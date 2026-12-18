# -*- coding: utf-8 -*-
"""校验统一后协议库：按列名逐字段对比统一库与原库（语义等价）。"""
import csv
import os
import subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
MGR = os.path.join(HERE, "dbmgr.ps1")
PS32 = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "SysWOW64", "WindowsPowerShell", "v1.0", "powershell.exe")
UNI = os.path.join(ROOT, "协议库", "TestData_unified.mdb")
CSVDIR = os.path.join(HERE, "_proto_csv")

# (统一表, 源CSV, [(统一列, 源列)]) —— 只校验有对应源列的字段
CHECKS = {}
for key in ["全", "1B", "128", "20A", "20A_C", "2A"]:
    t = "协议信号解析定义表_" + key
    pairs = [("标号", "MsgID"), ("信号名称", "信号名称"), ("单位", "单位"),
             ("长度", "长度"), ("偏移", "偏移"), ("LSB", "LSB"), ("信号类型", "信号类型"),
             ("所属设备", "所属设备"), ("信号索引ID", "信号索引ID"), ("测试模式", "测试模式")]
    CHECKS[t] = (t, pairs)
for key in ["2019", "2034"]:
    t = "429协议信号表_" + key
    pairs = [("标号", "标号OCT"), ("信号名称", "信号名称"), ("单位", "单位"),
             ("方向", "方向"), ("协议", "协议"), ("范围", "范围"),
             ("分辨率", "分辨率"), ("码制", "码制"), ("周期ms", "周期ms")]
    CHECKS[t] = (t, pairs)
    t = "429信号位定义表_" + key
    pairs = [("标号", "标号OCT"), ("信号名称", "说明"), ("方向", "方向"),
             ("协议", "协议"), ("位", "位")]
    CHECKS[t] = (t, pairs)


def q(db, sql):
    p = subprocess.run([PS32, "-NoProfile", "-File", MGR, "-Mdb", db, "-Sql", sql], capture_output=True)
    txt = p.stdout.decode("gbk", "replace")
    if p.returncode != 0:
        raise RuntimeError(txt.strip()[:150])
    return [ln for ln in txt.splitlines() if ln.strip() and not ln.startswith("ACE_")]


def norm(v):
    # Access DOUBLE 读出可能是 0.5 / 0,500000 等，统一数字格式
    v = (v or "").strip()
    try:
        return str(float(v))
    except:
        return v


def main():
    bad = 0
    for t, (src, pairs) in CHECKS.items():
        with open(os.path.join(CSVDIR, src + ".csv"), encoding="utf-8") as f:
            csvrows = list(csv.DictReader(f))
        sel = ", ".join("[" + c + "]" for c, _ in pairs)
        dbrows = q(UNI, "SELECT " + sel + " FROM [" + t + "]")
        if len(csvrows) != len(dbrows):
            print("%-28s 行数不符 CSV=%d DB=%d" % (t, len(csvrows), len(dbrows)))
            bad += 1
            continue
        diffs = 0
        for i, (cr, dr) in enumerate(zip(csvrows, dbrows)):
            dv = [x.strip() for x in dr.split(" | ")]
            for j, (uc, sc) in enumerate(pairs):
                a, b = norm(cr.get(sc, "")), norm(dv[j] if j < len(dv) else "")
                if a != b:
                    if diffs < 2:
                        print("  %s row=%d 列=%s CSV=[%s] DB=[%s]" % (t, i, uc, a[:40], b[:40]))
                    diffs += 1
        print("%-28s 行数 %4d / 字段差异 %d / %s" % (t, len(dbrows), diffs, "OK" if diffs == 0 else "异常"))
        if diffs: bad += 1
    print("=== 异常表数:", bad, "===")


if __name__ == "__main__":
    main()
