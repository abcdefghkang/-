# 真实 VI 就地改造（不是玩具，是从真家伙动手术）

用户指出：正常 VI 有 1000+ 控件、600KB+，我之前从空模板搭的 6KB 骨架毫无意义。**这个方法纠正了：复制真实 VI → 用 VI Scripting 就地删除多余节点 → 保留真实规模。**

## 数据说话

| VI | 大小 | 对象数 |
|---|---|---|
| 上位机 `系统校准(APSC).vi` | 692 KB | — |
| 上位机 `RIU总线_MainVI.vi` | 547 KB | — |
| 下位机真实 `采集控制.vi` | 97 KB / 99716 B | **1357 对象**（575 端子 / 201 连线 / 31 SubVI / 21 函数 / 7 对移位寄存器 / 41 SelectorTunnel…） |
| 改造后 `采集控制_改造中.vi` | 68 KB / 68259 B | **1028 对象** |

**关键事实**：VI Scripting（`labview-native` MCP 的 `open_vi` / `inspect_vi`）能完整打开并读出真实的 97KB 采集 VI 的 1357 个对象——所以"从真实 VI 改造"这条路是通的，不用重造。

## 已完成的手术（在副本上，原件不动）

`采集控制_改造中.vi` = 真实 `采集控制.vi` 的副本，删掉了 17 个"层层套"节点：

| 删除类别 | 节点 | 数量 |
|---|---|---|
| 消息队列 | `03.Enqueue Message.vi` ×7、`03.Dequeue Message.vi` ×1 | 8 |
| variant 转换 | `转换为变体` ×2、`变体至数据转换` ×1 | 3 |
| 队列操作 | `清空队列` ×2、`释放采集队列引用` ×1 | 3 |
| 全局函数 | `FunGlobal.vi` ×3 | 3 |

`delete_objects(references, clean_wires=True)` 自动清理了断线，VI 仍是 68KB / 1028 对象的真实规模。

## 验收（inspect_vi 实测）

- 消息节点残留 **Enqueue=0 / Dequeue=0**
- 采集逻辑**全部保留**：AI/DI 批量采集、DO 批量输出、AI 批量滤波、AI/AO/DI/DO 任务批量配置、DAQmx 批量开始/清除任务、数据转换、筛选保存数据、RT 屏幕打印、Action Formular、FormulaInit_PXI、LV2G PXI SystemCfg、Error Cluster From Error Code

即：**只切掉了消息队列这层壳，采集的真家伙一点没动。**

## 脚本（可重跑、可改）

- `dissect_real.py` —— 解剖任意真实 VI：open_vi + inspect_vi，列出 SubVI/Function 清单。
- `flatten_real.py` —— 扁平化手术：dry run 列出要删的节点（默认），设 `APPLY=1` 才真删并保存。
  - `KILL_SUBVI` / `KILL_FUNC` 两个名单决定删什么——可按需增删，先 dry run 确认。

运行：
```bash
set LABVIEW_VERSION=2018
"%LOCALAPPDATA%\LabVIEWNativeMCP\runtime\python.exe" dissect_real.py
set APPLY=1
"%LOCALAPPDATA%\LabVIEWNativeMCP\runtime\python.exe" flatten_real.py
```

> 前提：LabVIEW 2018 运行、VI Scripting 开启。**永远先复制再改，不碰原件。**

## 下一步（用户定）

这只是第一刀（采集控制.vi 去消息队列）。按这个方式还能继续：
- `数据保存.vi`（73KB）去消息循环、改 TDMS
- `TCP Listening/Query/Receive/Send/Answer.vi`（41–79KB）合并成一个 TCP 服务、去 5 个队列
- `Read SysConfig Ini.vi`（45KB）改读配置方式

每刀都在副本上做、dry run 先看清单、inspect_vi 验收。
