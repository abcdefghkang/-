# -*- coding: utf-8 -*-
"""三工具融合：lvkit 语义 + FPHb 坐标 → 工程清单。
用法：python merge_digest.py <lvkit_out_dir> <fphb_manifest_dir> <out.json>
"""
import os, re, json, sys

def parse_lvkit(path):
    txt = open(path, encoding='utf-8', errors='replace').read()
    out = {'window': None, 'title': None, 'controls': [], 'indicators': [], 'tabs': [], 'warnings': []}
    m = re.search(r'window_bounds:\s*\(([^)]*)\)', txt)
    if m: out['window'] = [int(x) for x in re.findall(r'-?\d+', m.group(1))]
    m = re.search(r'window_title:\s*(.+)', txt)
    if m: out['title'] = m.group(1).strip()
    sec = None
    for line in txt.splitlines():
        st = line.strip()
        if st.startswith('## Front Panel'): sec = 'fp'; continue
        if st.startswith('## ') and sec == 'fp': sec = None
        if sec != 'fp': continue
        if st == 'Controls': cur = 'controls'; continue
        if st == 'Indicators': cur = 'indicators'; continue
        if not line.startswith('    ') or ':' not in line: continue
        name, rest = line.strip().split(':', 1)
        rest = rest.strip()
        flags = []
        for f in ('hidden', 'disabled', 'grayed out'):
            if f in rest: flags.append(f)
        enum = None
        me = re.search(r'enum\{([^}]*)\}', rest)
        if me: enum = [x.strip() for x in me.group(1).split(',')]
        t = rest.split(' ')[0]
        item = {'name': name.strip(), 'type': t, 'raw': rest, 'flags': flags}
        if enum: item['enum'] = enum
        if cur == 'controls': out['controls'].append(item)
        else: out['indicators'].append(item)
        if enum and ('选项卡' in name): out['tabs'].append({'name': name, 'items': enum})
    for line in txt.splitlines():
        if line.startswith('lvkit:') or 'control(s) record no label' in line:
            out['warnings'].append(line.strip())
    return out

def parse_manifest(path):
    cs = json.load(open(path, encoding='utf-8'))
    res = []
    for c in cs:
        w = c['b'] - c['t']; h = c['r'] - c['l']
        res.append({'name': c.get('text', ''), 'cls': c.get('cls'), 'x': c['t'], 'y': c['l'], 'w': w, 'h': h})
    return res

def main(lvdir, fphbdir, outpath):
    digest = {}
    for key in ['riu', 'monitor', 'curve', 'calib', 'm429']:
        lp = os.path.join(lvdir, key + '.txt')
        mp = os.path.join(fphbdir, key + '_manifest.json')
        d = {'lvkit': parse_lvkit(lp) if os.path.exists(lp) else None,
             'fphb': parse_manifest(mp) if os.path.exists(mp) else []}
        # 名称匹配
        names = [c['name'] for c in d['fphb']]
        matched = 0
        for c in (d['lvkit']['controls'] + d['lvkit']['indicators']) if d['lvkit'] else []:
            n = c['name']
            if any(n == x or (len(n) > 3 and n in x) or (len(x) > 3 and x in n) for x in names):
                matched += 1
        d['stats'] = {
            'lvkit_items': (len(d['lvkit']['controls']) + len(d['lvkit']['indicators'])) if d['lvkit'] else 0,
            'fphb_controls': len(d['fphb']),
            'name_matched': matched,
        }
        digest[key] = d
    json.dump(digest, open(outpath, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    for k, v in digest.items():
        s = v['stats']
        print('%-8s lvkit=%3d  fphb=%3d  匹配=%3d  tabs=%d' % (
            k, s['lvkit_items'], s['fphb_controls'], s['name_matched'],
            len(v['lvkit']['tabs']) if v['lvkit'] else 0))
        if v['lvkit'] and v['lvkit']['tabs']:
            for t in v['lvkit']['tabs'][:2]:
                print('   页签:', t['name'], '=', len(t['items']), '项')

if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else 'project_digest.json')
