#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
extract_skins.py — 从 LabVIEW 2018 原生渲染的框图 PNG 中提取结构外框，
生成 LVBlockStudio 使用的「真实皮肤」（sequence / case / event / for / while / timed）。

原始图片来自 LabVIEW 自带 Print.VI To HTML 的渲染结果，放在 assets/source/。
运行：python tools/extract_skins.py
输出：assets/skins/*.png，并把 base64 data URI 写入 lvblockstudio.html 的 SKINS 常量。
"""
import os, base64
from PIL import Image, ImageOps

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "assets", "source")
OUT = os.path.join(ROOT, "assets", "skins")
APP = os.path.join(ROOT, "lvblockstudio.html")
os.makedirs(OUT, exist_ok=True)


def open_src(name):
    p = os.path.join(SRC, name)
    if not os.path.exists(p):
        raise FileNotFoundError(p)
    return Image.open(p).convert("RGB")


def frame_skin(top_box, left_box, W=240, H=140, bw=10, corner_box=None, corner_pos=(2, 2), corner_scale=1.0):
    """用真实 LabVIEW 渲染的上边框/左边框拼接出结构皮肤（内部留白）。"""
    top = open_src(top_box[0]).crop(top_box[1:])
    left = open_src(left_box[0]).crop(left_box[1:])
    skin = Image.new("RGB", (W, H), (255, 255, 255))
    top_r = top.resize((W, bw), Image.LANCZOS)
    left_r = left.resize((bw, H), Image.LANCZOS)
    skin.paste(top_r, (0, 0))
    skin.paste(top_r.rotate(180), (0, H - bw))
    skin.paste(left_r, (0, 0))
    skin.paste(ImageOps.mirror(left_r), (W - bw, 0))
    if corner_box:
        im = open_src(corner_box[0]).crop(corner_box[1:])
        if corner_scale != 1.0:
            im = im.resize((max(1, int(im.width * corner_scale)), max(1, int(im.height * corner_scale))), Image.LANCZOS)
        skin.paste(im, corner_pos)
    # 补四角，防止拼接缝隙
    skin.paste(skin.crop((0, 0, bw, bw)), (W - bw, H - bw))
    return skin


def whiten(im, keep_left=0, keep_top=0, border=14):
    """把结构内部刷白，保留真实边框与端子；timed loop 保留左上配置面板。"""
    im = im.copy()
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            inside = (border <= x < w - border and border <= y < h - border)
            if keep_left and x < keep_left and y < keep_top:
                inside = False
            if inside:
                px[x, y] = (255, 255, 255)
    return im


def save(im, name):
    p = os.path.join(OUT, name)
    im.save(p, optimize=True)
    print("skin", name, im.size, os.path.getsize(p))
    return p


def main():
    skins = {}

    # Flat Sequence：初始配置文件读取.vi 最外层胶卷边框（含左侧帧号 0）
    skins["sequence"] = frame_skin(
        ("initial_config.png", 0, 0, 1400, 16),
        ("initial_config.png", 0, 0, 16, 405),
        W=240, H=140, bw=9,
        corner_box=("initial_config.png", 118, 0, 172, 34), corner_pos=(4, 3), corner_scale=0.9,
    )

    # Case：初始配置文件读取.vi 内部的链状边框（选择器文字由软件 SVG 绘制）
    skins["case"] = frame_skin(
        ("initial_config.png", 700, 34, 1030, 48),
        ("initial_config.png", 700, 34, 713, 196),
        W=240, H=140, bw=12,
    )

    # Event：主界面试验台.vi 的 Event Structure 米黄胶卷边框
    skins["event"] = frame_skin(
        ("main_shell.png", 1446, 103, 2691, 120),
        ("main_shell.png", 1446, 103, 1462, 640),
        W=240, H=140, bw=12,
    )

    # While Loop：真实 Pascal 模板 While 循环（含 i / 停止端子 / 隧道）
    wl = open_src("while_template.png").crop((216, 0, 424, 88))
    skins["while"] = whiten(wl, border=16)

    # For Loop：真实 For 循环（含 N / i 端子）
    fl = open_src("for_template.png").crop((210, 0, 454, 88))
    skins["for"] = whiten(fl, border=16)

    # Timed Loop：主界面里带计时配置面板的真实 Timed Loop（保留左上配置区）
    tl = open_src("main_shell.png").crop((1330, 660, 1930, 910))
    skins["timed"] = whiten(tl, keep_left=130, keep_top=110, border=12)

    for k, im in skins.items():
        save(im, k + ".png")

    # ---- embed into lvblockstudio.html ----
    pairs = []
    for k in ("sequence", "case", "event", "while", "for", "timed"):
        p = os.path.join(OUT, k + ".png")
        uri = "data:image/png;base64," + base64.b64encode(open(p, "rb").read()).decode("ascii")
        pairs.append('%s:"%s"' % (k, uri))
    meta = {
        "sequence": (240, 140, 9), "case": (240, 140, 12), "event": (240, 140, 12),
        "while": (208, 88, 16), "for": (244, 88, 16), "timed": (600, 250, 12),
    }
    meta_txt = ",".join('%s:[%d,%d,%d]' % (k, *meta[k]) for k in ("sequence", "case", "event", "while", "for", "timed"))
    block = "const SKINS = {%s};\nconst SKIN_META = {%s};\n" % (",".join(pairs), meta_txt)
    s = open(APP, encoding="utf-8").read()
    marker_start = "/* __SKINS_BEGIN__ */"
    marker_end = "/* __SKINS_END__ */"
    if marker_start in s and marker_end in s:
        i = s.index(marker_start) + len(marker_start)
        j = s.index(marker_end)
        s = s[:i] + "\n" + block + s[j:]
    else:
        s = s.replace('const NODE_PORTS={', marker_start + "\n" + block + marker_end + "\nconst NODE_PORTS={", 1)
    open(APP, "w", encoding="utf-8").write(s)
    print("embedded skins into", APP, "html size", len(s))


if __name__ == "__main__":
    main()
