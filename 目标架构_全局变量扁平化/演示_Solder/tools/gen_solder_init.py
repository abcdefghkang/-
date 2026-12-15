#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_solder_init.py — 生成“初始配置读取.vi”的 Solder .ovi 文件（演示用，不要求可运行）。

参考：流体回路控制系统新软件/初始配置文件读取.vi + 本项目目标架构的 初始配置读取.vi。
输出：examples/初始配置读取.ovi
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "examples", "初始配置读取.ovi")

ovi = {
    "solder": 14,
    "meta": {
        "title": "初始配置读取",
        "description": "启动时一次读 System Config.ini 与产品测控数据库，写入全局变量。演示用框图，不要求运行。",
    },
    "front-panel": [
        {"name": "ini_path", "role": "control", "type": "path"},
        {"name": "db_path", "role": "control", "type": "path"},
        {"name": "ready", "role": "indicator", "type": "boolean", "default": False},
        {"name": "ini_count", "role": "indicator", "type": "number", "default": 0},
        {"name": "table_count", "role": "indicator", "type": "number", "default": 0},
        {"name": "error_out", "role": "indicator", "type": "string", "default": ""},
    ],
    "block-diagram": {"nodes": [], "wires": [], "structures": []},
    "layout": {"diagram": {}, "panel": {}, "wires": {}, "windows": {
        "block-diagram": {"x": 0, "y": 0, "width": 2000, "height": 1420},
        "front-panel": {"x": 0, "y": 0, "width": 1100, "height": 520},
    }},
}

diagram = ovi["block-diagram"]
lay = ovi["layout"]["diagram"]
pan = ovi["layout"]["panel"]

def node(name, typ, x, y, label=None, config=None, body=None, container=None, visible=True, w=None, h=None):
    n = {"name": name, "type": typ}
    if config is not None:
        n["config"] = config
    target = container["body"]["nodes"] if container else diagram["nodes"]
    target.append(n)
    L = {"x": x, "y": y, "label": {"text": label or "", "visible": visible}}
    if w is not None: L["w"] = w
    if h is not None: L["h"] = h
    lay[name] = L
    # 结构内节点绝不能写进 layout.panel：reader 会给它们赋 panel 属性，
    # 前面板渲染时把它们当控件画，数字类型节点拿到非数字值 → toExponential 崩溃。
    return n

def wire(a, b, body=None, bends=None):
    w = {"from": a, "to": b}
    (body or diagram)["wires"].append(w)
    # 不写自定义 bends：手写坐标与节点实际位置不匹配会让线折回/穿过节点，看起来像断线。
    # 让 Solder 按端口实际位置自动布线（LabVIEW 式直角路由）。
    # if bends:
    #     ovi["layout"]["wires"][b] = {"bends": bends}

def label(name, text, x, y):
    node(name, "free-label", x, y, text, visible=True)

def gvar(name, item, x, y, write=True):
    node(name, "global-variable", x, y, item,
         {"global": "全局变量.ovi", "item": item, "write": write})

def clfn(name, x, y, label, dll, fn, params, ret="void", body=None, container=None):
    """Call Library Function Node：自包含，不依赖外部 .ovi 文件。"""
    cfg = {
        "library": dll,
        "specify-path-on-diagram": False,
        "function": fn,
        "thread": "any",
        "calling-convention": "stdcall",
        "error-checking": "default",
        "return-type": {"type": ret} if ret == "void" else {"type": "numeric", "data-type": ret},
        "parameters": [{"name": p, "type": "string", "string-format": "string-handle"} for p in params],
    }
    return node(name, "call-library", x, y, label, cfg, body=body, container=container)

def subvi(name, x, y, vi, body=None, container=None):
    """子 VI 调用节点：vi 指向 子VI/ 下真实存在的占位 .ovi（有名字+连接器）。"""
    return node(name, "subvi", x, y, None, {"vi": "子VI/" + vi}, body=body, container=container)

# ---------------------------------------------------------------- front panel
pan.update({
    "ini_path": {"x": 30, "y": 30, "label": {"text": "IniPath"}},
    "db_path": {"x": 30, "y": 80, "label": {"text": "DBPath"}},
    "ready": {"x": 30, "y": 150, "label": {"text": "Ready"}},
    "ini_count": {"x": 30, "y": 200, "label": {"text": "IniKeyCount"}},
    "table_count": {"x": 30, "y": 250, "label": {"text": "TableCount"}},
    "error_out": {"x": 30, "y": 300, "label": {"text": "Error Out"}},
})

# ---------------------------------------------------------------- section 1
# 布局约定：控件列 x=40；处理节点列 x=300 / 480；全局变量列 x=1120（间距 54）。
label("lb1", "1. 路径与目录：Application Directory / Build Path → 写 路径_*", 30, 26)
node("ini_path", "path-control", 60, 80, "IniPath")
node("cfg_name", "str-const", 210, 140, "System Config.ini", {"default": "System Config.ini"}, visible=True)
node("build_ini", "build-path", 300, 80, "Build Path")
subvi("open_cfg", 480, 80, "Open Config Data.ovi")
subvi("app_dir", 300, 200, "Application Directory.ovi")
node("db_path", "path-control", 60, 260, "DBPath")
gvar("gv_prog", "路径_程序目录", 1120, 50)
gvar("gv_log", "路径_日志目录", 1120, 104)
gvar("gv_save", "路径_存盘", 1120, 158)
gvar("gv_shot", "路径_截图", 1120, 212)
gvar("gv_db", "路径_数据库", 1120, 266)
wire("ini_path.result", "build_ini.base-path")
wire("cfg_name.result", "build_ini.name")
# Open Config Data.vi：ini_path(path) → cfg_ref(string)，无需 path-to-string
wire("build_ini.appended-path", "open_cfg.ini_path")
# cfg_ref 输出同时作为 INI 循环的 cfg 隧道输入（外部源）
wire("open_cfg.cfg_ref", "f_ini.cfg")
wire("app_dir.dir", "gv_prog.value")
wire("app_dir.dir", "gv_log.value")
wire("app_dir.dir", "gv_save.value")
wire("app_dir.dir", "gv_shot.value")
wire("db_path.result", "gv_db.value")

# ---------------------------------------------------------------- section 2: INI loop
# 循环框 x=300..1240（宽 940），y=370..650；输出侧 x=1380 / 1520。
label("lb2", "2. 读 System Config.ini：7 分区 / 39 键 → 写 配置_*", 30, 336)
sections = ["系统信息", "The PC", "产品运转测控PC", "The PXI", "曲线配置信息", "进气加热", "All Signal Debug"]
node("section_arr", "arr-const", 60, 400, "分区名[7]", {"type": {"array": "string"}, "default": sections})
node("n_sections", "array-size", 200, 400, "分区数")
wire("section_arr.result", "n_sections.array")
wire("section_arr.result", "f_ini.sections")
wire("n_sections.size", "f_ini.N")

ini_body = {"nodes": [], "wires": []}
ini_struct = {
    "name": "f_ini", "kind": "for-loop",
    "tunnels": [
        {"name": "sections", "type": {"array": "string"}, "dir": "in"},
        {"name": "cfg", "type": "string", "dir": "in"},
        {"name": "kv", "type": {"array": "string"}, "dir": "out", "indexed": True},
    ],
    "body": ini_body,
}
diagram["structures"].append(ini_struct)
lay["f_ini"] = {"x": 300, "y": 370, "w": 940, "h": 280, "label": {"text": "For Loop · 分区"}}
lay["f_ini.sections"] = {"x": 320, "y": 430, "label": {"text": "分区", "visible": True}}
lay["f_ini.cfg"] = {"x": 320, "y": 540, "label": {"text": "cfg ref", "visible": True}}
lay["f_ini.kv"] = {"x": 1180, "y": 430, "label": {"text": "[键,值]", "visible": True}}
# 循环体内：分区名(x=380) → Read Key(x=620) → Build Array(x=900)
node("sec_name", "index-array", 380, 430, "分区名", body=ini_body, container=ini_struct, visible=False)
subvi("read_key", 620, 430, "Read Key.ovi", body=ini_body, container=ini_struct)
node("key_names", "arr-const", 380, 520, "键名常量[39]",
     {"type": {"array": "string"}, "default": ["更新日期", "宿主机IP", "System Tag", "…"]},
     body=ini_body, container=ini_struct)
node("mk_row", "build-array", 900, 440, "Build Array [键,值]", {"inputs": 2},
     body=ini_body, container=ini_struct, visible=False)
wire("f_ini.sections", "sec_name.array", body=ini_body)
wire("f_ini.i", "sec_name.index", body=ini_body)
wire("f_ini.cfg", "read_key.cfg_ref", body=ini_body)
wire("sec_name.element", "read_key.section", body=ini_body)
node("key_first", "index-array", 500, 545, "键名[0]", body=ini_body, container=ini_struct)
node("key_zero", "num-const", 440, 585, "0", {"default": 0}, body=ini_body, container=ini_struct)
wire("key_names.result", "key_first.array", body=ini_body)
wire("key_zero.result", "key_first.index", body=ini_body)
wire("key_first.element", "read_key.key", body=ini_body)
wire("read_key.value", "mk_row.element-0", body=ini_body)
wire("mk_row.result", "f_ini.kv", body=ini_body)
# 输出侧：全局写 + 计数
gvar("gv_cfg", "配置_系统信息", 1380, 430, write=True)
lay["gv_cfg"] = {"x": 1380, "y": 430, "label": {"text": "配置_系统信息", "visible": True}}
wire("f_ini.kv", "gv_cfg.value")
node("cfg_count", "array-size", 1380, 560, "IniKeyCount")
node("cfg_first", "index-array", 1500, 560, "行数")
node("cfg_zero", "num-const", 1460, 610, "0", {"default": 0})
node("ini_count", "indicator", 1620, 560, "IniKeyCount")
wire("f_ini.kv", "cfg_count.array")
wire("cfg_count.size", "cfg_first.array")
wire("cfg_zero.result", "cfg_first.index")
wire("cfg_first.element", "ini_count.value")

# ---------------------------------------------------------------- section 3: DB loop
# 循环框 x=300..1240，y=790..1070；输出侧 x=1380 / 1520。
label("lb3", "3. 读 产品测控数据库.accdb：28 张表 → 写 表_*", 30, 756)
tables = ["00 信号总表", "01_用户管理", "01 软件配置表", "01 控件曲线配置表", "01 控件数值配置表", "01 系统校准配置", "04 软件信息查询总表", "… 其余 21 张"]
node("table_arr", "arr-const", 60, 820, "表名[28]", {"type": {"array": "string"}, "default": tables})
node("n_tables", "array-size", 200, 820, "表数")
wire("table_arr.result", "n_tables.array")
wire("table_arr.result", "f_db.tables")
wire("n_tables.size", "f_db.N")
subvi("open_db", 200, 900, "Open Connection.ovi")
wire("db_path.result", "open_db.db_path")
wire("open_db.conn", "f_db.conn")

db_body = {"nodes": [], "wires": []}
db_struct = {
    "name": "f_db", "kind": "for-loop",
    "tunnels": [
        {"name": "tables", "type": {"array": "string"}, "dir": "in"},
        {"name": "conn", "type": "string", "dir": "in"},
        {"name": "tbl", "type": {"array": "string"}, "dir": "out", "indexed": True},
    ],
    "body": db_body,
}
diagram["structures"].append(db_struct)
lay["f_db"] = {"x": 300, "y": 790, "w": 940, "h": 280, "label": {"text": "For Loop · 表"}}
lay["f_db.tables"] = {"x": 320, "y": 850, "label": {"text": "表名", "visible": True}}
lay["f_db.conn"] = {"x": 320, "y": 960, "label": {"text": "conn", "visible": True}}
lay["f_db.tbl"] = {"x": 1180, "y": 850, "label": {"text": "表数据", "visible": True}}
# 循环体内：表名(x=380) → Access Read ALL(x=620) → Spreadsheet To Array(x=880)
node("tbl_name", "index-array", 380, 850, "表名", body=db_body, container=db_struct, visible=False)
subvi("access", 620, 850, "Access Read ALL.ovi", body=db_body, container=db_struct)
node("to_array", "spreadsheet-string-to-array", 880, 850, "Spreadsheet String To Array", body=db_body, container=db_struct)
wire("f_db.tables", "tbl_name.array", body=db_body)
wire("f_db.i", "tbl_name.index", body=db_body)
wire("tbl_name.element", "access.tbl", body=db_body)
wire("f_db.conn", "access.conn", body=db_body)
wire("access.data", "to_array.spreadsheet-string", body=db_body)
wire("to_array.array", "f_db.tbl", body=db_body)
# 输出侧：全局写 + 计数
gvar("gv_table", "表_00 信号总表", 1380, 850, write=True)
lay["gv_table"] = {"x": 1380, "y": 850, "label": {"text": "表_00 信号总表", "visible": True}}
wire("f_db.tbl", "gv_table.value")
node("tbl_count", "array-size", 1380, 980, "TableCount")
node("tbl_first", "index-array", 1500, 980, "行数")
node("tbl_zero", "num-const", 1460, 1030, "0", {"default": 0})
node("table_count", "indicator", 1620, 980, "TableCount")
wire("f_db.tbl", "tbl_count.array")
wire("tbl_count.size", "tbl_first.array")
wire("tbl_zero.result", "tbl_first.index")
wire("tbl_first.element", "table_count.value")

# ---------------------------------------------------------------- section 4
# 两行排列，常量 → 全局变量/指示器，水平间距 180，垂直间距 60。
label("lb4", "4. 写默认状态 → 状态_*", 30, 1136)
node("t_mode", "bool-const", 80, 1200, "True", {"default": True})
gvar("gv_rt", "状态_实时模式", 300, 1200)
node("f_save", "bool-const", 80, 1270, "False", {"default": False})
gvar("gv_save2", "状态_存盘", 300, 1270)
node("empty_user", "str-const", 560, 1200, "空用户名", {"default": ""})
gvar("gv_user", "状态_当前用户", 780, 1200)
node("ready_const", "bool-const", 1080, 1200, "True", {"default": True})
node("ready", "bool-indicator", 1300, 1200, "Ready")
wire("t_mode.result", "gv_rt.value")
wire("f_save.result", "gv_save2.value")
wire("empty_user.result", "gv_user.value")
wire("ready_const.result", "ready.value")

# 演示图中子 VI 的连线暂不画（动态端子未在本 .ovi 中定义连接器），保留节点外形即可。
bad_nodes = {"open_cfg", "app_dir", "read_key", "access", "to_array", "open_db"} if os.environ.get("FILTER_SUBVI_WIRES") == "1" else set()
def clean_wires(scope):
    scope["wires"] = [w for w in scope.get("wires", [])
                      if w["from"].split(".")[0] not in bad_nodes and w["to"].split(".")[0] not in bad_nodes]
clean_wires(diagram)
for st in diagram["structures"]:
    clean_wires(st["body"])
for k in list(ovi["layout"]["wires"]):
    if k.split(".")[0] in bad_nodes:
        del ovi["layout"]["wires"][k]

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8") as f:
    json.dump(ovi, f, ensure_ascii=False, indent=1)
print("wrote", OUT, "nodes", len(diagram["nodes"]), "wires", len(diagram["wires"]), "structures", len(diagram["structures"]))
