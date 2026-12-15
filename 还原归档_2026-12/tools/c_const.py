# -*- coding: utf-8 -*-
import json, os, re, sys, collections
D = sys.argv[1]
cons = json.load(open(os.path.join(D, 'constants.json'), encoding='utf-8'))
KEY = re.compile(r'(?i)(\\\\|\.mdb|\.accdb|\.ini|\.csv|\.tdms|\.xctl|\.lvlib|COM\d|192\.168|127\.0\.0\.1|Provider=|SELECT |INSERT |UPDATE |AA55|0x[0-9A-Fa-f]{2,}|注册|密码|admin|AT\+|AT\s|#|%\.|\\bCLSID|ADODB|\.xls|D:\\|C:\\|校验|CRC|波特率|115200|9600|6001|58432|234\.5)')
seen = collections.Counter()
for c in cons:
    v = (c['value'] or '').strip()
    if not v or len(v) > 220: continue
    if not KEY.search(v): continue
    seen[(v, c['label'] or '')] += 1
print("distinct interesting strings:", len(seen))
for (v, lab), n in sorted(seen.items(), key=lambda x: (-x[1], x[0][0])):
    print("%3d  %-24s %s" % (n, lab[:24], v.replace('\n', '\\n')[:200]))
