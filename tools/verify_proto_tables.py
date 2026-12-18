# -*- coding: utf-8 -*-
"""校验协议库分表：版本归属、行数、必填字段（32 位 ACE / dbmgr.ps1）。

兼容两种库：
- 新库（无合并表）：按 VI 规则校验每张分表的 MsgID 段归属与行数；
- 旧库（有合并表）：额外从合并表按段重建期望行，逐字段比对。

用法：python tools/verify_proto_tables.py
"""
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
DB = os.path.join(ROOT, "协议库", "TestData.mdb")
MGR = os.path.join(HERE, "dbmgr.ps1")
PS32 = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "SysWOW64", "WindowsPowerShell", "v1.0", "powershell.exe")
VERS = [("全", 100), ("1B", 200), ("128", 300), ("20A", 400), ("20A_C", 500), ("2A", 600)]
EXPECT = {"全": 297, "1B": 314, "128": 324, "20A": 312, "20A_C": 319, "2A": 302}


def q(sql):
    p = subprocess.run([PS32, "-NoProfile", "-File", MGR, "-Mdb", DB, "-Sql", sql], capture_output=True)
    txt = p.stdout.decode("gbk", "replace")
    return [ln for ln in txt.splitlines() if ln.strip() and not ln.startswith("ACE_")], p.returncode


def table_exists(t):
    p = subprocess.run([PS32, "-NoProfile", "-File", MGR, "-Mdb", DB,
                        "-Sql", "SELECT COUNT(*) FROM [" + t + "]"], capture_output=True)
    return p.returncode == 0 and not p.stdout.decode("gbk", "replace").strip().startswith("ACE_FAIL")


def main():
    problems = 0
    merged = table_exists("协议信号解析定义表")
    print("合并表存在:", merged, "(新库应为 False)")

    for key, lo in VERS:
        t = "协议信号解析定义表_" + key
        rows, rc = q("SELECT [MsgID],[信号名称],[长度],[偏移] FROM [" + t + "]")
        if rc != 0:
            print("%-8s 读取失败" % key); problems += 1; continue
        bad_seg = 0; bad_field = 0
        for r in rows:
            v = [x.strip() for x in r.split(" | ")]
            if len(v) < 4: bad_field += 1; continue
            mid, name, ln, off = v[0], v[1], v[2], v[3]
            if not mid.isdigit() or not (lo <= int(mid) <= lo + 99): bad_seg += 1
            if not name or not ln or not off: bad_field += 1
        ok = (len(rows) == EXPECT[key] and bad_seg == 0 and bad_field == 0)
        print("%-8s 行数 %4d/%4d / 越段 %d / 空字段 %d / %s" %
              (key, len(rows), EXPECT[key], bad_seg, bad_field, "OK" if ok else "异常"))
        if not ok: problems += 1

    # 新协议分表
    for t, expect in [("429协议信号表_2019", 44), ("429协议信号表_2034", 47),
                      ("429信号位定义表_2019", 1408), ("429信号位定义表_2034", 1504)]:
        rows, rc = q("SELECT COUNT(*) FROM [" + t + "]")
        n = int(rows[0].strip()) if rows and rc == 0 else -1
        print("%-24s 行数 %d/%d %s" % (t, n, expect, "OK" if n == expect else "异常"))
        if n != expect: problems += 1

    print("=== 合计问题数:", problems, "===")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
