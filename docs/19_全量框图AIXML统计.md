# 19 · 全量框图 AIXML 统计（新基准）

日期：2026-12-15

## 1. 覆盖

对真原工程 699 个 VI + 108 个 CTL 全量生成 Zuehlke AIXML：

- 归档里字节一致的 **663** 份直接复用；
- 与真原工程不同/归档没有的 **144** 份重新转换，`ok=144, fail=0`；
- 合计 **807 份**（699 VI + 108 CTL），原始 XML 在工作区 `_aixml_new/`。

统计导出：`data/original_catalog/aixml_stats.csv`（807 行）。

## 2. 框图规模

| 元素 | 数量 |
|---|---:|
| Node | **7425** |
| Control | 1950 |
| Constant | 5217 |
| Structure | 1684 |
| `not read` 标记 | 190 |

节点数最多的 VI：

| VI | Node |
|---|---:|
| 协议控制\RIU总线_MainVI.vi | 399 |
| 测试操作\系统校准(APSC).vi | 363 |
| 协议控制\协议解析\03_ReadConfige.vi | 125 |
| 429通信\429 DataSender.vi | 118 |
| 协议控制\XControl\…\发送值.vi | 111 |

## 3. 口径说明

- AIXML 的 `Control` (1950) 少于 FPHb 的顶层控件 (3398)，因为 AIXML 只序列化连接器/部分前面板对象，
  **几何与完整控件清单仍以 FPHb 为准**（docs/18）；
- 190 个 `not read` 标记主要集中在下位机 RT VI（`timeLoop / xDataNode`），
  该边界与已定案的 20 ms 周期见 docs/12、docs/16；
- 静态调用边 1402（docs/17）+ 动态打开目标 16（docs/18）+
  节点/常量/结构统计（本文件）构成每个 VI 的框图级证据。

## 4. 状态

七个维度现已全部按 VI 落盘：

1. VI 目录与签名 699
2. 连接器端子 3398
3. 前面板控件 3398
4. 静态调用 1402
5. 动态打开 16
6. 事件 343
7. 框图节点/常量/结构 7425/5217/1684（807 份 AIXML）

## 5. 复现

```bash
python _batch_aixml_new.py      # 复用 + 补差异，807 份
python tools/export_fp_inventory.py ...   # 见 docs/18
```
