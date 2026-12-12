# -*- coding: utf-8 -*-
"""Convert extracted LLB member binaries into Zuehlke AIXML."""
import os, sys, io, glob

SD = r'C:\LV_MCP\bin\scripts\aixml-pylabview'
sys.path.insert(0, SD)
import vi2aixml  # noqa

SRC = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\llb_out'
DST = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\llb_aixml'
os.makedirs(DST, exist_ok=True)

files = []
for p in sorted(glob.glob(os.path.join(SRC, '*.bin'))):
    b = os.path.basename(p)
    if b.startswith(('syssupport_', 'ctlMenu_', 'paletteMenu_')):
        continue
    if '_icl8' in b or '_ICON' in b or '_icl4' in b or '_ics8' in b or '_STRG' in b:
        continue
    files.append(p)

ok = fail = 0
for p in files:
    dst = os.path.join(DST, os.path.splitext(os.path.basename(p))[0] + '.xml')
    if os.path.exists(dst) and os.path.getsize(dst) > 200:
        ok += 1
        continue
    buf = io.StringIO()
    old = sys.stdout
    sys.stdout = buf
    try:
        vi2aixml.main([p, dst])
        ok += 1
    except BaseException as ex:
        fail += 1
        print('FAIL %s : %s' % (os.path.basename(p), ex))
    finally:
        sys.stdout = old

print('llb members converted: ok=%d fail=%d total=%d' % (ok, fail, len(files)))
