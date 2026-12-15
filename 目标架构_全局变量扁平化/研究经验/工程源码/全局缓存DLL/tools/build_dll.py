# -*- coding: utf-8 -*-
"""Build AppCacheDll.dll (x86) and its test host with Visual Studio 2010 (VC10).

Works without vcvarsall: INCLUDE / LIB / PATH are set explicitly.  Override the
tool locations with env vars VC10_ROOT / SDK_ROOT if they live elsewhere.
"""
import os
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
VC = Path(os.environ.get("VC10_ROOT", r"C:\Program Files (x86)\Microsoft Visual Studio 10.0\VC"))
SDK = Path(os.environ.get("SDK_ROOT", r"C:\Program Files (x86)\Microsoft SDKs\Windows\v7.0A"))
CL = VC / "bin" / "cl.exe"

for p, label in ((CL, "cl.exe (VC10)"), (SDK / "Include" / "sqlext.h", "Windows SDK sqlext.h")):
    if not p.exists():
        print(f"missing {label}: {p}", file=sys.stderr)
        sys.exit(2)

env = {}
for k, v in os.environ.items():
    if k.upper() in ("PATH", "INCLUDE", "LIB"):
        continue
    env[k] = v
env["PATH"] = (
    str(VC / "bin") + ";" + str(VC / "bin" / "1033") + ";" + str(VC.parent / "Common7" / "IDE") + ";"
    + str(SDK / "Bin") + ";" + str(SDK / "Bin" / "x86") + ";" + env.get("PATH", "")
)
env["INCLUDE"] = ";".join([
    str(VC / "include"),
    str(SDK / "Include"),
])
env["LIB"] = ";".join([
    str(VC / "lib"),
    str(SDK / "Lib"),
])

x86 = ROOT / "x86"
x86.mkdir(exist_ok=True)
test_dir = ROOT / "test"


def run(cmd, cwd):
    print(">", " ".join(str(c) for c in cmd), flush=True)
    p = subprocess.run([str(c) for c in cmd], cwd=str(cwd), env=env,
                       capture_output=True, text=True, encoding="mbcs", errors="replace")
    sys.stdout.write(p.stdout)
    sys.stderr.write(p.stderr)
    return p.returncode


LINK = VC / "bin" / "link.exe"

rc = run([
    CL, "/c", "/nologo", "/O2", "/Oi-", "/GS-", "/Gs65536", "/EHs-c-", "/GR-", "/Zl",
    "/Fo" + str(x86 / "AppCacheDll.obj"),
    str(ROOT / "src" / "AppCacheDll.cpp"),
], ROOT)
if rc == 0:
    rc = run([
        LINK, "/NOLOGO", "/DLL", "/NODEFAULTLIB", "/ENTRY:DllMain",
        "/DEF:" + str(ROOT / "src" / "AppCacheDll.def"),
        "/OUT:" + str(x86 / "AppCacheDll.dll"),
        "/IMPLIB:" + str(x86 / "AppCacheDll.lib"),
        str(x86 / "AppCacheDll.obj"),
        "odbc32.lib", "kernel32.lib",
    ], ROOT)
if rc != 0 or not (x86 / "AppCacheDll.dll").exists():
    print("DLL BUILD FAILED", file=sys.stderr)
    sys.exit(1)
print("built", x86 / "AppCacheDll.dll", (x86 / "AppCacheDll.dll").stat().st_size, "bytes")

if rc == 0:
    rc = run([
        CL, "/c", "/nologo", "/O2", "/Oi-", "/GS-", "/Gs65536", "/EHs-c-", "/GR-", "/Zl",
        "/Fo" + str(test_dir / "test_host.obj"),
        str(test_dir / "test_host.cpp"),
    ], ROOT)
if rc == 0:
    rc = run([
        LINK, "/NOLOGO", "/NODEFAULTLIB", "/SUBSYSTEM:CONSOLE", "/ENTRY:Entry",
        "/OUT:" + str(test_dir / "test_host.exe"),
        str(test_dir / "test_host.obj"),
        "kernel32.lib",
    ], ROOT)
if rc != 0 or not (test_dir / "test_host.exe").exists():
    print("TEST HOST BUILD FAILED", file=sys.stderr)
    sys.exit(1)
print("built", test_dir / "test_host.exe")
