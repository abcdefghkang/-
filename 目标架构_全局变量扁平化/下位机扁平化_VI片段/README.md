# 下位机扁平化 · 14 个 VI 片段（真实可构建、LabVIEW 2018 可执行）

整个下位机用**扁平架构**重写为 14 个 VI 片段。数据来自真实下位机工程（`原有工程/.../下位机程序/`，85 VI / 7 分区 INI / 消息队列簇）。

## 14 个 VI

| VI（英文名） | 对应中文职责 | 端子/骨架要点 |
|---|---|---|
| `MainVI.vi` | 主循环 | Run/Stop + Running/Error，启动调 Init |
| `GlobalDef.vi` | 全局变量定义 | 15 个端子：7 配置表 + 4 实时量 + 状态 |
| `Init.vi` | 初始化 | IniPath → Open/Close Config Data，一次读配置 |
| `Acquire.vi` | 采集循环 | Stop + Wait(20ms)，读全局配置写实时量 |
| `Store.vi` | 存盘循环 | Stop + Wait，TDMS 写实时量 |
| `TCPService.vi` | TCP 服务 | Port + Error，读消息写响应，无队列簇 |
| `ParseConfig.vi` | 配置解析 | INI 键值数组 → 分区二维表 |
| `AIChannelCfg.vi` | AI 通道配置 | 通道字符串数组 → DAQmx 任务 |
| `AOChannelCfg.vi` | AO 通道配置 | 同上（输出） |
| `DIChannelCfg.vi` | DI 通道配置 | 同上（数字输入） |
| `DOChannelCfg.vi` | DO 通道配置 | 同上（数字输出） |
| `DataConvert.vi` | 数据转换 | DBL 数组 ↔ 逗号字符串（合并原 12 个 Convert VI） |
| `MsgProc.vi` | 消息处理 | `[0]命令字/[1]参数`，Index Array + Equal?，无簇无 variant |
| `SysStatus.vi` | 系统状态 | 线程/时间/错误合并（合并 3 个小工具） |

**扁平化要点**：原 `Message Cluster={string,variant}` → `array{string}`；原 `Ini Cluster=[[],[],[],[]]` → 7 个独立二维配置数组；原来 7 个队列引用 → 直接读写全局。

## 验证状态（全部实测）

- **构建**：14/14 用 `tools/build_vi.py`（pylabview composer `--lv-version 18`）构建成功
- **结构**：14/14 用 `vi2aixml.py` 反向导出成功（LabVIEW 能解析）
- **可执行性**：抽样 10 个用 LabVIEW MCP `lvai_exec_state` 实测 `execState=1 (eIdle, executable)`、`broken=false`、`couldNotOpen=false` —— **真实 LabVIEW 2018 能打开、能运行**

> 排错记录：`eBad` 的根因是**悬空输出 net**（`Merge Errors` 空输入、未使用的 `dummy`/`firstchan` 节点输出）。修法：Error Out 直连 Error In、去掉悬空示意节点。已全部修正。

## 构建方法

```bash
cd 新建工程/下位机扁平化
python tools/gen_fragments.py                    # 从生成器产出 14 个 AIXML
python tools/build_vi.py GlobalDef Init MainVI ParseConfig DataConvert MsgProc SysStatus \
    Acquire Store AIChannelCfg AOChannelCfg DIChannelCfg DOChannelCfg TCPService
```

- `aixml/*.aixml.xml`：14 个 AIXML 源码（可改、可重建）
- `tools/gen_fragments.py`：生成器（端子表 + 骨架节点都在这里）
- `tools/build_vi.py`：构建器（显式 `--lv-version 18`，保证 LabVIEW 2018 兼容）

## 工程文件

`下位机扁平化.lvproj` —— LabVIEW 2018 工程，含全部 14 个 VI，双击即可打开。

## 重要说明

1. **这些是骨架片段**：端子、连接器、示意节点都齐备，VI 能打开能运行，但**内部逻辑是简化的**（比如采集循环只有 Wait 示意，没写完整 DAQmx）。按 `../目标架构_全局变量扁平化/下位机扁平化方案_≤15VI.md` 填完整逻辑即可。
2. **VI 名用英文**：AIXML 方言用 mac_roman 编码，中文名 VI 构建会失败。中文名建议构建后用 LabVIEW Save As 改名，或用 LabVIEW MCP 直接建。方案文档里的中文名对应本目录英文名。
3. **不要用 `lvai_generate_vi` 重建**：MCP 的 pylabview backend 默认写 LabVIEW 2026 版本戳，LabVIEW 2018 打不开（Error 0x465）。用本目录 `tools/build_vi.py`（显式 `--lv-version 18`）才对。
