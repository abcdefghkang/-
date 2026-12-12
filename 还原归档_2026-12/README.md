# 原工程完整还原归档（2026-12）

本目录是对 `产品测控软件.lvproj`（LabVIEW 2018 · 32-bit · 上位机 + PXI RT 双目标）的**全量解析与还原结果**，
与仓库原有 `docs/`（C# 重构阶段的理解）并列存在，但**覆盖面更全、证据更硬**。

- 解析对象：`产品测控软件 - 副本`（871 个工程文件、728 VI、108 CTL、17 XCTL、6 LLB）
- 解析工具：**lvkit 0.9.1** + **Zuehlke AIXML（vi2aixml）** + **pylabview / FPHb** + **fp_parse** + 原生读 `.lvproj/.lvlib/.ini/.csv/.mdb/.accdb/.dll.h`
- 复核方式：两套解析互相校验（前面板控件两路都统计为 3522；调用点 lvkit 1454 / AIXML 1125，差异来自 XControl 与动态调用判定）

---

## 1. 目录

```
还原归档_2026-12/
├─ reports/   HTML 报告（离线可看，无需依赖）
│   ├─ 原工程完整还原报告.html              16 节 / 50 表：工程骨架、模块、界面、协议、数据、设备
│   ├─ 线级走读_XControl与校准TDMS.html      XControl 六件套、校准算法、TDMS 建文件与双校验
│   ├─ 线级走读（二）_通信429设备采集.html   组帧/校验、协议字典、429、设备、LV2G、All Signal
│   ├─ 线级走读（三）_Action引擎源码级还原.html  LLB 解包、46 个内核 VI、量程/校准公式、DB 四动作
│   ├─ 复核报告_全量数字对撞.html            22 项数字对撞、2 处更正、5 处口径澄清、5 处原数据瑕疵
│   ├─ 攻坚报告_余下四项.html                429 连线级、XControl 像素级、颜色字体可提取、TDMS 实测更正
│   ├─ TDMS读写_实测与工具方案.html          TDMS 格式解剖、4 文件实测、双向互读验证、零依赖读写器
│   ├─ VI_Scripting生成器_实测.html          COM/VI Scripting 从零生成 VI，实跑验收 + 5 个坑
│   ├─ AIXML与VI_Scripting_能力对比.html     同一 VI 双路线实测：自动布线/产物可运行性/对象覆盖面 16 维对比
│   └─ legacy_csharp/                        C# 重构阶段的 6 份过程报告（历史存档，结论以本归档为准）
├─ data/      全部机器可读结果（CSV / JSON），含 10_前面板几何/ 14 份 JSON
├─ aixml/     836 份 Zuehlke AIXML（每个 VI/CTL 一份，含连线；等同 data/14_AIXML）
├─ action_engine/   系统支持.llb 解包成果
│   ├─ py/      51 个 .py（46 个内核 VI 的生成结果 + 辅助模块，含 fBox 公式求值）
│   └─ aixml/   46 个成员的 AIXML（结构/调用/常量）
└─ tools/     本次使用的解析与导出脚本（可复跑；含 tools/tdms/ 零依赖 TDMS 读写器、tools/lvgen/ VI 生成器与产物）
```

---

## 2. data/ 索引

| 文件 | 内容 | 规模 |
|---|---|---|
| `00_文件清单.csv` | 工程内全部文件（相对路径/大小/扩展名/修改时间） | 990 行 |
| `01_VI清单.csv` | 每个 VI 的类型、窗口标题、调用者数、影响分、重入、执行优先级、锁定状态 | 728 行 |
| `02_调用关系.csv` | 调用方 → 被调 VI 的边（含 callee_key / llb 成员路径） | 1.9 万条 |
| `03_连接器端子.csv` | 端子名/方向/类型/枚举值/簇字段 | 3522 行 |
| `04_事件清单.csv` | 事件结构的类型、帧、动态索引 | 343 行 |
| `05_自定义控件.csv` / `07_自定义控件字段.csv` | 108 个 .ctl 及其嵌套字段树 | — |
| `06_字符串与报文常量.csv` | 框图字符串常量（GBK 解码）：SQL、路径、AA55 报文、日志文案 | — |
| `08_IO配置汇总.csv` | AI 44 / DI 96 / DO 32 / AO 0，共 172 路 | 172 行 |
| `09_数据库表清单.csv` | `TestData.mdb` 11 表与样例行 | — |
| `10_前面板几何/*.json` | 14 个窗口的控件包围盒（像素 x/y/w/h） | 14 份 |
| `11_索引摘要.json` | lvkit 索引统计与按目录计数 | — |
| `12_产品测控数据库accdb_表清单.csv` | `产品测控数据库.accdb` **37 表**（行数/列名/首行） | 37 行 |
| `13_AIXML统计.csv` | 逐 VI 的控件/常量/节点/结构/调用/隧道统计 | 836 行 |
| `15_协议信号解析定义表_全量.csv` | 协议字典（按 MsgID 分 6 版本 × 收发） | **1869 行** |
| `16_APS系统运行命令表_全量.csv` | 命令 ID / 名称 / 值 / 起始位 / 位长 / 协议版本 / 类别 | **408 行** |
| `17_循环故障码_全量.csv` | 英文信号名 ↔ 中文故障名 ↔ 位序号 | **430 行** |
| `18_HMC码0_全量.csv` / `19_HMC码1_全量.csv` | 50 字节位图定义（第 1–25 / 26–50 字节） | 各 200 行 |
| `20_TDMS实测文件结构.csv` | 4 个真实 TDMS 的端序/版本/段数/组通道/值数/极值 | 4 行 |
| `21_TDMS实测组通道明细.csv` | 逐组通道数、有值通道数、首末通道、每通道值数 | 25 行 |
| `22_TDMS交叉验证.csv` / `23_TDMS交叉验证.json` | 纯 Python 解析器 ↔ npTDMS 的结构/逐值/写入互读对撞 | 15 / 详见 JSON |
| `24_TDMS数值分布统计.csv` | 202510 数值分布：值域/均值/标准差/[0,10]占比/相邻秒相关 | 10 行 |
| `25_AI前12路与TDMS12值假说.csv` | Dev1 ch0–ch11 定义，用于对齐“每通道 12 值” | 12 行 |
| `26_AIXML往返样例.xml` | 由 VI Scripting 生成的 VI 反向导出所得 AIXML（8 行声明） | 8 行 / 744 B |
| `27_能力对比矩阵.csv` | AIXML vs VI Scripting 的 16 维实测对比 | 16 行 |

---

## 3. 完整理解地图（16 个面）

1. **工程骨架**：按文件夹引用的 `.lvproj`，双目标（我的电脑 / NI-PXIe8840-APSC），3 个生成规范（APSC校准 EXE、主 EXE、APSC_IOServerApp rtexe）。
2. **共享变量**：上位机 15 个（`[APSC]APU转速1/2`、`[RIU]打开左/右ATS`、`[设备]开始试验`…），`产品测控状态` 与 `控制器版本` 的 `UseBinding=False`；下位机 `共享变量库.lvlib` 是从「设备运转测控」工程复制来的遗留库，只剩 `是否校准?`。
3. **模块**：上位机 643 VI（协议控制 222 / 测试操作 266 / 429 46 / 设备驱动 45 / 通用模块 35 / 采集控制 26 / 根 3）+ 下位机 85 VI。
4. **界面**：14 个窗口全部还原尺寸与控件；主界面 1910×1140、11 个页签；校准 1187×646、4 页签（AI/DI/AO/DO）；曲线 1899×1111、2 页签。
5. **XControl**：32 个 / 114 个成员 VI，六件套（Data.ctl / State.ctl / Faced / Init / unInit / Read·Write）。写属性=一步 `Bundle By Name`，无算法；`有效字1 Faced` 把 8 个布尔 → 数值 → `Generate User Event("有效字触发")`。
6. **协议（RIU 422）**：帧头 `AA55`，双校验；帧长 全 90/56 · 1B 98/58 · 128/20A/20A_C/2A 128/64；7 个版本可切（另有 090）。T 帧（MsgID 201）逐字节地图见报告二 §2.2。
7. **协议字典**：三条 SQL 串起「版本→帧长→信号偏移」；`协议信号解析定义表` 接收帧 266–295 信号 / 发送帧 20–39。
8. **HMC / 故障码**：HMC 400 条（50 字节位图，4B/4C 各一套）+ 循环故障码 430 条（英文名来自控制器固件）。
9. **429**：神州飞航 AEC429A（PCI-S3），23 个 C API 全封装；4 收 × 8 发；单次读 100 字；含 Label 过滤、时间戳、定时发送。
10. **设备**：TDK GEN 程控电源（COM11 / 9600 / GEN Addr=6）、光盾模块（Modbus RTU，CRC16 0xA001）、起动电机变频器（Init/Write/Read，100 ms，10 次重试）、组播进气加热（234.5.6.7:58432）。
11. **采集**：PXIe-1082 + 8840RT + PXIe-4302（AI32 / Dev7）+ PXI-6515-X4（DI32 / Dev5）+ PXI-6515-X2（DI/DO 32/32 / Dev6）；DAQmx 任务串见 INI。
12. **数据**：双库 —— `TestData.mdb`（11 表，协议字典）+ `产品测控数据库.accdb`（37 表，串口/板卡/通道/曲线/存储/校准台账，密码 `xw137512`）。
13. **存储**：TDMS 建文件（组 `RIU4B接收值/RIU4C接收值`、通道 `[RIU%s]%s，%02d）`、属性 传感器Min/Max/信号100%、另存 Event 整帧）；`02_SaveData.vi` 每 6 次循环写一批（6 个 Case：Rec4B/Rec4C/SaveSend4B/SaveSend4C/Error4B/Error4C，通道名数组 = `[帧号, 数据包识别符, 附加数据段]`）；RT 侧为 NI TDMS Logging 状态机；`筛选保存数据.vi` 按「保存=Y」筛通道。**历史文件（老版本）实测为「日期/试验编号」组 + 「yyyymmdd-HH:MM:SS」秒通道，与大端字节序**，见 `reports/TDMS读写_实测与工具方案.html`。
14. **校验**：`07_校验计算.vi` 对 128 字节做 **Σbyte≡0 且 ⊕byte=0**；`校验和1/2.vi` 对 19 字节子报文做 **XOR(B1..B16)→Byte17、SUM(B0..B17)→Byte18**。
15. **Action 引擎**：`系统支持.llb` 内 36 个 VI（`Action Database/Data/Config Ini/Formular`、`Lv2g TestResource/Board Resource`），接口契约已由全部调用点聚合得出。
16. **All Signal**：运行时建界面的唯一模块 —— 读 `[01 通道维护界面查询]` 按「所属面板」分组、按「控件索引」排序 → `New Tab` → 动态实例化 `.ctl` → 定位。

---

## 4. 关键事实速查

| 项 | 值 |
|---|---|
| 工程版本 | LabVIEW 2018（`LVVersion 18008000`），32-bit |
| 目标 IP | alias `192.168.0.201` / INI `192.168.0.200` / 共享变量 `psp://192.168.0.100`（三处不一致，需现场校正） |
| TCP 端口 | 6001（LV2G 数据服务器） |
| 串口 | **8 个**：COM7/COM8=RIU4B/4C（115200,8,2,1）；COM9/COM10=38400；COM11=程控电源 9600（GEN Addr=6）；COM12=9600；COM13/COM14=115200 |
| 系统 Tag | PC=0、PXI=3（产品 INI）、DEV_PXI=4（下位机 INI） |
| 数据库密码 | `xw137512`（Jet 4.0 / ACE 12.0，`User ID=Admin`） |
| 存储路径 | `F:\测试记录\`、`F:\操作日志`、`E:\下位机数据\`、`C:\TestData`、`\\192.168.0.2\D\testdata_KZQ.tdms` |
| 厂商 | 西安翔迅科技有限责任公司（太白北路 56 号 / 029-88151333），软件版本 V1.0 |

---

## 5. 与仓库原有文档的差异（以本归档为准）

| 旧说法（docs/09 等） | 实证更正 |
|---|---|
| 「1B/4B/4C 是旧代号，已废弃，现行只有 2019/2034」 | **错**。工程内确实并存 7 套版本：全 / 1B / 128 / 20A / 20A_C / 2A / 090，界面可切换，数据库按 MsgID 100–601 分版本存 1869 条信号；2019/2034 是外部文档对 429 协议的另行编号 |
| 「AI 32 在 Dev7、DI 96 = Dev5×64+Dev4×32」 | 存在**两套板卡编号**：CSV 为 Dev1/Dev4/Dev5（旧台架），数据库与 RT INI 为 Dev5/Dev6/Dev7（PXIe-1082 现行）；现场以数据库为准 |
| 「AO 有 1 路」 | **AO = 0 路**，模拟输出全部由 429/串口命令替代 |
| 「数据库只有 accdb」 | **双库**：`TestData.mdb`（11 表，字典）+ `产品测控数据库.accdb`（37 表，台账/配置） |
| 「串口只有 COM7/COM8」 | **8 个端口**，见速查表 |
| 「校准算法未明」 | 已确定：NI `Linear Fit`（最小二乘）+ 公式节点 `y = K*x + b`，要求 ≥3 组样本 |
| 「校验为 CRC16」 | 主体是 **Σ≡0 与 ⊕≡0**；CRC16 仅用于光盾 Modbus |

---

## 6. 原先的唯一边界：`系统支持.llb`（已破解）

**结论：36 个内核 VI 已全部解包，实现级代码已恢复。**

| 难点 | 真相 | 解法 |
|---|---|---|
| lvkit 拒绝 `.llb` | LLB 是资源容器，不是 VI | 用 pylabview 的 `UCRF` 块（"Uncompressed Resource File，存放 LLB 成员"）按 section 拆出 |
| vi2aixml 报 `fBox not read` | 这些 VI 的算术写在 **fBox 公式节点** | 改用 `lvkit generate`，它把 fBox 当表达式求值 |
| 中文字符报 latin-1 错 | lvkit 生成器缺陷（非文件损坏） | 改用 `lvkit describe --format json` 取节点图，再与 AIXML 交叉比对补齐 |

实测：`readRSRC -d --keep-names` → 241 个文件（含图标）→ 过滤出 **46 个真 VI** → `lvkit generate` 成功 **42 个**（Python AST 共 1.0 MB）→ 剩余 8 个用 `describe --format json` 补齐（证据在 `action_engine/describe8/`）。

三工具分工：`vi2aixml` 给常量/Case 标签/调用结构；`lvkit generate` 给 fBox 算术与可执行 Python；`lvkit describe` 给节点图与端子连线。三者交叉一致，无冲突。

补充结论：
- 4 个 `Lv2g TestResource(*)` 的真实数据源是 **`04 软件信息查询总表`（41 列）**，`(APSC)` 额外 `order by 软件ID`
- 装载时一次性算出 Gk/Gb → Kk/Bb → 精度格式 → 板卡索引，缓存进内存表；之后只 `Read Buffer` / `Update Buffer`
- `Test Resource Cluster` / `Sifted Cluster` 是纯 `.ctl` 类型定义，无逻辑
- 系统类型分 7 类：产品参数监测(默认)、产品电流监测、产品指令软控、产品协议位监控、台架信号控制、信号回采指示、缓存参数

由此恢复的核心代码：

```python
# 量程系数（AI，默认帧）
Gk = (SImax - SImin) / (AImax - AImin) ;  Gb = SImin - Gk * AImin
# 量程系数（AO，帧 "AO"）
Gk = (AImax - AImin) / (SImax - SImin) ;  Gb = AImin - Gk * SImin
# 校准系数合成
Kk = Gk * Jk ;  Bb = Jk * Gb + Jb
# 运行期换算
y = Kk*x + Bb
```

数据库门面：`acton 0=Open(读 INI 段)/1=Select(可转置)/2=Update/3=Close`，连接串为 **ODBC**
`Driver={Microsoft Access Driver (*.mdb, *.accdb)};Dbq=%s;Pwd=%s`（这解释了 `.accdb` 为何能直开）。

详见报告 `reports/线级走读（三）_Action引擎源码级还原.html`，代码在 `action_engine/py/`。

---

## 7. 复现

```bash
# 1) 全库索引（728 VI，约 4.5 分钟）
lvkit index "<工程根>" --refresh

# 2) 全量 AIXML（836 个 VI/CTL，约 19 分钟）
python tools/batch_aixml.py

# 3) 单 VI 线级阅读
python tools/view_aixml.py <x.vi.xml>          # 线级树（uid 解析、MacRoman 还原）
python tools/scan_aixml.py <x.vi.xml>          # 调用/常量/属性/分支 汇总

# 4) 统计与导出
python tools/aixml_stats.py                    # → 13_AIXML统计.csv
python tools/dump_index.py <index.db> <outdir> # lvkit 索引 → JSON
python tools/export_csv.py                     # → 01–07 号 CSV

# 5) TDMS 读写（零依赖；大端/小端自适应）
python tools/tdms/tdms_pure.py info  <x.tdms> --values --segments --json out.json
python tools/tdms/tdms_pure.py dump  <x.tdms> --csv out.csv
python tools/tdms/tdms_pure.py write spec.json out.tdms
python tools/tdms/tdms_compare.py               # 与 npTDMS 双向对撞（需 numpy）
python tools/tdms/tdms_export_csv.py            # → 20–22 号 CSV

# 6) VI Scripting 生成器（需 LabVIEW 2018 x86 + 32 位 Python，先清残留进程）
#    详见 reports/VI_Scripting生成器_实测.html
python tools/lvgen/lvgen.py probe
python tools/lvgen/lvgen.py demo  out/Demo_y_eq_kx_plus_b.vi
python tools/lvgen/lvgen.py gk_gb out/Calc_Gk_Gb.vi
```

> AIXML 的控件名按 MacRoman 存储，脚本内已统一做 `s.encode('mac_roman').decode('gbk')` 还原，直接看 XML 会看到乱码。

---

## 8　归档完整性校验（2026-12-13 全面整理）

| 目录 | 实测数量 | 校验方式 |
|---|---|---|
| `reports/` | 9 份主报告 + `legacy_csharp/` 6 份历史报告 | 与桌面 `产品测控软件\*.html` 逐名对比，无缺 |
| `data/` | **26** 个 CSV/JSON/XML + `10_前面板几何/` 14 份 JSON（共 40 文件） | 与 `原工程还原_数据\` 逐名对比；唯一差异是源目录的 `14_AIXML/` 已等价落在 `aixml/`，不重复存放 |
| `aixml/` | **836** 份 XML | 与源 `14_AIXML`、`13_AIXML统计.csv` 的 836 行三处一致 |
| `action_engine/py` | **51** 个 `.py` | 与 `llb_py` 生成物逐名一致（46 个内核 VI + 辅助模块） |
| `action_engine/aixml` | **46** 个 XML | 与 `llb_aixml` 一致，过滤自 LLB 解包出的 241 个文件 |
| `action_engine/describe8` | **8** 份 | lvkit generate 失败（latin-1）的 8 个 VI 的 describe 节点图 |
| `tools/` | 23 个脚本 + `tdms/` 6 个 + `lvgen/`（3 脚本 + 3 个 VI） | 与 `lvread` 临时目录逐名一致 |

数据行数口径：CSV 首行为表头，故 `00_文件清单.csv` 991 行 = 990 文件 + 表头，其余同理。

说明两点：
- `tools/tdms_read.py` 是最早的“字节扫描版”最小解析器，**仅作对照保留**；实际读写用 `tools/tdms/tdms_pure.py`。
- `reports/legacy_csharp/` 的 6 份报告成文于 C# 复刻阶段，其中的设备/协议结论部分已被本归档的报告更新，**冲突时以主报告与 data/ 为准**。
