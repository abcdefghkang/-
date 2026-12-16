# VI Scripting 脚手架 · 节点控件已摆好，连线留给你

按你的思路：用 **VI Scripting**（`labview-native-2018` MCP）把每个 VI 需要的**真实控件和节点**摆进 VI，**不连线**——你打开就能看到真实的 NI 配置 VI / DB Tools / 循环 / 函数节点，自己连线即可。

## 验证结果（inspect_vi 实测，不是看图猜）

`Scaffold_VI/Init.vi` 里真实存在：
- **4 个 NI 配置 SubVI**：`Open Config Data.vi`、`Get Section Names.vi`、`Get Key Names.vi`、`Close Config Data.vi`（每个 12 个真实端子）
- 1 个多态 SubVI（Read Key）、2 个 For Loop、1 个 Build Array
- 控件：IniPath（Path）、Ready（Boolean）、IniCount、Error Out
- **所有节点连线数 = 0** —— 全部留给你连

16 个 VI 全部生成，零 warning（找不到的节点路径已换成真实存在的，如 DB Tools 在 `addons/database/Auxilliary.llb`、CSV 用 MGI Read Spreadsheet File）。

## 16 个脚手架 VI

| VI | 已摆的真实节点/控件 |
|---|---|
| `Init.vi` | Open Config Data / Get Section Names / Get Key Names / Read Key / Close Config Data + 2 For Loop + Build Array；IniPath、Ready、IniCount、Error Out |
| `ReadCSV.vi` | MGI Read Spreadsheet File + Array Size + Index Array；文件路径、数据、行数、Error Out |
| `ReadAccess.vi` | DB Tools Open Connection / Execute Query / Fetch Recordset Data / Close Connection + For + Concatenate Strings；表数量、Error Out |
| `GlobalDef.vi` | INI_段名/键名/键值、AI_值、DI_值、状态_运行 控件 + String Constant |
| `Main.vi` | Flat Sequence Structure + Call Init；Run、Running、Error Out |
| `AI/AO/DI/DOChannelCfg.vi` | For + Index Array + Concatenate；ChannelStrings、Error Out |
| `Acquire.vi` | Timed Loop + Call AI/DI 通道配置 + Wait；Stop、Error Out |
| `Store.vi` | While Loop + Wait + Build Array；Stop、Error Out |
| `TCPService.vi` | TCP Create Listener / Wait On Listener / Read / Write + Search/Split String；Port、Error Out |
| `ParseConfig.vi` | For + Unbundle By Name + Build Array；Sections/Keys/Values |
| `DataConvert.vi` | For + Number To Fractional String + Concatenate + Build Array；DBLArray、ResultString、FullMessage |
| `MsgProc.vi` | Index Array + Equal? + Case Structure；Message、Command、IsGetAI |
| `SysStatus.vi` | Merge Errors + Wait；Error In/Out |

## 怎么继续开发

1. 打开 `下位机扁平化.lvproj`（或直接在 `Scaffold_VI/` 里双击某个 VI）。
2. 每个 VI 里节点和控件都摆好了——按 `下位机开发施工图_详细版.md` 的第 2、3 节连线和配置。
3. 连线可用 VI Scripting 的 `wire` 工具（见生成器里 `lv.call('wire', ...)`），也可以手工连。
4. 需要改节点参数（比如 Read Key 的 section/key）用 `set_property` / `invoke`。

## 生成器（可重跑、可改）

`Scaffold脚本/gen_scaffold.py` —— 改 `PLANS` 字典就能加/减节点和控件，重跑前删掉 `Scaffold_VI/` 目录（脚本不覆盖已存在 VI）。

运行：
```bash
set LABVIEW_VERSION=2018
"%LOCALAPPDATA%\LabVIEWNativeMCP\runtime\python.exe" "Scaffold脚本\gen_scaffold.py"
```

> 前提：LabVIEW 2018 已运行、VI Scripting 已开启（`SuperSecretPrivateSpecialStuff=True`）。这个能力来自你 GitHub 上的 `labview-vi-mcp` 仓库记录的 `labview-native-2018` MCP（开源 `chinayuren2022-2025/labview-native-mcp`）。

## 说明

- 这些是**脚手架**：节点和控件是真的，连线留空。不是玩具，也不是成品。
- 控件样式名踩坑：`Path Control (modern)` 不存在，要用 `File Path Control (modern)`；布尔控件用 `Push Button`、指示器用 `LED Button`；错误簇控件用 String 指示器占位。
- 生成后对每个 VI 调了 `clean_up_diagram` 整理布局。
