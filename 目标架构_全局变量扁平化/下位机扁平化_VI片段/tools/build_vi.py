"""从 AIXML 构建下位机扁平化 VI（LabVIEW 2018 32-bit）。"""
import os, shutil, subprocess, sys, tempfile
from pathlib import Path

BASE = Path(__file__).resolve().parents[1]
SRC = BASE / "aixml"
LV_ROOT = Path(os.environ.get("LABVIEW2018_ROOT", r"C:\Program Files (x86)\National Instruments\LabVIEW 2018"))
COMPOSER = Path(os.environ.get("AIXML2VI", r"C:\Users\heiyashi\labview-mcp\bin\scripts\aixml-pylabview\aixml2vi.py"))
PYTHON = Path(os.environ.get("PYLVIEW_PYTHON", r"C:\Users\heiyashi\labview-mcp\bin\pylabview\python.exe"))

BUILD = [n for n in (sys.argv[1:] or ["数据转换"]) ]

def main():
    env = os.environ.copy()
    env["AIXML2VI_TRY_WIRES"] = "Refnum.DataLog"
    with tempfile.TemporaryDirectory(prefix="downbuild_") as tmpname:
        tmp = Path(tmpname)
        # 把工程里已构建的 .vi 也放进临时目录，供 Call 节点解析同目录依赖（如 TCPService -> MsgProc）
        for dep in BASE.glob("*.vi"):
            shutil.copyfile(dep, tmp / dep.name)
        for name in BUILD:
            srcxml = SRC / (name + ".aixml.xml")
            if not srcxml.exists():
                print(f"missing {srcxml}", file=sys.stderr); continue
            s = tmp / (name + ".aixml.xml")
            o = tmp / (name + ".vi")
            shutil.copyfile(srcxml, s)
            p = subprocess.run([str(PYTHON), str(COMPOSER), "--labview-root", str(LV_ROOT),
                                "--lv-version", "18", str(s), str(o)],
                               env=env, capture_output=True, text=True, encoding="utf-8", errors="replace")
            print(f"[{name}] rc={p.returncode}")
            if p.stdout: print("  OUT", p.stdout[-600:])
            if p.stderr: print("  ERR", p.stderr[-600:])
            if o.exists():
                shutil.copyfile(o, BASE / (name + ".vi"))
                print(f"  -> wrote {BASE/(name+'.vi')} ({o.stat().st_size} bytes)")

if __name__ == "__main__":
    main()
