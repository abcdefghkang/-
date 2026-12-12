# -*- coding: utf-8 -*-
"""VI Scripting 侧能力探针：关键对象的可放置性（AIXML 已知做不到的那几项）。"""
import os
import sys
import traceback

sys.stdout.reconfigure(encoding='utf-8')
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'tools'))
os.environ.setdefault('LABVIEW_VERSION', '2018')
os.environ.setdefault('LABVIEW_HOME', r'C:\Program Files (x86)\National Instruments\LabVIEW 2018')
import lvscript  # noqa: E402

PROBES = ['Split Array', 'Timestamp Constant', 'Event Structure', 'While Loop',
          'Case Structure', 'Formula Node', 'Array Subset', 'Delete From Array',
          'Build Array', 'Bundle By Name', 'Unbundle By Name']

s = lvscript.Session()
try:
    for q in ['Split Array', 'Timestamp', 'Event Structure']:
        st = s.search_styles(q, limit=6)
        print('style "%s": total=%d -> %s' % (q, st['total'], [m['name'] for m in st['matches']]))

    tmp = os.path.join(HERE, 'out', 'Probe_Objects.vi')
    os.makedirs(os.path.dirname(tmp), exist_ok=True)
    if os.path.exists(tmp):
        os.remove(tmp)
    s.new_vi(tmp)
    d = s.diagram(tmp)
    x = 40
    for name in PROBES:
        try:
            ref = s.new_object(d, name, (x, 40))
            terms = list(s._terminals(ref))
            print('%-22s OK    terminals=%s' % (name, terms[:8]))
        except Exception as exc:  # noqa
            print('%-22s FAIL  %s' % (name, str(exc).splitlines()[0][:110]))
        x += 120
    s.save(tmp)
    print('probe vi:', tmp, os.path.getsize(tmp), 'bytes')
finally:
    try:
        s.app.Quit()
    except Exception:
        traceback.print_exc()
