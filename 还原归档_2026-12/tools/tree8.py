# -*- coding: utf-8 -*-
import json, sys

def show(nodes, ind, out, depth=0):
    for n in nodes:
        k = n.get('kind')
        if k == 'instance':
            q = n.get('qualified_name') or n.get('name')
            ins = [i.get('terminal') for i in (n.get('inputs') or []) if isinstance(i, dict)]
            outs = [o.get('terminal') for o in (n.get('outputs') or []) if isinstance(o, dict)]
            line = '%s[%s]' % (ind, q)
            if ins: line += ' in(%s)' % ','.join([x for x in ins if x][:6])
            if outs: line += ' out(%s)' % ','.join([x for x in outs if x][:6])
            out.append(line)
        elif k in ('constant', 'string-constant', 'numeric-constant'):
            st = n.get('settings') or {}
            v = n.get('value') or st.get('value') or st.get('string') or st.get('text') or ''
            out.append('%s"%s"' % (ind, str(v)[:70]))
        elif k == 'scope':
            sk = n.get('scope_kind') or (n.get('settings') or {}).get('scope-kind')
            cond = n.get('condition') or (n.get('settings') or {}).get('condition') or ''
            out.append('%s<%s %s>' % (ind, sk, str(cond)[:30]))
            for fr in (n.get('frames') or []):
                lab = fr.get('label')
                val = fr.get('value')
                tag = lab if lab not in (None, '') else val
                out.append('%s  ── 帧[%s]%s' % (ind, tag, ' (默认)' if fr.get('is_default') else ''))
                if depth < 6:
                    show(fr.get('body') or [], ind + '    ', out, depth + 1)
        elif k in ('call',):
            out.append('%s[call %s]' % (ind, n.get('qualified_name')))
        elif isinstance(n.get('body'), list):
            show(n['body'], ind, out, depth)
        if depth < 6 and isinstance(n.get('outputs'), list) and False:
            pass

for p in sys.argv[1:]:
    d = json.load(open(p, encoding='utf-8-sig'))
    print('\n' + '=' * 90)
    print('##', p.split('\\')[-1][:-5])
    print('  输入:', ', '.join([x.get('name') or '' for x in (d.get('inputs') or [])]))
    print('  输出:', ', '.join([x.get('name') or '' for x in (d.get('outputs') or [])]))
    out = []
    show(d.get('body') or [], ' ', out)
    print('\n'.join(out[:120]))
    if len(out) > 120:
        print('  ... 共 %d 行' % len(out))
