# -*- coding: utf-8 -*-
import re, os
TMP = r'C:\Users\heiyashi\AppData\Local\Temp\lvread'
g = {'__name__': '__main__'}
for f in ('build_report.py', 'build_report2.py', 'build_report3.py'):
    exec(open(os.path.join(TMP, f), encoding='utf-8').read(), g)

parts = g['parts']
shell = open(os.path.join(TMP, 'shell.html'), encoding='utf-8').read()
for k, v in parts.items():
    shell = shell.replace('<!--%s-->' % k, v)
missing = re.findall(r'<!--(__[A-Z]+__)-->', shell)
out = r'C:\Users\heiyashi\Desktop\161\产品测控软件\原工程完整还原报告.html'
open(out, 'w', encoding='utf-8').write(shell)
print('written', len(shell), 'chars; missing:', missing)
