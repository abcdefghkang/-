# APS 起动系统试验台 产品测控软件

本仓库是 **产品测控软件**（APS 起动系统试验台上位机）的完整研究与重构记录：
原工程是 LabVIEW 2018 编写的上位机程序，本仓库包含对它的**结构理解、协议与数据源、
界面还原方法、C# 重构实现、进度与遗留问题**。

> 目标：先在 C# / WinForms 上把原上位机的**功能与界面**尽可能完整复刻，再逐步接入真实硬件
> （神州飞航 CHR429 板卡、RS-485、AI/DI/AO/DO）。

---

## 1. 这是什么设备

APS（Auxiliary Power System，辅助动力系统）起动系统试验台的产品测控软件：

- 通过 **ARINC 429** 总线与产品（APSC 控制器 / 电子控制器）交联；
- 采集/模拟 APU 相关模拟量、离散量（AI / DI / AO / DO）；
- 支持两套通信协议：**J4900-2019-A（44 条信号）** 与 **2034 全电台（47 条信号）**；
- 具备试验状态监视、故障字/状态字位监视、HMC 码、循环故障码、EVENT 数据包、
  参数曲线、系统校准、APS 系统命令与关键 LRU 读取等界面。

> 备注：早期资料里的 **1B / 4B / 4C** 是旧协议代号，现已废弃；现行只有 **2019** 与 **2034**。

---

## 2. 目录

```
docs/     项目理解文档（架构 / 数据 / 协议 / 界面 / 逆向方法 / 进度）
src/      C# 重构实现（WinForms，C# 4 语法，32 位，无 NuGet）
build/    构建与界面截图工具（Python + C#）
data/     协议信号表与前面板控件清单（JSON / CSV）
previews/ 界面截图（按原 LabVIEW 面板还原后的效果）
```

---

## 3. 文档索引

| 文档 | 内容 |
|---|---|
| `docs/01_系统架构.md` | 原工程目录、模块划分、数据流、启动链路 |
| `docs/02_数据与协议.md` | 两个数据库、140 条信号、2019/2034 协议信号表、故障码/HMC 表 |
| `docs/03_界面规格与还原.md` | 1920×1080 规格、五个主界面 + 登录/版本/启动、原面板布局与比例 |
| `docs/04_逆向方法与工具.md` | 如何从 `.vi` / `.ctl` 提取前面板（pylabview、FPHb、坐标变换、Facade） |
| `docs/05_重构实现说明.md` | C# 代码结构、变量总线、模拟引擎、TabControl 十页、登录模式 |
| `docs/06_进度与遗留.md` | 已完成 / 未完成 / 已知偏差 / 下一步 |
| `docs/07_MCP能力对比实测.md` | Zuehlke 与 lvkit 同 VI 实测：耗时/控件语义/坐标/调用图对比 |
| `docs/08_三工具融合读工程.md` | 固定读取流水线 + 五个主界面完整清单 + 页签/簇成员发现 |

---

## 4. 快速运行

```bash
# 编译（Windows，安装 .NET Framework 4.x 即可，无需 Visual Studio）
python build/build_x86.py src/00_Common.cs src/01_Init.cs src/02_Login.cs \
  src/03_Board.cs src/04_Curve.cs src/05_Calib.cs src/06_Main.cs \
  src/07_Arinc429.cs src/08_Protocol.cs src/09_SignalPanel.cs \
  src/13_FaithfulUI.cs src/14_FaithfulMain.cs src/15_SimEngine.cs \
  -o bin/产品测控软件.exe --main ApscTest.FaithfulProgram
```

运行 `bin/产品测控软件.exe`：

- 登录账号：`admin / 123456`（管理员）、`test / xaxx`（测试员），用户表来自 `产品测控数据库.accdb`；
- 登录界面可选 **数据模拟** 或 **实时采集**：
  - 数据模拟：无硬件也能全界面运行，所有字段按量纲生成合理值并持续刷新；
  - 实时采集：走 CHR429 板卡，未检测到板卡时提示并保持空值。

---

## 5. 当前状态（概览）

- 五个主界面 + 登录/版本选择已用 C# 重画，主界面按 1920×1080 设计；
- RIU 界面为 **真 TabControl 十页**（2019/2034 各四页 + 循环故障码 + EVENT）；
- 故障字页 5×24、状态字页 4×24 已按原 Facade 外观与真实条目还原；
- 协议信号已切换到 `429_signals_master.csv`（2019 + 2034 共 91 条）；
- 待办：电机参数簇内部、部分页签逐控件对位、实时采集联调。详见 `docs/06_进度与遗留.md`。
