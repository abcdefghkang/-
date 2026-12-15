# -*- coding: utf-8 -*-
"""从全量 FPHb XML 导出每个 VI 的前面板控件清单与摘要。
用法：python tools/export_fp_inventory.py <fphb_dir> <out_dir>
"""
import os, sys, re, csv, glob, json
import xml.etree.ElementTree as ET

def decode_label(t):
    for a, b in [('mac_roman', 'gbk'), ('latin1', 'gbk')]:
        try: return t.encode(a).decode(b)
        except Exception: pass
    return t

def parse(fp):
    try: root = ET.parse(fp).getroot()
    except Exception: return []
    out = []
    for e in root.iter():
        if e.get('class') != 'fPDCO': continue
        d = next((c for c in e if c.tag == 'ddo'), None)
        if d is None: continue
        b = d.find('bounds')
        if b is None or not b.text: continue
        n = [int(x) for x in re.findall(r'-?\d+', b.text)]
        if len(n) != 4: continue
        l, t, r, bo = n
        txt = ''
        for te in d.iter('text'):
            if te.text and te.text.strip('"'):
                txt = decode_label(te.text.strip('"')); break
        out.append(dict(cls=d.get('class', ''), name=txt, x=t, y=l, w=bo-t, h=r-l))
    return out

def main():
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    details, summary = [], []
    for fp in sorted(glob.glob(os.path.join(src, '*_FPHb.xml'))):
        key = os.path.basename(fp).replace('_FPHb.xml', '')
        cs = parse(fp)
        summary.append(dict(vi=key, controls=len(cs),
                            classes=';'.join(sorted(set(c['cls'] for c in cs)))))
        for c in cs:
            details.append(dict(vi=key, **c))
    for fn, rows in [('frontpanel_controls_all.csv', details), ('frontpanel_summary.csv', summary)]:
        if not rows: continue
        with open(os.path.join(out, fn), 'w', encoding='utf-8-sig', newline='') as f:
            w = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
            w.writeheader(); w.writerows(rows)
        print(fn, len(rows))
    print('VIs', len(summary), 'controls', len(details))

if __name__ == '__main__':
    main()
