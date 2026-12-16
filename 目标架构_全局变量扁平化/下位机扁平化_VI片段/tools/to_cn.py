"""把 AIXML 里的中文名按 GBK->latin1 转成 mojibake，供 aixml2vi.py 用 mac_roman 编码。

用法: python to_cn.py <映射json> <输入.aixml.xml> <输出.aixml.xml>
映射 json: {"EnglishName": "中文名", ...}
compose 出的 .vi 在 LabVIEW 里会显示正确中文（因为 mac_roman 字节流正是 GBK 字节）。
"""
import json, sys

def mob(s):
    return s.encode("gbk").decode("latin1")

mapping = json.load(open(sys.argv[1], encoding="utf-8"))
src, dst = sys.argv[2], sys.argv[3]
text = open(src, encoding="utf-8").read()
# 长的先替换，避免 "DBLArray" 与 "Array" 之类前缀冲突
for en in sorted(mapping, key=len, reverse=True):
    text = text.replace(en, mob(mapping[en]))
open(dst, "w", encoding="utf-8").write(text)
print("wrote", dst)
