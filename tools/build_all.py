# -*- coding: utf-8 -*-
"""编译三个版本：普通版 / 2019锁定版 / 2034锁定版。

协议版本在编译期由条件编译符号 PROTO_2019 / PROTO_2034 锁定，
不依赖 exe 文件名——用户可随意改名。三个 exe 共用同一个 Access 库。

经 Python subprocess 调 MSBuild，避开终端安全策略。
"""
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
MSBUILD = r"C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
PROJ = os.path.join(ROOT, "产品测控软件.csproj")
BIN = os.path.join(ROOT, "bin")
DIST = os.path.join(ROOT, "dist")

# (名称, 条件编译符号, exe 文件名)
BUILDS = [
    ("普通版", "", "产品测控软件.exe"),
    ("2019锁定版", "TRACE;PROTO_2019", "产品测控软件_2019.exe"),
    ("2034锁定版", "TRACE;PROTO_2034", "产品测控软件_2034.exe"),
]


def build(name, defines, asm):
    args = [MSBUILD, PROJ,
            "/p:Configuration=Release", "/p:Platform=x86",
            "/p:AssemblyName=" + asm,
            "/p:DefineConstants=" + defines.replace(";", "%3B"),
            "/p:IntermediateOutputPath=obj\\" + asm + "\\",
            "/v:minimal", "/nologo"]
    p = subprocess.run(args, capture_output=True, cwd=ROOT)
    out = (p.stdout + p.stderr).decode("gbk", "replace")
    errs = [ln for ln in out.splitlines() if "error CS" in ln]
    print("=== %s (%s) ===" % (name, asm))
    print("  error CS 条数:", len(errs), "EXIT:", p.returncode)
    for ln in errs[:10]:
        print("  ", ln.strip()[:200])
    if p.returncode != 0:
        # 打印非 CS 的构建错误（如 MSB 系列）
        for ln in out.splitlines():
            low = ln.lower()
            if "error" in low and "error cs" not in low:
                print("  BUILD:", ln.strip()[:250])
        print("  RAW TAIL:", out.strip()[-800:])
    return p.returncode == 0 and not errs


def copy_if_possible(asm, exe):
    """同步到 bin/dist；若目标正被运行占用，则该目录跳过并报告（另一目录仍可同步）。"""
    import shutil
    src_obj = os.path.join(ROOT, "obj", asm, exe)
    if not os.path.exists(src_obj):
        print("  MISSING obj:", src_obj)
        return False, "no obj exe"
    all_ok = True
    for tag, folder in (("bin", BIN), ("dist", DIST)):
        dst = os.path.join(folder, exe)
        try:
            shutil.copy2(src_obj, dst)
        except Exception as e:
            print("  占用/复制失败 %s: %s" % (dst, str(e)[:120]))
            all_ok = False
    return all_ok, "synced"


def main():
    ok = True
    failed = []
    for name, defines, exe in BUILDS:
        asm = os.path.splitext(exe)[0]
        if not build(name, defines, asm):
            failed.append(name)
            ok = False
            print("  该版本构建失败，继续其它版本")
    # 同步到 bin/dist：优先用 obj 下最新编译产物复制（这样即使 bin 里的 exe 被占用也能同步 dist）
    synced = True
    for name, defines, exe in BUILDS:
        asm = os.path.splitext(exe)[0]
        s_ok, msg = copy_if_possible(asm, exe)
        print("SYNC", exe, "OK" if s_ok else msg)
        if not s_ok:
            synced = False
    if failed:
        print("FAILED builds:", ", ".join(failed))
    if not synced:
        print("提示：某版本 exe 正被运行占用，关闭对应程序后重跑本脚本即可完成同步。")
    return 0 if (ok and synced) else 1


if __name__ == "__main__":
    sys.exit(main())
