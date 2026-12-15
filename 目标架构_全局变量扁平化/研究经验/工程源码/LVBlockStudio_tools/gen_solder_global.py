#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_solder_global.py — 生成配套的「全局变量.ovi」(Solder kind=global)。

初始配置读取.ovi 里的 10 个 global-variable 节点通过 config.global = "全局变量.ovi"
引用本文件；这些节点的 item 名字对应本文件前面板控件的 label.text。
没有这个文件，官方 Solder 打开主 VI 时会报 "Global OVI is missing" 并可能崩溃。
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "examples", "全局变量.ovi")

# (控件 name, 显示 label = 主 VI 里 global 节点的 item, 数据类型, 默认值)
ITEMS = [
    ("path_prog",  "路径_程序目录",   "path", {"kind": 0, "components": []}),
    ("path_log",   "路径_日志目录",   "path", {"kind": 0, "components": []}),
    ("path_save",  "路径_存盘",       "path", {"kind": 0, "components": []}),
    ("path_shot",  "路径_截图",       "path", {"kind": 0, "components": []}),
    ("path_db",    "路径_数据库",     "path", {"kind": 0, "components": []}),
    ("cfg_sys",    "配置_系统信息",   {"array": "string", "dims": 2}, []),
    ("tbl_00",     "表_00 信号总表",  {"array": "number", "dims": 3}, []),
    ("st_rt",      "状态_实时模式",   "boolean", False),
    ("st_save",    "状态_存盘",       "boolean", False),
    ("st_user",    "状态_当前用户",   "string",  ""),
]

ovi = {
    "solder": 14,
    "kind": "global",
    "meta": {
        "title": "全局变量",
        "description": "目标架构的唯一全局变量容器。启动只写一次，后续各 VI 只读。"
    },
    "front-panel": [
        {"name": name, "role": "control", "type": typ, "default": default}
        for (name, label, typ, default) in ITEMS
    ],
    # 每个前面板控件在框图里必须有对应节点，reader 才会产出带 label 的 panel object，
    # 主 VI 的 global-variable 节点才能按 label.text 找到 item。
    "block-diagram": {
        "nodes": [
            {"name": name, "type": "str-control" if typ == "string" else
                           "bool-control" if typ == "boolean" else
                           "path-control" if typ == "path" else
                           "arr-control" if isinstance(typ, dict) else "control"}
            for (name, label, typ, default) in ITEMS
        ],
        "wires": [],
        "structures": [],
    },
    "layout": {
        "panel": {},
        "diagram": {},
        "windows": {
            "front-panel": {"x": 0, "y": 0, "width": 900, "height": 620},
            "block-diagram": {"x": 0, "y": 0, "width": 640, "height": 480},
        },
    },
}

for i, (name, label, typ, default) in enumerate(ITEMS):
    ovi["layout"]["panel"][name] = {
        "x": 30,
        "y": 30 + i * 58,
        "label": {"text": label, "visible": True},
    }

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8") as f:
    json.dump(ovi, f, ensure_ascii=False, indent=1)
print("wrote", OUT, "items", len(ITEMS))
