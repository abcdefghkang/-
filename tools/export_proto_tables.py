# -*- coding: utf-8 -*-
"""从源协议库导出各版本分表为 UTF-8 CSV（32 位 ACE / dbmgr.ps1）。"""
import csv
import os
import subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
DB = os.path.join(ROOT, "协议库", "TestData.mdb")
MGR = os.path.join(HERE, "dbmgr.ps1")
PS32 = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "SysWOW64", "WindowsPowerShell", "v1.0", "powershell.exe")
OUT = os.path.join(HERE, "_proto_csv")

TABLES = [
    "协议信号解析定义表_全", "协议信号解析定义表_1B", "协议信号解析定义表_128",
    "协议信号解析定义表_20A", "协议信号解析定义表_20A_C", "协议信号解析定义表_2A",
    "429协议信号表_2019", "429协议信号表_2034",
    "429信号位定义表_2019", "429信号位定义表_2034",
    "协议版本规则表", "新协议版本表", "协议版本状态", "老协议版本表",
]


def run(mode, arg):
    p = subprocess.run([PS32, "-NoProfile", "-File", MGR, "-Mdb", DB, mode, arg], capture_output=True)
    txt = p.stdout.decode("gbk", "replace")
    if p.returncode != 0:
        raise RuntimeError(txt.strip())
    return [ln for ln in txt.splitlines() if ln.strip() and not ln.startswith("ACE_")]


def main():
    os.makedirs(OUT, exist_ok=True)
    for t in TABLES:
        col_lines = run("-Cols", t)
        cols = [ln.split("|")[0].strip() for ln in col_lines if "|" in ln]
        sel = ", ".join("[" + c + "]" for c in cols)
        rows = run("-Sql", "SELECT " + sel + " FROM [" + t + "]")
        path = os.path.join(OUT, t + ".csv")
        with open(path, "w", newline="", encoding="utf-8") as f:
            w = csv.writer(f)
            w.writerow(cols)
            for r in rows:
                vals = r.split(" | ")
                if len(vals) != len(cols):
                    raise RuntimeError("列数不匹配 %s: %d vs %d" % (t, len(vals), len(cols)))
                w.writerow([v.strip() for v in vals])
        print("EXPORTED %s : %d rows" % (t, len(rows)))


if __name__ == "__main__":
    main()
