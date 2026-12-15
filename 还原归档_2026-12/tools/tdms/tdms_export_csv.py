# -*- coding: utf-8 -*-
"""导出 TDMS 实测结构 CSV（20 文件级 / 21 组级）与交叉验证 CSV（22）。"""
import csv
import io
import json
import os
import sys

sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:\Users\heiyashi\AppData\Local\Temp\lvread')

import tdms_pure

DATA_DIR = r'C:\Users\heiyashi\Documents\空气涡轮起动机超越旋转试验台\老软件\存储数据'
OUT_DIR = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\ghrepo\还原归档_2026-12\data'
FILES = ['202602.tdms', '202511.tdms', '202509.tdms', '202510.tdms']

rows_file, rows_group = [], []
for name in FILES:
    path = os.path.join(DATA_DIR, name)
    f = tdms_pure.TdmsFile.read(path, read_data=True)
    chans = f.channels()
    with_data = [c for c in chans if c['values']]
    total = sum(len(c['values']) for c in with_data)
    nonzero = sum(1 for c in with_data for v in c['values'] if v)
    maxabs = max((abs(float(v)) for c in with_data for v in c['values']), default=0.0)
    types = sorted({tdms_pure.TYPE_NAME.get(c['type'], str(c['type'])) for c in with_data})
    rows_file.append({
        '文件': name, '字节': os.path.getsize(path), '端序': '大端(>)' if f.endianness == '>' else '小端(<)',
        '版本': f.version, 'Segment数': len(f.segments), '组数': len(f.groups()),
        '通道数': len(chans), '有值通道数': len(with_data), '数值总数': total,
        '非零值数': nonzero, '最大绝对值': ('%.6g' % maxabs) if maxabs else '0',
        '数据类型': '/'.join(types) if types else '-',
    })
    print(name, rows_file[-1])
    for g in f.groups():
        gc = f.channels(g['name'])
        gd = [c for c in gc if c['values']]
        rows_group.append({
            '文件': name, '组名': g['name'], '通道数': len(gc), '有值通道数': len(gd),
            '数值总数': sum(len(c['values']) for c in gd),
            '首通道': gc[0]['name'] if gc else '', '末通道': gc[-1]['name'] if gc else '',
            '通道类型': tdms_pure.TYPE_NAME.get(gc[0]['type'], str(gc[0]['type'])) if gc else '',
            '每通道值数': gc[0]['num_values'] if gc else '',
        })

with io.open(os.path.join(OUT_DIR, '20_TDMS实测文件结构.csv'), 'w', encoding='utf-8-sig', newline='') as fh:
    w = csv.DictWriter(fh, fieldnames=list(rows_file[0].keys()))
    w.writeheader()
    w.writerows(rows_file)

with io.open(os.path.join(OUT_DIR, '21_TDMS实测组通道明细.csv'), 'w', encoding='utf-8-sig', newline='') as fh:
    w = csv.DictWriter(fh, fieldnames=list(rows_group[0].keys()))
    w.writeheader()
    w.writerows(rows_group)

# 22 号：交叉验证结果
with io.open(r'C:\Users\heiyashi\AppData\Local\Temp\lvread\tdms_crosscheck.json', encoding='utf-8') as fh:
    cross = json.load(fh)
rows = []
for item in cross['files']:
    checks = item.get('value_checks', [])
    rows.append({
        '项目': '读侧结构', '对象': item['file'],
        '我方(tdms_pure)': '组%d/通道%d' % (item['groups_pure'], item['channels_pure']),
        '参照(npTDMS)': '组%d/通道%d' % (item['groups_ref'], item['channels_ref']),
        '结果': '一致' if (item['groups_pure'] == item['groups_ref'] and
                          item['channels_pure'] == item['channels_ref'] and
                          item['group_names_equal']) else '不一致',
    })
    for chk in checks:
        if 'error' in chk:
            rows.append({'项目': '读侧数值', '对象': item['file'], '我方(tdms_pure)': '-',
                         '参照(npTDMS)': chk['error'], '结果': '异常'})
        else:
            rows.append({'项目': '读侧数值', '对象': '%s / %s / %s' % (item['file'], chk['group'], chk['channel']),
                         '我方(tdms_pure)': '%d 值' % chk['n'], '参照(npTDMS)': '%s，%d 值' % (chk['ref_dtype'], chk['n']),
                         '结果': '逐值一致' if chk['match'] else '不一致'})
for t in cross['write_tests']:
    rows.append({'项目': '写侧互读', '对象': '%s → %s' % (t['writer'], t['reader']),
                 '我方(tdms_pure)': '写入 %s' % ('OK' if t.get('all_match') else 'FAIL'),
                 '参照(npTDMS)': str(t.get('channels_match', t.get('c1'))),
                 '结果': '通过' if t.get('all_match') else '失败'})
with io.open(os.path.join(OUT_DIR, '22_TDMS交叉验证.csv'), 'w', encoding='utf-8-sig', newline='') as fh:
    w = csv.DictWriter(fh, fieldnames=['项目', '对象', '我方(tdms_pure)', '参照(npTDMS)', '结果'])
    w.writeheader()
    w.writerows(rows)

print('rows:', len(rows_file), len(rows_group), len(rows))
