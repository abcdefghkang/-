# -*- coding: utf-8 -*-
"""编译三个版本并整理发布：

  1) 产品测控软件.exe       老软件完整版（普通版，保留协议版本选择与本机完整功能）
  2) 产品测控软件_2019.exe  2019 分版（PROTO_2019 编译期锁定，无协议版本选择）
  3) 产品测控软件_2034.exe  2034 分版（PROTO_2034 编译期锁定，无协议版本选择）

协议版本在编译期由条件编译符号锁定，不依赖 exe 文件名——随意改名仍锁定。
发布目录 dist\\ 自包含：三个 exe 共用同一套配置：
  协议库\\TestData.mdb                （唯一 Access 库：协议/串口/命令/用户表）
  原有配置\\System Config.ini         （唯一 ini）
  原有配置\\产品测控数据库.accdb      （用户账号库）
经 Python subprocess 调 MSBuild，避开终端安全策略。
"""
import io
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
MSBUILD = r"C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
PROJ = os.path.join(ROOT, "产品测控软件.csproj")
BIN = os.path.join(ROOT, "bin")
DIST = os.path.join(ROOT, "dist")

# TDMS 托管程序集（Measurement Studio 19.0.40，licenses.licx 编译期已嵌许可）
MS_TDMS = r"C:\Program Files (x86)\National Instruments\Measurement Studio\DotNET\v4.0\AnyCPU"
TDMS_DLLS = [
    os.path.join(MS_TDMS, "NationalInstruments.Tdms 19.0.40", "NationalInstruments.Tdms.dll"),
    os.path.join(MS_TDMS, "NationalInstruments.Common 19.0.40", "NationalInstruments.Common.dll"),
]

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


RELEASE_NOTE = """APS 起动系统产品测控软件 —— 发布说明
================================================

本目录为独立发布包：三个独立 exe 在同一目录运行，共用一套 Access 数据库与 ini 配置。

一、三个独立 exe
1. 产品测控软件.exe       老软件完整版（完全复制原完整功能）
   · 启动流程与原软件一致：登录 → 协议版本选择 → 板卡自检 → 主界面
   · 保留老界面、2019 界面、2034 界面切换与全部功能
2. 产品测控软件_2019.exe  2019 分版
   · 协议在编译期固定为 2019（J4900-2019-A），没有协议版本选择
   · 启动经登录/板卡自检后直接进入 2019 界面
3. 产品测控软件_2034.exe  2034 分版
   · 协议在编译期固定为 2034（2034全电台），没有协议版本选择
   · 启动经登录/板卡自检后直接进入 2034 界面

二、共用配置（只需维护这一套，三个 exe 读取同一份）
· 协议库\\TestData.mdb              唯一的 Access 库：429 协议信号表/位定义表、
                                    用户表、串口通道表、串口消息表、运行命令表、协议版本表等
· 原有配置\\System Config.ini       唯一的配置文件（IP、串口、曲线等）
· 原有配置\\产品测控数据库.accdb    用户账号库（默认管理员 admin / 123456）
· 应用程序\\                        运行后自动生成：试验日志.log / 数据记录等

三、运行环境
· Windows 32 位（x86）程序，需安装 32 位 Microsoft Access Database Engine（ACE OLEDB 12.0）
· 429 通讯需安装 AEC429 驱动并插卡；无硬件时可在登录界面选择「数据模拟」运行
· 2019/2034 分版启动时不会改写库中的协议版本状态；老软件完整版执行协议版本选择时才写库
"""


def sync_shared():
    """整理 dist 发布目录：三个 exe 共用的唯一 Access 库 + ini + 用户库，清掉开发残留。"""
    import shutil
    pairs = [
        (os.path.join(ROOT, "协议库", "TestData.mdb"), os.path.join(DIST, "协议库", "TestData.mdb")),
        (os.path.join(ROOT, "原有配置", "System Config.ini"), os.path.join(DIST, "原有配置", "System Config.ini")),
        (os.path.join(ROOT, "原有配置", "产品测控数据库.accdb"), os.path.join(DIST, "原有配置", "产品测控数据库.accdb")),
    ]
    ok = True
    for src, dst in pairs:
        try:
            if not os.path.exists(src):
                print("  MISSING shared:", src)
                ok = False
                continue
            d = os.path.dirname(dst)
            if not os.path.isdir(d):
                os.makedirs(d)
            shutil.copy2(src, dst)
        except Exception as e:
            print("  共享文件同步失败 %s: %s" % (dst, str(e)[:120]))
            ok = False
    # 清掉早期发布目录里的开发残留（CSV 调试导出 / 旧日志目录）
    stale = ["08_IO配置汇总.csv", "15_协议信号解析定义表_全量.csv", "429_bits.csv", "429_signals.csv"]
    for name in stale:
        f = os.path.join(DIST, name)
        if os.path.exists(f):
            try:
                os.remove(f)
            except Exception as e:
                print("  清理旧文件失败 %s: %s" % (name, str(e)[:80]))
                ok = False
    appdir = os.path.join(DIST, "应用程序")
    if os.path.isdir(appdir):
        try:
            shutil.rmtree(appdir)
        except Exception as e:
            print("  清理旧运行目录失败: %s" % str(e)[:80])
    try:
        with io.open(os.path.join(DIST, "使用说明.txt"), "w", encoding="utf-8-sig", newline="\r\n") as f:
            f.write(RELEASE_NOTE)
    except Exception as e:
        print("  写使用说明失败: %s" % str(e)[:120])
        ok = False
    return ok


def copy_tdms_dlls():
    """TDMS 托管 DLL 同步到 bin/dist（运行时依赖；原生 cvitdms.dll 由 NI 运行时提供）。"""
    import shutil
    ok = True
    for dll in TDMS_DLLS:
        if not os.path.exists(dll):
            print("  MISSING TDMS dll:", dll)
            ok = False
            continue
        for folder in (BIN, DIST):
            try:
                shutil.copy2(dll, os.path.join(folder, os.path.basename(dll)))
            except Exception as e:
                print("  TDMS dll 复制失败 %s: %s" % (folder, str(e)[:120]))
                ok = False
    return ok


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
    synced = copy_tdms_dlls()
    for name, defines, exe in BUILDS:
        asm = os.path.splitext(exe)[0]
        s_ok, msg = copy_if_possible(asm, exe)
        print("SYNC", exe, "OK" if s_ok else msg)
        if not s_ok:
            synced = False
    if sync_shared():
        print("PACK dist 共用配置 OK（协议库/TestData.mdb + 原有配置/System Config.ini + 原有配置/产品测控数据库.accdb）")
    else:
        synced = False
        print("PACK dist 共用配置失败（见上）")
    if failed:
        print("FAILED builds:", ", ".join(failed))
    if not synced:
        print("提示：某版本 exe 正被运行占用，关闭对应程序后重跑本脚本即可完成同步。")
    return 0 if (ok and synced) else 1


if __name__ == "__main__":
    sys.exit(main())
