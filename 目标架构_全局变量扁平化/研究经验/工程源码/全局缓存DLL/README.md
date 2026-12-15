# 全局缓存 DLL 版（x86 32-bit）

把核心逻辑从 LabVIEW 挪到原生 DLL：DLL 自己解析 `System Config.ini`、用 32 位 ACE ODBC 读取数据库全部表并常驻内存；LabVIEW 只做一次 `Call Library Function Node` 调用即可，**不需要 LV2 全局变量，也不需要一堆子 VI**。

已编译：`x86\AppCacheDll.dll`（12 KB，32 位，只依赖 `kernel32.dll` / `odbc32.dll` 和系统里已有的 32 位 `Microsoft Access Driver (*.mdb, *.accdb)`）。

---

## 1. 文件

| 文件 | 说明 |
|---|---|
| `x86\AppCacheDll.dll` | 32 位成品 DLL（给 LabVIEW 2018 / 2026 32 位调用） |
| `src\AppCacheDll.cpp` | 核心源码（无 CRT 依赖、直接 ODBC + 自写 INI 解析，见第 5 节） |
| `src\AppCacheDll.def` | 导出表：stdcall 函数映射成无修饰名 |
| `src\AppCacheDll.h` | C 原型（导入共享库向导/其他语言可用） |
| `tools\build_dll.py` | 一键编译脚本（VC10 x86，无需 vcvarsall） |
| `test\test_host.cpp` / `test\test_host.exe` | 32 位原生自测程序 |
| `test\result.txt` | 最近一次自测结果（ALLPASS） |

---

## 2. 导出函数（stdcall，无修饰名）

| 函数 | 返回 | 参数 | 说明 |
|---|---|---|---|
| `appcache_init(const char* ini, const char* db)` | int32 | 两个 C 字符串 | 读 INI + 数据库到内存；0=成功，非 0=失败 |
| `appcache_last_error()` | 字符串指针 | 无 | 最近一次错误信息（成功为空串） |
| `appcache_ini_count()` | int32 | 无 | INI 键值条数（本机 39） |
| `appcache_table_count()` | int32 | 无 | 表数量（本机 28） |
| `appcache_table_name(int i)` | 字符串指针 | int32 | 第 i 张表名，越界为空串 |
| `appcache_get_ini(const char* sec, const char* key)` | 字符串指针 | 两个 C 字符串 | 查 INI 值；未找到为空串 |
| `appcache_get_table_text(const char* tbl, int* rows, int* cols)` | 字符串指针 | C 字符串 + 两个 int32 输出指针 | 整表 TSV 文本；`*rows=-1` 表示表不存在 |
| `appcache_free()` | 无 | 无 | 释放缓存 |

约定：
- 所有字符串都是**系统 ANSI 编码**（中文 Windows = GBK），与 LabVIEW 传统 String 字节一致；LabVIEW 不用转码。
- 返回的字符串指针指向 DLL 内部缓冲，在下一次调用本 DLL 前有效；LabVIEW 的 CLFN 调用返回时会立即复制进 LabVIEW 字符串，正常使用无问题。
- 表文本格式：单元格用 **TAB(\t)** 分隔，行用 **LF(\n)** 分隔，无表头；单元格内部的 Tab/CR/LF 已被替换为空格。空表返回空串，`rows=0, cols=0`。
- 非线程安全（静态内存），按主界面单线程调用即可；不要在多线程里同时 Init/Free。

---

## 3. LabVIEW 2018 里怎么调

### 方式 A（推荐，最省事）：导入共享库向导

菜单 **工具 → 导入 → 共享库 (.dll)**，选 `x86\AppCacheDll.dll`，头文件可选 `src\AppCacheDll.h`，完成向导后会为 8 个函数各生成一个包装 VI。之后直接调用包装 VI 即可。

### 方式 B：手放 Call Library Function Node（参数配置）

所有函数：**Calling convention = stdcall (WINAPI)**；**Library name** 填 `x86\AppCacheDll.dll` 的绝对路径（或把 DLL 放到调用 VI 同目录后填相对路径）。

| 函数名 | 返回类型 | 参数 1 | 参数 2 | 参数 3 |
|---|---|---|---|---|
| `appcache_init` | Numeric → Signed 32-bit Integer | String / C String Pointer / Input | String / C String Pointer / Input | — |
| `appcache_last_error` | String / C String Pointer | — | — | — |
| `appcache_ini_count` | Numeric → Signed 32-bit Integer | — | — | — |
| `appcache_table_count` | Numeric → Signed 32-bit Integer | — | — | — |
| `appcache_table_name` | String / C String Pointer | Numeric int32 / Input (index) | — | — |
| `appcache_get_ini` | String / C String Pointer | String / C String Pointer / Input (section) | String / C String Pointer / Input (key) | — |
| `appcache_get_table_text` | String / C String Pointer | String / C String Pointer / Input (table name) | Numeric int32 / **Output pointer** (rows) | Numeric int32 / **Output pointer** (cols) |
| `appcache_free` | Void | — | — | — |

> 说明：以上类型名按英文版 CLFN 面板写的；中文版下拉框对应“数值→有符号32位整型 / 字符串 / C字符串指针 / 输入 / 输出指针”。若你的 LabVIEW 里“返回类型 String”下拉不可选，把 `appcache_last_error / appcache_get_ini / appcache_table_name / appcache_get_table_text` 改成“返回 void + 第一个参数为输出型 String 缓冲区”的方法，我也可以把 DLL 的这几个函数改成 buffer 版本。

### 调用示意（只需要 3 个极简包装 VI，或直接放在原 VI 里）

**① 初始化（启动时调一次，替代原 `系统初始化.vi` 里的 INI/DB 读取）**
```
iniPath, dbPath ──► appcache_init ──► rc(int32)
                                        ├─ rc=0：继续
                                        └─ rc≠0：appcache_last_error ──► 错误文本
```
- `iniPath`、`dbPath` 传 LabVIEW 字符串（路径控件的 `Path To String` 结果）。
- 成功后数据一直留在 DLL 内存里，不需要 LabVIEW 全局变量；LabVIEW 退出或调 `appcache_free` 才释放。

**② 查 INI（替代原 `Action Config Ini.vi` 的 13 个调用点）**
```
"Section", "Key" ──► appcache_get_ini ──► String（空串=未找到）
```

**③ 查表（替代原 `Access Read*.vi` 读表）**
```
"表名" ──► appcache_get_table_text ──► text(String)
                       ├ rows(int32 输出), cols(int32 输出)
                       └ rows<0 → 表不存在
rows>=0 时：text ──► Spreadsheet String To Array
                     delimiter = 制表符（字符串常量 "\t"）
                     format = "%s"
                 ──► 二维字符串数组（行=rows，列=cols）
```
例：表名 `01_用户管理` → rows=2, cols=6；`00 信号总表` → rows=140, cols=14。

---

## 4. 实测结果（`test\test_host.exe`，32 位原生进程直接 LoadLibrary）

运行：在项目目录下执行 `test\test_host.exe`，结果写入 `test\result.txt`。

- `exports resolved by undecorated names` — 8 个导出名无需修饰即可 GetProcAddress
- `appcache_init` 成功，`INI_COUNT 39 TABLE_COUNT 28`，整次初始化（INI + 28 张表）约 **0.98 s**
- `[系统信息] 更新日期` = `2021.11.16`；`[The PC] 宿主机IP` = `192.168.0.200`；`[The PXI] System Tag` = `3`
- `01_用户管理` = 2×6；`00 信号总表` = 140×14，TSV 的 TAB 数 1820、换行 139 全部正确
- 首行示例：`2  缓存参数  TPM转速传感器1(+)  AInum001  Hz  Ntpm1  10  0  10000  0  4856    TPM转速1  HARD_AI_200`
- `板卡类别` = 6×3；不存在的表 `rows=-1`；`appcache_free` 后计数清零
- 28 张表清单与之前在 LabVIEW 侧读到的完全一致（见 `test\result.txt` 的 `TABLE_NAMES` 行）

注：DLL 用 32 位 ACE **ODBC** 驱动读取，日期/数字列由驱动转成字符串，日期格式为 ODBC 风格（如 `2019-10-16 10:33:36`），与 LabVIEW Database Toolkit（ADO）显示的 `2019年10月16日...` 略有差异，但行列结构和内容一致。

---

## 5. 实现说明（为什么源码这么怪）

本机 VC10 只有 `cl.exe/link.exe`，**没有 VC 的 CRT 头文件和库**（`VC\include`、`VC\lib` 不存在），所以 `AppCacheDll.cpp` 写成了不依赖 CRT 的形式：
- 不 `#include` 任何头；自己声明 `kernel32` / `odbc32` 的 原型与常量；
- 自带 `memcpy/memset/memmove`、内存池（`HeapAlloc`）、字符串构造器、INI 解析、ODBC 读取；
- 编译选项 `/NODEFAULTLIB /ENTRY:DllMain /GS- /Gs65536 /Oi- /EHs-c- /GR-`，只链接 `odbc32.lib kernel32.lib`；
- `.def` 把 `_appcache_init@8` 等 stdcall 修饰名映射成无修饰导出名（LabVIEW 里函数名直接填 `appcache_init`）。

数据库读取要点：
- 连接串 `Driver={Microsoft Access Driver (*.mdb, *.accdb)};DBQ=<dbPath>;`（32 位驱动，已在本机确认存在）；
- 用 `SQLTablesW(..., "TABLE")` 枚举表（自动排除 `~TMPCLP*` 临时表和 `MSys*`），不再需要手写表清单；
- 逐表 `SELECT * FROM [表名]`，`SQLGetData(SQL_C_WCHAR)` 分块取 Unicode 单元格，转成系统 ANSI 后存内存；Tab/CR/LF 替换为空格。

---

## 6. 重新编译

```powershell
cd "新建工程\全局缓存DLL"
python tools\build_dll.py
```
脚本会自动设置 `PATH/INCLUDE/LIB`（VC10 bin + `Common7\IDE` + Windows SDK 7.0A），生成 `x86\AppCacheDll.dll`、`test\test_host.exe`；产物里的 `.obj/.lib/.exp` 可随时删除。可用环境变量 `VC10_ROOT`、`SDK_ROOT` 覆盖工具路径。

---

## 7. 边界

- 只编译/测试了 **x86 32-bit**；LabVIEW 2026 若也是 32 位，同一 DLL 可直接用（未在 2026 实测）。
- 需要在装有 32 位 `Microsoft Access Driver (*.mdb, *.accdb)` 的机器上运行（本机 32 位 ODBC 驱动列表已有；如果你的部署机没有，要安装 32 位 Access Database Engine）。
- 数据库路径可为任意绝对路径；`IniPath` 可为任意 INI，不限于 `System Config.ini`。
- `AppCacheDll.cpp` 源码文件是 UTF-8，但代码里没有任何中文字符串，表名全部来自 ODBC 枚举，所以不存在编码编译问题。
- 之前 `新建工程\全局缓存重构`（纯 LabVIEW 版 3 个 VI）未删除，可留作对照；DLL 版验证通过后建议直接改用本目录，不要再维护两套。
