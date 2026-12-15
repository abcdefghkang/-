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
