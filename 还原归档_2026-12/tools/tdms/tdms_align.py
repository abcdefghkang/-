# -*- coding: utf-8 -*-
"""验证 202510 数值是否具备“连续采样”特征（相邻通道相关性），并导出两组 CSV。"""
import csv
import io
import math
import sys

sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:\Users\heiyashi\AppData\Local\Temp\lvread')
import tdms_pure

DATA = r'C:\Users\heiyashi\Documents\空气涡轮起动机超越旋转试验台\老软件\存储数据\202510.tdms'
OUT = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\ghrepo\还原归档_2026-12\data'
IO = r'c:\Users\heiyashi\Desktop\161\产品测控软件\原工程还原_数据\08_IO配置汇总.csv'

f = tdms_pure.TdmsFile.read(DATA, read_data=True)
c10 = [c for g in f.groups() for c in f.channels(g['name']) if len(c['values']) == 10]


def corr(a, b):
    n = len(a)
    ma, mb = sum(a) / n, sum(b) / n
    va = sum((x - ma) ** 2 for x in a)
    vb = sum((x - mb) ** 2 for x in b)
    if va == 0 or vb == 0:
        return 0.0
    return sum((x - ma) * (y - mb) for x, y in zip(a, b)) / math.sqrt(va * vb)


pairs = min(3000, len(c10) - 1)
cs = [corr(c10[i]['values'], c10[i + 1]['values']) for i in range(pairs)]
print('相邻通道相关系数：n=%d mean=%.4f min=%.3f max=%.3f |r|>0.5 的比例=%.3f' % (
    len(cs), sum(cs) / len(cs), min(cs), max(cs),
    sum(1 for x in cs if abs(x) > 0.5) / len(cs)))

# 每个位置的统计（第 1 位..第 10 位）
pos = [[float(c['values'][i]) for c in c10[:20000]] for i in range(10)]
print('按位置的均值: %s' % [round(sum(p) / len(p), 3) for p in pos])

# 导出 24 号 CSV：数值分布
rows24 = []
allv = [float(v) for c in c10 for v in c['values']]
n = len(allv)
mean = sum(allv) / n
std = math.sqrt(sum((v - mean) ** 2 for v in allv) / n)
rows24.append({'指标': '文件', '值': '202510.tdms'})
rows24.append({'指标': '数值总数(长度=10的通道)', '值': n})
rows24.append({'指标': 'min', '值': round(min(allv), 4)})
rows24.append({'指标': 'max', '值': round(max(allv), 4)})
rows24.append({'指标': 'mean', '值': round(mean, 4)})
rows24.append({'指标': 'std', '值': round(std, 4)})
rows24.append({'指标': '[0,10] 占比', '值': round(sum(1 for v in allv if 0 <= v <= 10) / n, 4)})
rows24.append({'指标': '负值占比', '值': round(sum(1 for v in allv if v < 0) / n, 4)})
rows24.append({'指标': '相邻通道相关系数均值', '值': round(sum(cs) / len(cs), 4)})
rows24.append({'指标': '均匀分布U(0,10)理论均值/标准差', '值': '5.0 / 2.8868'})
with io.open(OUT + r'\24_TDMS数值分布统计.csv', 'w', encoding='utf-8-sig', newline='') as fh:
    w = csv.DictWriter(fh, fieldnames=['指标', '值'])
    w.writeheader()
    w.writerows(rows24)

# 导出 25 号 CSV：Dev1 AI 前 12 路
io_rows = list(csv.DictReader(io.open(IO, encoding='utf-8-sig', newline='')))
ai = [r for r in io_rows if r['类型'] == 'AI' and r['板卡号'] == 'Dev1']
ai.sort(key=lambda r: int(r['通道号']))
print('\nDev1 AI 通道数=%d，前 12 路：' % len(ai))
rows25 = []
for r in ai[:12]:
    print('  ch%-2s %-22s %-4s 量程 %s..%s 保存=%s 可见=%s' % (
        r['通道号'], r['信号名称'], r['单位'], r['传感器Min'], r['传感器Max'], r['保存'], r['可见']))
    rows25.append({'板卡号': r['板卡号'], '通道号': r['通道号'], '信号ID': r['信号ID'],
                   '信号名称': r['信号名称'], '单位': r['单位'],
                   'AIMax': r['AIMax'], 'AIMin': r['AIMin'],
                   '传感器Min': r['传感器Min'], '传感器Max': r['传感器Max'],
                   '信号100%': r['信号100%'], '参数名': r['参数名'],
                   '可见': r['可见'], '保存': r['保存']})
with io.open(OUT + r'\25_AI前12路与TDMS12值假说.csv', 'w', encoding='utf-8-sig', newline='') as fh:
    w = csv.DictWriter(fh, fieldnames=list(rows25[0].keys()))
    w.writeheader()
    w.writerows(rows25)
print('\nwritten 24/25 CSV')
