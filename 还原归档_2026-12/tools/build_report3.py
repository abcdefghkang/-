# -*- coding: utf-8 -*-
# 追加：accdb / PC INI 进入数据层；Zuehlke AIXML 第 16 节
import os, csv, json, collections

DATA = r'C:\Users\heiyashi\Desktop\161\产品测控软件\原工程还原_数据'

# ---------- 10.5 accdb ----------
acc = []
p = os.path.join(DATA, '12_产品测控数据库accdb_表清单.csv')
if os.path.exists(p):
    for r in csv.DictReader(open(p, encoding='utf-8-sig')):
        acc.append([r['表名'], r['行数'], (r['列名'] or '')[:110]])
core = ['01 信号总表', '01 软件配置表', '01 串口配置', '02 板卡资源定义', '02 硬件配置表',
        '01 发送至产品运转数据表', '01 发送至设备运转数据表', '01 控件曲线配置表',
        '01 控件数值配置表', '01 控件仪表配置表', '01 存储文件配置表', '01 系统校准配置',
        '01 传感器配置表', '板卡类别', '模块端口定义', '单位定义表', '调理箱内部插头影射表',
        '板卡连接器影射表', '断连板索引影射表', '01_用户管理']
core_rows = [r for r in acc if r[0] in core]
other = [r for r in acc if r[0] not in core]

parts['__DATA__'] += '''
<h3>10.5　产品测控数据库.accdb（37 张表，运行期数据 + 硬件台账）</h3>
<p>这份库是<strong>工程真正的主数据源</strong>：串口、板卡、通道、曲线、控件、存储路径、校准项全部在此，VI 只负责读。表名带“01/02/04”前缀表示业务分层。</p>
''' + tblraw(['表', '行数', '主要列'],
            [[('<code>%s</code>' % e(a), ''), (e(b), 'n'), (e(c), '')] for a, b, c in core_rows]) + \
 '<details><summary>其余 %d 张表（含 7 张 <code>~TMPCLP*</code> 残留表）</summary>%s</details>' % (
     len(other), tblraw(['表', '行数', '主要列'],
                        [[('<code>%s</code>' % e(a), ''), (e(b), 'n'), (e(c), '')] for a, b, c in other])) + '''
<h4>关键表实测内容</h4>
<table><thead><tr><th>表</th><th>实测记录</th></tr></thead><tbody>
<tr><td><code>01 串口配置</code> (8)</td><td>RIU4B=COM7、RIU4C=COM8（115200/8/2/1）；COM9、COM10（38400/8/1/1）；<b>程控电源=COM11，9600/8/1/1，GEN Addr=6</b>；COM12（9600）；COM13（115200/8/2/1）</td></tr>
<tr><td><code>02 板卡资源定义</code> (9)</td><td>PXIe-1082 机箱 · PXIe-8840RT 零槽 <code>Dev0</code> · <b>PXIe-4302（AI 32，Dev7，槽8）</b> · <b>PXI-6515-X4（DI 32，Dev5，槽6）</b> · <b>PXI-6515-X2（DI/DO 32/32，Dev6，槽7）</b>；槽4/5 为 N/C（Dev3/Dev4）</td></tr>
<tr><td><code>01 信号总表</code> (140)</td><td>设备分类（产品试验室参数/燃油供给设备/辅助发电机电负载设备…）+ 信号名 + 软件ID（AI001…/DIS_RELAY_OUT001…）+ 接线端子（XS1-05、DB-05、M03、I/O、HI/LO、5B32-02 调理模块）</td></tr>
<tr><td><code>01 软件配置表</code> (172)</td><td>与 AI/DI/DO CSV 的 172 路一一对应，是界面“参数名/公式/可见/保存”的数据库版本</td></tr>
<tr><td><code>01 发送至产品运转数据表 / 至设备运转数据表</code> (各48)</td><td>上位机 ↔ RT ↔ 控制器 的三方数据映射（48 个字段的双向表）</td></tr>
<tr><td><code>01 存储文件配置表</code> (6)</td><td><code>F:\\测试记录\\</code>（正式记录）、<code>F:\\testdata_SYS.tdms</code>、<code>\\\\192.168.0.2\\本地磁盘 (D)\\testdata_KZQ.tdms</code>（控制器上传）、<code>F:\\testdata_LANKZQ.tdms</code>、<code>E:\\下位机数据\\</code>、<code>E:\\软件日志</code></td></tr>
<tr><td><code>01 系统校准配置</code> (5)</td><td>校准项目按软件ID前缀查询：AI% / AO% / DI% / DO% / MA%（计算式）</td></tr>
<tr><td><code>01 控件曲线配置表</code> (10)</td><td>曲线号 + 单位 + 线型/线宽/线色（如 16711680 红、16449346、16752811）+ Y 标尺 100% 与增量 + 精度位数</td></tr>
<tr><td><code>01 控件仪表配置表</code> (12)</td><td>仪表类型、标尺 100%、增量、双标尺、告警闪烁</td></tr>
<tr><td><code>调理箱内部插头影射表</code> (971)</td><td>最细粒度的接线台账（971 条），把“信号 ↔ 调理箱插头 ↔ 端子”完整串起来</td></tr>
<tr><td><code>板卡连接器影射表</code> (98) / <code>断连板索引影射表</code> (101)</td><td>板卡连接器与断连板的物理索引</td></tr>
<tr><td><code>板卡类别</code> (6)</td><td>PXIe-1082 机箱、PXIe-8840RT 零槽、PXIe-4302 32 通道 AI、PXI-6515 32DI+32DO、PXI-6511 64DI、N/C</td></tr>
</tbody></table>
<div class="note"><b>这解决了 §13 原先标记的“缺件”</b>：<code>01 串口配置</code> 正是框图中 <code>select * from [01 串口配置] where [名称]=\\'APSC电源控制\\'</code> 的目标表；程控电源 GEN 地址 6 也与 TDK GENser 协议对应。库里还有 7 张 <code>~TMPCLP*</code> 残留表（Access 异常退出留下的临时对象），说明该库曾被频繁编辑。</div>

<h3>10.6　PC 侧 System Config.ini（与 RT 侧不同的一份）</h3>
<table><thead><tr><th>段</th><th>键</th><th>值</th><th>含义</th></tr></thead><tbody>
<tr><td rowspan="4">[系统信息]</td><td>AI/DI/AO/DO/Math 正则</td><td><code>\\b[Aa][Ii]</code> / <code>\\b([Dd][Ii][Ll][Ee][Dd])\\w*</code> / <code>\\b[Aa][Oo]</code> / <code>\\b([Dd][Oo][Cc][Tt][Ll])\\w*</code> / <code>\\b([Mm][Aa][Tt][Hh])</code></td><td><b>按信号名正则自动归类</b>，决定 172 路信号进 AI/DI/AO/DO/Math 哪张表</td></tr>
<tr><td>Math 查询语句</td><td><code>Select * From [] Where [软件ID] Like '%%Math%%'</code></td><td>计算量（12 路）单独查询</td></tr>
<tr><td>试验日志目录</td><td><code>F:\\操作日志</code></td><td>审计日志落盘位置（对应 §12 的 24 条用户操作文案）</td></tr>
<tr><td>更新日期</td><td>2021.11.16</td><td>该版本配置的最后修订</td></tr>
<tr><td>[The PC] / [产品运转测控PC]</td><td>宿主机 IP / 数据库路径 / System Tag</td><td><code>192.168.0.200</code> / <code>D:\\资源配置\\产品测控数据库.accdb</code> / <b>0</b></td><td>上位机身份（Tag=0）</td></tr>
<tr><td>[The PXI]</td><td>目标机名称 / IP / 端口 / System Tag</td><td><code>DEV PXI</code> / <code>192.168.0.201</code> / <code>6001</code> / <b>3</b></td><td>RT 目标（<b>Tag=3</b>；而 <code>下位机\\资源配置\\System Config.ini</code> 是 Tag=4 = DEV_PXI，两套部署）</td></tr>
<tr><td>[曲线配置信息]</td><td>Y 轴系数 / X 轴时长</td><td><code>110%</code> / <code>0%</code> / <code>5 min</code></td><td>产品参数曲线默认量程与窗口</td></tr>
<tr><td>[进气加热]</td><td>Port / Multi Addr / TTL / Remote</td><td><code>58432</code> / <code>234.5.6.7</code> / <code>2</code> / <code>192.168.1.114:5</code></td><td><b>组播 UDP 控制进气加热装置</b>（0xE440 端口，与主 TCP 6001 不同链路）</td></tr>
<tr><td>[All Signal Debug]</td><td>簇父控件 / 自动刷新 / Tab 标签 / 坐标 / 页数</td><td><code>UsrDefCtr_Cluster(Father).ctl</code> / <code>Y</code> / <code>SysContainer</code> / 0,0,900,800 / <b>3 页</b></td><td><b>动态建界面</b>的关键：页 1 产品资源、页 2 控制资源、页 3 环控引气调节 —— 这正是 All Signal 面板“静态控件=0”的原因</td></tr>
</tbody></table>
<div class="note warn"><b>三份 System Config 并存</b>：<code>硬件驱动和协议\\产品System Config.ini</code>（Tag 0/3，PC 侧，含正则与 All Signal 配置）、<code>下位机\\资源配置\\System Config.ini</code>（Tag 4，DEV_PXI，DAQmx 任务串）、<code>下位机\\应用程序\\c\\ni-rt\\startup\\data\\System Config.ini</code>（部署副本）。程序按 <code>System Tag</code> 选择分支，<b>改错 Tag 会直接导致任务串与板卡号不匹配</b>。</div>
'''

# ---------- 16 AIXML ----------
ax = []
p2 = os.path.join(DATA, '13_AIXML统计.csv')
if os.path.exists(p2):
    ax = list(csv.DictReader(open(p2, encoding='utf-8-sig')))

if ax:
    n = len(ax)
    def sc(k):
        s = 0
        for r in ax:
            if r.get('类型') != 'VI': continue
            try: s += int(r[k])
            except Exception: pass
        return s
    ctl, const, node, struct, call, tun = sc('控件'), sc('常量'), sc('节点'), sc('结构'), sc('子VI调用'), sc('隧道/线')
    loc, prop = sc('局部变量'), sc('属性节点')
    top = sorted([r for r in ax if r.get('类型') == 'VI'], key=lambda r: -(int(r['子VI调用']) or 0))[:12]
    body = '''
<p><b>Zuehlke AIXML</b> 是这套工具链里唯一能把程序框图导出成“<b>节点 + 连线 + 分支帧 + 事件帧</b>”文本的通道。这里用的不是 LabVIEW 2026 IDE 的 <code>lvai_convert_vi_to_aixml</code>（那需要驱动一个运行中的 LabVIEW），而是同一套 AIXML 方言的离线后端 <code>scripts\\aixml-pylabview\\vi2aixml.py</code>（pylabview 堆解析 + AIXML 序列化），因此可以<b>无人值守全量跑</b>。</p>
<div class="kpis">
<div class="kpi"><b>%d</b><span>VI/CTL 成功转 AIXML（覆盖 728 VI + 108 CTL）</span></div>
<div class="kpi"><b>%s</b><span>框图节点</span></div>
<div class="kpi"><b>%s</b><span>常量（含全部字符串/枚举）</span></div>
<div class="kpi"><b>%s</b><span>子 VI 调用点</span></div>
<div class="kpi"><b>%s</b><span>结构（循环/条件/事件）</span></div>
<div class="kpi"><b>%s</b><span>隧道/连线端点</span></div>
</div>
<h4>16.1　AIXML 比 lvkit 多出来的东西</h4>
<table><thead><tr><th>能力</th><th>lvkit</th><th>AIXML</th></tr></thead><tbody>
<tr><td>节点清单</td><td>有（名称+类型）</td><td>有，且带 <code>uid</code> 与 <code>uid_parent</code>，可还原层级</td></tr>
<tr><td>连线</td><td>无</td><td><b>有</b>：<code>inputs="element:uid.value"</code> 精确到源端子</td></tr>
<tr><td>条件/事件分支</td><td>仅事件源名称</td><td><b>有</b>：<code>CaseFrame selector="…"</code>，事件帧含 <code>"控件": Value Change</code></td></tr>
<tr><td>常量值</td><td>16 进制原值</td><td><b>有</b>：字符串/枚举/数值直读，如 <code>uint16{初始化,测试操作,退出}</code></td></tr>
<tr><td>局部变量/属性节点</td><td>计入节点</td><td>单独标注 <code>element=</code> / <code>fields=write+Key Focus</code></td></tr>
</tbody></table>
<h4>16.2　调用最密集的 VI（AIXML 统计）</h4>
''' % (n, format(node, ','), format(const, ','), format(call, ','), format(struct, ','), format(tun, ',')) + \
 tbl(['VI', '子VI调用', '节点', '常量', '结构'], [[e(r['VI']), r['子VI调用'], r['节点'], r['常量'], r['结构']] for r in top]) + '''
<h4>16.2.1　AIXML 直接证实的状态机（<code>RIU总线_MainVI.vi</code> 条件帧枚举）</h4>
<p>在 270 KB 的 AIXML 里统计 <code>CaseFrame selector</code>，主界面的顶层分支就是这 5 个状态 + 3 类命令，与 §8.2 从字符串常量推断的结论<b>完全吻合</b>：</p>
<table><thead><tr><th>条件帧</th><th>出现次数</th><th>含义</th></tr></thead><tbody>
<tr><td><code>"初始化", Default</code></td><td class="n">5</td><td>InitConfig / InitUI（4B/4C 各一份）</td></tr>
<tr><td><code>"测试操作"</code></td><td class="n">5</td><td>主循环：读事件 → 组帧 → 发帧 → 刷界面</td></tr>
<tr><td><code>"退出"</code></td><td class="n">5</td><td>CloseCard → EXIT</td></tr>
<tr><td><code>"系统运行命令", Default</code></td><td class="n">2</td><td>命令字下发（0x00–0x0A）</td></tr>
<tr><td><code>"读取APS"</code></td><td class="n">2</td><td>读取 APS 系统及关键 LRU</td></tr>
<tr><td><code>"设置APS"</code></td><td class="n">2</td><td>设置 APS 系统及关键 LRU</td></tr>
</tbody></table>
''' + '''
<h4>16.3　线级样例：<code>登录.vi</code></h4>
<pre>&lt;VI _name="登录.vi"&gt;
  &lt;Control _name="布尔 2" type="bool" uid="2150" value="false"/&gt;
  &lt;Constant type="uint16{初始化,测试操作,退出}" uid="1894" value="0"/&gt;
  &lt;Structure _name="While Loop" uid="294"&gt;
    &lt;Structure _name="Case Structure" uid="319" selectin="301.value"&gt;
      &lt;CaseFrame selector="&quot;初始化&quot;, Default"&gt;
        &lt;Constant _name="用户名" type="string" value="123456"/&gt;
        &lt;Constant _name="Acton" type="uint16{&amp;lt;Open&amp;gt;,&amp;lt;Select&amp;gt;,&amp;lt;Update&amp;gt;,&amp;lt;Close&amp;gt;}" value="0"/&gt;
        &lt;Call target="Action Database(APSC).vi"
              inputs="命令语句:,装置(F):,?:2791.value,数据库类型:2734.value,密码:"/&gt;
      &lt;/CaseFrame&gt;
      &lt;CaseFrame selector="&quot;测试操作&quot;"&gt;
        &lt;Structure _name="Event Structure"&gt;
          &lt;CaseFrame selector="&quot;布尔 2&quot;: Value Change"&gt;
            &lt;Constant _name="Command Text" value="select * from [01_用户管理]"/&gt;
            &lt;Node _name="Search 1D Array"/&gt;&lt;Node _name="Index Array" dimensions="2"/&gt;
            &lt;Constant _name="y" value="管理员"/&gt;
          &lt;/CaseFrame&gt;
        &lt;/Structure&gt;
      &lt;/CaseFrame&gt;
    &lt;/Structure&gt;
  &lt;/Structure&gt;
&lt;/VI&gt;</pre>
<p>这一小段就解释了登录的全部行为：<b>初始化帧</b>默认填 123456 并打开数据库；<b>值改变帧</b>执行 <code>select * from [01_用户管理]</code>，用“用户名”在二维数组中定位，命中则把角色（管理员/测试员）写入全局并进入主界面，未命中给出“用户/s不存在！”；<b>退出帧</b>关库退出。这些在 lvkit 的节点表里是散落的 20 行，在 AIXML 里是一条可读的数据流。</p>
<div class="note"><b>两套解析的交叉校验</b>：同一工程的子 VI 调用点，lvkit 统计 <b>1454</b>、AIXML 统计 <b>1125</b>。差异不是错误，而是两者对“调用”的判定不同 —— lvkit 把 XControl 属性/方法节点、共享变量节点、动态调用也计入 <code>kind=vi</code>，AIXML 只输出 <code>&lt;Call target="…"&gt;</code> 的静态调用；两者互补，正好可以互相验证“哪些调用是静态可追的”。前面板控件两路统计都是 <b>3522</b>，说明控件树没有漏读。</div>
<div class="note warn"><b>编码陷阱</b>：AIXML 的控件名/常量名按 <b>MacRoman</b> 存储，直接读会看到 <code>”√ªß√˚</code>；必须 <code>s.encode('mac_roman').decode('gbk')</code> 才能还原成“用户名”。本报告与 <code>13_AIXML统计.csv</code> 已统一做该还原。</div>
'''
else:
    body = '<p>AIXML 全量转换仍在进行，本节数据将在转换完成后自动补齐。</p>'

parts['__AIXML__'] = body
