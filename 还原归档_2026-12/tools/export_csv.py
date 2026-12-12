# -*- coding: utf-8 -*-
"""Export consolidated CSVs/JSON from the full lvkit index."""
import json, os, csv, sys, collections, re

D = sys.argv[1]
ROOT = sys.argv[2]
OUT = sys.argv[3]
os.makedirs(OUT, exist_ok=True)
L = lambda n: json.load(open(os.path.join(D, n), encoding='utf-8'))

vis = L('vis.json'); terms = L('terminals.json'); nodes = L('nodes.json')
ev = L('events.json'); cons = L('constants.json'); tds = L('typedefs.json')
tdf = L('typedef_fields.json')

def rel(p):
    if not p: return ''
    i = p.find('产品测控软件 - 副本\\')
    return p[i + len('产品测控软件 - 副本\\'):] if i >= 0 else p

def w(name, header, rows):
    path = os.path.join(OUT, name)
    with open(path, 'w', encoding='utf-8-sig', newline='') as f:
        cw = csv.writer(f)
        cw.writerow(header)
        cw.writerows(rows)
    print('%-34s %6d' % (name, len(rows)))

# 1. VI 清单
w('01_VI清单.csv',
  ['相对路径', '名称', '所属目录', 'VI类型', '窗口标题', '调用者数', '影响分', '重入', '内联',
   '执行优先级', '锁定状态', '运行系统', '打开即运行', '加载显FP', '调用显FP', '调用后关FP', '允许调试'],
  [[rel(v['path']), v['name'], os.path.dirname(rel(v['path'])), v['vi_type'] or '',
    v['window_title'] or '', v['callers_count'], v['impact_score'], v['reentrancy'],
    v['exec_inline'], v['exec_priority'], v['lock_state'], v['exec_system'],
    v['exec_run_when_opened'], v['exec_show_fp_when_loaded'], v['exec_show_fp_when_called'],
    v['exec_close_fp_after_call'], v['exec_allow_debugging']] for v in sorted(vis, key=lambda x: rel(x['path']))])

# 2. 调用关系
rows = []
for n in nodes:
    if n['kind'] == 'vi':
        rows.append([rel(n['vi_path']), n['name'] or '', n['qualified_name'] or '',
                     rel(n['callee_path']) if n['callee_path'] else '', n['callee_key'] or '',
                     n['library_unreadable'] or '', n['network_path'] or ''])
w('02_调用关系.csv', ['调用方VI', '被调VI名', '限定名', '被调路径', 'callee_key', '库不可读', '网络路径'], rows)

# 3. 连接器端子
w('03_连接器端子.csv',
  ['VI', '序号', '端子名', '方向', '是否指示器', '是否公开', '控件类型', '字段名', '类型描述', '类型种类', '枚举值'],
  [[rel(t['vi_path']), t['ord'], t['name'] or '', t['direction'], t['is_indicator'],
    t['is_public'], t['control_type'] or '', t['field_names'], t['type_descriptor'],
    t['type_kind'] or '', t['enum_values']] for t in terms])

# 4. 事件
w('04_事件清单.csv', ['VI', '结构UID', '序号', '帧', '事件', '类型码', '事件类型', '动态索引', '动态名'],
  [[rel(e['vi_path']), e['structure_uid'], e['seq'], e['frame'], e['event'],
    e['type_code'] or '', e['event_type'] or '', e['dynamic_index'] or '', e['dynamic_name'] or ''] for e in ev])

# 5. 自定义控件
fields = collections.defaultdict(list)
for f in tdf: fields[f['typedef_path']].append(f)
w('05_自定义控件.csv', ['相对路径', '名称', '类型ID', '种类', '默认值', '字段层级', '字段名', '字段类型ID', '字段默认值'],
  [[rel(t['path']), t['name'], t['type_id'] or '', t['kind'] or '', t['default_text'] or '']
   + ([f['depth'], f['name'], f['type_id'] or '', f['default_text'] or ''] if fields.get(t['path']) else ['', '', '', '' ])
   for t in sorted(tds, key=lambda x: rel(x['path']))])

# 6. 常量（字符串解码）
def dec(v):
    try: b = bytes.fromhex(v)
    except Exception: return None
    for enc in ('gbk', 'ascii'):
        try: return b.decode(enc)
        except Exception: pass
    return None
rows = []
for c in cons:
    v = c['value'] or ''
    if c['type_descriptor'] in ('String', '[String]', 'LStr', '[LStr]'):
        s = dec(v)
        if s is not None and len(s.strip()) >= 2:
            rows.append([rel(c['vi_path']), c['ord'], c['label'] or '', c['type_kind'], c['type_descriptor'], s.replace('\r', ' ').replace('\n', '\\n')])
    elif len(v) > 8 and re.search(r'(?i)aa55', v):
        rows.append([rel(c['vi_path']), c['ord'], c['label'] or '', c['type_kind'], c['type_descriptor'], v])
w('06_字符串与报文常量.csv', ['VI', '序号', '标签', '类型种类', '类型描述', '值'], rows)

# 7. typedef 字段明细
w('07_自定义控件字段.csv', ['控件相对路径', '序号', '父序号', '层级', '字段名', '类型ID', '默认值'],
  [[rel(f['typedef_path']), f['seq'], f['parent_seq'] or '', f['depth'], f['name'], f['type_id'] or '', f['default_text'] or ''] for f in tdf])

print('ROOT rel check:', rel(vis[0]['path']))
