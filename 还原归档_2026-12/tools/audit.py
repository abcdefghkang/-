# -*- coding: utf-8 -*-
"""全量复核：把报告里的每个数字与原始数据对撞，输出 PASS/FAIL 清单。"""
import csv, os, glob, json, collections

DATA = r'C:\Users\heiyashi\Desktop\161\产品测控软件\原工程还原_数据'
PROJ = r'C:\Users\heiyashi\Desktop\161\产品测控软件\产品测控软件 - 副本'
rows = []

def add(item, claim, actual, ok):
    rows.append((item, str(claim), str(actual), 'PASS' if ok else 'FAIL'))

def rd(name):
    p = os.path.join(DATA, name)
    return list(csv.DictReader(open(p, encoding='utf-8-sig')))

# 1 文件清单
files = rd('00_文件清单.csv')
add('工程文件总数', 990, len(files), len(files) == 990)
ext = collections.Counter(os.path.splitext(r['相对路径'])[1].lower() for r in files)
for e, c in [('.vi', 728), ('.ctl', 108), ('.xctl', 17), ('.llb', 6)]:
    add('扩展名 %s' % e, c, ext.get(e, 0), ext.get(e, 0) == c)

# 2 VI 清单
vis = rd('01_VI清单.csv')
add('VI 总数', 728, len(vis), len(vis) == 728)
up = [v for v in vis if '上位机程序' in v.get('路径', '')]
dn = [v for v in vis if '下位机程序' in v.get('路径', '')]
add('上位机 VI', 643, len(up), len(up) == 643)
add('下位机 VI', 85, len(dn), len(dn) == 85)

# 3 端子 / 事件
add('连接器端子', 3522, len(rd('03_连接器端子.csv')), len(rd('03_连接器端子.csv')) == 3522)
add('事件条目', 343, len(rd('04_事件清单.csv')), len(rd('04_事件清单.csv')) == 343)

# 4 协议字典
proto = rd('15_协议信号解析定义表_全量.csv')
add('协议信号总数', 1869, len(proto), len(proto) == 1869)
per = collections.Counter(r['MsgID'] for r in proto)
for m, c in sorted(per.items()):
    print('   MsgID %s = %d' % (m, c))
add('MsgID 组数', 12, len(per), len(per) == 12)
add('命令表行数', 408, len(rd('16_APS系统运行命令表_全量.csv')), len(rd('16_APS系统运行命令表_全量.csv')) == 408)
add('循环故障码', 430, len(rd('17_循环故障码_全量.csv')), len(rd('17_循环故障码_全量.csv')) == 430)
add('HMC 码0', 200, len(rd('18_HMC码0_全量.csv')), len(rd('18_HMC码0_全量.csv')) == 200)
add('HMC 码1', 200, len(rd('19_HMC码1_全量.csv')), len(rd('19_HMC码1_全量.csv')) == 200)

# 5 IO 配置
io = rd('08_IO配置汇总.csv')
add('IO 总路数', 172, len(io), len(io) == 172)
kinds = collections.Counter()
for r in io:
    v = ' '.join(r.values()).upper()
    for k in ('AI', 'DI', 'DO', 'AO'):
        if k in v.split(' ')[0:3] or k in v[:12]:
            kinds[k] += 1
            break
print('   IO 文件表头:', list(io[0])[:8])

# 6 数据库表
add('accdb 表数', 37, len(rd('12_产品测控数据库accdb_表清单.csv')), len(rd('12_产品测控数据库accdb_表清单.csv')) == 37)

# 7 前面板几何
geo = glob.glob(os.path.join(DATA, '10_前面板几何', '*.json'))
add('面板几何文件', 14, len(geo), len(geo) == 14)
tot = 0
for g in geo:
    d = json.load(open(g, encoding='utf-8'))
    if isinstance(d, dict):
        tot += len(d.get('controls') or d.get('控件') or [])
print('   几何控件合计:', tot)

# 8 AIXML
ax = glob.glob(os.path.join(DATA, '14_AIXML', '*.xml'))
add('AIXML 份数', 836, len(ax), len(ax) == 836)

# 9 XControl 成员 VI
xctl_dirs = glob.glob(os.path.join(PROJ, '**', '*.xctl'), recursive=True)
add('.xctl 文件', 17, len(xctl_dirs), len(xctl_dirs) == 17)
mem = 0
for x in xctl_dirs:
    base = os.path.splitext(x)[0]
    mem += len(glob.glob(base + '\\*.vi')) + len(glob.glob(base + '\\**\\*.vi', recursive=True))
print('   xctl 内 VI 合计:', mem)

# 10 llb
llb = glob.glob(os.path.join(PROJ, '**', '*.llb'), recursive=True)
add('.llb 文件', 6, len(llb), len(llb) == 6)
print('   llb:', [os.path.basename(x) for x in llb])

# 输出
print('\n' + '=' * 70)
bad = 0
for it, c, a, st in rows:
    if st == 'FAIL':
        bad += 1
    print('%-4s %-18s 声明=%-6s 实测=%-6s' % (st, it, c, a))
print('=' * 70)
print('共 %d 项，FAIL %d 项' % (len(rows), bad))
