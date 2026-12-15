#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_solder_subvis.py — 生成初始配置读取用到的占位子 VI（有名字 + 连接器，内部逻辑可空）。

按用户要求：读 INI 用 LabVIEW 专门模块（Open Config Data / Read Key），
读 Access 用之前的语法（Open Connection / Access Read ALL），不再用一堆 DLL。
这些子 VI 在 Solder 里就是有名字、有端子的 .ovi；内部逻辑先留空（占位），
后续可在真实 LabVIEW 里补上实际实现。

每个子 VI：
  - connector：inputs/outputs（cell 用 4-2-2-4 的数字 pattern 4815）
  - front-panel：控件/指示器，name = 主 VI 连线所用的端子名
  - block-diagram：控件与指示器节点同名（空的占位，无内部逻辑）
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUTDIR = os.path.join(os.path.dirname(ROOT), "Solder工程", "子VI")

# name(文件名) -> (title, 描述, [(端子名, 方向in/out, 类型, 默认), ...])
SUBVIS = {
    "Open Config Data.ovi": (
        "Open Config Data",
        "打开配置 INI 文件，返回配置引用。对应 LabVIEW 配置模块 Open Config Data.vi。",
        [("ini_path", "in", "path", {"kind": 0, "components": []}),
         ("cfg_ref", "out", "string", "")],
    ),
    "Application Directory.ovi": (
        "Application Directory",
        "返回应用程序所在目录（路径）。对应 LabVIEW Application Directory.vi。",
        [("dir", "out", "path", {"kind": 0, "components": []})],
    ),
    "Read Key.ovi": (
        "Read Key",
        "从配置引用读取指定分区的键，返回键值。对应 LabVIEW 配置模块 Read Key.vi。",
        [("cfg_ref", "in", "string", ""),
         ("section", "in", "string", ""),
         ("key", "in", "string", ""),
         ("value", "out", "string", "")],
    ),
    "Open Connection.ovi": (
        "Open Connection",
        "打开产品测控数据库 (.accdb) 连接。对应旧工程的 Open Connection.vi。",
        [("db_path", "in", "path", {"kind": 0, "components": []}),
         ("conn", "out", "string", "")],
    ),
    "Access Read ALL.ovi": (
        "Access Read ALL",
        "读取指定表的全部数据（TSV 文本）。对应旧工程的 Access Read ALL.vi。",
        [("conn", "in", "string", ""),
         ("tbl", "in", "string", ""),
         ("data", "out", "string", "")],
    ),
}

# 4-2-2-4 的 cell：输入 0..3 左列自上而下，输出 8..11 右列自上而下
def make_subvi(title, desc, terminals):
    ins = [t for t in terminals if t[1] == "in"]
    outs = [t for t in terminals if t[1] == "out"]
    connector = {
        "pattern": 4815,
        "inputs": [{"name": t[0], "cell": i} for i, t in enumerate(ins)],
        "outputs": [{"name": t[0], "cell": 8 + i} for i, t in enumerate(outs)],
    }
    front = []
    nodes = []
    lay_panel = {}
    lay_diag = {}
    for i, (name, direction, typ, default) in enumerate(terminals):
        role = "control" if direction == "in" else "indicator"
        item = {"name": name, "role": role, "type": typ, "default": default}
        front.append(item)
        # 节点类型必须匹配方向：输出端子用 *-indicator，否则连接器找不到对应节点
        base = "path" if typ == "path" else "str" if typ == "string" else ""
        if direction == "in":
            block_type = base + "-control" if base else "control"
        else:
            block_type = base + "-indicator" if base else "indicator"
        nodes.append({"name": name, "type": block_type})
        lay_panel[name] = {"x": 30, "y": 30 + i * 50, "label": {"text": name, "visible": True}}
        lay_diag[name] = {"x": 60, "y": 40 + i * 50, "label": {"text": name, "visible": True}}
    return {
        "solder": 14,
        "meta": {"title": title, "description": desc},
        "connector": connector,
        "front-panel": front,
        "block-diagram": {"nodes": nodes, "wires": [], "structures": []},
        "layout": {
            "panel": lay_panel,
            "diagram": lay_diag,
            "wires": {},
            "windows": {
                "front-panel": {"x": 0, "y": 0, "width": 520, "height": 40 + len(terminals) * 50},
                "block-diagram": {"x": 0, "y": 0, "width": 520, "height": 40 + len(terminals) * 50},
            },
        },
    }

os.makedirs(OUTDIR, exist_ok=True)
for fname, (title, desc, terminals) in SUBVIS.items():
    ovi = make_subvi(title, desc, terminals)
    with open(os.path.join(OUTDIR, fname), "w", encoding="utf-8") as f:
        json.dump(ovi, f, ensure_ascii=False, indent=1)
    print("wrote", fname)
