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
        "block-diagram": {"x": 0, "y": 0, "width": 1760, "height": 980},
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
label("lb1", "1. 路径与目录：Application Directory / Build Path → 写 路径_*", 30, 22)
node("ini_path", "path-control", 60, 70, "IniPath")
node("db_path", "path-control", 60, 130, "DBPath")
node("cfg_name", "str-const", 230, 120, "System Config.ini", {"default": "System Config.ini"}, visible=True)
node("build_ini", "build-path", 250, 70, "Build Path")
clfn("open_cfg", 400, 70, "appcfg_open (DLL)", "AppCacheDll.dll", "appcfg_open", ["ini_path", "cfg_ref"])
clfn("app_dir", 150, 205, "appcfg_app_dir", "AppCacheDll.dll", "appcfg_app_dir", ["dir"])
gvar("gv_prog", "路径_程序目录", 560, 50)
gvar("gv_log", "路径_日志目录", 560, 95)
gvar("gv_save", "路径_存盘", 560, 140)
gvar("gv_shot", "路径_截图", 560, 185)
gvar("gv_db", "路径_数据库", 560, 230)
wire("ini_path.result", "build_ini.base-path", bends=[220])
wire("cfg_name.result", "build_ini.name", bends=[220])
node("ini_path_str", "path-to-string", 330, 70, "Path To String")
wire("build_ini.appended-path", "ini_path_str.path", bends=[330])
wire("ini_path_str.string", "open_cfg.arg-0-in", bends=[380])
# open_cfg 的 cfg_ref 输出同时作为 INI 循环的 cfg 隧道输入（外部源）
wire("open_cfg.arg-1-out", "f_ini.cfg", bends=[400])
wire("db_path.result", "gv_db.value", bends=[540])
wire("app_dir.arg-0-out", "gv_prog.value", bends=[540])
# 其余路径类全局变量用同一目录值填充，避免 "not connected" 提示
wire("app_dir.arg-0-out", "gv_log.value", bends=[560])
wire("app_dir.arg-0-out", "gv_save.value", bends=[580])
wire("app_dir.arg-0-out", "gv_shot.value", bends=[600])

# ---------------------------------------------------------------- section 2: INI loop
label("lb2", "2. 读 System Config.ini：7 分区 / 39 键 → 写 配置_*", 30, 290)
sections = ["系统信息", "The PC", "产品运转测控PC", "The PXI", "曲线配置信息", "进气加热", "All Signal Debug"]
node("section_arr", "arr-const", 60, 350, "分区名[7]", {"type": {"array": "string"}, "default": sections})
node("n_sections", "array-size", 230, 350, "分区数")
wire("section_arr.result", "n_sections.array", bends=[220])
wire("section_arr.result", "f_ini.sections", bends=[250])
wire("n_sections.size", "f_ini.N", bends=[270])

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
lay["f_ini"] = {"x": 300, "y": 320, "w": 760, "h": 220, "label": {"text": "For Loop · 分区"}}
lay["f_ini.sections"] = {"x": 300, "y": 380, "label": {"text": "分区", "visible": True}}
lay["f_ini.cfg"] = {"x": 300, "y": 430, "label": {"text": "cfg ref", "visible": True}}
lay["f_ini.kv"] = {"x": 1060, "y": 380, "label": {"text": "[键,值]", "visible": True}}
node("sec_name", "index-array", 340, 380, "分区名", body=ini_body, container=ini_struct, visible=False)
clfn("read_key", 500, 360, "appcfg_get (DLL)", "AppCacheDll.dll", "appcfg_get", ["cfg_ref", "section", "key", "value"], body=ini_body, container=ini_struct)
node("key_names", "arr-const", 340, 455, "键名常量[39]",
     {"type": {"array": "string"}, "default": ["更新日期", "宿主机IP", "System Tag", "…"]},
     body=ini_body, container=ini_struct)
node("mk_row", "build-array", 720, 370, "Build Array [键,值]", {"config": {"inputs": 2}} if False else {"inputs": 2},
     body=ini_body, container=ini_struct, visible=False)
gvar("gv_cfg", "配置_系统信息", 1120, 380, write=True)
lay["gv_cfg"] = {"x": 1120, "y": 380, "label": {"text": "配置_系统信息", "visible": True}}
wire("f_ini.sections", "sec_name.array", body=ini_body)
wire("f_ini.i", "sec_name.index", body=ini_body)
wire("f_ini.cfg", "read_key.arg-0-in", body=ini_body)
wire("sec_name.element", "read_key.arg-1-in", body=ini_body)
node("key_first", "index-array", 420, 470, "键名[0]", body=ini_body, container=ini_struct)
node("key_zero", "num-const", 380, 500, "0", {"default": 0}, body=ini_body, container=ini_struct)
wire("key_names.result", "key_first.array", body=ini_body)
wire("key_zero.result", "key_first.index", body=ini_body)
wire("key_first.element", "read_key.arg-2-in", body=ini_body)
wire("read_key.arg-3-out", "mk_row.element-0", body=ini_body)
wire("mk_row.result", "f_ini.kv", body=ini_body)
wire("f_ini.kv", "gv_cfg.value", bends=[1180])

node("cfg_count", "array-size", 1120, 350, "IniKeyCount")
node("cfg_first", "index-array", 1210, 350, "行数")
node("cfg_zero", "num-const", 1180, 400, "0", {"default": 0})
node("ini_count", "indicator", 1300, 350, "IniKeyCount")
wire("f_ini.kv", "cfg_count.array", bends=[1180])
wire("cfg_count.size", "cfg_first.array", bends=[1220])
wire("cfg_zero.result", "cfg_first.index", bends=[1200])
wire("cfg_first.element", "ini_count.value", bends=[1280])

# ---------------------------------------------------------------- section 3: DB loop
label("lb3", "3. 读 产品测控数据库.accdb：28 张表 → 写 表_*", 30, 580)
tables = ["00 信号总表", "01_用户管理", "01 软件配置表", "01 控件曲线配置表", "01 控件数值配置表", "01 系统校准配置", "04 软件信息查询总表", "… 其余 21 张"]
node("table_arr", "arr-const", 60, 640, "表名[28]", {"type": {"array": "string"}, "default": tables})
node("n_tables", "array-size", 230, 640, "表数")
wire("table_arr.result", "n_tables.array", bends=[220])
wire("table_arr.result", "f_db.tables", bends=[250])
wire("n_tables.size", "f_db.N", bends=[270])
clfn("open_db", 400, 640, "db_open (DLL)", "AppCacheDll.dll", "db_open", ["db_path", "conn"])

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
lay["f_db"] = {"x": 300, "y": 610, "w": 760, "h": 220, "label": {"text": "For Loop · 表"}}
lay["f_db.tables"] = {"x": 300, "y": 670, "label": {"text": "表名", "visible": True}}
lay["f_db.conn"] = {"x": 300, "y": 720, "label": {"text": "conn", "visible": True}}
lay["f_db.tbl"] = {"x": 1060, "y": 670, "label": {"text": "表数据", "visible": True}}
node("tbl_name", "index-array", 340, 670, "表名", body=db_body, container=db_struct, visible=False)
clfn("access", 500, 650, "db_read_table (DLL)", "AppCacheDll.dll", "db_read_table", ["conn", "tbl", "data"], body=db_body, container=db_struct)
node("to_array", "spreadsheet-string-to-array", 720, 650, "Spreadsheet String To Array", body=db_body, container=db_struct)
gvar("gv_table", "表_00 信号总表", 1120, 670, write=True)
lay["gv_table"] = {"x": 1120, "y": 670, "label": {"text": "表_00 信号总表", "visible": True}}
wire("f_db.tables", "tbl_name.array", body=db_body)
wire("f_db.i", "tbl_name.index", body=db_body)
wire("tbl_name.element", "access.arg-1-in", body=db_body)
wire("f_db.conn", "access.arg-0-in", body=db_body)
wire("access.arg-2-out", "to_array.spreadsheet-string", body=db_body)
wire("to_array.array", "f_db.tbl", body=db_body)
wire("f_db.tbl", "gv_table.value", bends=[1180])
node("db_path_str", "path-to-string", 340, 640, "Path To String")
wire("db_path.result", "db_path_str.path", bends=[340])
wire("db_path_str.string", "open_db.arg-0-in", bends=[380])
wire("open_db.arg-1-out", "f_db.conn", bends=[280])

node("tbl_count", "array-size", 1120, 640, "TableCount")
node("tbl_first", "index-array", 1210, 640, "行数")
node("tbl_zero", "num-const", 1180, 690, "0", {"default": 0})
node("table_count", "indicator", 1300, 640, "TableCount")
wire("f_db.tbl", "tbl_count.array", bends=[1180])
wire("tbl_count.size", "tbl_first.array", bends=[1220])
wire("tbl_zero.result", "tbl_first.index", bends=[1200])
wire("tbl_first.element", "table_count.value", bends=[1280])

# ---------------------------------------------------------------- section 4
label("lb4", "4. 写默认状态 → 状态_*", 30, 880)
node("t_mode", "bool-const", 60, 930, "True", {"default": True})
gvar("gv_rt", "状态_实时模式", 260, 920)
node("f_save", "bool-const", 60, 980, "False", {"default": False})
gvar("gv_save2", "状态_存盘", 260, 970)
node("empty_user", "str-const", 500, 920, "空用户名", {"default": ""})
gvar("gv_user", "状态_当前用户", 740, 920)
node("ready_const", "bool-const", 1000, 920, "True", {"default": True})
node("ready", "bool-indicator", 1300, 920, "Ready")
wire("t_mode.result", "gv_rt.value", bends=[240])
wire("f_save.result", "gv_save2.value", bends=[240])
wire("empty_user.result", "gv_user.value", bends=[720])
wire("ready_const.result", "ready.value", bends=[1280])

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
