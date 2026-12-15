# 全局缓存与 DLL 化：三种实现与实测

## 背景

源工程里 INI 由 `Action Config Ini.vi`（13 个调用方）懒读 `D:\资源配置\System Config.ini`；数据库访问集中在 `协议控制/系统支持/Access/Access Link|Read|Read ALL|Write|Write CMD.vi`，调用方含协议解析、信号名称索引、XControl APSC 等。目标：启动时**一次读全**，收敛到唯一全局。

## 实现一：纯 LabVIEW LV2 全局缓存

**目录**：`新建工程/全局缓存重构/`

交付（AIXML 由 `tools/gen_sources.py` 生成，`tools/build_vi2018.py` 用 pylabview composer 构建 LV2018 32-bit）：

- `AppGlobal.vi`（Cache, Variant 的 LV2 全局）
- `AppCache_TableList` / `AppCache_ReadIni` / `AppCache_ReadDb` / `AppCache_Init` / `AppCache_ReadState` / `AppCache_GetIni` / `AppCache_GetTable`
- `Test_AppCache_E2E.vi`（自检）

**实测**（LV2018）：`AllPass=true`，`IniCount=39`，`TableCount=28`，`IniValue=2021.11.16`，`IniValue2=192.168.0.200`，`01_用户管理 2×6`，`00 信号总表 140×14`，耗时约 0.6s。

**关键坑**（见总纲 3.1）：子 VI 连接器 conIdx、移位寄存器传引用、Variant 不能放 array.2{variant}、error 线串并行、List Tables 返回空。

## 实现二：精简 V2（用户嫌子 VI 多）

删除 6 个辅助 VI，核心只留 3 个：

- `AppGlobal.vi`（全局）
- `AppCache_Init.vi`（合并 ReadIni / ReadDb / TableList，**唯一碰 INI/DB 的 VI**）
- `AppCache_Get.vi`（合并 ReadState / GetIni / GetTable，一次返回 IniFound / IniValue + TableFound / Data / RowCount / ColCount，不碰文件/DB）
- `Test_AppCache_E2E.vi` 仅自检

**实测 V2**：`AllPass=true`，`IniCount=39`，`TableCount=28`，`runMs≈660`，Error 无。

**技巧**：AIXML input 的 type 由循环内本地 Constant 直接连 Variant To Data（避免跨 tunnel 丢 type）；`AppCache_Get` 用 `cond=eq` 的条件自动索引 Tunnel 过滤数组，再 Index Array 取第 0 项。

## 实现三：DLL 版（用户提议 DLL 化）

**目录**：`新建工程/全局缓存DLL/`

`AppCacheDll.dll`（x86 32-bit，12KB），导出 8 个无修饰 stdcall 函数：

| 函数 | 作用 |
|---|---|
| `appcache_init(ini, db)` | 一次读 INI + 全部表 |
| `last_error()` | 最近错误 |
| `ini_count()` / `table_count()` | 计数 |
| `table_name(i)` | 表名 |
| `get_ini(sec, key)` | 取 INI 值 |
| `get_table_text(tbl, *rows, *cols)` | TSV 表数据 |
| `free()` | 释放 |

DLL 内部常驻缓存，LabVIEW 侧不再需要 LV2 全局；INI + 28 表初始化约 0.98s。

### 无 CRT freestanding 技巧（本机只有 VC10）

- DLL 与 `test_host.exe` 都写成无 CRT：自声明 `kernel32/odbc32` 原型、自写 `memcpy/memset`、HeapAlloc 封装、SB。
- 编译：`/NODEFAULTLIB /ENTRY:DllMain /GS- /Gs65536 /Oi- /EHs-c-`。
- `cl` 需把 `Visual Studio 10.0\Common7\IDE` 加 PATH（mspdb100.dll 不在 VC\ 下）。
- `.def` 映射 `_fn@N` → 无修饰名，供 LabVIEW CLFN 调用。
- 32 位 ACE ODBC：`SQLTablesW` 枚举用户表，排除 `~TMPCLP` / `MSys`；`SELECT *` 逐表；`SQLGetData(SQL_C_WCHAR)` 转 CP_ACP/GBK。

**实测**（`test_host.exe`）：`ALLPASS` — INI 39、表 28、中文值 `2021.11.16` / `192.168.0.200`、`01_用户管理 2x6`、`00 信号总表 140x14`、板卡类别 6x3、缺失表 rows=-1。

**未能完成**：LabVIEW 内自动生成 CLFN VI —— AIXML 工具链不支持 Call Library Function Node（extFunc 为 reader gap）。`README.md` 给了"工具→导入→共享库"向导与 CLFN 手工配置表（stdcall, C String Pointer）。

## 计量校准重构

`新建工程/计量校准重构/`：同类模式，`Test_Calib_E2E` 仍 `AllPass=true`（重新 build 后需用 MCP `lvai_run_vi_and_read_values` 跑，自写 COM runner 读值过早会误判）。
