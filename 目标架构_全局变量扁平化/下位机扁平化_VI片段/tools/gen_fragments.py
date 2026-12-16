#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_fragments.py — 批量生成下位机扁平化的 14 个【简单 VI 片段】的 AIXML。

用户要求：VI 片段要简单。所以每个 VI 只是骨架：
  - 正确的 VI 名（英文名，规避 mac_roman 中文编码限制）
  - 连接器端子（Control/Indicator，conIdx 顺序）
  - 1~2 个示意节点（体现该 VI 的核心职责），不写完整逻辑。
全部用已验证可构建的 AIXML 节点 / Call 语法。

生成后用 build_vi.py 批量构建成真实 .vi。
"""
import os

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "aixml")
os.makedirs(OUT, exist_ok=True)

def esc(s):
    return s.replace("&", "&amp;").replace('"', "&quot;").replace("<", "&lt;").replace(">", "&gt;")

def frag(name, desc, controls, indicators, constants, body):
    """生成一个简单 VI 片段的 AIXML。
    controls/indicators: list of (name, type, value)
    constants: list of (name, type, value, netname)
    body: 节点/结构 XML 字符串（已带 uid）
    """
    lines = [f'<VI _name="{esc(name)}.vi" description="{esc(desc)}">']
    uid = 1
    for cname, ctype, cval in controls:
        lines.append(f'  <Control _name="{esc(cname)}" type="{ctype}" uid="{uid}" uid_parent="root" '
                     f'outputs="value:{uid}.value" value="{cval}" conIdx="{uid-1}" connection="recommended" />')
        uid += 1
    # Error In 控件的 net（若存在），用于把 Error Out 直连过去，避免悬空 net 导致 eBad
    err_in_net = None
    for i, (cname, ctype, cval) in enumerate(controls, start=1):
        if cname == "Error In":
            err_in_net = f"{i}.value"
    for iname, itype, ival in indicators:
        # Error Out 直连 Error In；其它指示器用 <name>Net（由 body 节点产出）
        src = err_in_net if (iname == "Error Out" and err_in_net) else f"{iname}Net"
        lines.append(f'  <Indicator _name="{esc(iname)}" type="{itype}" uid="{uid}" uid_parent="root" '
                     f'inputs="value:{src}" value="{ival}" conIdx="{uid-1}" connection="recommended" />')
        uid += 1
    # 常量从 20 开始，net 名由调用方指定
    for i, (const_name, ctype, cval, net) in enumerate(constants):
        lines.append(f'  <Constant _name="{esc(const_name)}" type="{ctype}" uid="{20+i}" uid_parent="root" '
                     f'value="{cval}" outputs="value:{net}" />')
    lines.append(body)
    lines.append('</VI>')
    return "\n".join(lines) + "\n"

C_ERR = ("Error In", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")
ERR_CONST = ("NoError", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]", "noerr")

def write(name, xml):
    with open(os.path.join(OUT, name + ".aixml.xml"), "w", encoding="utf-8") as f:
        f.write(xml)
    print("wrote", name)

# ── 1. GlobalDef（全局变量定义说明 VI：列出关键端子为前面板控件，示意"唯一全局容器"）──
# 真正的 LV2 Global 由 MCP/手工建；这个片段只是端子骨架，标明变量名与类型。
gctrl = [
    ("IniSection", "array{string}", "[]"), ("IniKey", "array{string}", "[]"),
    ("IniValue", "array{string}", "[]"),
    ("AIConfig", "array.2{string}", "[]"), ("DIConfig", "array.2{string}", "[]"),
    ("AOConfig", "array.2{string}", "[]"), ("DOConfig", "array.2{string}", "[]"),
    ("StoragePath", "array.2{string}", "[]"), ("SysInfo", "array.2{string}", "[]"),
    ("RealAI", "array{double}", "[]"), ("RealDI", "array{bool}", "[]"),
    ("RealAO", "array{double}", "[]"), ("RealDO", "array{bool}", "[]"),
    ("RunState", "bool", "false"), ("CalibFlag", "bool", "false"),
]
write("GlobalDef", frag("GlobalDef",
    "Skeleton: unique global container. 7 config tables + 4 realtime arrays + state. Real LV2 global built by MCP.",
    gctrl, [], [], "  <!-- LV2 global: front-panel terminals only; built as a true global via LabVIEW MCP -->\n"))

# ── 2. Init（初始化：示意 Open Config Data 调用，读配置写全局的骨架）──
body_init = '''  <Variable _name="GlobalRef" type="" />'''  # placeholder, replaced below
write("Init", frag("Init",
    "Skeleton: read System Config.ini once at startup via Config Data API; write global tables.",
    [("IniPath", "path", ""), C_ERR],
    [("Ready", "bool", "false"), ("Error Out", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")],
    [ERR_CONST, ("CreateFlag", "bool", "true", "cf"), ("Zero", "int32", "0", "zero")],
    '''  <Call uid="100" uid_parent="root" target="NI_LVConfig.lvlib:Open Config Data.vi"
        inputs="error in (no error):noerr,create file if necessary (T):cf,configuration file path:1.value"
        outputs="error out:openerr,file created?:,refnum:cfref" />
  <Call uid="101" uid_parent="root" target="NI_LVConfig.lvlib:Close Config Data.vi"
        inputs="error in (no error):openerr,write file if changed (T):,refnum:cfref"
        outputs="error out:Error OutNet,file path:" />
  <Constant uid="102" uid_parent="root" type="bool" value="true" outputs="value:ReadyNet" />
'''))

# ── 3. MainVI（主循环骨架：运行/停止 + 三循环开关）──
write("MainVI", frag("MainVI",
    "Skeleton: startup -> init -> launch Acquire/Store/TCP loops. Flat, no message cluster.",
    [("Run", "bool", "false"), C_ERR],
    [("Running", "bool", "false"), ("Error Out", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")],
    [ERR_CONST],
    '''  <Call uid="100" uid_parent="root" target="Init.vi" inputs="IniPath:,Error In:noerr"
        outputs="Ready:ready,Error Out:Error OutNet" />
  <Constant uid="101" uid_parent="root" type="bool" value="true" outputs="value:RunningNet" />
'''))

# ── 4. Acquire（采集循环骨架：Timed Loop 用 While 代替，示意 AI/DI 读写）──
write("Acquire", frag("Acquire",
    "Skeleton: acquisition loop. Reads config arrays from global, DAQmx read/write realtime arrays. 20ms.",
    [("Stop", "bool", "false"), C_ERR],
    [("Error Out", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")],
    [ERR_CONST, ("PeriodMs", "int32", "20", "period")],
    '''  <Node uid="100" uid_parent="root" _name="Wait (ms)" inputs="milliseconds to wait:period" outputs="" />
'''))

# ── 5. Store（存盘骨架：TDMS 写示意）──
write("Store", frag("Store",
    "Skeleton: store loop. Build TDMS path from StoragePath global, write realtime arrays.",
    [("Stop", "bool", "false"), C_ERR],
    [("Error Out", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")],
    [ERR_CONST],
    '''  <Node uid="100" uid_parent="root" _name="Wait (ms)" inputs="milliseconds to wait:period" outputs="" />
  <Constant uid="101" uid_parent="root" type="int32" value="1000" outputs="value:period" />
'''))

# ── 6. TCPService（TCP 服务骨架：监听/收/发示意）──
write("TCPService", frag("TCPService",
    "Skeleton: TCP listener. Read message string array, call MsgProc, write response. No queue cluster.",
    [("Port", "int32", "6001"), C_ERR],
    [("Error Out", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")],
    [ERR_CONST],
    '''
'''))

# ── 7. ParseConfig（配置解析骨架：INI 4 数组 -> 7 个二维配置表）──
write("ParseConfig", frag("ParseConfig",
    "Skeleton: turn INI section/key/value arrays into per-section 2D tables. No bundled cluster.",
    [("Sections", "array{string}", "[]"), ("Keys", "array{string}", "[]"), ("Values", "array{string}", "[]")],
    [("ConfigTable", "array.2{string}", "[]")],
    [],
    '''  <Node uid="100" uid_parent="root" _name="Build Array" inputs="element:1.value,element:2.value"
        outputs="appended array:ConfigTableNet" />
'''))

# ── 8~11. 四个通道配置 VI ──
for nm, role in [("AIChannelCfg", "analog input"), ("AOChannelCfg", "analog output"),
                 ("DIChannelCfg", "digital input"), ("DOChannelCfg", "digital output")]:
    write(nm, frag(nm,
        f"Skeleton: configure {role} DAQmx tasks from global config array (Dev/port strings).",
        [("ChannelStrings", "array{string}", "[]"), C_ERR],
        [("Error Out", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")],
        [ERR_CONST],
        '''
'''))

# ── 12. DataConvert（已单独做过，这里再生成一次确保一致）──
write("DataConvert", frag("DataConvert",
    "Skeleton: DBL array -> comma-separated string for TCP. Full version already built with shift register.",
    [("DBLArray", "array{double}", "[]"), ("Command", "string", "")],
    [("ResultString", "string", ""), ("FullMessage", "array{string}", "[]")],
    [("Zero", "int32", "0", "zero")],
    '''  <Node uid="100" uid_parent="root" _name="Index Array" inputs="array:1.value,index:zero"
        outputs="element:firstval" />
  <Node uid="101" uid_parent="root" _name="Number To Fractional String" inputs="number:firstval"
        outputs="F-format string:ResultStringNet" />
  <Node uid="102" uid_parent="root" _name="Build Array" inputs="element:2.value,element:ResultStringNet"
        outputs="appended array:FullMessageNet" />
'''))

# ── 13. MsgProc（消息解码骨架）──
write("MsgProc", frag("MsgProc",
    "Skeleton: decode message array [command,params]. No cluster/variant.",
    [("Message", "array{string}", "[]")],
    [("Command", "string", ""), ("IsGetAI", "bool", "false")],
    [("Zero", "int32", "0", "zero"), ("GetAICmd", "string", "GetAI", "getai")],
    '''  <Node uid="100" uid_parent="root" _name="Index Array" inputs="array:1.value,index:zero"
        outputs="element:CommandNet" />
  <Node uid="101" uid_parent="root" _name="Equal?" inputs="x:CommandNet,y:getai"
        outputs="x = y?:IsGetAINet" />
'''))

# ── 14. SysStatus（线程/时间/错误工具骨架）──
write("SysStatus", frag("SysStatus",
    "Skeleton: system utilities - thread CPU, timestamp, error merge (merged 3 tiny VIs).",
    [("Error In", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")],
    [("Error Out", "cluster{bool.status,int32.code,string.source}", "[false,0,&quot;&quot;]")],
    [],
    '''
'''))

print("DONE")
