# -*- coding: utf-8 -*-
"""验证：pylabview composer 写出的 VI，LabVIEW 2018 能否加载（VI Scripting 侧实测）。"""
import os
import sys
import traceback

sys.stdout.reconfigure(encoding='utf-8')
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'tools'))
os.environ.setdefault('LABVIEW_VERSION', '2018')
os.environ.setdefault('LABVIEW_HOME', r'C:\Program Files (x86)\National Instruments\LabVIEW 2018')
import lvscript  # noqa: E402

TARGET = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\aixtest\RoundTrip_y_eq_kx_b.vi'
s = lvscript.Session()
try:
    print('size:', os.path.getsize(TARGET), 'bytes')
    ref = s.vi(TARGET)
    print('open OK, ref =', ref)
    objs = s.find(TARGET, 'Node')
    print('nodes:', len(objs))
    for cls in ('Numeric', 'DigitalNumeric', 'Control', 'Indicator'):
        try:
            print('  %-16s %d' % (cls, len(s.find(TARGET, cls))))
        except Exception as exc:  # noqa
            print('  %-16s ERR %s' % (cls, str(exc).splitlines()[0][:80]))
    try:
        s.save(TARGET)
        print('save OK')
    except Exception as exc:  # noqa
        print('save ERR', str(exc).splitlines()[0][:120])
except Exception as exc:  # noqa
    print('OPEN FAILED:', str(exc).splitlines()[0][:300])
    traceback.print_exc(limit=1)
finally:
    try:
        s.app.Quit()
    except Exception:
        pass
