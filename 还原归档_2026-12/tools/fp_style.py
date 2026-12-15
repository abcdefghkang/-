# -*- coding: utf-8 -*-
"""从 FPHb XML 提取控件样式：位置 / 标题 / 标签 / 前景背景色 / 字体。"""
import xml.etree.ElementTree as ET, re, sys, collections

def loc(t): return t.split('}')[-1]

def parse(path):
    root = ET.parse(path).getroot()
    out = []
    for el in root.iter():
        cls = el.get('class') or ''
        if not cls.startswith('std'):
            continue
        uid = el.get('uid')
        b = el.find('bounds')
        m = re.match(r'\((-?\d+), (-?\d+), (-?\d+), (-?\d+)\)', (b.text or '').strip()) if b is not None else None
        if not m:
            continue
        t, l, bb, r = map(int, m.groups())
        cap = lab = ''
        fg = bg = ''
        font = ''
        for d in el.iter():
            part = (d.find('partID').text if d.find('partID') is not None else '') if d is not el else ''
            tr = d.find('textRec') if d is not el else None
            if tr is not None:
                tx = tr.find('text')
                txt = (tx.text or '').strip().strip('"') if tx is not None else ''
                if txt:
                    if part.strip() == '16' and not cap:
                        cap = txt
                    elif part.strip() == '82' and not lab:
                        lab = txt
                    elif not cap:
                        cap = txt
                fr = tr.find('fr')
                if fr is not None:
                    for run in fr.iter():
                        if loc(run.tag) == 'fontRun':
                            fi = run.find('fontid')
                            fc = run.find('fontcolor')
                            if fi is not None:
                                font = 'font%s' % (fi.text or '')
                            if fc is not None:
                                fg = fg or (fc.text or '')
            if fg == '':
                e = d.find('fgColor')
                if e is not None and (e.text or '').strip() not in ('', '01000000'):
                    fg = e.text.strip()
            if bg == '':
                e = d.find('bgColor')
                if e is not None and (e.text or '').strip() not in ('', '01000000'):
                    bg = e.text.strip()
        out.append(dict(cls=cls, uid=uid, x=l, y=t, w=r - l, h=bb - t, cap=cap, lab=lab, fg=fg, bg=bg, font=font))
    return out

for p in sys.argv[1:]:
    cs = parse(p)
    print('== %s  控件 %d' % (p.split('\\')[-1], len(cs)))
    print('  类分布:', dict(collections.Counter(c['cls'] for c in cs).most_common(10)))
    for c in sorted(cs, key=lambda z: (z['y'], z['x'])):
        print('  %-9s x=%4d y=%5d %3dx%-3d cap=%-14s lab=%-18s fg=%-10s bg=%-10s %s' % (
            c['cls'], c['x'], c['y'], c['w'], c['h'], c['cap'][:14], c['lab'][:18], c['fg'], c['bg'], c['font']))
