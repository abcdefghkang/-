#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_solder_init.py — 生成「初始配置读取.vi」的 Solder .ovi（演示用，不要求可运行）。

参考：流体回路控制系统新软件/初始配置文件读取.vi（Flat Sequence 4 帧）+ 目标架构。
用一个 Flat Sequence 把初始化分成 4 帧（顺序结构分块显示），帧间通过全局变量传递，
正好符合「启动时把 INI + 数据库资源一次性写入唯一全局变量」的目标架构。
输出：examples/初始配置读取.ovi
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "examples", "初始配置读取.ovi")

ovi = {
    "solder": 14,
    "meta": {
        "title": "初始配置读取",
        "description": "启动时一次读 System Config.ini 与产品测控数据库，写入全局变量。Flat Sequence 4 帧分块。演示用框图，不要求运行。",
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

# ---- Flat Sequence：4 帧，每帧一个阶段 ----
FRAME_TITLES = ["帧 0 · 路径与目录", "帧 1 · 读 INI（7 分区/39 键）", "帧 2 · 读数据库（28 表）", "帧 3 · 写默认状态"]
frames = [{"body": {"nodes": [], "wires": [], "structures": []}} for _ in range(4)]
seq = {"name": "init_seq", "kind": "flat-sequence", "frames": frames}
diagram["structures"].append(seq)
CUR = frames[0]["body"]          # 当前帧的 body，section 切换时改

def node(name, typ, x, y, label=None, config=None, body=None, container=None, visible=True, w=None, h=None):
    n = {"name": name, "type": typ}
    if config is not None:
        n["config"] = config
    target = container["body"]["nodes"] if container else (body["nodes"] if body else CUR["nodes"])
    target.append(n)
    L = {"x": x, "y": y, "label": {"text": label or "", "visible": visible}}
    if w is not None: L["w"] = w
    if h is not None: L["h"] = h
    lay[name] = L
    return n

def wire(a, b, body=None, bends=None):
    w = {"from": a, "to": b}
    (body["wires"] if body else CUR["wires"]).append(w)

def label(name, text, x, y):
    node(name, "free-label", x, y, text, visible=True)

def gvar(name, item, x, y, write=True):
    node(name, "global-variable", x, y, item,
         {"global": "全局变量.ovi", "item": item, "write": write})

def subvi(name, x, y, vi, body=None, container=None):
    return node(name, "subvi", x, y, None, {"vi": "子VI/" + vi}, body=body, container=container)

def add_structure(s):
    (CUR["structures"]).append(s)

# ---------------------------------------------------------------- front panel
pan.update({
    "ini_path": {"x": 30, "y": 30, "label": {"text": "IniPath"}},
    "db_path": {"x": 30, "y": 80, "label": {"text": "DBPath"}},
    "ready": {"x": 30, "y": 150, "label": {"text": "Ready"}},
    "ini_count": {"x": 30, "y": 200, "label": {"text": "IniKeyCount"}},
    "table_count": {"x": 30, "y": 250, "label": {"text": "TableCount"}},
    "error_out": {"x": 30, "y": 300, "label": {"text": "Error Out"}},
})

# 布局：4 帧横向并排，每帧宽 470，高 1300。节点坐标用帧内相对 + 帧原点偏移。
# 帧 k 的 x 原点 = 40 + k*490。为简化，各 section 内部坐标仍用之前的绝对值体系，
# 由 FRAME_X 统一平移到对应帧内。
FRAME_X = [40, 530, 1020, 1510]
def fx(k, x): return FRAME_X[k] + x

# ================================================================ 帧 0：路径与目录
CUR = frames[0]["body"]
label("lb1", "1. 路径与目录：Application Directory / Build Path → 写 路径_*", fx(0,10), 20)
node("ini_path", "path-control", fx(0,30), 80, "IniPath")
node("cfg_name", "str-const", fx(0,200), 140, "System Config.ini", {"default": "System Config.ini"}, visible=True)
node("build_ini", "build-path", fx(0,250), 80, "Build Path")
subvi("open_cfg", fx(0,250), 220, "Open Config Data.ovi")
subvi("app_dir", fx(0,30), 300, "Application Directory.ovi")
gvar("gv_prog", "路径_程序目录", fx(0,30), 420)
gvar("gv_log",  "路径_日志目录", fx(0,30), 474)
gvar("gv_save", "路径_存盘",     fx(0,30), 528)
gvar("gv_shot", "路径_截图",     fx(0,30), 582)
gvar("gv_db",   "路径_数据库",   fx(0,30), 636)
wire("ini_path.result", "build_ini.base-path")
wire("cfg_name.result", "build_ini.name")
wire("build_ini.appended-path", "open_cfg.ini_path")
wire("app_dir.dir", "gv_prog.value")
wire("app_dir.dir", "gv_log.value")
wire("app_dir.dir", "gv_save.value")
wire("app_dir.dir", "gv_shot.value")
wire("db_path.result", "gv_db.value")
# db_path 控件放帧0（供 gv_db 用）
node("db_path", "path-control", fx(0,200), 636, "DBPath")

# ================================================================ 帧 1：读 INI
CUR = frames[1]["body"]
label("lb2", "2. 读 System Config.ini：7 分区 / 39 键 → 写 配置_*", fx(1,10), 20)
sections = ["系统信息", "The PC", "产品运转测控PC", "The PXI", "曲线配置信息", "进气加热", "All Signal Debug"]
node("section_arr", "arr-const", fx(1,20), 80, "分区名[7]", {"type": {"array": "string"}, "default": sections})
node("n_sections", "array-size", fx(1,20), 170, "分区数")
wire("section_arr.result", "n_sections.array")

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
add_structure(ini_struct)
lay["f_ini"] = {"x": fx(1,20), "y": 250, "w": 440, "h": 470, "label": {"text": "For Loop · 分区"}}
lay["f_ini.sections"] = {"x": fx(1,30), "y": 300, "label": {"text": "分区", "visible": True}}
lay["f_ini.cfg"] = {"x": fx(1,30), "y": 400, "label": {"text": "cfg ref", "visible": True}}
lay["f_ini.kv"] = {"x": fx(1,400), "y": 300, "label": {"text": "[键,值]", "visible": True}}
node("sec_name", "index-array", fx(1,55), 300, "分区名", body=ini_body, container=ini_struct, visible=False)
subvi("read_key", fx(1,160), 300, "Read Key.ovi", body=ini_body, container=ini_struct)
node("key_names", "arr-const", fx(1,55), 390, "键名常量[39]",
     {"type": {"array": "string"}, "default": ["更新日期", "宿主机IP", "System Tag", "…"]},
     body=ini_body, container=ini_struct)
node("mk_row", "build-array", fx(1,320), 310, "Build Array [键,值]", {"inputs": 2},
     body=ini_body, container=ini_struct, visible=False)
wire("f_ini.sections", "sec_name.array", body=ini_body)
wire("f_ini.i", "sec_name.index", body=ini_body)
wire("f_ini.cfg", "read_key.cfg_ref", body=ini_body)
wire("sec_name.element", "read_key.section", body=ini_body)
node("key_first", "index-array", fx(1,180), 410, "键名[0]", body=ini_body, container=ini_struct)
node("key_zero", "num-const", fx(1,130), 450, "0", {"default": 0}, body=ini_body, container=ini_struct)
wire("key_names.result", "key_first.array", body=ini_body)
wire("key_zero.result", "key_first.index", body=ini_body)
wire("key_first.element", "read_key.key", body=ini_body)
wire("read_key.value", "mk_row.element-0", body=ini_body)
wire("mk_row.result", "f_ini.kv", body=ini_body)
# cfg 隧道外部源：帧1 内放一个 str-const 表示从帧0 的配置引用（帧间用文字说明，不跨帧连线）
node("cfg_ref_src", "str-const", fx(1,20), 210, "cfg ref（帧0 打开）", {"default": ""})
wire("cfg_ref_src.result", "f_ini.cfg")
wire("section_arr.result", "f_ini.sections")
wire("n_sections.size", "f_ini.N")
# 输出：全局 + 计数
gvar("gv_cfg", "配置_系统信息", fx(1,20), 780, write=True)
wire("f_ini.kv", "gv_cfg.value")
node("cfg_count", "array-size", fx(1,20), 860, "IniKeyCount")
node("cfg_first", "index-array", fx(1,140), 860, "行数")
node("cfg_zero", "num-const", fx(1,100), 910, "0", {"default": 0})
node("ini_count", "indicator", fx(1,260), 860, "IniKeyCount")
wire("f_ini.kv", "cfg_count.array")
wire("cfg_count.size", "cfg_first.array")
wire("cfg_zero.result", "cfg_first.index")
wire("cfg_first.element", "ini_count.value")

# ================================================================ 帧 2：读数据库
CUR = frames[2]["body"]
label("lb3", "3. 读 产品测控数据库.accdb：28 张表 → 写 表_*", fx(2,10), 20)
tables = ["00 信号总表", "01_用户管理", "01 软件配置表", "01 控件曲线配置表", "01 控件数值配置表", "01 系统校准配置", "04 软件信息查询总表", "… 其余 21 张"]
node("table_arr", "arr-const", fx(2,20), 80, "表名[28]", {"type": {"array": "string"}, "default": tables})
node("n_tables", "array-size", fx(2,20), 170, "表数")
wire("table_arr.result", "n_tables.array")
subvi("open_db", fx(2,20), 250, "Open Connection.ovi")
# 帧2 内放路径常量表示数据库路径（帧0 的 db_path 已在全局 gv_db）
node("db_path_2", "path-control", fx(2,180), 250, "DBPath")
wire("db_path_2.result", "open_db.db_path")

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
add_structure(db_struct)
lay["f_db"] = {"x": fx(2,20), "y": 320, "w": 440, "h": 400, "label": {"text": "For Loop · 表"}}
lay["f_db.tables"] = {"x": fx(2,30), "y": 370, "label": {"text": "表名", "visible": True}}
lay["f_db.conn"] = {"x": fx(2,30), "y": 470, "label": {"text": "conn", "visible": True}}
lay["f_db.tbl"] = {"x": fx(2,400), "y": 370, "label": {"text": "表数据", "visible": True}}
node("tbl_name", "index-array", fx(2,55), 370, "表名", body=db_body, container=db_struct, visible=False)
subvi("access", fx(2,160), 370, "Access Read ALL.ovi", body=db_body, container=db_struct)
node("to_array", "spreadsheet-string-to-array", fx(2,300), 370, "Spreadsheet String To Array", body=db_body, container=db_struct)
wire("f_db.tables", "tbl_name.array", body=db_body)
wire("f_db.i", "tbl_name.index", body=db_body)
wire("tbl_name.element", "access.tbl", body=db_body)
wire("f_db.conn", "access.conn", body=db_body)
wire("access.data", "to_array.spreadsheet-string", body=db_body)
wire("to_array.array", "f_db.tbl", body=db_body)
wire("table_arr.result", "f_db.tables")
wire("n_tables.size", "f_db.N")
wire("open_db.conn", "f_db.conn")
gvar("gv_table", "表_00 信号总表", fx(2,20), 780, write=True)
wire("f_db.tbl", "gv_table.value")
node("tbl_count", "array-size", fx(2,20), 860, "TableCount")
node("tbl_first", "index-array", fx(2,140), 860, "行数")
node("tbl_zero", "num-const", fx(2,100), 910, "0", {"default": 0})
node("table_count", "indicator", fx(2,260), 860, "TableCount")
wire("f_db.tbl", "tbl_count.array")
wire("tbl_count.size", "tbl_first.array")
wire("tbl_zero.result", "tbl_first.index")
wire("tbl_first.element", "table_count.value")

# ================================================================ 帧 3：写默认状态
CUR = frames[3]["body"]
label("lb4", "4. 写默认状态 → 状态_*", fx(3,10), 20)
node("t_mode", "bool-const", fx(3,40), 100, "True", {"default": True})
gvar("gv_rt", "状态_实时模式", fx(3,220), 100)
node("f_save", "bool-const", fx(3,40), 180, "False", {"default": False})
gvar("gv_save2", "状态_存盘", fx(3,220), 180)
node("empty_user", "str-const", fx(3,40), 260, "空用户名", {"default": ""})
gvar("gv_user", "状态_当前用户", fx(3,220), 260)
node("ready_const", "bool-const", fx(3,40), 340, "True", {"default": True})
node("ready", "bool-indicator", fx(3,220), 340, "Ready")
wire("t_mode.result", "gv_rt.value")
wire("f_save.result", "gv_save2.value")
wire("empty_user.result", "gv_user.value")
wire("ready_const.result", "ready.value")

# ---- Flat Sequence 布局：帧宽 470、间距 20，总宽 4*470+3*20 = 1940，高 1300 ----
lay["init_seq"] = {
    "x": 20, "y": 20, "w": 1940, "h": 1300,
    "frame-widths": [470, 470, 470, 470],
    "active-frame": 0,
    "label": {"text": "启动初始化（顺序执行）"},
}

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8") as f:
    json.dump(ovi, f, ensure_ascii=False, indent=1)
print("wrote", OUT, "frames", len(frames),
      "nodes", sum(len(fr["body"]["nodes"]) for fr in frames),
      "wires", sum(len(fr["body"]["wires"]) for fr in frames))
