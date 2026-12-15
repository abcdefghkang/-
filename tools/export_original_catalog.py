# -*- coding: utf-8 -*-
"""从原工程 lvkit 索引导出全量机器可读目录。
用法：python tools/export_original_catalog.py <工程根> <输出目录>
"""
import os, sys, json, csv, subprocess

LV = r"C:\Users\heiyashi\.workbuddy\binaries\python\versions\3.13.12\Scripts\lvkit.exe"

def q(root, sql):
    out, off, page = [], 0, 1000
    while True:
        page_sql = sql + (' LIMIT %d OFFSET %d' % (page, off))
        p = subprocess.run([LV, 'query', root, page_sql, '--no-refresh', '--format', 'json'],
                           capture_output=True, text=True, encoding='utf-8', timeout=600)
        if p.returncode != 0 or not p.stdout.strip():
            raise RuntimeError('query failed: ' + (p.stderr or p.stdout)[:300])
        d = json.loads(p.stdout)
        rows = [dict(zip(d['columns'], r)) for r in d['rows']] if isinstance(d, dict) and 'columns' in d else d
        out.extend(rows)
        if len(rows) < page: break
        off += page
    return out

def dump(rows, path):
    if not rows:
        open(path, 'w', encoding='utf-8').write('')
        return 0
    ks = list(rows[0].keys())
    with open(path, 'w', encoding='utf-8-sig', newline='') as f:
        w = csv.DictWriter(f, fieldnames=ks); w.writeheader()
        for r in rows: w.writerow(r)
    return len(rows)

def main():
    root, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    queries = {
      'vi_catalog.csv': "SELECT path,name,qualified_name,library,vi_type,lv_version,lock_state,exec_priority,reentrancy,callers_count,impact_score,window_title FROM vi ORDER BY path",
      'terminal_catalog.csv': "SELECT vi_path,name,direction,is_indicator,is_public,control_type,type_kind,type_descriptor,enum_values,field_names FROM terminal ORDER BY vi_path,name",
      'call_graph.csv': "SELECT vi_path,name,qualified_name,callee_path,callee_key FROM node WHERE kind='vi' ORDER BY vi_path",
      'event_catalog.csv': "SELECT vi_path,structure_uid,seq,frame,event,type_code FROM event_source ORDER BY vi_path",
      'class_facts.csv': "SELECT * FROM class_fact",
      'lvproj_facts.csv': "SELECT * FROM lvproj",
    }
    total = 0
    for fn, sql in queries.items():
        try:
            rows = q(root, sql)
            n = dump(rows, os.path.join(out, fn))
            print('%-24s %5d rows' % (fn, n))
            total += n
        except Exception as e:
            print('%-24s FAILED %s' % (fn, str(e)[:120]))
    print('total', total)

if __name__ == '__main__':
    main()
