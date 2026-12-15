# 计量校准后端重构（LabVIEW 2018 / 32-bit）

目标是把原工程里“系统校准(APSC).vi”的数据与系数逻辑拆出来，做成一个只关心后面板功能的可运行模块：
**初始化时从数据库读一次到真正的 LV2 全局变量，后面的查询、拟合、保存全部走全局缓存。**
只做最简的校准控制台，不还原原来的 84 控件界面；事件循环和视觉还原不在本轮范围内。

原工程保持原样，没有覆盖、没有删除原文件。

已另外部署到原工程副本：
[计量校准集成说明](../产品测控软件_校准集成/校准后端集成说明.md)。
该副本中旧 `系统校准(APSC).vi` 保留，新后端与 `CalibConsole.vi` 并行安装，尚未切换菜单入口
（原因见集成说明）。确认控制台后再做入口切换与旧 VI/辅助 VI 归档。

---

## 1. 结果

- 初始化一次读取 **140 条**校准信号（`04 软件信息查询总表`），写入一个真正的 LV2 全局变量。
- `Calib_GetSignal` 和 `Calib_Fit` 内部 **没有任何数据库访问**；初始化完成后，即使把数据库文件移走，信号查询仍然成功（已实测）。
- 原“系统校准(APSC).vi”的 96 个事件/条件帧、84 个前面板控件、动态调用“功能选择.vi / 采集控制.vi”、队列和自动采集循环，在本次后端中全部不保留。
- 拟合：`y = K*x + B` 最小二乘；少于 3 组或 X/Y 长度不一致时 `Valid=false`。
- 保存：同时更新 `04 软件信息查询总表` 和 `01 软件配置表` 的 `校准K/校准B`，并同步更新全局缓存。
- 系数应用：`Calib_Apply` 支持正向 `K*x+B` 与反向 `(y-B)/K`；反向且 `K=0` 时 `Valid=false`。
- 端到端自检 `Test_Calib_E2E.vi` 在 LabVIEW 2018 中实测 **AllPass=True**，耗时约 2.1 s。
- 自带最简后端控制台 `CalibConsole.vi`：第一次循环先初始化缓存，之后用
  `Action=Init/GetSignal/Fit/Save/Apply` + `Execute` 按钮操作；它不依赖旧界面。

详细输出见 [`docs/测试结果.txt`](docs/测试结果.txt)。

---

## 2. 文件清单

| 文件 | 作用 |
|---|---|
| `CalibGlobal.vi` | 真正的 LV2 全局 VI（Instrument Type = Global），唯一控件 `Cache`，类型为 Variant |
| `CalibCacheRead.vi` | 类型化读缓存：全局 Variant → 状态簇 |
| `CalibCacheWrite.vi` | 类型化写缓存：状态簇 → 全局 Variant |
| `Calib_Init.vi` | **唯一读库入口**，把信号表写入全局缓存 |
| `Calib_GetSignal.vi` | 按 `SignalID` 从缓存取一条信号，不访问数据库 |
| `Calib_Fit.vi` | 最小二乘拟合，返回 `K/B/Valid`，不访问数据库 |
| `Calib_SaveCoeff.vi` | 写数据库并同步缓存 |
| `Calib_Apply.vi` | 系数正向/反向应用，`K=0` 反向时返回 `Valid=false` |
| `Test_Calib_E2E.vi` | 端到端自检；**会修改测试库**，请只指向数据库副本 |
| `CalibConsole.vi` | 最简后端控制台；自动初始化，手动执行五类操作 |
| `计量校准重构.lvproj` | 最小工程文件 |
| `aixml/` | 9 个生成型 VI 的 AIXML 源 |
| `tools/build_vi2018.py` | 从 AIXML 重新生成 VI（LV2018 目标） |

状态簇（隐藏实现，由缓存读写 VI 强制类型）：

```
cluster{
    bool     Initialized,
    int32    Count,
    array.2{string} Rows,     // 8 列：ID, 名称, 分组, 单位, K, B, 参数代号, 公式
    string   Source           // 初始化时使用的数据库路径
}
```

为什么全局用 Variant：LabVIEW 2018 的 AIXML composer 不能新建 Global VI，也要求 ShiftReg 必须有初值；
因此用 NI 模板复制出一个真正的全局 VI，再把 `Cache` 控件做成 Variant，由两个类型化包装 VI 负责
“状态簇 ⇄ Variant”的转换。业务 VI 只看到强类型状态簇。

---

## 3. 数据流

```mermaid
flowchart LR
    DB[(产品测控数据库.accdb)]
    INIT[Calib_Init.vi<br/>只在这里读库]
    G[CalibGlobal.vi<br/>LV2 全局 Cache]
    GET[Calib_GetSignal.vi<br/>只读全局]
    FIT[Calib_Fit.vi<br/>纯计算]
    SAVE[Calib_SaveCoeff.vi<br/>写库 + 更新全局]
    TEST[Test_Calib_E2E.vi]

    DB -->|140 条信号| INIT --> G
    G --> GET
    FIT --> SAVE
    SAVE --> G
    GET --> TEST
    INIT --> TEST
    FIT --> TEST
    SAVE --> TEST
```

读库 SQL（固定列，按软件 ID 排序）：

```sql
SELECT 软件ID, 信号名称, 分组简称, 单位, 校准K, 校准B, 参数代号, 公式
FROM [04 软件信息查询总表]
ORDER BY 软件ID;
```

`K` 或 `B` 为空（计算式信号）时按 `K=1, B=0` 处理。数据库路径由 `DBPath` 端子传入，
没有把 `D:\资源配置\...` 写死。

---

## 4. 端子速查

| VI | 输入 | 输出 |
|---|---|---|
| `Calib_Init` | `DBPath`, `Error In` | `Ready`, `Count`, `Error Out` |
| `Calib_GetSignal` | `SignalID`, `Error In` | `Found`, `Signal`（ID/Name/Group/Unit/ParamCode/Formula/K/B）, `Error Out` |
| `Calib_Fit` | `X[]`, `Y[]`, `Error In` | `K`, `B`, `Valid`, `Error Out` |
| `Calib_SaveCoeff` | `SignalID`, `K`, `B`, `DBPath`, `Error In` | `Updated`, `Error Out` |
| `Calib_Apply` | `Value`, `K`, `B`, `Inverse`, `Error In` | `Result`, `Valid`, `Error Out` |
| `Test_Calib_E2E` | `DBPath`, `Error In` | `AllPass`, `Result`, `Error Out` |

集成方式：程序启动时调用一次 `Calib_Init(DBPath=配置库路径)`；之后界面或上层模块只调用
`Calib_GetSignal`、`Calib_Fit`、`Calib_SaveCoeff`、`Calib_Apply`。不要在每个事件分支里重复初始化。
`CalibConsole.vi` 的第一轮循环会自动完成这次初始化。

---

## 5. 本次删掉的东西

| 原“系统校准(APSC).vi” | 重构后 |
|---|---|
| 96 个条件/事件帧组成的巨型事件状态机 | 5 个单一职责的后端 VI |
| 84 个前面板控件、Tab、表格、曲线 | 仅函数所需的 I/O（测试 VI 额外输出一个结果簇） |
| 每次信号切换时调用 `Lv2g TestResource(APSC).vi` 读库 | 初始化一次，之后读全局 |
| 动态打开“功能选择.vi / 采集控制.vi” | 删除；不依赖 UI |
| 禁用/隐藏/重复的界面分支 | 不重构、不迁入新模块 |
| 全局 QuitFlag、队列消息、Set Busy 等界面辅助 | 删除 |

原 VI 仍然保留在原有工程中作为对照，没有在本轮做“删除旧文件”的动作；确认新模块可接入后，
再在原工程里替换并清理旧校准 VI、旧的 `Lv2g` 直读路径和仅剩包装作用的辅助 VI。

---

## 6. 范围边界（诚实说明）

本模块覆盖的是计量校准的**数据/系数后端**：

- 已经具备：信号资源缓存、信号查询、最小二乘拟合、系数保存（数据库 + 缓存）、正向/反向系数应用、错误透传、自检。
- 尚未迁入：硬件实时采集值读取（原 VI 从 `Fun Global(APSC).vi` 的缓冲区取 AI/DI/AO/DO 当前值）、
  逐点“添加采集值与实际值”的界面状态管理、主程序的多窗口导航。
  这些依赖运行时缓冲区/硬件，由上一层把样本数组直接交给 `Calib_Fit` 即可。
- `CalibConsole.vi` 是最简后端控制台，不是原校准界面的界面复刻；其 X/Y 需要手工输入或由外部传入。
- 只验证了 LabVIEW 2018 32-bit；2026 未测试。
- `Test_Calib_E2E.vi` 会把测试库里的 `AInum001` 改成 `K=2.5, B=1.2`。**请先把数据库复制一份再运行。**

---

## 7. 运行自检

1. 复制一份数据库，例如：

   ```powershell
   Copy-Item "原有工程\产品测控数据库.accdb" "C:\temp\calib_test.accdb"
   ```

2. 在 LabVIEW 2018 中打开 `Test_Calib_E2E.vi`，把 `DBPath` 设为副本路径，运行。
3. 期望 `AllPass=True`、`Error Out` 无错误，`Result` 中 `Ready/FoundBefore/ValidFit/Updated/FoundAfter/Ready2/FoundDb` 均为 True，
   `Count/Count2` 为 140，拟合及保存后的 K/B 为 2.5 / 1.2。

也可以在装好 LabVIEW 2018 的机器上直接运行 `Test_Calib_E2E.vi`；工程文件已列出全部 VI。

### 7.1 后端控制台

`CalibConsole.vi` 是给后面板功能验证用的最简控制台，不是原界面的外观复刻：

1. 打开 `CalibConsole.vi`，把 `DBPath` 指向数据库副本；
2. 运行后第一轮循环自动初始化（`Booted/Ready/Count` 确认结果）；
3. 在 `Action` 中选择 `Init / GetSignal / Fit / Save / Apply`，填好输入后置 `Execute=true`；
   - `GetSignal`：填 `SignalID`，读 `Found`、`Signal`，并回填 `K/B`；
   - `Fit`：填 `X[]`、`Y[]`，读回 `K/B/Valid`；
   - `Save`：用当前 `SignalID/K/B/DBPath` 保存；
   - `Apply`：用 `Value/K/B/Inverse` 做正向或反向计算；
4. 按 `Stop` 退出控制台。

`X[]/Y[]` 目前由人工输入或外部传入；自动采集值尚未接入这个控制台。

---

## 8. 重新生成

```powershell
python ".\tools\build_vi2018.py"
```

默认使用本机 `C:\Users\heiyashi\labview-mcp\bin` 下的 `pylabview` 与 `aixml2vi.py`，
LabVIEW 根目录为 2018 安装目录；可用 `LABVIEW2018_ROOT`、`AIXML2VI`、`PYLVIEW_PYTHON`
三个环境变量覆盖。构建用临时 ASCII 目录，生成成功后回写本目录。
`CalibGlobal.vi` 是二进制依赖，需要保留；composer 不能从 AIXML 创建 Global VI。

---

## 9. 下一步建议

1. 在“产品测控软件_校准集成”里先试用并验收 `CalibConsole.vi`；
2. 确认后再把旧校准入口（菜单/多窗口导航）切到新控制台，并归档旧 `系统校准(APSC).vi`
   和只剩旧界面在用的 `线性拟合.vi` / `初始化信号信息CTL.vi`；
3. 把实时缓冲值（AI/DI/AO/DO）接入一个独立数据总线，再把样本数组交给 `Calib_Fit`；
4. 同一套“初始化一次 → 全局缓存 → 模块只读缓存”的模式推广到登录、板卡自检、参数监控；
5. 再按字节零引用 + LabVIEW 加载体检的方式，对原工程做第二轮死代码清理。
