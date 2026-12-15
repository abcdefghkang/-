# Solder 演示（LabVIEW 风格程序框图）

Solder（https://github.com/anlaco/solder）是开源 LabVIEW 克隆编辑器。实测其绘制效果比我们自绘的引擎更接近真实 LabVIEW：橙 DBL / 绿布尔 / 蓝整数连线、小端子带类型徽标、粗灰循环框、菜单栏与工具栏都很像。

本目录把 Solder 作为**演示渲染器**，并已用 Solder 风格画出第一个改造后 VI：`初始配置读取.vi`。

## 文件

- `exports/初始配置读取_程序框图.png`：改造后项目第一个 VI（初始配置读取）的 Solder 风格框图
- `exports/Solder_程序框图_实测.png` / `Solder_前面板_实测.png`：Solder 自带 Temperature Monitor 示例的真实渲染截图
- `examples/初始配置读取.ovi`：AI 生成的 Solder 框图文件（纯 JSON：nodes / wires / structures / layout）
- `tools/gen_solder_init.py`：生成上述 `.ovi`
- `tools/solder_preview_server.py` + `tools/solder_cdp.mjs`：本机浏览器预览/截图工具（Solder 原本要求 Node 24，这里用 Node 22 也可渲染）

## 复现

```bash
git clone --depth 1 https://github.com/anlaco/solder.git C:/temp/solder

# 生成改造后 VI 的 .ovi
python tools/gen_solder_init.py

# 启动预览服务（把 SOLDER_OVI 指向 .ovi 文件）
SOLDER_OVI="<绝对路径>/examples/初始配置读取.ovi" SOLDER_PORT=8793 python tools/solder_preview_server.py

# 另开一个 Edge 调试实例，然后截图
msedge --headless=new --remote-debugging-port=9223 --user-data-dir=C:/temp/edge-cdp-solder about:blank
SOLDER_URL="http://127.0.0.1:8793/editor/index.html?ventana=block-diagram" \
OUT_PNG="exports/初始配置读取_程序框图.png" node tools/solder_cdp.mjs
```

## 边界

- 演示框图**不要求运行**；部分子 VI 端子未在本 `.ovi` 中定义连接器，会出现红色断线标记，但不影响外形演示
- Solder 目前支持 While / For / Case / Flat-Stacked Sequence，不支持 Event Structure 与 Timed Loop；目标架构里的这两个结构仍需用真实 LabVIEW 渲染或我们自己的绘图引擎补足
- `.ovi` 是纯 JSON，适合 AI 批量生成；后续可把目标架构 17 个 VI 逐个生成成 `.ovi` 演示图

## 打开方式与「打开即崩溃」修复

**官方安装包**：从 https://github.com/anlaco/solder/releases 下载 `Solder-<版本>-win-x64.exe`，安装后 Solder → File → Open 选 `.ovi`。

**曾崩溃的原因**：早期版本的 `初始配置读取.ovi` 里，5 个节点写成了 LabVIEW 子 VI（`Open Config Data.vi`、`Application Directory.vi`、`Read Key.vi`、`Open Connection.vi`、`Access Read ALL.vi`、`Spreadsheet String To Array.vi`），这些 `.vi` 文件并不随 `.ovi` 提供。Solder 打开时会去磁盘找这些子 VI，找不到就崩。用本地预览服务时因为子 VI 文本被桩设为空才没暴露。

**修复（当前版本）**：全部改为**自包含**节点——用 `Call Library Function Node` 表示 DLL 调用（对应 AppCacheDll.dll 的 appcfg_open / appcfg_app_dir / appcfg_get / db_open / db_read_table），用内置 `spreadsheet-string-to-array` 替代对应子 VI。生成脚本 `gen_solder_init.py` 已同步更新。经校验：`schema errors = 0`、`subvi nodes = 0`、官方 reader + hierarchy 加载 `errors = []`，无头 Edge 实际渲染成功不再崩溃。这类 Call Library 节点视觉上就是 LabVIEW 的 CLFN，正好契合核心代码 DLL 化的架构。

> 说明：DLL 节点仅作演示外形，不要求本机真有 AppCacheDll.dll；图上的红色断线标记是演示允许的外观。

## ★ 推荐：用完整工程打开（不会再崩）

在本仓库上一级目录 `目标架构_全局变量扁平化/Solder工程/` 有一个**完整自包含的 Solder 工程** `流体回路_目标架构.sdproj`，把主 VI + 全局变量全部纳入工程。官方 Solder 请用 **File → Open Project** 打开它，而不是单独双击 `.ovi`：

- 早期单 `.ovi` 还漏了 10 个 global-variable 节点引用的 `全局变量.vi`（同样不存在）→ 这是之前「还崩溃」的真正原因；这类缺失在层级测试里不报错，容易漏。
- 现已建成真实 `全局变量.ovi`（kind=global，10 个变量项），主 VI 用同目录相对路径引用；工程里两个 `.ovi` 与 `.sdproj` 同级。
- 官方全流程校验：`hierarchy errors=0`、`globalVariableErrors=0`、`subvi nodes=0`、schema errors=0。
- 生成脚本：`tools/gen_solder_init.py` / `gen_solder_global.py` / `gen_solder_project.py`。

单独打开 `examples/初始配置读取.ovi` 时，也请先把同目录的 `全局变量.ovi` 与它放在一起，否则全局变量节点找不到文件。
