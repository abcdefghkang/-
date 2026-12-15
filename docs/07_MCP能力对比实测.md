# 07 MCP 能力对比实测（Zuehlke vs lvkit）

> 日期：2026-12-12　对象：`RIU总线_MainVI.vi`（产品运转测控主界面，1912×1210）
> 目的：回答"读和理解原工程，到底哪个更强"，用同一 VI、同一台机器实测。

## 1. 测试环境

| 项 | 值 |
|---|---|
| OS | Windows |
| LabVIEW | 2018 (32-bit) 运行中；另装 2026 |
| Zuehlke MCP | 本机 `lvai_*` 工具，pylabview 后端（2018 < 2026 自动选） |
| lvkit | 0.9.1（`pip install lvkit`），CLI 路径 `…\Python313\Scripts\lvkit.exe` |
| VI | `产品测控软件 - 副本/上位机程序/协议控制/RIU总线_MainVI.vi` |

## 2. 实测数据

| 指标 | Zuehlke MCP | lvkit 0.9.1 |
|---|---|---|
| 单 VI 首次读取耗时 | **6.99 s**（AIXML 导出） | **65.2 s**（describe；6.3 s 小 VI） |
| 输出体积 | 276 KB AIXML（255 K 字符） | 123 KB 文本 / 173 KB JSON |
| 前置面板控件数 | AIXML 中 63 个 `Control` | 65 条（含 hidden/disabled 标记） |
| 控件名可用性 | **乱码**，需 `mac_roman→gbk` 解码 | **直接中文**，且带类型 |
| 控件类型/枚举/簇成员 | 只有 type 串，无枚举项 | **完整**：`enum{系统运行命令, 读取被测系统, 设置被测系统}`、`cluster{时, 分, 秒}` |
| 控件状态 | 无 | **有**：`(hidden)`、`(disabled and grayed out)`、caption |
| 控件坐标 | MCP 工具不暴露（需另跑 FPHb） | **无**，仅有窗口 bounds |
| 程序框图结构 | 399 Node / 95 Call / 68 Structure / 331 Constant | 完整图（nodes/wires/structures），可 `render` SVG |
| 调用关系 | 只能从 `Call` 列表间接看 | **`callers` / `callees` / `blast-radius`** |
| 整库索引 / SQL 查询 | 无 | **`index` + `query`** |
| 打开 / 截图 / 运行 / 修改 | **有**（本次 16 个 Facade 截图靠它） | **完全没有**（只读） |

## 3. 关键发现：lvkit 找到一个漏掉的页签

lvkit 把 `选项卡` 的枚举值完整列出：

```
选项卡: enum{RIU4B_命令与模拟量, RIU4B_故障字, RIU4B_状态字, RIU4B_HMC码,
             RIU4C_命令与模拟量, RIU4C_故障字, RIU4C_状态字, RIU4C_HMC码,
             循环故障码, EVENT数据包, 电机控制器参数}
```

**共 11 个页签**，我们此前按 FPHb 只做出 10 个，漏了「电机控制器参数」。
已补第 11 页（电机参数组 + 参数表），见 `previews` 同名截图。

> 这条最能说明问题：**FPHb 给坐标但不给语义，lvkit 给语义但不给坐标。**

## 4. 各自强在哪（结论）

### Zuehlke MCP —— 强在"能动手"

- 打开 VI / 前面板、截图（`lvai_labview_state` 自动出 PNG）；
- 导出 AIXML、读结构、运行 VI 并读值、改控件/保存；
- 本轮所有 Facade 真实外观、原面板对照图都靠它；
- 缺点：控件名乱码、无坐标、依赖未公开稳定的 LVAI RPC，LabVIEW 升级易断。

### lvkit —— 强在"能读懂"

- 控件清单直接中文，**带类型、枚举项、簇成员、hidden/disabled**；
- 程序框图成图，支持 `describe / render / diff / docs / index / query / callers / callees / blast-radius`；
- 不需要 LabVIEW 也能读，适合 CI 与批量文档；
- 缺点：**只读**；单 VI 首次 65 s（大工程索引耗时可观）；**无控件坐标**。

### 其他两个

- **LVGPT（wyxfhb）**：输入是 AST XML / 图 IR，输出 VI XML；**不具备读 VI 的能力**，
  节点库很小（实验项目），对本项目"理解原工程"没有直接价值。
- **mogestik MCP**：公开资料检索不到可核实的仓库与工具集，**未验证，不作推荐**。

## 5. 对本项目的推荐组合

```
理解/文档/影响分析   → lvkit（describe / index / query / callers / diff）
打开/截图/改/跑/验证 → Zuehlke MCP
像素级面板还原       → pylabview FPHb + 自写 fp_parse/fp_pages（坐标唯一来源）
交付开发             → C#/WinForms（两者都不生成 C#）
```

一句话：**不是二选一。lvkit 负责"看懂"，Zuehlke 负责"动手"，FPHb 负责"量准"。**

## 6. 复现命令

```bash
LV="<python>\Scripts\lvkit.exe"

# lvkit：语义清单（含枚举/簇成员/状态）
"$LV" describe "…/RIU总线_MainVI.vi"
"$LV" describe --format json "…/命令字 Faced.vi"

# lvkit：整库索引与调用影响
"$LV" index "…/上位机程序"
"$LV" callers "…/某子VI.vi"
"$LV" blast-radius "…/某子VI.vi"

# Zuehlke：结构导出 + 窗口截图
#   lvai_convert_vi_to_aixml(viPath, aiXmlFilePath)
#   lvai_open_file(viPath) → lvai_labview_state() → possibleDialogs[].screenshot

# 坐标清单（唯一给坐标的路径）
python tools/fp_parse.py 界面_原始/RIU总线_Main_FPHb.xml riu_manifest.json
```

## 7. 注意事项

- lvkit 自动探测到本机 **LabVIEW 2026** 的 vi.lib（注册表 CurrentVersion），而运行的是 2018；
  跨版本 vi.lib 可能影响子 VI 解析，必要时用 `--vi-lib` 指定；
- lvkit 提示 `30 control(s) record no label`，未命名控件以 `control_<uid>` 出现；
- Zuehlke 的 AIXML 控件名按 MacRoman 存储，`encode('mac_roman').decode('gbk')` 可还原。
