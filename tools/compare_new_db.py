# -*- coding: utf-8 -*-
"""按列名逐字段比对新旧协议库各版本分表内容（列物理顺序无关）。"""
import os
import subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
MGR = os.path.join(HERE, "dbmgr.ps1")
PS32 = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "SysWOW64", "WindowsPowerShell", "v1.0", "powershell.exe")
NEW = os.path.join(os.path.dirname(HERE), "协议库", "TestData_new.mdb")
OLD = os.path.join(os.path.dirname(HERE), "协议库", "TestData.mdb")
TABLES = [
    "协议信号解析定义表_全", "协议信号解析定义表_1B", "协议信号解析定义表_128",
    "协议信号解析定义表_20A", "协议信号解析定义表_20A_C", "协议信号解析定义表_2A",
    "429协议信号表_2019", "429协议信号表_2034",
    "429信号位定义表_2019", "429信号位定义表_2034",
    "协议版本规则表", "新协议版本表", "老协议版本表", "协议版本状态",
]


def q(db, sql):
    p = subprocess.run([PS32, "-NoProfile", "-File", MGR, "-Mdb", db, "-Sql", sql], capture_output=True)
    txt = p.stdout.decode("gbk", "replace")
    if p.returncode != 0:
        raise RuntimeError(txt.strip()[:200])
    return [ln for ln in txt.splitlines() if ln.strip() and not ln.startswith("ACE_")]


def norm(v):
    return (v or "").strip()


def rows(db, table, cols):
    sel = ", ".join("[" + c + "]" for c in cols)
    return [[norm(x) for x in ln.split(" | ")] for ln in q(db, "SELECT " + sel + " FROM [" + table + "]")]


def main():
    bad = 0
    for t in TABLES:
        col_lines = q(OLD, "") if False else q(OLD, "SELECT TOP 1 * FROM [" + t + "]")
        # 从 -Cols 获取列名
        p = subprocess.run([PS32, "-NoProfile", "-File", MGR, "-Mdb", OLD, "-Cols", t], capture_output=True)
        cols = [ln.split("|")[0].strip() for ln in p.stdout.decode("gbk", "replace").splitlines()
                if "|" in ln and not ln.startswith("ACE_")]
        a = rows(NEW, t, cols)
        b = rows(OLD, t, cols)
        same = (a == b)
        print("%-28s 新=%4d 旧=%4d 列=%2d %s" % (t, len(a), len(b), len(cols), "一致" if same else "不一致"))
        if not same:
            bad += 1
            for i in range(min(len(a), len(b))):
                if a[i] != b[i]:
                    for j, c in enumerate(cols):
                        if a[i][j] != b[i][j]:
                            print("  首处不同 row=%d 列=%s  新=[%s] 旧=[%s]" % (i, c, a[i][j][:80], b[i][j][:80]))
                            break
                    break
            if len(a) != len(b):
                print("  行数不同")
    print("=== 不一致表数:", bad, "===")


if __name__ == "__main__":
    main()
