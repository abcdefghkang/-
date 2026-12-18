# -*- coding: utf-8 -*-
"""编译自检：用 Python subprocess 调 MSBuild，GBK 输出解码，统计 error CS。"""
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
MSBUILD = r"C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
PROJ = os.path.join(ROOT, "产品测控软件.csproj")

args = [MSBUILD, PROJ, "/p:Configuration=Release", "/p:Platform=x86",
        "/v:minimal", "/nologo"]
try:
    p = subprocess.run(args, capture_output=True, cwd=ROOT)
    out = p.stdout.decode("gbk", "replace")
    err = p.stderr.decode("gbk", "replace")
    combined = out + "\n" + err
    lines = [ln for ln in combined.splitlines() if ln.strip()]
    # 只打印含 error / warning / Build / 生成 的行，避免中文 GBK 噪音
    keep = [ln for ln in lines if any(k in ln.lower() for k in
            ("error", "warning", "build succeeded", "build failed", "生成", "错误", "警告"))]
    print("\n".join(keep[-60:]) if keep else "(无 error/warning 行)")
    err_cs = [ln for ln in lines if "error CS" in ln]
    print("=== error CS 条数:", len(err_cs), "===")
    for ln in err_cs[:30]:
        print(ln)
    print("=== EXIT CODE:", p.returncode, "===")
except Exception as e:
    print("编译调用异常:", repr(e))
    sys.exit(2)
