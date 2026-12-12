# -*- coding: utf-8 -*-
"""Dump lvkit index.db into structured JSON digests for whole-project understanding."""
import sqlite3, json, os, sys, collections

db = sys.argv[1]
out = sys.argv[2]
os.makedirs(out, exist_ok=True)
c = sqlite3.connect(db)
c.row_factory = sqlite3.Row

def rows(sql, *a):
    return [dict(r) for r in c.execute(sql, a)]

def dump(name, obj):
    with open(os.path.join(out, name), 'w', encoding='utf-8') as f:
        json.dump(obj, f, ensure_ascii=False, indent=1)

# 1. VI inventory
vis = rows("SELECT * FROM vis")
dump('vis.json', vis)

# 2. terminals
terms = rows("SELECT * FROM terminals ORDER BY vi_path, ord")
dump('terminals.json', terms)

# 3. nodes (call graph raw)
nodes = rows("SELECT * FROM nodes")
dump('nodes.json', nodes)

# 4. events
ev = rows("SELECT * FROM event_sources")
dump('events.json', ev)

# 5. constants
cons = rows("SELECT * FROM constants")
dump('constants.json', cons)

# 6. typedefs
td = rows("SELECT * FROM typedefs")
dump('typedefs.json', td)
tdf = rows("SELECT * FROM typedef_fields ORDER BY typedef_path, seq")
dump('typedef_fields.json', tdf)

# 7. types
ty = rows("SELECT * FROM types")
dump('types.json', ty)
tf = rows("SELECT * FROM type_fields ORDER BY type_id, seq")
dump('type_fields.json', tf)
ti = rows("SELECT * FROM type_items ORDER BY type_id, seq")
dump('type_items.json', ti)

# 8. derived call graph by callee name
cnt = collections.Counter()
for n in nodes:
    if n['kind'] == 'vi' and n['name']:
        cnt[n['name']] += 1
dump('callee_counts.json', cnt.most_common())

summary = {
    'vis': len(vis),
    'terminals': len(terms),
    'nodes': len(nodes),
    'events': len(ev),
    'constants': len(cons),
    'typedefs': len(td),
    'types': len(ty),
    'vi_types': collections.Counter(v['vi_type'] for v in vis).most_common(),
    'node_kinds': collections.Counter(n['kind'] for n in nodes).most_common(),
}
dump('summary.json', summary)
print(json.dumps(summary, ensure_ascii=False, indent=1))
