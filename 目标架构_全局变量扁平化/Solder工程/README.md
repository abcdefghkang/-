# 流体回路控制系统 · 目标架构 Solder 工程

这是一个**完整、自包含**的 Solder 工程，用官方 Solder 打开即可，不会因缺少文件而崩溃。

## 怎么打开

1. 从 https://github.com/anlaco/solder/releases 下载安装 `Solder-<版本>-win-x64.exe`（当前 0.16.1-beta）。
2. 打开 Solder → **File → Open Project...** → 选本目录的 `流体回路_目标架构.sdproj`。
3. 在工程树里双击 `初始配置读取.ovi` 打开框图；双击 `全局变量.ovi` 看全局变量容器。

> 关键：请用 **Open Project** 打开 `.sdproj`，而不是单独双击 `.ovi`。工程会把全局变量等依赖一起加载。三个文件必须保持在同一目录（`.sdproj`、两个 `.ovi`），不要单独移动 `.ovi`。

## 目录内容

| 文件 | 作用 |
|---|---|
| `流体回路_目标架构.sdproj` | 工程文件（My Computer 目标 + 两个 OVI） |
| `初始配置读取.ovi` | 第一个改造 VI：启动读 INI(7 分区/39 键)+数据库(28 表)写全局 |
| `全局变量.ovi` | 唯一全局变量容器（kind=global，10 个变量项） |
| `子VI/*.ovi` | 5 个有名字的占位子 VI（见下） |

## 子 VI（按用户要求：不用 DLL，用 LabVIEW 原生模块名）

早期版本把读配置/读数据库画成 5 个 Call Library Function Node（DLL），现已按用户要求改成**有名字的子 VI**——读 INI 用 LabVIEW 配置模块的名字，读 Access 用旧工程的名字。每个子 VI 是一个真实的 `.ovi`，有连接器（端子）和前面板控件，内部逻辑先留空（占位），后续可在真实 LabVIEW 里补实现：

| 子 VI | 端子 | 对应 |
|---|---|---|
| `子VI/Open Config Data.ovi` | in: ini_path(path) → out: cfg_ref | LabVIEW 配置模块 Open Config Data.vi |
| `子VI/Read Key.ovi` | in: cfg_ref/section/key → out: value | LabVIEW 配置模块 Read Key.vi |
| `子VI/Application Directory.ovi` | out: dir(path) | LabVIEW Application Directory.vi |
| `子VI/Open Connection.ovi` | in: db_path(path) → out: conn | 旧工程 Open Connection.vi |
| `子VI/Access Read ALL.ovi` | in: conn/tbl → out: data | 旧工程 Access Read ALL.vi |

主 VI 里这 5 个节点是 `subvi` 类型，`config.vi = 子VI/<名字>.ovi`，相对路径解析。生成脚本 `tools/gen_solder_subvis.py`。工程树里也有「子VI」文件夹列全部 5 个。官方校验：`BROKEN 0 of 46`、`HIERARCHY ERRORS 0`、浏览器 `g.cable.roto = 0`。

## 为什么这样组织（不会再崩）

早期单文件演示会「打开即崩溃」，因为节点引用了磁盘上不存在的外部文件：

- 6 个 LabVIEW 子 VI（`Open Config Data.vi`、`Read Key.vi`、`Open Connection.vi`、`Access Read ALL.vi`、`Spreadsheet String To Array.vi`、`Application Directory.vi`）
- 10 个全局变量节点引用的 `全局变量.vi`

Solder 打开时会去找这些文件，找不到就崩。现在：

- 6 个子 VI → 改成 `Call Library Function Node`（`AppCacheDll.dll` 的 `appcfg_open` / `appcfg_app_dir` / `appcfg_get` / `db_open` / `db_read_table`）+ 内置 `spreadsheet-string-to-array`，全部自包含；这也正好对应「核心代码 DLL 化」的架构。
- 全局变量 → 建成真实存在的 `全局变量.ovi`（kind=global），主 VI 用相对路径 `全局变量.ovi` 引用，与它在同一目录。

官方校验结果：`hierarchy errors = 0`、`globalVariableErrors = 0`、`subvi nodes = 0`、两个 `.ovi` 的 schema errors 均为 0，用官方 reader + buildHierarchy + 工程加载全流程验证通过。

## 第三个崩溃源：前面板 toExponential（VI 打不开的真正原因）

工程能打开、树里能看到文件，但双击 VI 打不开——是因为 Solder 打开一个 VI 会同时开「框图」和「前面板」两个窗口，**前面板渲染崩溃**导致整个 VI 起不来。报错：

```
TypeError: value.toExponential is not a function
  at formatSignificant (core/model/types.mjs)
  at textoValor → drawObject (front-panel.mjs)
```

根因：生成脚本里 `node()` 对结构内节点误写了 `layout.panel` 坐标，reader 于是给 `index-array`/`call-library` 等**结构内节点**也赋了 `panel` 属性，前面板把它们当控件画；其中数字类型节点拿到对象值（如 path 值 `{kind,components}`），`formatear()` 调用 `toExponential` 就崩。

修复：`node()` 不再给结构内节点写 `layout.panel`；前面板现在只剩 5 个合法控件。实测两个 VI 的框图 + 前面板四个窗口全部渲染成功、无 JS 错误。

## 第四个问题：连线红叉（类型不匹配）已全部清零

框图里曾有 12 条红叉断线。用 Solder 官方 `Gr.tipos()` 类型解析精确定位后逐条修复：

- 结构隧道误设 `indexed:true` 导致输出维度错 → 输入隧道改非索引
- CLFN 参数是 string，却连入 path → 加 `path-to-string` 节点转换
- `array-size` 的 size 输出是数组，连给标量 indicator → 加 `index-array` 取第 0 项
- 键名数组连给 DLL 的标量 key 参数 → 加 `index-array` 取第 0 个键
- 全局变量项类型与实际连线不符 → 全局文件里 `路径_数据库`改 path、`表_00 信号总表`改 3D number
- 自定义 `bends` 坐标与节点实际位置不符让线折回 → 去掉所有自定义 bends，由 Solder 自动布线

验证工具 `tools/check_solder_wires.mjs`（用官方 reader + buildHierarchy + tipos）：**`BROKEN 0 of 48`、`HIERARCHY ERRORS 0`**；浏览器实测渲染 `g.cable.roto` 元素数为 0，红叉全部消失。

> 排错踩坑：本机曾有残留的旧预览进程与新进程同时监听预览端口，导致一直看到旧内容的假象。验证前务必确认端口只被一个进程占用。

## 边界

- 这些框图是**架构演示**，不要求运行；`AppCacheDll.dll` 节点只看外形，不要求本机真有该 DLL；图上可能有红色断线标记，属正常。
- Solder 支持 While / For / Case / Flat-Stacked Sequence，不支持 Event Structure 与 Timed Loop；目标架构里的这两个结构后续用真实 LabVIEW 渲染或自研引擎补足。
- `.ovi` 是纯 JSON，生成脚本在 `../演示_Solder/tools/`：`gen_solder_init.py`（主 VI）、`gen_solder_global.py`（全局）、`gen_solder_project.py`（工程）。后续逐个 VI 用同样方式加入工程即可。
