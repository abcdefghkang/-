# -*- coding: utf-8 -*-
"""Aggregate call-site signatures for the Action engine (which lives in 系统支持.llb)."""
import os, re, glob, collections
import xml.etree.ElementTree as ET

SRC = r'C:\Users\heiyashi\Desktop\161\产品测控软件\原工程还原_数据\14_AIXML'
def fix(s):
    if not s: return s
    try: return s.encode('mac_roman').decode('gbk')
    except Exception: return s

sig = collections.defaultdict(lambda: {'in': collections.Counter(), 'out': collections.Counter(), 'n': 0, 'callers': set()})
for f in glob.glob(os.path.join(SRC, '*.xml')):
    try: root = ET.parse(f).getroot()
    except Exception: continue
    for el in root.iter('Call'):
        t = fix(el.get('target') or '')
        if not re.search(r'Action|TestResource|Lv2g', t): continue
        s = sig[t]; s['n'] += 1; s['callers'].add(os.path.basename(f)[:-4].split('__')[-1])
        for e in (el.get('inputs') or '').split(','):
            if ':' in e: s['in'][fix(e.split(':')[0]).strip()] += 1
        for e in (el.get('outputs') or '').split(','):
            if ':' in e: s['out'][fix(e.split(':')[0]).strip()] += 1

for t in sorted(sig, key=lambda x: -sig[x]['n']):
    s = sig[t]
    print('\n## %s  （调用 %d 次，来自 %d 个 VI）' % (t, s['n'], len(s['callers'])))
    print('   输入:', ', '.join(k for k, _ in s['in'].most_common(14)))
    print('   输出:', ', '.join(k for k, _ in s['out'].most_common(14)))
    print('   调用者:', ', '.join(sorted(list(s['callers']))[:6]))
