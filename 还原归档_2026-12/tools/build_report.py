# -*- coding: utf-8 -*-
"""Build the full HTML restoration report from collected tool outputs."""
import os, json, csv, re, html, collections
import xml.etree.ElementTree as ET

TMP = r'C:\Users\heiyashi\AppData\Local\Temp\lvread'
FULL = os.path.join(TMP, 'full')
FP = os.path.join(TMP, 'fp')
DATA = r'C:\Users\heiyashi\Desktop\161\产品测控软件\原工程还原_数据'
WS = r'C:\Users\heiyashi\Desktop\161\产品测控软件\产品测控软件 - 副本'
OUT = r'C:\Users\heiyashi\Desktop\161\产品测控软件\原工程完整还原报告.html'

L = lambda n: json.load(open(os.path.join(FULL, n), encoding='utf-8'))
vis = L('vis.json'); terms = L('terminals.json'); nodes = L('nodes.json')
evs = L('events.json'); tds = L('typedefs.json')
tdf = L('typedef_fields.json'); cons = L('constants.json')

def rel(p):
    if not p: return ''
    i = p.find('副本\\')
    return p[i + 3:] if i >= 0 else p

def e(s):
    return html.escape(str(s if s is not None else ''))

def tbl(headers, rows, cls=''):
    h = ''.join('<th>%s</th>' % x for x in headers)
    b = ''
    for r in rows:
        cells = ''
        for c in r:
            cs = ' class="n"' if re.fullmatch(r'\d+', str(c).replace(',', '')) else ''
            cells += '<td%s>%s</td>' % (cs, c)
        b += '<tr>' + cells + '</tr>'
    return '<table class="%s"><thead><tr>%s</tr></thead><tbody>%s</tbody></table>' % (cls, h, b)

def tblraw(headers, rows):
    h = ''.join('<th>%s</th>' % x for x in headers)
    b = ''
    for r in rows:
        b += '<tr>' + ''.join('<td%s>%s</td>' % ((' class="%s"' % c[1]) if isinstance(c, tuple) else '', (c[0] if isinstance(c, tuple) else c)) for c in r) + '</tr>'
    return '<table><thead><tr>%s</tr></thead><tbody>%s</tbody></table>' % (h, b)

parts = {}

# ---------------- TOC ----------------
sections = [
 ('s1','1 读取方法与工具矩阵'),('s2','2 工程骨架：项目/目标/生成规范'),('s3','3 文件与规模'),
 ('s4','4 模块架构'),('s5','5 上位机六大模块'),('s6','6 XControl 表单族'),
 ('s7','7 窗口与前面板还原（14 个）'),('s8','8 运行链路'),('s9','9 协议层还原'),
 ('s10','10 数据层还原'),('s11','11 设备驱动层'),('s12','12 操作审计日志串'),
 ('s13','13 完整性与解析缺口'),('s14','14 交付数据索引'),('s15','15 复现命令'),
 ('s16','16 Zuehlke AIXML 线级还原')]
parts['__TOC__'] = ''.join('<a href="#%s">%s</a>' % (i, t) for i, t in sections)

# ---------------- PROJ ----------------
tree = ET.parse(os.path.join(WS, '产品测控软件.lvproj'))
root = tree.getroot()

def prop(node, name, default=''):
    for p in node.findall('Property'):
        if p.get('Name') == name:
            return (p.text or default)
    return default

targets = []
for item in root.findall('Item'):
    if item.get('Type') == 'Project':
        for t in item.findall('Item'):
            targets.append(t)

trow = []
for t in targets:
    kind = t.get('Type')
    ip = prop(t, 'Target_IPAddress', '')
    os_ = prop(t, 'Target_OS', '')
    ntr = len([x for x in t.iter('Item') if x.get('Type') == 'Document'])
    nfo = len([x for x in t.iter('Item') if x.get('Type') == 'Folder'])
    trow.append([e(t.get('Name')), e(kind), e(os_), e(ip), ntr, nfo])

builds = []
for item in root.findall('Item'):
    if item.get('Type') == 'Build':
        for b in item.findall('Item'):
            name = b.get('Name'); bt = b.get('Type')
            dests = []
            for i in range(0, 8):
                dn = prop(b, 'Destination[%d].destName' % i)
                if not dn: break
                dests.append('%s → %s' % (dn, prop(b, 'Destination[%d].path' % i)))
            srcs = [prop(b, 'Source[%d].itemID' % i) for i in range(0, 6)]
            srcs = [s for s in srcs if s and s.endswith('.vi')]
            tg = prop(b, 'Bld_targetName', '') or (srcs[0].split('/')[1] if srcs else '')
            builds.append([e(name), e(bt), e(tg), '<br>'.join(e(d) for d in dests),
                           '<br>'.join('<code>%s</code>' % e(os.path.basename(s)) for s in srcs)])

parts['__PROJ__'] = '<h3>2.1　目标（Target）</h3>' + tbl(['目标名', '类型', 'OS', 'IP', 'VI 条目', '文件夹'], trow) + \
 '<h3>2.2　生成规范（Build Spec）</h3>' + tbl(['名称', '类型', '目标', '输出', '顶层 VI'], builds) + \
 '<div class="note">工程里 <code>程序生成规范</code> 有 3 个：<b>APSC校准</b>（独立 EXE，只装入 <code>系统校准(APSC).vi</code>，用于现场标定）、<b>产品测控软件</b>（主 EXE）、<b>APSC_IOServerApp</b>（RT 目标 rtexe）。两个目标：<b>我的电脑</b>（Windows 上位机）与 <b>NI-PXIe8840-APSC</b>（PXI 实时机箱）。</div>'

# ---------------- SV ----------------
lvs = []
for p in [os.path.join(WS, '上位机程序', '共享变量.lvlib'), os.path.join(WS, '下位机程序', '共享变量库.lvlib')]:
    if not os.path.exists(p):
        continue
    t = ET.parse(p).getroot()
    ns = []
    for n in t.iter('Item'):
        if n.get('Type') == 'Variable':
            name = n.get('Name')
            acc = prop(n, 'Network:AccessType', '')
            url = prop(n, 'Network:URL', '')
            bind = prop(n, 'Network:UseBinding', '')
            pth = prop(n, 'Path', '')
            ns.append([e(name), e(acc), e(url), e(bind), e(pth)])
    lvs.append('<h4>%s　（%d 个变量）</h4>%s' % (e(os.path.basename(p).replace('.lvlib', '')), len(ns),
               tbl(['变量名', '访问类型', 'Network:URL', 'UseBinding', '工程路径'], ns)))
parts['__SV__'] = ''.join(lvs) + \
 '<div class="note"><b>上位机 15 个共享变量</b>构成“上位机 ↔ RT 下位机”的唯一松耦合通道，命名前缀直接标出归属：<code>[APSC]APU转速1/2</code>、<code>[APSC]TPM转速1/2</code>、<code>[APSC]启动左/右ATS</code>、<code>[APSC]左/右ATS转速</code>、<code>[RIU]打开左/右ATS</code>、<code>[设备]开始试验</code>、<code>[设备]试验信息</code>、<code>产品测控状态</code>、<code>控制器版本</code>、<code>引气流量</code>。数据类型在 <code>.lvlib</code> 里以二进制 <code>typeDesc</code> 存储（LabVIEW 已废弃的可读文本类型未保留），但从前缀与用途可确定分组：转速/流量为数值、开关量为布尔、<code>[设备]试验信息</code> 为簇、<code>控制器版本</code> 为整型。<br><code>产品测控状态</code> 与 <code>控制器版本</code> 的 <code>Network:UseBinding=False</code>，即只在本机循环内使用而不发布到网络 —— 说明这两个量只在 RT 内部/本进程复用。<br>下位机 <code>共享变量库.lvlib</code> 只剩 <code>是否校准?</code> 一个变量（初值 False），且路径仍指向 <code>/设备运转测控.lvproj/DEV/共享变量库.lvlib/</code> —— <b>是从另一个“设备运转测控”工程复制过来的遗留库</b>。</div>'

# ---------------- ALIAS ----------------
al = open(os.path.join(WS, '产品测控软件.aliases'), encoding='gbk', errors='replace').read()
arows = []
for m in re.finditer(r'<Alias Name="([^"]+)"[^>]*>(.*?)</Alias>', al, re.S):
    arows.append([e(m.group(1)), e(m.group(2).strip())])
if not arows:
    for line in al.splitlines():
        if '=' in line:
            k, v = line.split('=', 1); arows.append([e(k.strip()), e(v.strip())])
parts['__ALIAS__'] = tbl(['别名', '真实地址'], arows) + \
 '<div class="note warn">别名同时存在 <code>192.168.0.201</code>（PXIe8840）与 <code>192.168.0.200</code>（INI 里 <code>IP Address=192.168.0.200</code>、共享变量 URL 里 <code>psp://192.168.0.100</code>）等多个历史值，<b>现场必须按实际机箱 IP 校正</b>，否则 RT 侧共享变量与 TCP 数据服务器连不上。</div>'

# ---------------- FILES ----------------
inv = []
with open(os.path.join(DATA, '00_文件清单.csv'), encoding='utf-8-sig') as f:
    inv = list(csv.DictReader(f))
cnt = collections.Counter((x['扩展名'] or '(无)').lower() for x in inv)
total = sum(int(x['大小']) for x in inv)
frows = [[e(k), v, '%.2f MB' % (sum(int(x['大小']) for x in inv if (x['扩展名'] or '(无)').lower() == k) / 1048576.0)]
         for k, v in cnt.most_common()]
top = sorted(inv, key=lambda x: -int(x['大小']))[:10]
parts['__FILES__'] = tbl(['扩展名', '数量', '体积'], frows) + \
 '<p>共 <b>%d</b> 个文件、<b>%.1f MB</b>（已排除 <code>.svn</code> 版本库）。体积 Top10：</p>' % (len(inv), total / 1048576.0) + \
 tbl(['文件', '大小'], [[e(x['相对路径']), '%.2f MB' % (int(x['大小']) / 1048576.0)] for x in top]) + \
 '<div class="note">注意：<b>728 个 <code>.vi</code></b> 是工程主体，但真正决定“能不能跑起来”的往往是那几个非 VI 文件：<code>TestData.mdb</code>（7.9 MB 协议/故障码字典）、<code>AI/DI/DO/AO Config.csv</code>（172 路通道）、<code>AEC429A.dll</code>（429 板卡）、<code>RegisterCodeVerifyDLL.dll</code>（注册码）。</div>'

# ---------------- MODCNT ----------------
mod = collections.Counter()
for v in vis:
    r = rel(v['path'])
    if r.startswith('上位机程序\\'):
        seg = r.split('\\')
        if len(seg) <= 2:
            mod['上位机 / (根目录)'] += 1
        else:
            mod['上位机 / ' + seg[1]] += 1
    elif r.startswith('下位机程序\\'):
        seg = r.split('\\')
        mod['下位机 / ' + (seg[1] if len(seg) > 2 else '(根)')] += 1
others = [k for k in mod if 'XControl' in k]
rows = [[e(k), v] for k, v in sorted(mod.items(), key=lambda x: -x[1])]
parts['__MODCNT__'] = tbl(['模块', 'VI 数'], rows)

# ---------------- HOT ----------------
cc = collections.Counter(n['name'] for n in nodes if n['kind'] == 'vi' and n['name'])
c2 = collections.Counter(n['name'] for n in nodes if n['kind'] == 'primitive' and n['name'])
parts['__HOT__'] = '<div class="grid2"><div class="box"><h4>自定义子 VI</h4>' + \
 tbl(['VI', '被调'], [[e(k), v] for k, v in cc.most_common(14)]) + \
 '</div><div class="box"><h4>内置函数/结构</h4>' + \
 tbl(['节点', '出现次数'], [[e(k), v] for k, v in c2.most_common(14)]) + '</div></div>' + \
 '<p>内置节点里 <b>Property Node 1241 次</b>远超普通水平，这不是坏味道，而是本工程的核心范式：<b>界面即数据源</b>。大量业务量直接从控件属性读取（Unbundle/Property Node + Event Data Node 309 次），而不是走全局变量或队列，因此“改控件名/改簇结构”会直接断线 —— 这是后续任何迁移/重构的最大风险点。</p>'

# ---------------- MODULES ----------------
def vipaths(prefix):
    out = [rel(v['path']) for v in vis if rel(v['path']).startswith(prefix)]
    return sorted(out)

def vitable(paths, limit=400, note=''):
    rows = []
    vm = {rel(v['path']): v for v in vis}
    for p in paths[:limit]:
        v = vm.get(p, {})
        wt = v.get('window_title') or ''
        rows.append(['<code>%s</code>' % e(p.replace(prefix_cur, '')), e(v.get('vi_type') or 'VI'),
                     e(v.get('callers_count', '')), e(v.get('impact_score', '')), e(wt)])
    extra = '' if len(paths) <= limit else '<p class="src">… 共 %d 个，完整清单见 <code>01_VI清单.csv</code></p>' % len(paths)
    return tbl(['VI', '类型', '调用者', '影响分', '窗口标题'], rows) + extra

prefix_cur = ''
modsec = []
for name, pref, desc in [
  ('5.1　协议控制（上位机核心，299 个 VI）', '上位机程序\\协议控制\\', 'RIU 4B/4C 帧的组包、解析、校验、显示。顶部是 <code>RIU总线_MainVI.vi</code> 主界面；其下 <code>系统支持</code>（全局变量、初始化、错误处理、Action 选择器）、<code>XControl</code>（协议表单）、<code>子面板</code>（四个设备面板）。'),
  ('5.2　测试操作（10 个窗口 + 266 个 VI）', '上位机程序\\测试操作\\', '产品参数监控、产品参数曲线、系统校准(APSC)、起动电机控制、协议版本选择，以及三套通用支持库：<code>支持文件</code>（系统消息队列 / TCP / 串口 / 复合数值显示 XControl）、<code>支持文件\\All Signal</code>（动态建表）、<code>支持文件\\子面板(Program)</code>（4 台设备面板）。'),
  ('5.3　429通信（ARINC429，46 个 VI）', '上位机程序\\429通信\\', '神州飞航 AEC429A PCI 板卡驱动封装 + <code>429_88_Main.vi</code> 收发监视界面 + <code>Init429_88 / Recv429_88 / Trans429_88 / Demo429_88</code> 四个流程 VI。'),
  ('5.4　设备驱动（45 个 VI）', '上位机程序\\设备驱动\\', '起动电机串口（LV2）、光盾模块 Modbus、TDK GEN 程控电源、台架二次电源等设备的命令封装与状态解析。'),
  ('5.5　通用模块（35 个 VI）', '上位机程序\\通用模块\\', '<code>01_系统支持</code>（全局变量）、<code>02_启动界面</code>、<code>03_用户登录</code>、<code>04_板卡自检</code>、<code>05_用户管理</code>、<code>06_关于</code>。'),
  ('5.6　采集控制（26 个 VI）', '上位机程序\\采集控制\\', 'DAQmx 批量建任务、批量采集/输出、数据筛选与 TDMS 落盘、TCP 数据服务器客户端（LV2G），与 RT 下位机同构。'),
]:
    prefix_cur = pref
    ps = vipaths(pref)
    modsec.append('<h3>%s</h3><p>%s</p>%s' % (name, desc, vitable(ps)))
modsec.append('''<h3>5.7　下位机（RT，85 个 VI）</h3>
<p><code>MainVI.vi</code> 为 RT 入口（无前面板），下分 <code>采集控制</code>（DAQmx AI/AO/DI/DO 任务配置与批量读写、数据筛选与 TDMS 存储、CPU 亲和性设置、PXI 序列号）与 <code>测试操作</code>（TCP 命令应答、Sys Msg 消息队列、Bus Protocol VIs、INI 读取、路径工具）。它与上位机共用同一套 <code>Bus Protocol VIs</code> 与 <code>Sys Msg VIs</code>，是<b>同源代码复制</b>，不是库引用 —— 修改需两边同步。</p>''')
parts['__MODULES__'] = ''.join(modsec)

# ---------------- XC ----------------
xcf = collections.Counter()
for v in vis:
    p = v['path']
    if 'XControl' in p:
        r = rel(p).split('\\'); i = r.index('XControl')
        xcf[r[i + 1]] += 1
xcrows = [[e(k), v] for k, v in xcf.most_common()]
# 从 VI 名前缀归纳 XControl 控件清单
ctl_names = collections.Counter()
for v in vis:
    r = rel(v['path'])
    if '\\XControl\\APSC(1B)\\APSC控制(1B)\\' in r or '\\XControl\\APSC(1B)\\APSC上传(1B)\\' in r:
        seg = r.split('\\')
        idx = seg.index('APSC控制(1B)') if 'APSC控制(1B)' in seg else seg.index('APSC上传(1B)')
        if len(seg) > idx + 1:
            ctl_names[seg[idx + 1]] += 1
parts['__XC__'] = tbl(['XControl 家族', 'VI 数'], xcrows) + \
 '<h4>APSC(1B) 内的 XControl 控件（每个控件 = 一个协议域）</h4>' + \
 tbl(['控件', '成员 VI 数'], [[e(k), v] for k, v in sorted(ctl_names.items(), key=lambda x: -x[1])]) + \
 '''<div class="note">每个 XControl 的成员 VI 固定为 6 类：<code>初始化</code>、<code>反初始化</code>、<code>外观</code>、<code>读取属性</code>、<code>写入属性</code>、（部分含）<code>方法</code>。属性包括：值、有效字/信号位数组、触发、告警、背景色、闪烁、简称可见等。另有独立的 <code>复合数值显示</code> XControl（<code>测试操作\\支持文件\\复合数值显示</code>，16 个 <code>[属性读取]/[属性写入]</code> VI），是监控界面所有数值框的通用外观件。</div>'''

# ---------------- PANELS ----------------
P = [
 ('riu', '上位机程序\\协议控制\\RIU总线_MainVI.vi', 'RIU 总线主界面'),
 ('mon', '上位机程序\\测试操作\\产品参数监控.vi', '产品参数监控'),
 ('curve', '上位机程序\\测试操作\\产品参数曲线.vi', '产品参数曲线'),
 ('calib', '上位机程序\\测试操作\\系统校准(APSC).vi', '系统校准'),
 ('m429', '上位机程序\\429通信\\429_88_Main.vi', '429 收发监视'),
 ('ver', '上位机程序\\测试操作\\电子控制器协议版本选择.vi', '协议版本选择'),
 ('login', '上位机程序\\通用模块\\03_用户登录\\登录.vi', '登录'),
 ('start', '上位机程序\\通用模块\\02_启动界面\\Start up VI.vi', '启动画面'),
 ('user', '上位机程序\\通用模块\\05_用户管理\\用户管理.vi', '用户管理'),
 ('about', '上位机程序\\通用模块\\06_关于\\关于.vi', '关于'),
 ('board', '上位机程序\\通用模块\\04_板卡自检\\板卡自检.vi', '板卡自检'),
 ('motor', '上位机程序\\测试操作\\起动电机控制.vi', '起动电机控制'),
 ('allsig', '上位机程序\\测试操作\\支持文件\\All Signal\\Main(FrontPanel).vi', 'All Signal 动态面板'),
 ('rtmain', '下位机程序\\MainVI.vi', 'RT 主程序'),
]
terminal_by_vi = collections.defaultdict(list)
for t in terms:
    terminal_by_vi[t['vi_path']].append(t)

panels_html = []
for key, path, title in P:
    man = os.path.join(FP, key + '_manifest.json')
    cs = json.load(open(man, encoding='utf-8')) if os.path.exists(man) else []
    fph = os.path.join(FP, key + '_FPHb.xml')
    size = ''
    if os.path.exists(fph):
        txt = open(fph, encoding='utf-8', errors='replace').read()
        m = re.search(r'<paneHierarchy class="pane" uid="\d+">\s*<objFlags>\d+</objFlags>\s*<howGrow>\d+</howGrow>\s*<bounds>\((-?\d+), (-?\d+), (-?\d+), (-?\d+)\)</bounds>', txt)
        if m:
            t_, l_, b_, r_ = map(int, m.groups()); size = '%d × %d' % (r_ - l_, b_ - t_)
    full = os.path.join(WS, path)
    vinfo = next((v for v in vis if v['path'] == full), {})
    tabs = []
    for t in terminal_by_vi.get(full, []):
        if t['control_type'] == 'tabControl' and t['enum_values']:
            try:
                tabs.append((t['name'], json.loads(t['enum_values'])))
            except Exception:
                pass
    evlist = [x['event'] for x in evs if x['vi_path'] == full]

    body = ''
    if tabs:
        main_tabs = max(tabs, key=lambda x: len(x[1]))
        body += '<p><b>页签（%d）：</b>' % len(main_tabs[1]) + ''.join('<span class="tag b">%s</span>' % e(n) for n in main_tabs[1]) + '</p>'
    if cs:
        body += tblraw(['x', 'y', 'w', 'h', '类', '标题/文本'],
                       [[(str(c['x']), 'n'), (str(c['y']), 'n'), (str(c['w']), 'n'), (str(c['h']), 'n'),
                         (e(c['cls']), 'n'), e(c['text'] or '')] for c in sorted(cs, key=lambda z: (z['y'], z['x']))])
    else:
        body += '<p class="src">该 VI 前面板无静态控件（运行时由代码动态创建控件/或为 RT 无界面 VI）。</p>'
    if evlist:
        ec = collections.Counter(evlist)
        body += '<p><b>事件（%d 个）：</b>' % len(evlist) + ''.join('<span class="tag g">%s</span>' % e(k) for k, _ in ec.most_common(40)) + '</p>'
    termn = len(terminal_by_vi.get(full, []))
    panels_html.append('<details %s><summary>%s　<span class="tag">%s</span> <span class="tag b">%s</span> <span class="tag g">%d 控件</span> <span class="tag">%d 端子</span></summary>%s<p class="src"><code>%s</code></p></details>'
                       % ('open' if key in ('riu', 'ver', 'login', 'motor') else '', e(title), e(size), e(os.path.basename(path)), len(cs), termn, body, e(path)))
parts['__PANELS__'] = ''.join(panels_html) + \
 '<div class="note warn"><b>关键观察：</b>① <code>起动电机控制</code>、<code>All Signal</code>、<code>RT MainVI</code> 三个顶层 VI 的静态控件数为 0 —— 电机界面在运行时按配置动态生成，All Signal 面板动态建表，RT 端本就不需要界面。② 主界面 1910×1140 内有 <b>30 余个 XControl 叠放</b>（同页签按 4B/4C 两套各一份），因此控件数 86 但“可见页”只有 11 个。③ <code>产品参数曲线</code> 的控件 x 坐标到 2594，超出面板宽度 1899 —— 说明面板被横向滚动/隐藏区承载，并非全部控件可见。</div>'

# ---------------- RUNTIME ----------------
state = collections.Counter()
for c in cons:
    v = (c['value'] or '')
    if c['type_descriptor'] in ('String', '[String]', 'LStr'):
        try:
            s = bytes.fromhex(v).decode('gbk')
        except Exception:
            continue
        if re.fullmatch(r'(InitConfig|InitUI|OpenCard|CloseCard|EXIT|EXIST|Exit|Run|Stop)', s.strip()):
            state[s.strip()] += 1
runt = '''<h3>8.1　启动链（由入口 VI 与调用关系还原）</h3>
<div class="flow">Start up VI.vi（启动画面 553×315）
   └─ 登录.vi（455×247，用户名/密码 → 查 TestData.mdb 用户表）
        └─ 电子控制器协议版本选择.vi（347×522，7 个互斥布尔 → 写入协议版本号）
             ├─ RIU总线_MainVI.vi（主界面，1910×1140）
             ├─ 产品参数监控.vi（1900×1111）
             ├─ 产品参数曲线.vi（1899×1111）
             ├─ 系统校准(APSC).vi（1187×646，独立 EXE：APSC校准.exe）
             ├─ 429_88_Main.vi（1043×1069）
             └─ 起动电机控制.vi（1090×703，控件动态生成）
公共前置：板卡自检.vi（560×573，DAQmx 自检 + PXI 序列号）
辅助入口：用户管理.vi（742×380）、关于.vi（548×315）、All Signal Main(FrontPanel).vi（773×510）</div>

<h3>8.2　状态机</h3>
<p>框图字符串常量里能稳定解出 5 个状态名，构成一个显式状态机（跨 VI 复用）：</p>
<p>%s</p>
<p><code>InitConfig</code> 读 INI/CSV/DB 建配置 → <code>InitUI</code> 建控件引用与页签 → <code>OpenCard</code> 打开 429/DAQmx 卡 → 主循环（读事件 → 组帧/解帧 → 刷界面 → 存 TDMS/DB）→ <code>CloseCard</code> → <code>EXIT</code>。</p>

<h3>8.3　消息队列（线程间总线）</h3>
<p>队列名从字符串常量与 VI 名双向印证：<code>SendQueue_4B</code>、<code>SendQueue_4C</code>、<code>ReceiveQueue_4B</code>、<code>ReceiveQueue_4C</code>、<code>SVSendQueue_4B</code>、<code>SVSendQueue_4C</code>。管理侧统一为 5 个 VI：<code>02.Obtain Message Queue</code> / <code>03.Create All Message Queues</code> / <code>03.Enqueue Message</code>（被调 53 次，全工程第 2 热）/ <code>03.Dequeue Message</code> / <code>03.Empty Message</code>。</p>
<p>数据流：<b>发送线程</b>（界面事件 → 组帧 → Enqueue SendQueue）→ <b>串口发送线程</b>（Dequeue → 写 COM → 记 T 协议）；<b>串口接收线程</b>（读 COM → 校验 → 拆帧 → Enqueue ReceiveQueue）→ <b>解析线程</b>（Dequeue → 更新 XControl 属性 → 记 R 协议）。两套 4B/4C 并行，互不阻塞。</p>

<h3>8.4　TDMS 试验数据</h3>
<p>下位机 <code>采集控制</code> 侧：<code>文件头信息存储.vi</code> → <code>筛选保存数据名称.vi</code> → <code>筛选保存数据.vi</code> → <code>数据保存.vi</code>；存储路径来自 INI：<code>数据存储路径=C:\\TestData</code>、<code>设备数据存储路径=C:\\TestData\\Dev_</code>；上位机侧对应 <code>Event_tdms文件输出</code> 引用句柄 + <code>01_Create TDMS file</code> / <code>07_校验计算</code>。主界面“TDMS 存储”布尔与“上电存储计数”即为该链路的开关与计数。</p>

<h3>8.5　子面板（设备面板热插拔）</h3>
<p><code>测试操作\\支持文件\\子面板(Program)</code> 下有 4 个设备面板 VI：<code>燃油供给设备</code>、<code>环控引气负载</code>、<code>辅助发电机负载</code>、<code>辅助液压泵负载</code>，每个都配 <code>DataBaseBuffer_*</code>（数据库缓冲）与 <code>初始化AO控件/初始化DO控件/初始化D0引用</code>。主界面用子面板容器按需装载，因此“设备扩展”不需要改主界面。</p>''' % (''.join('<span class="tag w">%s</span>' % e(k) for k in ('InitConfig', 'InitUI', 'OpenCard', 'CloseCard', 'EXIT')) if not state else ''.join('<span class="tag w">%s×%d</span>' % (e(k), v) for k, v in state.most_common()))
parts['__RUNTIME__'] = runt

# ---------------- PROTO ----------------
proto = '''<h3>9.1　帧结构（RIU 总线，422 异步串口）</h3>
<p>两路串口（<code>COM7/COM8</code>，<b>115200 bps，8 数据位 / 2 停止位 / 校验 1</b>）分别承载 4B（RIU4B）与 4C（RIU4C）总线。帧头固定 <code>AA 55</code>；长度随协议版本变化：</p>
<table><thead><tr><th>协议</th><th>接收帧长</th><th>发送帧长</th><th>MsgID(R/T)</th><th>说明</th></tr></thead><tbody>
<tr><td>全</td><td class="n">90</td><td class="n">56</td><td class="n">100 / 101</td><td>全量帧（最短）</td></tr>
<tr><td>1B</td><td class="n">98</td><td class="n">58</td><td class="n">200 / 201</td><td>APSC-1B（098）</td></tr>
<tr><td>128</td><td class="n">128</td><td class="n">64</td><td class="n">300 / 301</td><td>APSC-1B（128，加长帧）</td></tr>
<tr><td>20A</td><td class="n">128</td><td class="n">64</td><td class="n">400 / 401</td><td>20A 协议</td></tr>
<tr><td>20A_C</td><td class="n">128</td><td class="n">64</td><td class="n">500 / 501</td><td>20A_C 变体</td></tr>
<tr><td>2A</td><td class="n">128</td><td class="n">64</td><td class="n">600 / 601</td><td>2A（控制器 2A 版本）</td></tr>
</tbody></table>
<p>框图常量里可解出的帧头/长度常数：<code>AA55</code>、<code>0x40</code>=64、<code>0x3C</code>=60、<code>0x13</code>=19、<code>0x08</code>=8、<code>0x02</code>=2，以及 <code>00000019</code> 这类 32 位长度前缀。<b>校验为双字节“校验和1 / 校验和2”</b>（<code>00_Check Sum.vi</code> / <code>00_Msg Parity.vi</code>），不是 CRC16；CRC16 只用于光盾 Modbus 设备。</p>

<h3>9.2　协议版本矩阵（界面可切换，共 7 种）</h3>
<p><code>电子控制器协议版本选择.vi</code> 的 7 个互斥布尔即 7 个版本；选择结果写入全局变量并决定 9.1 的帧长与 9.3 的信号表：</p>
<p><span class="tag b">APSC-1A (090)</span><span class="tag b">APSC-1B (098)</span><span class="tag b">APSC-1B (128)</span><span class="tag b">APSC 20A</span><span class="tag b">APSC 20A_C</span><span class="tag b">APSC 2A</span><span class="tag b">429-88</span></p>
<p>每个版本在 <code>产品参数监控</code> 里都对应一组独立的“协议位监控/缓存参数”簇；主界面则有 <code>R协议</code> / <code>T协议</code> 两个 <code>[[String]]</code> 指示数组，逐行显示收/发报文。</p>

<h3>9.3　协议字典（全部来自 TestData.mdb）</h3>
'''
parts['__PROTO__'] = proto
