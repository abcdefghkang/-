# -*- coding: utf-8 -*-
"""Readable wire-level dump of a Zuehlke AIXML export."""
import sys, os, re
import xml.etree.ElementTree as ET

def fix(s):
    if not s: return s
    try: return s.encode('mac_roman').decode('gbk')
    except Exception: return s

def short(s, n=60):
    s = (s or '').replace('\n', '\\n')
    return s if len(s) <= n else s[:n] + '…'

path = sys.argv[1]
maxdepth = int(sys.argv[2]) if len(sys.argv) > 2 else 99
maxchild = int(sys.argv[3]) if len(sys.argv) > 3 else 99
only = sys.argv[4] if len(sys.argv) > 4 else None

root = ET.parse(path).getroot()
uid = {}
for el in root.iter():
    u = el.get('uid')
    if u:
        nm = fix(el.get('_name') or el.get('type') or el.get('target') or el.tag)
        uid[u] = (el.tag, nm)

def resolve(exprs):
    out = []
    for e in (exprs or '').split(','):
        e = e.strip()
        if not e: continue
        if ':' in e:
            f, src = e.split(':', 1)
            m = re.match(r'^(\d+)', src)
            if m and m.group(1) in uid:
                tag, nm = uid[m.group(1)]
                out.append('%s←%s(%s)' % (fix(f), short(nm, 26), m.group(1)))
            elif src:
                out.append('%s←%s' % (fix(f), short(src, 22)))
            else:
                out.append(fix(f))
        else:
            out.append(fix(e))
    return ', '.join(out)

lines = []
def emit(s): lines.append(s)

def walk(el, depth):
    if depth > maxdepth: return
    tag = el.tag
    name = fix(el.get('_name') or '')
    u = el.get('uid') or ''
    pad = '  ' * depth
    if tag in ('VI',):
        emit('%s[VI] %s  desc=%s' % (pad, fix(el.get('_name')), short(fix(el.get('description')), 80)))
    elif tag == 'Structure':
        emit('%s[结构] %s  uid=%s  sel=%s' % (pad, name, u, resolve(el.get('selectin'))))
    elif tag == 'CaseFrame':
        emit('%s[帧] %s' % (pad, fix(el.get('selector'))))
    elif tag == 'Tunnel':
        ins = resolve(el.get('inputs')); outs = resolve(el.get('outputs'))
        emit('%s[隧道] %s %s' % (pad, el.get('_id'), ('in:' + ins) if ins else ('out:' + outs)))
        return
    elif tag == 'Call':
        emit('%s[调用] %s  %s' % (pad, fix(el.get('target')), resolve(el.get('inputs'))))
    elif tag == 'Node':
        nm = fix(el.get('_name') or '')
        extra = el.get('element') or el.get('fields') or el.get('dimensions') or ''
        emit('%s[节点] %s%s  %s' % (pad, short(nm, 34), ('(' + fix(extra) + ')') if extra else '', resolve(el.get('inputs'))))
        return
    elif tag == 'Constant':
        val = fix(el.get('value') or '')
        emit('%s[常量] %s%s = %s' % (pad, (name + ' ') if name else '', short(fix(el.get('type')), 46), short(val, 70)))
        return
    elif tag in ('Control', 'Indicator'):
        emit('%s[控件] %s  type=%s  value=%s' % (pad, name, short(fix(el.get('type')), 40), short(fix(el.get('value')), 24)))
        return
    else:
        emit('%s[%s] %s' % (pad, tag, name))
    kids = [c for c in el if c.tag not in ('objFlags', 'howGrow', 'bounds', 'fontInfo')]
    if only and all(only not in (fix(c.get('_name') or '') + fix(c.get('selector') or '')) for c in kids):
        pass
    for i, c in enumerate(kids):
        if i >= maxchild:
            emit('%s  … 其余 %d 个节点省略' % (pad, len(kids) - maxchild)); break
        walk(c, depth + 1)

walk(root, 0)
print('\n'.join(lines))
print('--- 行数 %d；文件 %s' % (len(lines), os.path.basename(path)))
