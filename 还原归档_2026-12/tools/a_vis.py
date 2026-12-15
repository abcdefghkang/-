# -*- coding: utf-8 -*-
import json, os, collections, re, sys
D = sys.argv[1]
L = lambda n: json.load(open(os.path.join(D, n), encoding='utf-8'))
vis = L('vis.json'); terms = L('terminals.json'); nodes = L('nodes.json')
ev = L('events.json'); cons = L('constants.json'); tds = L('typedefs.json')
ROOT = "C:\\Users\\heiyashi\\Desktop\\161\\产品测控软件\\产品测控软件 - 副本\\"

def rel(p):
    return p[len(ROOT):] if p.startswith(ROOT) else p

print("="*100)
print("A. VI 清单按目录分组（名称 / 类型 / 窗口标题 / 调用者数 / 影响分）")
print("="*100)
by = collections.defaultdict(list)
for v in vis:
    r = rel(v['path']); parts = r.split('\\')
    key = '\\'.join(parts[:2]) if len(parts) > 1 else parts[0]
    by[key].append(v)
for k in sorted(by):
    print("\n### %s   (%d)" % (k, len(by[k])))
    for v in sorted(by[k], key=lambda x: rel(x['path'])):
        wt = (' | 窗口:' + v['window_title']) if v['window_title'] else ''
        extra = []
        if v['vi_type'] != 'VI': extra.append(v['vi_type'])
        if v['reentrancy'] != 'non_reentrant': extra.append('reentrant:'+v['reentrancy'])
        if v['exec_inline']: extra.append('inline')
        if v['lock_state'] != 'unlocked': extra.append(v['lock_state'])
        print("  %-58s callers=%-3d impact=%-5d%s %s" % (
            rel(v['path']).replace(k + '\\', '')[:58], v['callers_count'], v['impact_score'],
            wt, ('[' + ','.join(extra) + ']') if extra else ''))
