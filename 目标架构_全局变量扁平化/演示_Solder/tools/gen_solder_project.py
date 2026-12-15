#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_solder_project.py — 生成一个完整、自包含的 Solder 工程 (.sdproj)。

目录结构（相对本脚本的上两级）：
  Solder工程/
    流体回路_目标架构.sdproj
    全局变量.ovi
    OVI/
      初始配置读取.ovi
      ...（后续逐个 VI 加入）

工程把每个 .ovi 作为 My Computer 下的 ovi item 列出，path 相对 .sdproj。
Solder 打开工程时会连同全局文件一起加载，避免 "Global OVI is missing" 崩溃。
"""
import json, os, shutil

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))  # LVBlockStudio
PROJ = os.path.join(os.path.dirname(ROOT), "Solder工程")            # 新建工程/Solder工程
EXAMPLES = os.path.join(ROOT, "examples")

GLOBAL_OVI = "全局变量.ovi"
# 扁平结构：所有 .ovi 与 .sdproj 同目录。
# 主 VI 里 config.global = "全局变量.ovi" 按相对路径解析，必须与它在同一目录，
# 否则 Solder 找不到全局文件 → "Global OVI is missing" → 打开崩溃。
OVIS = [
    ("初始配置读取.ovi", "初始配置读取.ovi"),
]
# 占位子 VI（有名字+连接器），放在 子VI/ 子目录
SUBVI_DIR = "子VI"
SUBVIS = [
    "Open Config Data.ovi", "Read Key.ovi", "Application Directory.ovi",
    "Open Connection.ovi", "Access Read ALL.ovi",
]

os.makedirs(PROJ, exist_ok=True)
os.makedirs(os.path.join(PROJ, SUBVI_DIR), exist_ok=True)

# 复制全局文件与主 VI 到工程目录（同级）
shutil.copyfile(os.path.join(EXAMPLES, GLOBAL_OVI), os.path.join(PROJ, GLOBAL_OVI))
for rel, _ in OVIS:
    shutil.copyfile(os.path.join(EXAMPLES, os.path.basename(rel)), os.path.join(PROJ, rel))
# 复制占位子 VI（由 gen_solder_subvis.py 生成到 子VI/）
sub_src = os.path.join(os.path.dirname(ROOT), "Solder工程", SUBVI_DIR)
for s in SUBVIS:
    src = os.path.join(sub_src, s)
    dst = os.path.join(PROJ, SUBVI_DIR, s)
    if os.path.exists(src) and os.path.normcase(os.path.abspath(src)) != os.path.normcase(os.path.abspath(dst)):
        shutil.copyfile(src, dst)

# 按官方 blankProject + addFiles 结构构造工程
def ovi_item(path, name):
    return {"name": name, "kind": "ovi", "path": path}

# 清掉旧的 OVI 子目录（若存在），避免残留造成混淆
old_sub = os.path.join(PROJ, "OVI")
if os.path.isdir(old_sub):
    shutil.rmtree(old_sub)

# My Computer 下：文件夹在前，其余按名排序，最后是 Dependencies / Build Specifications
items_ovi = [ovi_item(path, name) for path, name in OVIS]
items_ovi.append(ovi_item(GLOBAL_OVI, GLOBAL_OVI))
items_ovi.sort(key=lambda x: x["name"])
folder_subvi = {
    "name": SUBVI_DIR, "kind": "folder", "path": SUBVI_DIR,
    "items": sorted([ovi_item(SUBVI_DIR + "/" + s, s) for s in SUBVIS], key=lambda x: x["name"]),
}
top = [folder_subvi] + items_ovi
deps = {"name": "Dependencies", "kind": "dependencies"}
build = {"name": "Build Specifications", "kind": "build"}

project = {
    "solder-project": 2,
    "items": [
        {
            "name": "My Computer",
            "kind": "my-computer",
            "items": top + [deps, build],
        }
    ],
}

out = os.path.join(PROJ, "流体回路_目标架构.sdproj")
with open(out, "w", encoding="utf-8") as f:
    json.dump(project, f, ensure_ascii=False, indent=2)
print("wrote", out)
print("project dir:", PROJ)
