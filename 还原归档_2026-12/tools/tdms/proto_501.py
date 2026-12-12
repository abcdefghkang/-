# -*- coding: utf-8 -*-
"""打印 MsgID=501 全部信号定义，并抽取历史 TDMS 实际值做量程比对。"""
import csv
import io
import sys

sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:\Users\heiyashi\AppData\Local\Temp\lvread')
import tdms_pure

PATH = r'c:\Users\heiyashi\Desktop\161\产品测控软件\原工程还原_数据\15_协议信号解析定义表_全量.csv'
rows = list(csv.DictReader(io.open(PATH, encoding='utf-8-sig', newline='')))

sel = [r for r in rows if r['MsgID'] == '501']
sel.sort(key=lambda r: int(r['偏移']))
print('MsgID=501 共 %d 行' % len(sel))
for r in sel:
    print('%3s | %-22s | %-10s | len=%-3s off=%-4s | %-4s | LSB=%-6s | %s..%s | %s' % (
        r['信号索引ID'], r['信号名称'], r['信号缩写'], r['长度'], r['偏移'],
        r['单位'], r['LSB'], r['传感器Min'], r['传感器Max'], r['信号类型']))

DATA = r'C:\Users\heiyashi\Documents\空气涡轮起动机超越旋转试验台\老软件\存储数据'
for name, gname, chname in [
    ('202510.tdms', '2025-10-30/20250423-01_FC-XLSD_20250423-01', None),
    ('202602.tdms', '2026-02-09/20250423-01_FC-XLSD_20250423-01', None),
]:
    f = tdms_pure.TdmsFile.read(DATA + '\\' + name, read_data=True)
    chans = [c for c in f.channels(gname) if c['values']]
    print('\n%s 组=%s 有值通道=%d' % (name, gname, len(chans)))
    for c in chans[:2]:
        print('  通道 %s  值(%d)=%s' % (c['name'], len(c['values']),
                                      [round(float(v), 3) for v in c['values']]))
