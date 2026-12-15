#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
lvblocks.py — CLI for LVBlockStudio (LabVIEW-style block diagram drawing engine).

Render an AI-authored scene JSON to PNG or SVG without opening a browser window.
Reserved interface for future AI / scripts:

  python lvblocks.py scene.json out.png [--scale 2]
  python lvblocks.py scene.json out.svg
  python lvblocks.py --print-examples

How it works:
  PNG: injects window.__LV_SCENE__ / __LV_EXPORT__ into lvblockstudio.html, opens
       it with Edge/Chrome headless at scene.width x scene.height, screenshots it
       (--force-device-scale-factor=scale) -> pixel-exact render of the engine.
  SVG: runs the engine in headless Edge, calls window.LVBlocks.exportSVG() and
       extracts the <svg> markup.

Scene schema and JS API: see ../README_API.md
"""
import argparse, base64, html, json, os, re, shutil, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_APP = os.path.abspath(os.path.join(HERE, "..", "lvblockstudio.html"))

BROWSER_CANDIDATES = [
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
    shutil.which("msedge"), shutil.which("chromium"), shutil.which("google-chrome"),
]

def find_browser(explicit=None):
    if explicit:
        if os.path.exists(explicit): return explicit
        sys.exit("browser not found: " + explicit)
    for p in BROWSER_CANDIDATES:
        if p and os.path.exists(p):
            return p
    sys.exit("Edge/Chrome not found; pass --browser <path>")

def load_scene(path):
    with open(path, "r", encoding="utf-8-sig") as f:
        sc = json.load(f)
    sc.setdefault("version", "1.0")
    sc.setdefault("width", 1000)
    sc.setdefault("height", 620)
    sc.setdefault("items", [])
    sc.setdefault("wires", [])
    return sc

def inject_scene(app_html, scene, export=True, extra_script=""):
    payload = json.dumps(scene, ensure_ascii=False)
    tag = '<script>window.__LV_SCENE__=' + payload + ';' + ('window.__LV_EXPORT__=true;' if export else '') + '</script>'
    out = app_html.replace("<body>", "<body>" + tag, 1)
    if extra_script:
        out = out.replace("</body>", extra_script + "</body>", 1)
    return out

def run(cmd, timeout=120):
    return subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=timeout)

def render_png(scene_path, out_png, scale=2.0, browser=None, app=None):
    app = app or DEFAULT_APP
    browser = find_browser(browser)
    sc = load_scene(scene_path)
    W, H = int(sc.get("width", 1000)), int(sc.get("height", 620))
    html_text = inject_scene(open(app, encoding="utf-8").read(), sc, export=True)
    tmpdir = tempfile.mkdtemp(prefix="lvblocks_")
    try:
        tmp_html = os.path.join(tmpdir, "scene.html")
        open(tmp_html, "w", encoding="utf-8").write(html_text)
        out_png = os.path.abspath(out_png)
        os.makedirs(os.path.dirname(out_png), exist_ok=True)
        if os.path.exists(out_png):
            os.remove(out_png)
        cmd = [browser, "--headless=new", "--disable-gpu", "--hide-scrollbars",
               "--no-first-run", "--disable-extensions",
               ("--force-device-scale-factor=%s" % scale), "--window-size=%d,%d" % (W, H),
               "--virtual-time-budget=1800",
               "--screenshot=" + out_png, "file:///" + tmp_html.replace("\\", "/")]
        r = run(cmd, timeout=120)
        if not os.path.exists(out_png):
            sys.stderr.write(r.stderr.decode("utf-8", "replace")[-1200:] + "\n")
            sys.exit("render failed: " + out_png)
        return out_png
    finally:
        shutil.rmtree(tmpdir, ignore_errors=True)

def render_svg(scene_path, out_svg, browser=None, app=None):
    app = app or DEFAULT_APP
    browser = find_browser(browser)
    sc = load_scene(scene_path)
    extra = ("<script>setTimeout(function(){try{var s=window.LVBlocks.exportSVG();"
             "var pre=document.createElement('pre');pre.id='svgout';pre.textContent=s;"
             "document.body.innerHTML='';document.body.appendChild(pre);}catch(e){"
             "document.body.innerHTML='<pre id=\"svgout\">ERROR '+e+'</pre>';}},350);</script>")
    html_text = inject_scene(open(app, encoding="utf-8").read(), sc, export=False, extra_script=extra)
    tmpdir = tempfile.mkdtemp(prefix="lvblocks_")
    try:
        tmp_html = os.path.join(tmpdir, "scene.html")
        open(tmp_html, "w", encoding="utf-8").write(html_text)
        cmd = [browser, "--headless=new", "--disable-gpu", "--no-first-run", "--disable-extensions",
               "--virtual-time-budget=2500", "--dump-dom", "file:///" + tmp_html.replace("\\", "/")]
        r = run(cmd, timeout=120)
        dom = r.stdout.decode("utf-8", "replace")
        m = re.search(r'<pre id="svgout">(.*?)</pre>', dom, re.S)
        if not m:
            sys.stderr.write("could not extract svg\n")
            sys.exit(1)
        svg = html.unescape(m.group(1))
        if svg.startswith("ERROR"):
            sys.exit(svg)
        out_svg = os.path.abspath(out_svg)
        os.makedirs(os.path.dirname(out_svg), exist_ok=True)
        open(out_svg, "w", encoding="utf-8").write(svg)
        return out_svg
    finally:
        shutil.rmtree(tmpdir, ignore_errors=True)

def main():
    ap = argparse.ArgumentParser(description="LVBlockStudio CLI — render scene JSON to PNG/SVG")
    ap.add_argument("scene", nargs="?", help="scene JSON path")
    ap.add_argument("output", nargs="?", help="output .png or .svg")
    ap.add_argument("--scale", type=float, default=2.0, help="PNG scale (default 2)")
    ap.add_argument("--browser", default=None, help="path to msedge/chrome")
    ap.add_argument("--app", default=None, help="path to lvblockstudio.html")
    ap.add_argument("--print-examples", action="store_true", help="list example scenes")
    a = ap.parse_args()
    if a.print_examples:
        d = os.path.join(HERE, "..", "examples")
        for f in sorted(os.listdir(d)):
            if f.endswith(".json"): print(os.path.join(d, f))
        return
    if not a.scene or not a.output:
        ap.print_help(); return
    out = a.output.lower()
    if out.endswith(".svg"):
        p = render_svg(a.scene, a.output, a.browser, a.app)
    else:
        p = render_png(a.scene, a.output, a.scale, a.browser, a.app)
    print("wrote", p)

if __name__ == "__main__":
    main()
