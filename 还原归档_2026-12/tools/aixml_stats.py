# -*- coding: utf-8 -*-
"""Summarise Zuehlke AIXML exports: per-VI node/wire/constant/call statistics."""
import os, csv, json, collections
import xml.etree.ElementTree as ET

SRC = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\aixml_all'
OUT = r'C:\Users\heiyashi\Desktop\161\产品测控软件\原工程还原_数据\13_AIXML统计.csv'

def fix(s):
    if not s: return s
    try: return s.encode('mac_roman').decode('gbk')
    except Exception: return s

rows = []
tot = collections.Counter()
problems = []
for fn in sorted(os.listdir(SRC)):
    if not fn.endswith('.xml') or fn.startswith('_'): continue
    p = os.path.join(SRC, fn)
    try:
        root = ET.parse(p).getroot()
    except Exception as ex:
        problems.append([fn, type(ex).__name__])
        continue
    typ = 'CTL' if '.ctl.' in fn else 'VI'
    c = collections.Counter(); calls = collections.Counter(); wires = 0
    for el in root.iter():
        t = el.tag
        if t in ('Control', 'Indicator'): c['控件'] += 1
        elif t == 'Constant': c['常量'] += 1
        elif t == 'Node':
            c['节点'] += 1
            nm = fix(el.get('_name') or '')
            if nm == 'Local Variable': c['局部变量'] += 1
            elif nm == 'Property Node': c['属性节点'] += 1
            elif nm == 'Invoke Node': c['调用节点'] += 1
        elif t == 'Call':
            c['子VI调用'] += 1; calls[fix(el.get('target') or '')] += 1
        elif t == 'Structure': c['结构'] += 1
        elif t == 'CaseFrame': c['分支帧'] += 1
        elif t in ('Wire', 'WireBranch', 'Tunnel'): wires += 1
        for v in (el.get('inputs') or '').split(','):
            if ':' in v: c['连线端点'] += 1
    name = fn[:-4].replace('__', '\\')
    rows.append([name, typ, c['控件'], c['常量'], c['节点'], c['结构'], c['子VI调用'], wires,
                 c['局部变量'], c['属性节点'], c['分支帧'],
                 ';'.join('%s×%d' % (k, v) for k, v in calls.most_common(3))])
    if typ == 'VI':
        for k in c: tot[k] += c[k]

with open(OUT, 'w', encoding='utf-8-sig', newline='') as f:
    w = csv.writer(f)
    w.writerow(['VI', '类型', '控件', '常量', '节点', '结构', '子VI调用', '隧道/线', '局部变量', '属性节点', '分支帧', '主要被调'])
    w.writerows(rows)

summary = {'files': len(rows), 'vi': sum(1 for r in rows if r[1] == 'VI'),
           'ctl': sum(1 for r in rows if r[1] == 'CTL'),
           'controls': tot['控件'], 'constants': tot['常量'], 'nodes': tot['节点'],
           'structures': tot['结构'], 'calls': tot['子VI调用'], 'wires': tot['连线端点'],
           'locals': tot['局部变量'], 'props': tot['属性节点'], 'frames': tot['分支帧'],
           'parse_failures': len(problems)}
json.dump(summary, open(os.path.join(SRC, '_summary.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(json.dumps(summary, ensure_ascii=False))
