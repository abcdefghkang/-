# -*- coding: utf-8 -*-
"""把已落盘的 7 类证据合成逐 VI 语义索引（Markdown + JSON）。"""
import os, sys, json, csv, re, collections

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'data', 'original_catalog')
BASE = r'C:\Users\heiyashi\Desktop\新建文件夹 (2)\产品测控软件2\产品测控软件 - 副本'

def norm(p):
    if not p: return ''
    p = p.replace('/', '\\')
    for m in ('上位机程序\\', '下位机程序\\'):
        i = p.find(m)
        if i >= 0:
            s = p[i:].replace('\\', '__')
            return s[:-3] if s.endswith('.vi') else s
    return os.path.basename(p).replace('.vi', '')

def read(name):
    p = os.path.join(ROOT, name)
    if not os.path.exists(p):
        p = os.path.join(os.path.dirname(ROOT), name)
    with open(p, encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

CLASS_CN = {'stdClust':'簇','typeDef':'类型定义','indArr':'数组指示','stdNum':'数值','stdString':'字符串',
            'stdRefNum':'引用','stdBool':'布尔','stdRing':'枚举环','stdPath':'路径','xControl':'XControl',
            'stdLvVariant':'变体','tabControl':'选项卡'}

RULES = [
 (('date','日期','时间','时分秒','年月日'), '日期/时间输入与转换对话框'),
 (('登录','用户','密码'), '登录与用户管理：身份验证、用户增删改与权限维护'),
 (('关于','启动','splash'), '启动/关于对话框：版本与软件信息展示'),
 (('自检','板卡'), '板卡自检与硬件状态检查'),
 (('校准','标定','拟合','系数'), '系统校准：样本采集、线性拟合与 K/b 系数管理'),
 (('曲线','波形','Graph','Chart','XYGraph'), '曲线/波形显示与参数编辑'),
 (('429','ARINC'), 'ARINC429 总线：板卡驱动、U32 字组帧与解析'),
 (('校验和','crc','parity','奇偶'), '校验计算：和校验/异或校验/CRC'),
 (('组包','解析','报文','Receive','Send','Message'), '协议报文处理：打包、解析与收发'),
 (('串口','VISA','COM'), '串口设备通信：VISA 读写与端口配置'),
 (('TCP','消息队列','Queue','Enqueue','Dequeue'), 'TCP/消息队列：上下位机链路与队列调度'),
 (('采集','DAQ','AI','DI','DO','AO'), '数据采集与输出：DAQ 任务与通道换算'),
 (('TDMS','存储','保存','数据保存'), '数据存储：TDMS 写入与记录管理'),
 (('XControl','Faced','Init','unInit','State','Data'), 'XControl 成员：外观、状态与属性读写'),
 (('菜单','工具栏','树导航','界面','显示到界面'), '界面辅助：菜单、工具栏与显示刷新'),
 (('数据库','Database','ADO','Access','SQL','Read ALL'), '数据库访问：ADO/SQL 查询与写入'),
 (('Ini','INI','Config','配置'), '配置读取：INI 与全局配置缓存'),
 (('事件','Event'), '事件管理：用户事件注册与触发'),
 (('电机','起动电机'), '起动电机：串口控制与状态解析'),
 (('光盾','Modbus','CRC(16)'), '光盾设备：Modbus RTU 帧与 CRC16'),
 (('电源','GEN','程控'), '程控电源：TDK GEN 串行控制'),
 (('转','转换','Convert','Format','To '), '数据转换：类型/字符串/数值格式变换'),
]

def role(name, path, key, sig=''):
    n = (name + ' ' + sig).lower()
    for kws, desc in RULES:
        for k in kws:
            if k.lower() in n:
                return desc
    if 'XControl' in path: return 'XControl 内部成员 VI'
    if '下位机' in path: return 'RT 下位机：实时任务/状态机成员'
    if '协议控制' in path: return '协议控制业务 VI（见签名与调用）'
    if '429通信' in path: return 'ARINC429 相关支持 VI'
    if '系统支持' in path or '支持文件' in path: return '通用支持函数（工具/缓冲/索引）'
    return '业务/工具 VI（依据签名、控件与调用关系判定）'

def main():
    vis = read('vi_catalog.csv')
    terms = read('terminal_catalog.csv')
    calls = read('call_graph.csv')
    events = read('event_catalog.csv')
    fps = read('frontpanel_summary.csv')
    aix = read('aixml_stats.csv')
    unread = read('unread_node_recovery.csv')
    dyn = read('dynamic_vi_targets.csv')
    descs = read('vi_descriptions.csv')
    DESC = {}
    for d in descs:
        b = d['file']
        k = b[:-7] if b.endswith('.vi.xml') else (b[:-8] if b.endswith('.ctl.xml') else b[:-4])
        DESC[k] = d['description']

    T = collections.defaultdict(list); C = collections.defaultdict(list)
    CC = collections.defaultdict(list); E = collections.defaultdict(list)
    U = collections.defaultdict(list); D = collections.defaultdict(list)
    for x in terms: T[norm(x['vi_path'])].append(x)
    for x in calls: C[norm(x['vi_path'])].append(x['name'])
    for x in events: E[norm(x['vi_path'])].append(x['event'])
    for x in unread: U[x['vi']].append(x)
    for x in dyn: D[norm(x['引用方VI'])].append(x['动态打开的目标VI'])
    FP = {x['vi']: x for x in fps}
    AI = {x['file'][:-4]: x for x in aix}

    out = []
    for v in vis:
        key = norm(v['path'])
        ins = [x['name'] for x in T[key] if x['direction'] == 'input'][:10]
        outs = [x['name'] for x in T[key] if x['direction'] == 'output'][:10]
        fp = FP.get(key, {})
        ai = AI.get(key + '.vi', {})
        cls = collections.Counter(x['cls'] for x in read('frontpanel_controls_all.csv') if x['vi'] == key) if False else {}
        events_v = list(dict.fromkeys(E[key]))[:6]
        ur = U.get(key, [])
        urtext = [x['text_all'] or x['text'] for x in ur if x.get('text_all') or x.get('text')][:2]
        rec = {
          'name': v['name'], 'path': v['path'], 'key': key,
          'role': role(v['name'], v['path'], key, ' '.join(ins + outs)),
          'description': DESC.get(key, ''),
          'lv_version': v['lv_version'], 'lock': v['lock_state'],
          'callers': v['callers_count'], 'impact': v['impact_score'],
          'inputs': ins, 'outputs': outs,
          'fp_controls': fp.get('controls', '0'), 'fp_classes': fp.get('classes', ''),
          'callees': list(dict.fromkeys(C[key]))[:8],
          'events': events_v,
          'nodes': ai.get('nodes', '0'), 'constants': ai.get('constants', '0'),
          'structures': ai.get('structures', '0'),
          'dynamic_targets': D.get(key, []),
          'unread_recovered': urtext,
        }
        out.append(rec)

    os.makedirs(os.path.join(ROOT, '..'), exist_ok=True)
    with open(os.path.join(os.path.dirname(ROOT), 'vi_semantic_index.json'), 'w', encoding='utf-8') as f:
        json.dump(out, f, ensure_ascii=False, indent=1)

    lines = ['# 22 · 699 个 VI 逐 VI 语义索引', '',
             '> 由 `data/original_catalog/` 的目录、端子、控件、调用、事件、AIXML 与未读节点恢复自动合成。',
             '> 每条含职责判定 + 证据；角色判定是关键词辅助，不替代框图走读。', '']
    groups = collections.defaultdict(list)
    for r in out:
        k = r['key'].split('__')[0] + '/' + (r['key'].split('__')[1] if len(r['key'].split('__')) > 1 else '根')
        groups[k].append(r)
    for g in sorted(groups):
        lines += ['## ' + g, '']
        for r in sorted(groups[g], key=lambda x: x['name']):
            lines += ['### `%s`' % r['name'], '']
            lines += ['- **职责**：%s' % r['role'], '']
            if r.get('description'):
                lines += ['- **作者描述**：%s' % r['description'].replace('\n', ' ')[:600], '']
            if r['inputs'] or r['outputs']:
                lines += ['- **签名**：入 `%s` → 出 `%s`' % (', '.join(r['inputs']) or '—', ', '.join(r['outputs']) or '—'), '']
            lines += ['- **前面板**：%s 个控件（%s）；**框图**：%s 节点 / %s 常量 / %s 结构' % (
                        r['fp_controls'], (r['fp_classes'][:80] or '—'), r['nodes'], r['constants'], r['structures']), '']
            if r['callees']: lines += ['- **调用**：→ %s' % '、'.join(r['callees']), '']
            lines += ['- **被调用**：%s 处；LV %s；%s' % (r['callers'], r['lv_version'], r['lock']), '']
            if r['events']: lines += ['- **事件**：%s' % '、'.join(r['events']), '']
            if r['dynamic_targets']: lines += ['- **动态打开**：%s' % '、'.join(r['dynamic_targets']), '']
            if r['unread_recovered']: lines += ['- **恢复文本/公式**：%s' % '；'.join(r['unread_recovered'])[:240], '']
            lines += ['']
    md = os.path.join(os.path.dirname(os.path.dirname(ROOT)), 'docs', '22_699VI逐VI语义索引.md')
    open(md, 'w', encoding='utf-8').write('\n'.join(lines))
    print('VIs', len(out), 'md lines', len(lines))

if __name__ == '__main__':
    main()
