# -*- coding: utf-8 -*-
"""npTDMS 结构扫描：read_metadata 取结构，少量通道取数值，避免大文件 O(n^2)。"""
import io
import json
import os
import sys
import time

sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:\Users\heiyashi\AppData\Local\Temp\lvread\nptdms')

import numpy as np
import nptdms

DATA_DIR = r'C:\Users\heiyashi\Documents\空气涡轮起动机超越旋转试验台\老软件\存储数据'
OUT = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\tdms_nptdms_report.json'

summary = {'tool': 'npTDMS %s + numpy %s' % (nptdms.__version__, np.__version__), 'files': []}

for name in ['202602.tdms', '202511.tdms', '202509.tdms', '202510.tdms']:
    path = os.path.join(DATA_DIR, name)
    if not os.path.exists(path):
        continue
    t0 = time.time()
    meta = nptdms.TdmsFile.read_metadata(path)
    info = {
        'file': name,
        'size': os.path.getsize(path),
        'root_properties': {k: str(v) for k, v in meta.properties.items()},
        'n_groups': len(meta.groups()),
        'groups': [],
    }
    for g in meta.groups():
        channels = g.channels()
        ginfo = {
            'name': g.name,
            'properties': {k: str(v) for k, v in g.properties.items()},
            'n_channels': len(channels),
            'first_channel': channels[0].name if channels else None,
            'last_channel': channels[-1].name if channels else None,
            'channel_dtype': str(channels[0].dtype) if channels else None,
            'n_values_per_channel': len(channels[0]) if channels else None,
            'first_channel_properties': ({k: str(v) for k, v in channels[0].properties.items()}
                                         if channels else {}),
        }
        info['groups'].append(ginfo)
    info['meta_seconds'] = round(time.time() - t0, 3)

    # 只读第一个组的第一条通道数值（单次读取，代价可控）
    t1 = time.time()
    try:
        with nptdms.TdmsFile.open(path) as f:
            g0 = f.groups()[0]
            c0 = g0.channels()[0]
            d = c0[:]
            info['sample'] = {
                'channel': c0.name,
                'values': [round(float(x), 6) for x in d],
            }
            # 大文件只再抽最后一条通道的末 3 个值
            chs = g0.channels()
            if len(chs) > 1:
                cl = chs[-1]
                dl = cl[:]
                info['sample_last'] = {
                    'channel': cl.name,
                    'values': [round(float(x), 6) for x in dl[-3:]],
                }
    except Exception as exc:  # noqa
        info['sample_error'] = '%s: %s' % (type(exc).__name__, exc)
    info['sample_seconds'] = round(time.time() - t1, 3)

    summary['files'].append(info)
    print('=' * 78)
    print('%s  %d bytes  groups=%d  meta=%.3fs  sample=%.3fs' % (
        name, info['size'], info['n_groups'], info['meta_seconds'], info['sample_seconds']))
    print('  root props :', info['root_properties'])
    for g in info['groups']:
        print('  [group] %s | props=%s' % (g['name'], g['properties']))
        print('          channels=%d  首=%s  末=%s  dtype=%s  n=%s' % (
            g['n_channels'], g['first_channel'], g['last_channel'],
            g['channel_dtype'], g['n_values_per_channel']))
        if g['first_channel_properties']:
            print('          chan props=%s' % g['first_channel_properties'])
    if 'sample' in info:
        print('  sample[%s] = %s' % (info['sample']['channel'], info['sample']['values']))
    if 'sample_last' in info:
        print('  last  [%s] = %s' % (info['sample_last']['channel'], info['sample_last']['values']))

with io.open(OUT, 'w', encoding='utf-8') as fh:
    json.dump(summary, fh, ensure_ascii=False, indent=1)
print('\nwritten', OUT)
