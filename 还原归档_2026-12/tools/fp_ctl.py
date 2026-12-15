# -*- coding: utf-8 -*-
import xml.etree.ElementTree as ET, collections, sys, re

p = sys.argv[1]
tree = ET.parse(p)
root = tree.getroot()

def local(t):
    return t.split('}')[-1]

nodes = []
for el in root.iter():
    cls = el.get('class')
    uid = el.get('uid')
    if not cls or not uid:
        continue
    b = el.find('bounds')
    bounds = None
    if b is not None and b.text:
        m = re.match(r'\((-?\d+), (-?\d+), (-?\d+), (-?\d+)\)', b.text.strip())
        if m:
            bounds = tuple(map(int, m.groups()))
    txt = ''
    for tag in ('text', 'caption', 'label'):
        e = el.find(tag)
        if e is not None and (e.text or '').strip():
            txt = e.text.strip()
            break
    if not txt:
        for d in el.iter():
            if local(d.tag) in ('text', 'caption') and (d.text or '').strip():
                txt = d.text.strip()
                break
    bg = el.find('bgColor')
    fg = el.find('textColor')
    nodes.append(dict(cls=cls, uid=uid, bounds=bounds, text=txt,
                      bg=(bg.text if bg is not None else None),
                      fg=(fg.text if fg is not None else None)))

cnt = collections.Counter(n['cls'] for n in nodes)
print('对象类分布:', dict(cnt.most_common(14)))

sel = [n for n in nodes if n['cls'] in ('stdBool','stdString','stdNum','stdClust','stdPath','stdEnum','stdRadio','stdLED','stdNumeric') and n['bounds']]
print('\n控件（按 y 再 x 排序）: %d 个' % len(sel))
seen = set()
for n in sorted(sel, key=lambda z: (z['bounds'][1], z['bounds'][0])):
    if n['uid'] in seen:
        continue
    seen.add(n['uid'])
    t, l, b, r = n['bounds']
    print('  %-9s uid=%-6s x=%4d y=%4d w=%4d h=%4d  bg=%-12s fg=%-10s %s' % (
        n['cls'], n['uid'], l, t, r - l, b - t, str(n['bg'])[:12], str(n['fg'])[:10], n['text'][:36]))

