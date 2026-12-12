# -*- coding: utf-8 -*-
import json, os, collections, re, sys
D = sys.argv[1]; ROOT = sys.argv[2]
L = lambda n: json.load(open(os.path.join(D, n), encoding='utf-8'))
vis = L('vis.json'); terms = L('terminals.json'); nodes = L('nodes.json')
ev = L('events.json'); cons = L('constants.json'); tds = L('typedefs.json')
tdf = L('typedef_fields.json'); types = L('types.json'); tfields = L('type_fields.json')

def rel(p): return p[len(ROOT):] if p and p.startswith(ROOT) else p
byname = {v['path']: v for v in vis}

print("="*90); print("B1. 入口 VI（callers=0 且不是 XControl 内部）"); print("="*90)
for v in vis:
    if v['callers_count'] == 0 and 'XControl' not in v['path']:
        print("  %-70s %s" % (rel(v['path'])[:70], ('窗口=' + v['window_title']) if v['window_title'] else ''))
print("  [XControl 内部 VI 共 %d 个，全部 callers=0，属属性/方法节点]"
      % sum(1 for v in vis if 'XControl' in v['path']))

print()
print("="*90); print("B2. 全部 XControl 及其成员 VI"); print("="*90)
xc = collections.defaultdict(list)
for v in vis:
    if 'XControl' in v['path']:
        r = rel(v['path'])
        # xcontrol name = top folder under XControl
        seg = r.split('\\')
        i = seg.index('XControl')
        key = seg[i+1] if len(seg) > i+1 else '?'
        xc[key].append(r)
for k in sorted(xc):
    print("  %-14s %d 个 VI" % (k, len(xc[k])))

print()
print("="*90); print("B3. 用户事件 / 界面交互点（按 VI 汇总）"); print("="*90)
byev = collections.defaultdict(collections.Counter)
for e in ev:
    byev[e['vi_path']][e['event']] += 1
for p in sorted(byev, key=lambda x: -sum(byev[x].values())):
    if 'XControl' in p and sum(byev[p].values()) < 3: continue
    print("\n  %s  (%d 个事件)" % (rel(p), sum(byev[p].values())))
    for name, n in byev[p].most_common(60):
        print("      - %s" % name)

print()
print("="*90); print("B4. 自定义控件 typedef（%d）" % len(tds)); print("="*90)
fields = collections.defaultdict(list)
for f in tdf: fields[f['typedef_path']].append(f)
for t in sorted(tds, key=lambda x: rel(x['path'])):
    print("\n  %s  kind=%s  type=%s" % (rel(t['path']), t['kind'], t['type_id']))
    fl = fields.get(t['path'], [])
    for f in fl[:40]:
        print("      %s%s : %s%s" % ('  ' * f['depth'], f['name'], f['type_id'],
                                     ('  default=' + f['default_text'][:40]) if f['default_text'] else ''))
    if len(fl) > 40: print("      ... 共 %d 个字段" % len(fl))
