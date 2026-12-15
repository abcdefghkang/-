# Solder `.ovi` 排错完全手册

整个改造中最耗时的是让 Solder 工程能真正打开、无崩溃、无断线。这里把定位方法系统整理。**核心原则：schema 合法 ≠ 能打开；崩溃在加载/渲染阶段，必须用官方代码路径 + 浏览器异常验证，不能只靠猜或截图。**

## 1. 三类独立崩溃源（按出现顺序）

### 崩溃 1：缺失子 VI
早期文件有 6 个 `subvi` 引用磁盘上不存在的 `.vi`（`Open Config Data.vi` / `Read Key.vi` / `Open Connection.vi` / `Access Read ALL.vi` / `Spreadsheet String To Array.vi` / `Application Directory.vi`）。本地预览桩把子 VI 文本设空故未崩；官方版加载报 6 个 "cannot be found" 并崩。

- 定位：`buildHierarchy` 的 `errors` 数组。
- 修复：改成自包含节点（先 CLFN，后占位子 VI），或创建真实存在的子 VI 文件。

### 崩溃 2：缺失全局文件
10 个 `global-variable` 节点引用不存在的 `全局变量.vi`。**这类缺失在 buildHierarchy 里不报错**（官方当节点错误），必须用 `globalVariableErrors(g, cat)` 才查出 13 个错误。

- 修复：生成 `kind:"global"` 的 `全局变量.ovi`，放主 VI **同目录**（主 VI 在子目录时相对路径会解析到子目录导致找不到）。
- 关键：`全局变量.ovi` 的 block-diagram 里**必须有对应控件节点**，reader 才会产出带 `label.text` 的 panel object，`itemObject` 才能按名字匹配。

### 崩溃 3：前面板 toExponential（VI 双击打不开）
工程能打开、树里能看到文件，但双击 VI 无反应。原因：Solder 打开 VI 会同时开**框图 + 前面板**两个窗口，前面板崩则整个 VI 起不来。

```
TypeError: value.toExponential is not a function
  at formatSignificant (core/model/types.mjs)
  at textoValor → drawObject (front-panel.mjs)
```

- 根因：生成脚本给**结构内节点**误写了 `layout.panel`，reader 给它们赋 `panel` 属性，前面板当控件画；数字类型节点拿到对象值（path 值 `{kind,components}`）→ `formatear` → `toExponential` 崩。
- 修复：结构内节点绝不写 `layout.panel`。
- **教训**：验证必须同时测 `?ventana=block-diagram` 和 `?ventana=front-panel`，并抓 `Runtime.exceptionThrown`。

## 2. 断线（红叉）系统定位法

红叉 = `g.cable.roto`。原因两类：loose end / 类型不匹配。**不要猜，用官方代码算**：

```js
const t = Gr.tipos(g, cat);       // 官方类型解析
for (const c of g.cables) {
  const info = t.cables.get(c.id);
  if (info?.roto) console.log(c.id, info.roto);  // 精确原因
}
```

固化为 `tools/check_solder_wires.mjs`，每次改完必跑，目标 `BROKEN 0 of N`。

实际修过的 12 条断线：

| 原因 | 修复 |
|---|---|
| 隧道 `indexed:true` 让输入隧道内部端口维度错 | 输入隧道改非索引 |
| CLFN string 参数连入 path | 加 `path-to-string` 节点 |
| `array-size` 的 size 是 `array i32`（2D 输入）连给标量 indicator | 加 `index-array` + 常量 0 取第 0 项 |
| 键名 array 连 DLL 标量 key | 加 `index-array` 取 [0] |
| 全局项类型与连线不符 | 全局文件里改类型（path / 3D number） |
| 手写 bends 坐标与节点位置不符，线折回 | 去掉自定义 bends，由 Solder 自动布线 |

浏览器端复核：`document.querySelectorAll('g.cable.roto').length` 应为 0。

## 3. `.ovi` 格式要点

- `config` 写**扁平值**，不是 `{type, value}` 描述符。
- `wire.bends` 放 `layout.wires`，键是连线的 `to` 端点；格式是交替 x/y 的数字数组，从 x 开始以 x 结束。
- For 循环的 N 端子用连线 `结构.N`，不是 count 属性；迭代端子 `结构.i`。
- 全局变量端子名 `value`；`index-array` 输入 `array`；`build-array` 输入 `element-N`。
- 隧道节点端口是 `x`（进）/ `y`（出），不是 `array`/`element`。
- 子 VI 连接器：`connector:{pattern:4815, inputs:[{name,cell:0..3}], outputs:[{name,cell:8..11}]}`；block-diagram 节点类型必须匹配方向（输出用 `*-indicator` 而非 `*-control`，否则 connectorPorts 崩 `own.name undefined`）。
- Flat Sequence：`structure={name,kind:'flat-sequence',frames:[{body:{nodes,wires,structures}}...]}`；reader 给节点赋 `dentro=结构id,marco=帧号`；layout 用 `frame-widths:[...]` + `active-frame:0`。
- 全局 OVI：`kind:"global"`，前面板含各变量控件，block-diagram 空但需有对应控件节点。

## 4. 验证流程（标准作业）

```bash
# 1) 生成顺序：子VI → 全局 → 主VI → 工程
python tools/gen_solder_subvis.py
python tools/gen_solder_global.py
python tools/gen_solder_init.py
python tools/gen_solder_project.py

# 2) 官方 schema + 类型检查（必跑）
python -c "import json,jsonschema; ..."   # 两个 .ovi 都应为 0
node tools/check_solder_wires.mjs "<工程目录>/"   # BROKEN 0 of N, HIERARCHY 0

# 3) 官方 reader + buildHierarchy + globalVariableErrors（Node 脚本）
#    应 hierarchy errors=0, globalVariableErrors=0, subvi nodes=0

# 4) 浏览器实测两个窗口
msedge --headless=new --remote-debugging-port=9333 ...
# 抓 ?ventana=block-diagram 的 g.cable.roto == 0
# 抓 ?ventana=front-panel 的 Runtime.exceptionThrown == none
```

## 5. 环境坑

- 本机 Node 22，Solder 仓库要求 Node 24 → 用 Python `ThreadingHTTPServer` + Electron API 桩在浏览器渲染，不必装官方 exe；但**官方 exe 行为更严格**，最终要以官方路径验证。
- 官方安装包：`https://github.com/anlaco/solder/releases` 的 `Solder-<版本>-win-x64.exe`。
- **端口冲突**：曾有旧预览进程与新进程同时监听 8791，请求被旧进程接管，一直看到旧内容假象（`__OVI__.key` 仍是 `/temp/Temperature Monitor.ovi`）。"改了没生效"先 `netstat -ano | grep :端口` 查占用，杀干净再换端口。
- CDP 默认视口约 800px 宽只显示左上；用 `--window-size=1800,1000` 或 `Emulation.setDeviceMetricsOverride` + `body.zoom` 看全貌。

## 6. Solder 能力边界

支持 While / For / Case / Flat-Stacked Sequence；**不支持 Event Structure 与 Timed Loop**。目标架构里这两个结构需用真实 LabVIEW 渲染或自研引擎补足。path 类型连线是青色虚线（正常，非断线）。
