# -*- coding: utf-8 -*-
"""Batch-convert every VI in the project to Zuehlke AIXML (pylabview backend, no LabVIEW)."""
import os, sys, io, json, time, traceback

SD = r'C:\LV_MCP\bin\scripts\aixml-pylabview'
sys.path.insert(0, SD)
WS = r'C://Users//heiyashi//Desktop//新建文件夹 (2)\产品测控软件2\产品测控软件 - 副本'
OUT = r'C://Users//heiyashi//Desktop//161//产品测控软件//_aixml_new'
os.makedirs(OUT, exist_ok=True)

import vi2aixml  # noqa

files = []
for root, dirs, fs in os.walk(WS):
    dirs[:] = [d for d in dirs if d.lower() != '.svn']
    for f in fs:
        if f.lower().endswith(('.vi', '.ctl')):
            files.append(os.path.join(root, f))
files.sort()

ok = fail = skip = 0
problems = []
t0 = time.time()
for i, p in enumerate(files, 1):
    rel = os.path.relpath(p, WS).replace('\\', '__') + '.xml'
    dst = os.path.join(OUT, rel)
    if os.path.exists(dst) and os.path.getsize(dst) > 100:
        skip += 1
        continue
    try:
        buf = io.StringIO()
        old = sys.stdout
        sys.stdout = buf
        try:
            vi2aixml.main([p, dst])
        finally:
            sys.stdout = old
        ok += 1
    except SystemExit as ex:
        fail += 1
        problems.append([os.path.relpath(p, WS), 'SystemExit', str(ex)])
    except Exception as ex:
        fail += 1
        problems.append([os.path.relpath(p, WS), type(ex).__name__, str(ex)[:200]])
    if i % 25 == 0:
        print('%d/%d ok=%d fail=%d skip=%d  %.0fs' % (i, len(files), ok, fail, skip, time.time() - t0), flush=True)

json.dump(problems, open(os.path.join(OUT, '_problems.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('DONE total=%d ok=%d fail=%d skip=%d in %.0fs' % (len(files), ok, fail, skip, time.time() - t0), flush=True)
