# -*- coding: utf-8 -*-
"""双向交叉验证：纯 Python 解析器 vs npTDMS（读出结果对撞 + 写回互读）。"""
import io
import json
import os
import sys
import time

sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:\Users\heiyashi\AppData\Local\Temp\lvread\nptdms')
sys.path.insert(0, r'C:\Users\heiyashi\AppData\Local\Temp\lvread')

import numpy as np
import nptdms
import tdms_pure

DATA_DIR = r'C:\Users\heiyashi\Documents\空气涡轮起动机超越旋转试验台\老软件\存储数据'
OUT_JSON = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\tdms_crosscheck.json'
report = {'reader_pure': 'tdms_pure.py', 'reader_ref': 'npTDMS %s' % nptdms.__version__,
          'files': [], 'write_tests': []}

for name in ['202602.tdms', '202511.tdms', '202509.tdms', '202510.tdms']:
    path = os.path.join(DATA_DIR, name)
    if not os.path.exists(path):
        continue
    t0 = time.time()
    pure = tdms_pure.TdmsFile.read(path, read_data=True)
    t_pure = time.time() - t0
    meta = nptdms.TdmsFile.read_metadata(path)

    pure_groups = {g['name']: g for g in pure.groups()}
    ref_groups = {g.name: g for g in meta.groups()}
    entry = {
        'file': name, 'size': os.path.getsize(path),
        'endianness': pure.endianness, 'version': pure.version,
        'pure_seconds': round(t_pure, 2),
        'n_segments': len(pure.segments),
        'groups_pure': len(pure_groups), 'groups_ref': len(ref_groups),
        'channels_pure': len(pure.channels()), 'channels_ref': sum(len(g.channels()) for g in meta.groups()),
        'group_names_equal': set(pure_groups) == set(ref_groups),
        'channels_with_data': 0, 'total_values': 0, 'nonzero_values': 0,
        'max_abs': 0.0, 'dtype_set': set(),
    }
    for gname, g in pure_groups.items():
        for c in pure.channels(gname):
            if c['values']:
                entry['channels_with_data'] += 1
                entry['total_values'] += len(c['values'])
                entry['nonzero_values'] += sum(1 for v in c['values'] if v)
                m = max(abs(float(v)) for v in c['values'])
                entry['max_abs'] = max(entry['max_abs'], m)
                if c['type'] is not None:
                    entry['dtype_set'].add(tdms_pure.TYPE_NAME.get(c['type'], c['type']))
    entry['dtype_set'] = sorted(entry['dtype_set'])

    # 抽样对撞：每个组里第一个有数据的通道，与 npTDMS 逐值比较
    checks = []
    try:
        with nptdms.TdmsFile.open(path) as f:
            for gname, g in pure_groups.items():
                for c in pure.channels(gname):
                    if not c['values']:
                        continue
                    ref = f[gname][c['name']][:]
                    same = len(ref) == len(c['values']) and np.allclose(
                        np.array(c['values'], dtype=float), np.array(ref, dtype=float), equal_nan=True)
                    checks.append({'group': gname, 'channel': c['name'], 'n': len(ref),
                                   'match': bool(same), 'ref_dtype': str(ref.dtype)})
                    break
    except Exception as exc:  # noqa
        checks.append({'error': '%s: %s' % (type(exc).__name__, exc)})
    entry['value_checks'] = checks
    report['files'].append(entry)

    print('%s  %d B  seg=%d  groups=%d(pure)/%d(ref)  channels=%d/%d  names_equal=%s' % (
        name, entry['size'], entry['n_segments'], entry['groups_pure'], entry['groups_ref'],
        entry['channels_pure'], entry['channels_ref'], entry['group_names_equal']))
    print('   pure=%.2fs  channels_with_data=%d  values=%d  nonzero=%d  max|v|=%.6g  dtypes=%s' % (
        t_pure, entry['channels_with_data'], entry['total_values'], entry['nonzero_values'],
        entry['max_abs'], entry['dtype_set']))
    for chk in checks:
        print('   check:', chk)

# ---------------- 写回测试 ----------------
SPEC = {
    'properties': {'name': ('string', 'LV_RESTORE_TEST'), '说明': ('string', '纯Python写入验证')},
    'groups': [{
        'name': 'RIU4B接收值',
        'properties': {'传感器Min': ('f64', -100.0), '传感器Max': ('f64', 100.0), '信号100%': ('f64', 5.0)},
        'channels': [
            {'name': '[RIU4B]转速，01', 'type': 'f64', 'values': [1.5, -2.25, 3.0, 0.0],
             'properties': {'单位': ('string', 'r/min')}},
            {'name': '[RIU4B]温度，02', 'type': 'f32', 'values': [20.5, 21.0, 19.75, 22.0]},
            {'name': '[RIU4B]状态字，03', 'type': 'i32', 'values': [1, 0, 7, 65535]},
        ],
    }],
}


def spec_to_pure(spec):
    """把 (type, value) 属性规格展开为 tdms_pure 需要的 {name: value} + 类型映射"""
    root_props = {k: v[1] for k, v in spec.get('properties', {}).items()}
    groups = []
    for g in spec['groups']:
        groups.append({
            'name': g['name'],
            'properties': {k: v[1] for k, v in g.get('properties', {}).items()},
            'channels': [{'name': c['name'], 'type': c['type'], 'values': c['values'],
                          'properties': {k: v[1] for k, v in c.get('properties', {}).items()}}
                         for c in g['channels']],
        })
    return root_props, groups


def write_with_pure(path, spec):
    """tdms_pure.write_tdms 只接受 {name: value}，这里按值类型自动推属性类型"""
    def typed(props):
        out = {}
        for k, v in props.items():
            if isinstance(v, tuple) and len(v) == 2:
                tname, val = v
                out[k] = ({'string': 0x20, 'f64': 10, 'f32': 9, 'i32': 3, 'i16': 2, 'u8': 5}[tname], val)
            elif isinstance(v, str):
                out[k] = (0x20, v)
            elif isinstance(v, float):
                out[k] = (10, v)
            elif isinstance(v, int):
                out[k] = (3, v)
            else:
                raise ValueError(k)
        return out

    groups = []
    for g in spec['groups']:
        groups.append({
            'name': g['name'], 'properties': typed(g.get('properties', {})),
            'channels': [{'name': c['name'], 'type': c['type'], 'values': c['values'],
                          'properties': typed(c.get('properties', {}))} for c in g['channels']],
        })
    tdms_pure.write_tdms(path, typed(spec.get('properties', {})), groups)


WP = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\out_pure_write.tdms'
write_with_pure(WP, SPEC)
# 1) 用 npTDMS 独立读回
with nptdms.TdmsFile.open(WP) as f:
    ok_np = []
    for g in SPEC['groups']:
        for c in g['channels']:
            vals = f[g['name']][c['name']][:]
            same = (len(vals) == len(c['values']) and
                    np.allclose(np.array(vals, dtype=float), np.array(c['values'], dtype=float)))
            ok_np.append(same)
    np_root = dict(f.properties)
report['write_tests'].append({
    'writer': 'tdms_pure.write_tdms', 'reader': 'npTDMS',
    'path': WP, 'size': os.path.getsize(WP),
    'root_properties_read_back': {k: str(v) for k, v in np_root.items()},
    'channels_match': ok_np, 'all_match': all(ok_np),
})
print('\n[write->pure / read->npTDMS] size=%d  root_props=%s  channel_match=%s' % (
    os.path.getsize(WP), {k: str(v) for k, v in np_root.items()}, ok_np))

# 2) 用纯 Python 读回自己写的文件
f2 = tdms_pure.TdmsFile.read(WP, read_data=True)
ok_self = []
for g in SPEC['groups']:
    for c in g['channels']:
        got = [x for x in f2.channels(g['name']) if x['name'] == c['name']][0]['values']
        ok_self.append(len(got) == len(c['values']) and np.allclose(
            np.array(got, dtype=float), np.array(c['values'], dtype=float)))
report['write_tests'].append({'writer': 'tdms_pure.write_tdms', 'reader': 'tdms_pure',
                             'channels_match': ok_self, 'all_match': all(ok_self)})
print('[write->pure / read->pure] channel_match=%s' % ok_self)

# 3) 用 npTDMS 写，用纯 Python 读（验证我们的读取器能读标准小端写入器产物）
WN = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\out_nptdms_write.tdms'
with nptdms.TdmsWriter(WN) as writer:
    writer.write_segment([
        nptdms.RootObject(properties={'name': 'NP_WRITE'}),
        nptdms.GroupObject('G1', properties={'k': 'v'}),
        nptdms.ChannelObject('G1', 'C1', np.array([1.0, 2.0, 3.5], dtype=np.float64),
                             properties={'unit': 'V'}),
        nptdms.ChannelObject('G1', 'C2', np.array([-1, 0, 5], dtype=np.int32)),
    ])
f3 = tdms_pure.TdmsFile.read(WN, read_data=True)
c1 = [x for x in f3.channels('G1') if x['name'] == 'C1'][0]['values']
c2 = [x for x in f3.channels('G1') if x['name'] == 'C2'][0]['values']
ok_np2 = (np.allclose(np.array(c1, dtype=float), [1.0, 2.0, 3.5]) and list(c2) == [-1, 0, 5])
report['write_tests'].append({'writer': 'npTDMS', 'reader': 'tdms_pure', 'path': WN,
                             'c1': c1, 'c2': c2, 'all_match': bool(ok_np2)})
print('[write->npTDMS / read->pure] root_props=%s c1=%s c2=%s  match=%s' % (
    f3.properties, c1, c2, ok_np2))

with io.open(OUT_JSON, 'w', encoding='utf-8') as fh:
    json.dump(report, fh, ensure_ascii=False, indent=1)
print('\nwritten', OUT_JSON)
