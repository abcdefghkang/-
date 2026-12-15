# -*- coding: utf-8 -*-
"""Aggregate view of one AIXML: calls, string constants, property nodes, case selectors."""
import sys, os, re, collections
import xml.etree.ElementTree as ET

def fix(s):
    if not s: return s
    try: return s.encode('mac_roman').decode('gbk')
    except Exception: return s

path = sys.argv[1]
root = ET.parse(path).getroot()
calls = collections.Counter(); consts = collections.Counter()
props = collections.Counter(); locs = collections.Counter()
sel = collections.Counter(); structs = collections.Counter()
for el in root.iter():
    t = el.tag
    if t == 'Call':
        calls[fix(el.get('target') or '')] += 1
    elif t == 'Constant':
        v = fix(el.get('value') or '')
        ty = fix(el.get('type') or '')
        if v and len(v) <= 90:
            consts['%s = %s' % (ty[:28], v)] += 1
    elif t == 'Node':
        nm = fix(el.get('_name') or '')
        if nm == 'Property Node': props[fix(el.get('fields') or '')] += 1
        elif nm == 'Local Variable': locs[fix(el.get('element') or '')] += 1
    elif t == 'CaseFrame':
        sel[fix(el.get('selector'))[:50]] += 1
    elif t == 'Structure':
        structs[fix(el.get('_name') or '')] += 1

def show(title, c, n=28):
    print('\n===== %s (%d) =====' % (title, len(c)))
    for k, v in c.most_common(n):
        print('%4d  %s' % (v, k))

show('子VI调用', calls)
show('字符串/数值常量', consts, 40)
show('属性节点', props, 20)
show('局部变量', locs, 12)
show('条件帧选择器', sel, 20)
show('结构', structs)
