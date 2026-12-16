# 原工程 VI → C# 对照清单

> 扫描 `产品测控软件 - 副本\上位机程序` 下全部 .vi/.ctl：**645** 个，逐个给出对应 C# 文件与核对状态；下位机程序另有 **81** 个，不在上位机复刻范围（标记 —）。

## 0. 状态口径（别把 ◐ 当 ✅）

| 标记 | 含义 |
|---|---|
| ✅ | **已逐条核对**：几何、事件帧、数据流都对着原 VI 比过 |
| ◐ | **等效实现**：C# 有对应功能，但没逐 VI 逐帧比对，可能漏分支 |
| ○ | **仅界面重绘**：只复刻外观/位置，行为由 C# 侧另写 |
| ✗ | **未实现**：明确缺口 |
| — | **不适用**：下位机 FPGA、厂商自带库、纯模板 |

## 1. 统计

| 状态 | 数量 | 占比 |
|---|---|---|
| ✅ | 8 | 1.2% |
| ◐ | 388 | 60.2% |
| ○ | 201 | 31.2% |
| ✗ | 48 | 7.4% |
| 合计 | 645 | 100% |

按子系统：

| 子系统 | 总数 | ✅ | ◐ | ○ | ✗ |
|---|---|---|---|---|---|
| （上位机根） | 1 | 1 | 0 | 0 | 0 |
| 429通信 | 47 | 0 | 47 | 0 | 0 |
| 采集控制 | 10 | 0 | 10 | 0 | 0 |
| 测试操作 | 291 | 5 | 183 | 55 | 48 |
| 设备驱动 | 38 | 0 | 38 | 0 | 0 |
| 通用模块 | 37 | 1 | 36 | 0 | 0 |
| 协议控制 | 221 | 1 | 74 | 146 | 0 |

## 2. 明确缺口（✗，共 48 条）

| VI | 说明 |
|---|---|
| 测试操作\光盾模块\char to hex.vi | ✗ 未实现：光盾模块 |
| 测试操作\光盾模块\CRC(16).vi | ✗ 未实现：光盾模块 |
| 测试操作\光盾模块\光盾控制组包.vi | ✗ 未实现：光盾模块 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate CSV File(AI).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate CSV File(AO).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate CSV File(DI).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate CSV File(DO).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate Order Num(AI).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate Order Num(AO).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate Order Num(DI).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate Order Num(DO).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate SigID(AI).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate SigID(AO).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate SigID(DI).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Generate SigID(DO).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Obtain Board Resource(AI).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Obtain Board Resource(AO).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Obtain Board Resource(DI).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\CSV文件生成器(APSC)\Obtain Board Resource(DO).vi | ✗ 未实现：CSV 生成器 |
| 测试操作\支持文件\Formula(Program)\_StrArrToULStrArr.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\_StrToULStr.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\Action_Formular.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\Analysis_StdFun.vi.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\Analysis_UsrDefinedFun.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\Formula.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\Formula_PXI.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\GetArrayMaxOrMinValue.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\GetVariable_StdFun&&Index.vi.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\GetVariable_StdFun.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\GetVariable_UsrDefinedFun.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\GetVariableIndex_StdFun.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\LV2G_PXI_AICfg.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\OperatorCheck.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\ParameterKindRgularCheck.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\ParameterNameRgularCheck.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\ParameterOK.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\Prameter&&OperatorCheck_StdFun.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\PressureToHeight.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\SiftedByParameterType.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\UsrDefCtrl_FormularProperty.ctl | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\UsrDefCtrl_FormulaType.ctl | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\UsrDefinedVariableToStdVariable.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\VariableIsDefined.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Formula(Program)\变量索引转公式解析变量命名.vi | ✗ 未实现：公式引擎/参数配置 |
| 测试操作\支持文件\Log File\Action Log File ( 产品参数记录 ).vi | ✗ 未实现：产品/软件参数记录日志 |
| 测试操作\支持文件\Log File\Action Log File ( 软件参数记录 ).vi | ✗ 未实现：产品/软件参数记录日志 |
| 测试操作\支持文件\Log File\Action Log File States.ctl | ✗ 未实现：产品/软件参数记录日志 |
| 测试操作\支持文件\Log File\Action Log File.vi | ✗ 未实现：产品/软件参数记录日志 |

## 3. 已逐条核对（✅，共 8 条）

| VI | C# 对应 | 说明 |
|---|---|---|
| 测试操作\产品参数监控.vi | 13b_Panels.cs、23_VarMonitor.cs | ✅ 已核对（MonRoot 逐条） |
| 测试操作\产品参数曲线.vi | 13e_Curve.cs | ✅ 已核对（1930×1395 重建） |
| 测试操作\系统校准(APSC).vi | 13c_Calib.cs | ✅ 已核对（四页几何+事件帧） |
| 测试操作\支持文件\Max Line Value\Action Line MAX Val States.ctl | 13e_Curve.cs | ✅ 已核对（最大值/在时刻取法） |
| 测试操作\支持文件\Max Line Value\Action Max Line Value.vi | 13e_Curve.cs | ✅ 已核对（最大值/在时刻取法） |
| 通用模块\01_系统支持\Write log.vi | 00_Common.cs（App.Log） | ✅ 已对齐（应用程序\试验日志.log，%H:%M:%S%1u） |
| 系统初始化.vi | 01_Init.cs | ✅ 已核对（初始化 11 步/数据库/版本） |
| 协议控制\RIU总线_MainVI.vi | 14_FaithfulMain.cs、13b_Panels.cs | ✅ 已核对（11 页签几何+控件） |

## 4. 按目录明细（逐条打勾用）

### 上位机程序（根）（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 系统初始化.vi | 01_Init.cs | ✅ 已核对（初始化 11 步/数据库/版本） |

### 429通信（10）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 0c064.vi | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |
| 0c070.vi | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |
| 429 DataHander.vi | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |
| 429 DataSender.vi | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |
| 429 GenNumber.vi | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |
| 429 ParseASCII.vi | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |
| 429_88_Main.vi | 13d_Comm429.cs | ◐ 界面已重建；发送参数回写未接 |
| 429GV.vi | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |
| DateToBoolArray.vi | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |
| 接收列表列首.ctl | 07_Arinc429.cs | ◐ 等效实现（收发/解析/码表） |

### 429通信\神州飞航429_88（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Demo429_88.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Init429_88.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Recv429_88.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Trans429_88.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |

### 429通信\神州飞航429_88\AEC429_PCI_88S3\VIs（33）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Add Time Tag.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Close.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Enable Timer Mode.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| External Trigger Enable.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Get Card SN.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Get Card Type.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Inner Trigger Enable.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Num To Send.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Open.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Reset Rx FIFO.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Reset Tx FIFO.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Reset.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Rx FIFOSTR.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Rx Len.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Rx Read.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Rx Start.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Delay Time.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Event.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Inner Trigger Period.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Int Mask Reg.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Label Filter.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Rx Cfg Word.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Trigger Depth.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Trigger Level.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Tx Cfg Word.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Set Word Interval.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Start Label Filter.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Trigger Cnt.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Tx FIFOSTR.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Tx Len.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Tx Start.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Tx Write.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |
| Word Convert En.vi | 18_Devices.cs（厂商 DLL P/Invoke） | ◐ 驱动封装，未实机验证 |

### 采集控制\支持文件（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Obtain Date And Time.vi | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |
| Send Msg Pack.vi | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |

### 采集控制\支持文件\Bus Protocol VIs\01.TCP VIs（6）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 01.Msg Cluster.ctl | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |
| 01.TCP Msg Cluster.ctl | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |
| 01.TCP Msg.CmdType.ctl | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |
| 01.TCP Msg.Status.ctl | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |
| 01.TCP Msg.SysTag.ctl | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |
| 03.PackMsg[TCP].vi | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |

### 采集控制\支持文件\Bus Protocol VIs\02.General VIs（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 00.Msg Parity Check 01.vi | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |
| 00.字符串转十六进制.vi | 19_PxiLink.cs、20_Services.cs | ◐ 采集线程等效，无硬件走模拟 |

### 测试操作（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 产品参数监控.vi | 13b_Panels.cs、23_VarMonitor.cs | ✅ 已核对（MonRoot 逐条） |
| 产品参数曲线.vi | 13e_Curve.cs | ✅ 已核对（1930×1395 重建） |
| 电子控制器协议版本选择.vi | 14_FaithfulMain.cs | ◐ 主界面行为等效 |
| 起动电机控制.vi | 14_FaithfulMain.cs | ◐ 主界面行为等效 |
| 系统校准(APSC).vi | 13c_Calib.cs | ✅ 已核对（四页几何+事件帧） |

### 测试操作\光盾模块（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| char to hex.vi | （无） | ✗ 未实现：光盾模块 |
| CRC(16).vi | （无） | ✗ 未实现：光盾模块 |
| 光盾控制组包.vi | （无） | ✗ 未实现：光盾模块 |

### 测试操作\支持文件（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| PingIP.vi | （待归类） | ◐ 未逐条核对 |
| 存储状态监控.vi | （待归类） | ◐ 未逐条核对 |

### 测试操作\支持文件\[试验流程][分系统](Program)（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| [Demo][Receive].vi | （待归类） | ◐ 未逐条核对 |
| Reiceve.vi | （待归类） | ◐ 未逐条核对 |
| 分系统.vi | （待归类） | ◐ 未逐条核对 |

### 测试操作\支持文件\Action(Mode)（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Action States.ctl | 22_Commands.cs | ◐ 操作命令等效 |
| Action(Demo).vi | 22_Commands.cs | ◐ 操作命令等效 |
| Action(Mode).vi | 22_Commands.cs | ◐ 操作命令等效 |

### 测试操作\支持文件\AI Debug(Program)（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Tables_Action.vi | 23_VarMonitor.cs | ◐ 变量监视等效 |
| Tables_Init.vi | 23_VarMonitor.cs | ◐ 变量监视等效 |
| VI_Init_AIDebug.vi | 23_VarMonitor.cs | ◐ 变量监视等效 |

### 测试操作\支持文件\All Signal（27）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| AI Member.Unit Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| AI Member.Val Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| AO Member.Unit[0] Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| AO Member.Val Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Auto FP Conf.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| AutoFP.ctl | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Cluster Elements Disabled.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Cluster Elements Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Device Type Cluster.ctl | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| DI Member.Val Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Diagram(Mode).vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| DO Member.Unit[0] Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| DO Member.Unit[1] Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| DO Member.Val Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Get Father Cluster Handle.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Lv2g Device Type DB buffer.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Main(FrontPanel).vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Member.Name Init.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| New Sub Cluster.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| New Tab.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| New VI.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Obtain Ctrl Refnum & Index.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Obtain Tab Config.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Obtain Unit Array.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Obtain Unit.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Obtain User Ctrl Path.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |
| Tag.vi | 17_IoConfig.cs、23_VarMonitor.cs | ◐ 信号表/换算已实现 |

### 测试操作\支持文件\Convert VIs(Mode)（12）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| DBL Array To Str Array.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Precision Format String.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str Array To DBL Array.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str Array To I32 Array.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str Array To U32 Array.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str Array To U8 Array.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str To DBL.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str To I32.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str To U32.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str To U8.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str YorT Array To Bool Array.vi | 17_IoConfig.cs | ◐ 量程换算等效 |
| Str YorT Array To Bool.vi | 17_IoConfig.cs | ◐ 量程换算等效 |

### 测试操作\支持文件\CSV文件生成器(APSC)（16）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Generate CSV File(AI).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate CSV File(AO).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate CSV File(DI).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate CSV File(DO).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate Order Num(AI).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate Order Num(AO).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate Order Num(DI).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate Order Num(DO).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate SigID(AI).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate SigID(AO).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate SigID(DI).vi | （无） | ✗ 未实现：CSV 生成器 |
| Generate SigID(DO).vi | （无） | ✗ 未实现：CSV 生成器 |
| Obtain Board Resource(AI).vi | （无） | ✗ 未实现：CSV 生成器 |
| Obtain Board Resource(AO).vi | （无） | ✗ 未实现：CSV 生成器 |
| Obtain Board Resource(DI).vi | （无） | ✗ 未实现：CSV 生成器 |
| Obtain Board Resource(DO).vi | （无） | ✗ 未实现：CSV 生成器 |

### 测试操作\支持文件\Formula(Program)（25）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| _StrArrToULStrArr.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| _StrToULStr.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| Action_Formular.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| Analysis_StdFun.vi.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| Analysis_UsrDefinedFun.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| Formula.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| Formula_PXI.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| GetArrayMaxOrMinValue.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| GetVariable_StdFun&&Index.vi.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| GetVariable_StdFun.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| GetVariable_UsrDefinedFun.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| GetVariableIndex_StdFun.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| LV2G_PXI_AICfg.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| OperatorCheck.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| ParameterKindRgularCheck.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| ParameterNameRgularCheck.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| ParameterOK.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| Prameter&&OperatorCheck_StdFun.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| PressureToHeight.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| SiftedByParameterType.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| UsrDefCtrl_FormularProperty.ctl | （无） | ✗ 未实现：公式引擎/参数配置 |
| UsrDefCtrl_FormulaType.ctl | （无） | ✗ 未实现：公式引擎/参数配置 |
| UsrDefinedVariableToStdVariable.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| VariableIsDefined.vi | （无） | ✗ 未实现：公式引擎/参数配置 |
| 变量索引转公式解析变量命名.vi | （无） | ✗ 未实现：公式引擎/参数配置 |

### 测试操作\支持文件\General(Mode)（22）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Calculate Signal Index Array.vi | 00_Common.cs | ◐ 通用函数等效 |
| Calculate Signal Index.vi | 00_Common.cs | ◐ 通用函数等效 |
| Creat Folder.vi | 00_Common.cs | ◐ 通用函数等效 |
| Defer Pannel Updates.vi | 00_Common.cs | ◐ 通用函数等效 |
| File is Existent.vi | 00_Common.cs | ◐ 通用函数等效 |
| FP ransparency 0 To 100.vi | 00_Common.cs | ◐ 通用函数等效 |
| FP Transparency 100 To 0.vi | 00_Common.cs | ◐ 通用函数等效 |
| Get StrArr Repeat Element.vi | 00_Common.cs | ◐ 通用函数等效 |
| Get String Height & Width.vi | 00_Common.cs | ◐ 通用函数等效 |
| Obain Monitor Info.vi | 00_Common.cs | ◐ 通用函数等效 |
| Obtain Absolute Path.vi | 00_Common.cs | ◐ 通用函数等效 |
| Obtain CCluster Refnum.vi | 00_Common.cs | ◐ 通用函数等效 |
| Obtain File Path.vi | 00_Common.cs | ◐ 通用函数等效 |
| Obtain FP Ctrl Refnum.vi | 00_Common.cs | ◐ 通用函数等效 |
| Obtain Relative Path.vi | 00_Common.cs | ◐ 通用函数等效 |
| Obtain Resource File Path.vi | 00_Common.cs | ◐ 通用函数等效 |
| Obtain Time String.vi | 00_Common.cs | ◐ 通用函数等效 |
| ShutDownByRemote.vi | 00_Common.cs | ◐ 通用函数等效 |
| SigName(Unit).vi | 00_Common.cs | ◐ 通用函数等效 |
| SigName(Unit)Array.vi | 00_Common.cs | ◐ 通用函数等效 |
| Sine Generator.vi | 00_Common.cs | ◐ 通用函数等效 |
| X乘以Y的N次方.vi | 00_Common.cs | ◐ 通用函数等效 |

### 测试操作\支持文件\Ini File VIs(Mode)（8）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Action Config Ini.vi | 00_Common.cs | ◐ Ini 读写等效 |
| Cache2D.vi | 00_Common.cs | ◐ Ini 读写等效 |
| Cfg_E2E.vi | 00_Common.cs | ◐ Ini 读写等效 |
| Cfg_GetSystem.vi | 00_Common.cs | ◐ Ini 读写等效 |
| Ini Cluster.ctl | 00_Common.cs | ◐ Ini 读写等效 |
| Read SysConfig Ini.vi | 00_Common.cs | ◐ Ini 读写等效 |
| ReadIni.vi | 00_Common.cs | ◐ Ini 读写等效 |
| Sys_INI_Init.vi | 00_Common.cs | ◐ Ini 读写等效 |

### 测试操作\支持文件\Log File（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Action Log File ( 产品参数记录 ).vi | （无） | ✗ 未实现：产品/软件参数记录日志 |
| Action Log File ( 日志 ).vi | 00_Common.cs（App.Log） | ◐ 试验日志通道已落盘，参数记录通道未接 |
| Action Log File ( 软件参数记录 ).vi | （无） | ✗ 未实现：产品/软件参数记录日志 |
| Action Log File States.ctl | （无） | ✗ 未实现：产品/软件参数记录日志 |
| Action Log File.vi | （无） | ✗ 未实现：产品/软件参数记录日志 |

### 测试操作\支持文件\Main Parameter（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Action Main Parameter States.ctl | 17_IoConfig.cs | ◐ 主参数表等效 |
| Action MainParameter.vi | 17_IoConfig.cs | ◐ 主参数表等效 |
| Lv2g Main Parameter.vi | 17_IoConfig.cs | ◐ 主参数表等效 |
| Main Parameter Cluster.ctl | 17_IoConfig.cs | ◐ 主参数表等效 |
| Obtain MParameter SigName.vi | 17_IoConfig.cs | ◐ 主参数表等效 |

### 测试操作\支持文件\Max Line Value（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Action Line MAX Val States.ctl | 13e_Curve.cs | ✅ 已核对（最大值/在时刻取法） |
| Action Max Line Value.vi | 13e_Curve.cs | ✅ 已核对（最大值/在时刻取法） |

### 测试操作\支持文件\Sys Msg VIs(Mode)（10）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 01.All Message Queues.ctl | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 01.Message Cluster.ctl | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 02.Del Q Element.vi | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 02.Obtain Message Queue.vi | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 02.Q manager.vi | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 03.Create All Message Queues.vi | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 03.Dequeue Message.vi | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 03.Empty Message.vi | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 03.Enqueue Message.vi | 21_Dialogs.cs | ◐ 弹窗/提示等效 |
| 03.Lv2g All Message Queues.vi | 21_Dialogs.cs | ◐ 弹窗/提示等效 |

### 测试操作\支持文件\Tools Bar(Program)（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Tools Bar Init.vi | 14_FaithfulMain.cs | ◐ 工具栏等效 |
| 获取前面板图像.vi | 14_FaithfulMain.cs | ◐ 工具栏等效 |

### 测试操作\支持文件\XYGraph Line（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Action XYGraph Line States.ctl | 13e_Curve.cs、05_Calib.cs | ◐ 等效绘制 |
| Action XYGraph Line.vi | 13e_Curve.cs、05_Calib.cs | ◐ 等效绘制 |

### 测试操作\支持文件\XYGraph VIs(Program)（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Action XYGraph States.ctl | 13e_Curve.cs、05_Calib.cs | ◐ 等效绘制 |
| Action XYGraph.vi | 13e_Curve.cs、05_Calib.cs | ◐ 等效绘制 |
| Lv2g XYGraph Table.vi | 13e_Curve.cs、05_Calib.cs | ◐ 等效绘制 |
| XYGraph Cluster.ctl | 13e_Curve.cs、05_Calib.cs | ◐ 等效绘制 |
| XYGraph Init.vi | 13e_Curve.cs、05_Calib.cs | ◐ 等效绘制 |

### 测试操作\支持文件\编辑主屏&&波形参数(Program)（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 初始化树.vi | 21_Dialogs.cs | ◐ 对话框等效 |

### 测试操作\支持文件\程控电源控制（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| PowerCTR.vi | 18_Devices.cs | ◐ TDK 电源封装，无硬件走模拟 |
| 电源按钮交互.vi | 18_Devices.cs | ◐ TDK 电源封装，无硬件走模拟 |
| 电源输出 (子VI).vi | 18_Devices.cs | ◐ TDK 电源封装，无硬件走模拟 |

### 测试操作\支持文件\串口\串口调试助手(单)（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| SystemSerials.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| 串口调试助手.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| 获取本机串口资源.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |

### 测试操作\支持文件\串口\串口调试助手(双)（8）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Global[串口调试助手].vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| Main.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| UpDateMsg.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| 串口调试助手1.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| 串口调试助手2.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| 串口调试助手3.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| 获取本机串口资源[串口调试助手].vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| 数组排序.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |

### 测试操作\支持文件\串口\串口解析（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| COM Msg Parity Check.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| Generate Parity.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |
| ReceiveBuffer.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |

### 测试操作\支持文件\串口操作（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 串口操作LV2.vi | 18_Devices.cs | ◐ 串口已封装，无硬件走模拟 |

### 测试操作\支持文件\分系统实验(Program)（7）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| GetValue.vi | 15_SimEngine.cs、26_SharedVarBinding.cs | ◐ 试验流程状态机等效 |
| 波形最大值与最小值.vi | 15_SimEngine.cs、26_SharedVarBinding.cs | ◐ 试验流程状态机等效 |
| 初始化曲线名称簇.vi | 15_SimEngine.cs、26_SharedVarBinding.cs | ◐ 试验流程状态机等效 |
| 初始化数据显示簇.vi | 15_SimEngine.cs、26_SharedVarBinding.cs | ◐ 试验流程状态机等效 |
| 缓冲区[XYGraph].vi | 15_SimEngine.cs、26_SharedVarBinding.cs | ◐ 试验流程状态机等效 |
| 获取信号类型.vi | 15_SimEngine.cs、26_SharedVarBinding.cs | ◐ 试验流程状态机等效 |
| 求信号%.vi | 15_SimEngine.cs、26_SharedVarBinding.cs | ◐ 试验流程状态机等效 |

### 测试操作\支持文件\复合数值显示（26）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| [属性读取]背景色.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性读取]范围.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性读取]告警.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性读取]基本.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性读取]简称可见？.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性读取]全控件警示？.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性读取]闪烁.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性读取]数值颜色.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性写入]背景色.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性写入]范围.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性写入]告警.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性写入]基本.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性写入]简称可见？.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性写入]全控件警示？.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性写入]闪烁.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| [属性写入]数值颜色.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 方法.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 复合数值控件范围属性.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 复合数值控件基本属性.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 复合数值控件控件背景色属性.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 复合数值控件属性.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 复合数值控件数值颜色属性.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 数值背景颜色.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 数值范围枚举.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 外观.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |

### 测试操作\支持文件\复合数值显示\复合数值显示（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 数据.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 状态.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |

### 测试操作\支持文件\系统校准(Program)（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 初始化信号信息CTL.vi | （待归类） | ◐ 未逐条核对 |
| 线性拟合.vi | （待归类） | ◐ 未逐条核对 |

### 测试操作\支持文件\协议操作（45）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 422Receive.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 422解析.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| Init_CTL_DI&DOtable.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| Init_CTL_串口号.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| Pd_LV2Global_APSCWorkingCMDWorld.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| Pd_RIUSendMsgUpack.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| Pd_WorkingMsgUpack.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| TDMS浏览器.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 报文int16处理.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 表格颜色.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 产品协议位状态监控buffer.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 创建TDMS.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 创建存储文件夹.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 打包查询报文.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 打包握手报文.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 打包闲时报文.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 打包应答报文.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 丢失帧计数_4B.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 丢失帧计数_4C.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 发送数据解析.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 附加数据段标题更新.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 改变标题.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 故障索引.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 获取年月日.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 获取时分秒.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 获取树项名.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 计数器_4B.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 界面渐变透明.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 界面渐变显示.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 路径处理.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 命令解析.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 设备类型.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 树导航.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 数据解析.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 数据库连接字符串.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 数值计算.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 数值计算_有符号.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 刷新表格数据.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 维护数据包解析.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 位状态改变转文本行.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 显示到界面.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 校验和1.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 校验和2.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 延迟前面板更新.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 字符串删除空格.vi | 08_Protocol.cs | ◐ 组帧/解析等效 |

### 测试操作\支持文件\协议操作\CTL（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 接收内容解析簇.ctl | 08_Protocol.cs | ◐ 组帧/解析等效 |
| 模拟量_4B.ctl | 08_Protocol.cs | ◐ 组帧/解析等效 |

### 测试操作\支持文件\状态栏操作（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| State bar操作.vi | 14_FaithfulMain.cs | ◐ 状态栏等效 |

### 测试操作\支持文件\子面板(Program)（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 辅助发电机负载.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 辅助液压泵负载.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 环控引气负载.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 燃油供给设备.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |

### 测试操作\支持文件\子面板(Program)\支持文件（23）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| DataBaseBuffer_APSC参数面板.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| DataBaseBuffer_环控引气电负载.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| DataBaseBuffer_燃油供给设备.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| DataBaseBuffer_应辅发电机.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| DataBaseBuffer_应辅液压泵.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| Lv2Global_YeYaFuZai.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化AO控件_环控引气.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化AO控件_燃油供油.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化AO控件_应辅发电机.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化AO控件_应辅液压.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化DO控件_环控引气.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化DO控件_燃油供油.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化DO控件_应辅发电机.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化DO控件_应辅液压.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化获得AI_Value引用_环控引气.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化获得AI_Value引用_燃油供油.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化获得AI_Value引用_应辅发电机.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化获得AI_Value引用_应辅液压.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化获得DO_Value引用_环控引气.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化获得DO_Value引用_燃油供油.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化获得DO_Value引用_应辅发电机.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 初始化获得DO_Value引用_应辅液压.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |
| 设备状态[环控引气负载].vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘 |

### 设备驱动\LabSQL（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| SQL Fetch Data (GetString).vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |

### 设备驱动\LabSQL\Command（10）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| ADO Command Create.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Destroy.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Execute.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Get Integer Parameter Value.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Get Parameters.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Set Active Connection.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Set Command Text.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Set Paramter Value.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Set Stored Procedure Text.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Command Set String Parameter Value.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |

### 设备驱动\LabSQL\Connection（10）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| ADO Connection Begin Transaction.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Close.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Commit Transaction.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Create.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Destroy.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Execute.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Open.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Rollback Transaction.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Set Mode.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Connection Set Timeout.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |

### 设备驱动\LabSQL\Recordset（17）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| ADO Fields Get Count.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Fields Item.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Item Value.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset BOF.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset Cache Size.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset Close.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset Create.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset Destroy.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset EOF.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset Get Fields.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset GetString.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset Move.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset MoveFirst.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset MoveLast.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset MoveNext.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset Open.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |
| ADO Recordset RecordCount.vi | 01_Init.cs（OleDb/ACE） | ◐ 数据库访问已用 OleDb 等效 |

### 通用模块\01_系统支持（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Glo_全局变量.vi | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |
| Global Variable.vi | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |
| Write log.vi | 00_Common.cs（App.Log） | ✅ 已对齐（应用程序\试验日志.log，%H:%M:%S%1u） |

### 通用模块\01_系统支持\配置全局（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Glo_配置缓存2D.vi | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |

### 通用模块\01_系统支持\自定义控件（6）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Ctrl_数据库_表格字段_01用户管理.ctl | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |
| Ctrl_用户管理_确认.ctl | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |
| Ctrl_用户管理_完成.ctl | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |
| Ctrl_用户管理_用户权限.ctl | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |
| Ctrl_用户管理_用户信息.ctl | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |
| Ctrl_用户管理_重置.ctl | 00_Common.cs | ◐ 等效实现（.NET 原生替代） |

### 通用模块\02_启动界面（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Start up VI.vi | 01_Init.cs、21_Dialogs.cs | ◐ 启动画面等效 |

### 通用模块\03_用户登录（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 登录.vi | 02_Login.cs | ◐ 已实现（登录校验走数据库） |

### 通用模块\04_板卡自检（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 板卡自检.vi | 03_Board.cs | ◐ 已实现（无硬件走模拟） |

### 通用模块\04_板卡自检\支持控件（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| HW validation.ctl | 03_Board.cs | ◐ 已实现（无硬件走模拟） |
| validation status.ctl | 03_Board.cs | ◐ 已实现（无硬件走模拟） |

### 通用模块\04_板卡自检\支持子VI（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| HW validation Init.vi | 03_Board.cs | ◐ 已实现（无硬件走模拟） |
| HW validation operation.vi | 03_Board.cs | ◐ 已实现（无硬件走模拟） |
| self validation status.vi | 03_Board.cs | ◐ 已实现（无硬件走模拟） |
| 硬件板卡查询.vi | 03_Board.cs | ◐ 已实现（无硬件走模拟） |

### 通用模块\04_板卡自检\支持子VI\HW validation（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| HW validation dynmaic.vi | 03_Board.cs | ◐ 已实现（无硬件走模拟） |

### 通用模块\05_用户管理（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 用户管理.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |

### 通用模块\05_用户管理\SubVIs（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| VI_用户管理_查看用户_查看用户信息.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_检索所有可用用户.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| 更新登陆次数以及时间.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |

### 通用模块\05_用户管理\删除用户（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| VI_用户管理_删除用户_更新数据库.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_删除用户_删除确定.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_删除用户_设置删除用户表格.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |

### 通用模块\05_用户管理\修改密码（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Ctrl_用户管理_修改密码.ctl | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_修改密码_更新数据库.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_修改密码_设置用户名.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_修改密码_修改密码完成.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_修改密码_重置其他控件.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |

### 通用模块\05_用户管理\增加用户（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Ctrl_用户管理_增加用户.ctl | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_增加用户_更新数据库.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_增加用户_增加用户完成.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |
| VI_用户管理_增加用户_重置其他控件.vi | 21_Dialogs.cs | ◐ 已实现（用户增删改） |

### 通用模块\06_关于（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 关于.vi | 21_Dialogs.cs | ◐ 已实现 |

### 协议控制（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| RIU总线_MainVI.vi | 14_FaithfulMain.cs、13b_Panels.cs | ✅ 已核对（11 页签几何+控件） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APS运行命令字.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 发送值.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 信号偏移.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC飞机状态字(1B)（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 飞机状态字  Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 飞机状态字  uInit(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 飞机状态字 Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 飞机状态字 Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 飞机状态字 State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC飞机状态字(1B)\飞机状态字触发（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 飞机状态字触发 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC飞机状态字(1B)\飞机状态字偏移（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 飞机状态字偏移 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 飞机状态字偏移 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC飞机状态字(1B)\飞机状态字信号名称（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 飞机状态字信号名称read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 飞机状态字信号名称write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC飞机状态字(1B)\飞机状态字值（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 飞机状态字值 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 飞机状态字值 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC模拟量(1B)（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC模拟量 Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC模拟量 Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC模拟量 Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC模拟量 State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC模拟量 uInit(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC模拟量(1B)\APSC模拟量触发（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC模拟量触发 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC模拟量(1B)\APSC模拟量偏移（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC模拟量偏移 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC模拟量偏移 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC模拟量(1B)\APSC模拟量信号名称（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC模拟量信号名称read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC模拟量信号名称write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC模拟量(1B)\APSC模拟量值（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC模拟量 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC模拟量 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC通讯故障字(1B)（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 通讯故障字  State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 通讯故障字 Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 通讯故障字 Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 通讯故障字 Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 通讯故障字 uInit(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC通讯故障字(1B)\通讯故障字触发（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 通讯故障字触发 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC通讯故障字(1B)\通讯故障字偏移（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 通讯故障字偏移 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 通讯故障字偏移 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC通讯故障字(1B)\通讯故障字信号名称（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 通讯故障字信号名称读取.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 通讯故障字信号名称写入.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC通讯故障字(1B)\通讯故障字值（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 通讯故障字值 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 通讯故障字值 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字1(1B)（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 有效字1 Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字1 Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字1 Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字1 State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字1 unInit(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字1(1B)\APSC有效字1（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC有效字1 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC有效字1 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字1(1B)\有效字触发（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 有效字触发 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字1(1B)\有效字信号名称（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC有效字1信号名称read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC有效字1信号名称write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字1(1B)\有效字值（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 有效字值 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字值 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字2(1B)（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 有效字2 Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字2 Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字2 Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字2 State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字2 uInit(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字2(1B)\APSC有效字2（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC有效字2 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC有效字2 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字2(1B)\有效字2触发（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 有效字2触发 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字2(1B)\有效字2信号名称（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC有效字2信号名称read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC有效字2信号名称write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC有效字2(1B)\有效字2值（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 有效字2值  Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字2值  Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC运行命令字(1B)（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 命令字 Data.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 命令字 Faced.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 命令字 Init.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 命令字 State.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 命令字 uInit.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC运行命令字(1B)\APS命令字偏移（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APS命令字偏移 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APS命令字偏移 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC运行命令字(1B)\命令码更新(1B)（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 命令码更新 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC运行命令字(1B)\命令字触发(1B)（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 命令字触发 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\APSC运行命令字(1B)\命令字值(1B)（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 命令字值(1B) Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 命令字值(1B) Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\RIU4B发送报文(1B)（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| RIU4B发送  Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| RIU4B发送  Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| RIU4B发送 Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| RIU4B发送 State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\RIU4B发送报文(1B)\RIU4B发送报文(1B)（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| RIU4B发送报文(1B) Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| RIU4B发送报文(1B) Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\RIU4B发送报文(1B)\有效字 Write（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 有效字值 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 有效字值 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\读取APS系统及关键LRU（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| ReadLRUData.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| ReadLRUFaced.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| ReadLRUInit.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| ReadLRUState.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| ReadLRUuInit.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\读取APS系统及关键LRU\LRU命令码更新（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| LRU命令码 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\读取APS系统及关键LRU\读取APSLRU命令字偏移（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 读取APSLRU命令字偏移 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 读取APSLRU命令字偏移 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\读取APS系统及关键LRU\读取APSLRU值（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 读取APSLRU值 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 读取APSLRU值 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\读取APS系统及关键LRU\读取LRU命令字触发（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 读取LRU命令字触发 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\设置APS系统及关键LRU（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| WriteLRUData.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| WriteLRUFaced.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| WriteLRUInit.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| WriteLRUState.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\设置APS系统及关键LRU\设置APSLRU命令字偏移（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 设置APSLRU命令字偏移 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 设置APSLRU命令字偏移 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\设置APS系统及关键LRU\设置APSLRU值（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 设置APSLRU值 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 设置APSLRU值 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\设置APS系统及关键LRU\设置LRU命令码更新（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 设置LRU命令码 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC控制(1B)\设置APS系统及关键LRU\设置LRU命令字触发（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 设置LRU命令字触发 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传EVENT数据包(1B)（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| EVETN数据包(1B) Data.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| EVETN数据包(1B) Faced.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| EVETN数据包(1B) Int.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| EVETN数据包(1B) State.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传EVENT数据包(1B)\EVENT数据包(1B)（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| EVENT数据包(1B) Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传HMC码(1B)（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| HMC码Data.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| HMC码Faced.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| HMC码Int.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| HMC码State.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传HMC码(1B)\HMC码（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| HMC码(1B) Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 数据包标识(1B) Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传包头信息(1B)（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 包头信息 Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 包头信息 Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 包头信息 Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 包头信息 State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传包头信息(1B)\APSC包头信息(1B)（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC包头信息(1B)  Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC包头信息(1B)  Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传故障字(1B)（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 故障字Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 故障字Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 故障字Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 故障字State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传故障字(1B)\APSC故障字(1B)（3）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC故障字(1B) Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC故障字(1B) Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 故障字标题名称 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传模拟量(1B)（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 模拟量Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 模拟量Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 模拟量Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 模拟量State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传模拟量(1B)\APSC模拟量(1B)（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC模拟量 Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC模拟量 Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传循环故障码(1B)（4）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 循环故障码(1B) Data.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 循环故障码(1B) Faced.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 循环故障码(1B) Int.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 循环故障码(1B) State.ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传循环故障码(1B)\循环故障码（1）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 循环故障码(1B) Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传状态字(1B)（6）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 状态字Data(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 状态字Faced(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 状态字Init(1B).vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 状态字State(1B).ctl | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 状态字标题名称读取.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| 状态字标题名称写入.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\XControl\APSC(1B)\APSC上传(1B)\APSC上传状态字(1B)\APSC状态字(1B)（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC状态字(1B) Read.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |
| APSC状态字(1B) Write.vi | 13a_FpEngine.cs、13b_Panels.cs | ○ 界面重绘（控件外观） |

### 协议控制\测试操作（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| HexToNormalString.vi | 22_Commands.cs | ◐ 等效实现（命令表） |
| 创建菜单.vi | 22_Commands.cs | ◐ 等效实现（命令表） |

### 协议控制\测试操作\SubVI（5）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 01_Obtain Date And Time.vi | （待归类） | ◐ 未逐条核对 |
| 02_Send Msg Pack.vi | （待归类） | ◐ 未逐条核对 |
| AccessLink.vi | （待归类） | ◐ 未逐条核对 |
| AccessReadAll.vi | （待归类） | ◐ 未逐条核对 |
| 资源配置路径(子VI).vi | （待归类） | ◐ 未逐条核对 |

### 协议控制\测试操作\SubVI\支持文件（16）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 03_APSC Send 4B.vi | （待归类） | ◐ 未逐条核对 |
| 04_APSC Send 4C.vi | （待归类） | ◐ 未逐条核对 |
| 05_QueueCommand.vi | （待归类） | ◐ 未逐条核对 |
| 06_DataDisplay.vi | （待归类） | ◐ 未逐条核对 |
| 08_DataUpdate.vi | （待归类） | ◐ 未逐条核对 |
| 10_Init.vi | （待归类） | ◐ 未逐条核对 |
| 11_Count.vi | （待归类） | ◐ 未逐条核对 |
| 12_4BMessageSend.vi | （待归类） | ◐ 未逐条核对 |
| 13_APSC参数应用.vi | （待归类） | ◐ 未逐条核对 |
| 14_丢失帧计数.vi | （待归类） | ◐ 未逐条核对 |
| 15_4B报文发送.vi | （待归类） | ◐ 未逐条核对 |
| 422ReceiveALL.vi | （待归类） | ◐ 未逐条核对 |
| H转字符.vi | （待归类） | ◐ 未逐条核对 |
| 动态事件管理.vi | （待归类） | ◐ 未逐条核对 |
| 队列句柄管理.vi | （待归类） | ◐ 未逐条核对 |
| 字符转H字符.vi | （待归类） | ◐ 未逐条核对 |

### 协议控制\测试操作\SubVI\支持文件\TMDS存储（7）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 01_Create TDMS file.vi | （待归类） | ◐ 未逐条核对 |
| 02_SaveData.vi | （待归类） | ◐ 未逐条核对 |
| 03_RecCommandValue.vi | （待归类） | ◐ 未逐条核对 |
| 04_SendCommandValue.vi | （待归类） | ◐ 未逐条核对 |
| 05_QuitSaveData.vi | （待归类） | ◐ 未逐条核对 |
| 06_SaveEventData.vi | （待归类） | ◐ 未逐条核对 |
| 07_校验计算.vi | （待归类） | ◐ 未逐条核对 |

### 协议控制\系统支持（22）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| APSC参数曲线buffer.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| csv文件操作.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| EVENT数据包信息索引.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Globle.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| HMC码信号名称索引.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| R协议重排.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Transfer.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Word_LabVIEW.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 电机起动状态_LV2.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 电机实时数据_LV2.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 二维数组排序.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 更新时间.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 模拟量信号名称索引.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 起动电机串口_LV2.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 起动电机启停控制.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 起动电机数据存储.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 起动电机数据解析.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 数据包分类.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 系统命令信号名称索引.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 信号名称索引.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 循环故障码操作.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| 循环故障码信息索引.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |

### 协议控制\系统支持\Access（8）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Access Close.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Access Link.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Access Read ALL.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Access Write CMD.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| AccessLink.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| AccessReadAll.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Cache2D.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Init.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |

### 协议控制\系统支持\Control（2）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| AccessConfig.ctl | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| MainCtl.ctl | 01_Init.cs、00_Common.cs | ◐ 等效实现 |

### 协议控制\系统支持\TDK GENH-40-19-1P200\28V程控电源（6）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| Ctrl_程控电源GEN40-19_保护参数设置.ctl | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Ctrl_程控电源GEN40-19_操作.ctl | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Ctrl_程控电源GEN40-19_初始化设置.ctl | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Ctrl_程控电源GEN40-19_电压电流设置.ctl | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| Ctrl_程控电源GEN40-19_读取电压电流.ctl | 01_Init.cs、00_Common.cs | ◐ 等效实现 |
| VI_28V程控电源控制_1.vi | 01_Init.cs、00_Common.cs | ◐ 等效实现 |

### 协议控制\协议解析（6）

| VI / CTL | C# 对应 | 状态 |
|---|---|---|
| 01_ReceiveDataSolve.vi | 08_Protocol.cs | ◐ 等效实现（信号库 1869 条） |
| 02_SendDataSolve.vi | 08_Protocol.cs | ◐ 等效实现（信号库 1869 条） |
| 03_ReadConfige.vi | 08_Protocol.cs | ◐ 等效实现（信号库 1869 条） |
| 4B EVENT Buffer.vi | 08_Protocol.cs | ◐ 等效实现（信号库 1869 条） |
| 4C EVENT Buffer.vi | 08_Protocol.cs | ◐ 等效实现（信号库 1869 条） |
| 软件版本解析.vi | 08_Protocol.cs | ◐ 等效实现（信号库 1869 条） |

## 5. 怎么用

1. 先补「✗ 缺口」：CSV 生成器（16）、公式引擎/参数配置（25）、Log File 落盘（5）、光盾模块（3），这四类没有对应实现。
2. 再把 ◐ 逐条升 ✅：打开原 VI 框图，事件帧/分支对着上表 C# 文件核，核完改状态并写证据（行号/截图）。
3. ○ 类只需核对外观与位置。
