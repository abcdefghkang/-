# -*- coding: utf-8 -*-
import csv, os, json, shutil, glob, sys
OUT = r'C:\Users\heiyashi\Desktop\161\产品测控软件\原工程还原_数据'
WS  = r'C:\Users\heiyashi\Desktop\161\产品测控软件\产品测控软件 - 副本'
FP  = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\fp'
FULL= r'C:\Users\heiyashi\AppData\Local\Temp\lvread\full'

# --- IO 汇总 ---
rows = []
for kind, fn in (('AI', 'AI Config.csv'), ('DI', 'DI Config.csv'), ('DO', 'DO Config.csv'), ('AO', 'AO Config.csv')):
    p = os.path.join(WS, '下位机程序', '资源配置', fn)
    with open(p, encoding='gbk', errors='replace') as f:
        r = csv.reader(f)
        hdr = next(r)
        for x in r:
            if not any(x): continue
            rows.append([kind] + x)
with open(os.path.join(OUT, '08_IO配置汇总.csv'), 'w', encoding='utf-8-sig', newline='') as f:
    w = csv.writer(f)
    w.writerow(['类型'] + hdr)
    w.writerows(rows)
print('08_IO配置汇总.csv', len(rows))

# --- 数据库表 ---
dbrows = []
src = os.path.join(os.path.dirname(OUT), '..', 'x')
txt = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\mdb2.txt'
cur = None
for line in open(txt, encoding='utf-8', errors='replace'):
    line = line.rstrip('\n')
    if line.startswith('=== '):
        cur = line[4:]; dbrows.append([cur, '', ''])
    elif line.strip().startswith('ROW|') and cur:
        dbrows.append([cur, '示例', line.strip()[4:][:300]])
with open(os.path.join(OUT, '09_数据库表清单.csv'), 'w', encoding='utf-8-sig', newline='') as f:
    w = csv.writer(f)
    w.writerow(['表', '类型', '内容/示例'])
    w.writerows(dbrows)
print('09_数据库表清单.csv', len(dbrows))

# --- 面板几何 ---
pd = os.path.join(OUT, '10_前面板几何')
os.makedirs(pd, exist_ok=True)
n = 0
for p in glob.glob(os.path.join(FP, '*_manifest.json')):
    shutil.copy2(p, pd); n += 1
print('10_前面板几何', n)

# --- 索引摘要 ---
s = json.load(open(os.path.join(FULL, 'summary.json'), encoding='utf-8'))
import sqlite3
db = r'C:\Users\heiyashi\.lvkit\cache\projects\产品测控软件---副本-a35a9149\index\43847c87\index.db'
c = sqlite3.connect(db)
s['按目录VI数'] = c.execute("select substr(path, instr(path,'副本\\')+3) p, count(*) from vis group by substr(p,1,instr(p,'\\')-1)").fetchall()
s['上位机VI数'] = c.execute("select count(*) from vis where path like '%上位机程序%'").fetchone()[0]
s['下位机VI数'] = c.execute("select count(*) from vis where path like '%下位机程序%'").fetchone()[0]
json.dump(s, open(os.path.join(OUT, '11_索引摘要.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('11_索引摘要.json ok')
