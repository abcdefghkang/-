# -*- coding: utf-8 -*-
import json, glob, os, collections

D = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\json8'

def walk(nodes, out, depth=0):
    for n in nodes:
        out.append((depth, n))
        for k in ('frames', 'diagrams', 'children', 'items'):
            if isinstance(n.get(k), list):
                walk(n[k], out, depth + 1)

for f in sorted(glob.glob(os.path.join(D, '*.json'))):
    try:
        d = json.load(open(f, encoding='utf-8-sig'))
    except Exception as e:
        print('##', os.path.basename(f), 'parse fail', e); continue
    print('\n' + '=' * 78)
    print('##', os.path.basename(f)[:-5])
    ins = [x.get('name') for x in (d.get('inputs') or [])]
    outs = [x.get('name') for x in (d.get('outputs') or [])]
    print('  输入:', ', '.join([x for x in ins if x]))
    print('  输出:', ', '.join([x for x in outs if x]))
    body = d.get('body') or []
    flat = []
    walk(body, flat)
    kinds = collections.Counter()
    insts = collections.Counter()
    consts = []
    sels = collections.Counter()
    for depth, n in flat:
        k = n.get('kind')
        kinds[k] += 1
        if k in ('instance', 'call') and n.get('qualified_name'):
            insts[n['qualified_name']] += 1
        if k in ('constant', 'const'):
            v = n.get('value')
            if v in (None, ''):
                st = n.get('settings') or {}
                v = st.get('value') or st.get('string') or st.get('label')
            if v not in (None, ''):
                consts.append(str(v)[:60])
        st = n.get('settings') or {}
        for kk in ('selector', 'frame', 'case', 'diagram-name', 'label'):
            if st.get(kk) not in (None, ''):
                sels[str(st.get(kk))[:40]] += 1
    print('  节点类型:', dict(kinds.most_common(8)))
    if sels:
        print('  分支/标签:', dict(sels.most_common(20)))
    if consts:
        seen = []
        for c in consts:
            if c not in seen: seen.append(c)
        print('  常量:', ' | '.join(seen[:26]))
    if insts:
        print('  调用:', '; '.join('%s×%d' % (a, b) for a, b in insts.most_common(14)))
