# LVBlockStudio · LabVIEW 风格程序框图绘制引擎 v1.0

一个**独立、可离线运行**的 LabVIEW 风格程序框图绘制软件（单文件 HTML + JS，无外部依赖）。
它不依赖 LabVIEW，也不生成 VI；只负责把“场景 JSON”画成 LabVIEW 2018 视觉规范的框图（PNG / SVG），
并**预留了完整的程序化接口**，后续 AI 只需写 JSON 或调用 JS API / CLI 就能批量出图。

---

## 1. 目录

```text
LVBlockStudio/
├─ lvblockstudio.html        # 绘制引擎 + 编辑器（双击打开即可用）
├─ tools/lvblocks.py         # CLI：JSON → PNG / SVG（AI 批处理入口）
├─ examples/
│  ├─ 01_界面索引刷新.json
│  ├─ 02_配置分区读取.json
│  ├─ 03_用户登录校验.json
│  ├─ 04_界面刷新循环.json
│  ├─ 05_流体试验台_AIXML.json # 由真实 VI 的 AIXML 自动转换（见 §7）
│  └─ 06_真实结构皮肤展示.json # 6 种真实 LabVIEW 结构皮肤展示（见 §8）
├─ exports/                  # CLI 实测导出的 PNG / SVG
│  ├─ 01_界面索引刷新.png …
│  ├─ 04_界面刷新循环.svg
│  ├─ 05_流体试验台_AIXML.png / .svg
│  ├─ 05_流体试验台_AIXML_预览.html # 编辑器 + 预载该场景，双击即可看
│  ├─ 06_真实结构皮肤展示.png / _预览.html
│  └─ 04_界面刷新循环.png 等实测导出
├─ tools/aixml2scene.py      # AIXML → 场景 JSON（含自动布局）
├─ tools/extract_skins.py    # 从 LabVIEW 原生渲染 PNG 提取 6 种结构皮肤并嵌入 HTML
├─ assets/source/            # 用于提取皮肤的 LabVIEW 2018 原生渲染 PNG
└─ assets/skins/             # sequence/case/event/for/while/timed 真实结构外框 PNG
└─ README_API.md             # 本文件：场景格式 / JS API / CLI / AI 接入
```

打开方式：直接双击 `lvblockstudio.html`（Edge / Chrome / Chromium，推荐 1920 宽屏）。

---

## 2. 界面怎么用

- **左侧面板**：点按钮即添加元素 —— 结构（For/While/Case/Event/Flat Sequence）、端子、常量、全局变量（读/写）、节点（Index Array / Build Array / Replace Array Subset / Equal? / And / Property Node / Invoke Node / Read Key 等 27 个），文字注释。
- **选择模式 (V)**：点选元素；拖动移动（8 px 网格对齐；按住 Alt 可 1 px 自由拖）；双击改标签/常量值；Delete 删除；右侧属性面板可改标签、数据类型、方向、坐标、宽高、结构类型/选择器/注释。
- **连线模式 (C)**：所有元素的端口出现蓝色圆点；从一个端口拖到另一个端口即可连线（自动直角路由；数据类型默认由源元素推断）。
- **连线属性**：点选一条连线，可改数据类型、起点/终点、自定义拐点 `points`、删除。
- **撤销/重做**：Ctrl+Z / Ctrl+Y，工具栏按钮。
- **文件**：载入示例、导入 JSON、导出 JSON、导出 SVG、导出 PNG(2x)、缩放 75%–200%。
- **视觉规范（LabVIEW 2018）**：橙 DBL / 蓝整数 / 绿布尔 / 粉字符串 / 青路径 / 棕黄错误簇 / 紫引用；线宽 2 px 标量、3.6 px 一维数组、4.6 px 二维表；For Loop 左上蓝 `N` 左下蓝 `i`；While Loop `i` + 右下红色停止端子；Case/Event 浅青选择器标签；结构边框细灰；跨边框导线自动画隧道小方块；控件/指示器为彩色厚边+类型徽标的端子；节点为 30×30 图标瓦片+下方标签。
- **紧凑模式（默认）**：端子高 24px、标签 8–10.5px、徽标 7.5px、连线 1.5–3.4px，贴近真实 LabVIEW 的比例；结构外框默认用 SVG 绘制。

---

## 3. 场景 JSON 格式（AI 出图的主接口）

一个场景 = 一张框图。**坐标为场景像素坐标（左上原点，x 向右，y 向下）**；元素平铺在 `items`，连线在 `wires`。

```json
{
  "version": "1.0",
  "title": "界面索引刷新",
  "width": 960,
  "height": 420,
  "items": [ ... ],
  "wires": [ ... ]
}
```

### 3.1 元素 item 公共字段

| 字段 | 说明 |
|---|---|
| `id` | 唯一 ID（省略时自动生成；连线用它引用） |
| `type` | `terminal` / `constant` / `global` / `node` / `structure` / `text` |
| `x`,`y` | 左上角坐标（`node` 为 30×30 图标瓦片左上；标签自动画在下方 y+42） |
| `label` | 端子/节点/全局变量的显示文字（`constant` 用 `value`） |
| `dtype` | 数据类型键，见 3.4（`node` 可带，用于属性显示/推断连线颜色；`constant/terminal/global` 必填） |

### 3.2 各 type 专属字段

**terminal（前面板端子）**
```json
{"id":"t1","type":"terminal","dir":"control","label":"表_00 信号总表","dtype":"array2d_string",
 "x":20,"y":36,"w":160,"h":42}
```
- `dir`: `control`（控件/输入，端口在右，左侧有小三角）或 `indicator`（指示器/输出，端口在左）
- `w,h` 可省略（按标签长度估算）；端口名固定 `value`。

**constant（常量）**
```json
{"id":"c1","type":"constant","dtype":"int","value":"2","x":405,"y":132}
```
- `value` 可为字符串/数字；`w,h` 省略时自动按字符数。端口名 `value`，固定从右侧出。
- 显示文本可用 `"display":"..."`，与完整 `value` 分离（长数组只显示摘要，完整值放 `value`，`tip` 为悬停提示）；`"display"` 支持 `\n` 多行。

**global（全局变量节点）**
```json
{"id":"g1","type":"global","mode":"read","label":"配置_系统信息","dtype":"array2d_string","x":20,"y":150,"w":170,"h":42}
```
- `mode`: `read`（端口在右，输出）或 `write`（端口在左，输入，显示“写 · …”）
- 橙色边框 + `G` 徽标；端口名 `value`。

**node（函数 / 子VI 节点）**
```json
{"id":"n1","type":"node","icon":"index_array","label":"Index Array","x":250,"y":130}
```
- `icon` 见 3.5；`label` 默认取节点库中文/英文名，标签自动居中显示在瓦片下方。
- 端口名由 icon 固定（可用 `LVBlocks.getPorts(item)` 或 3.5 表查询）。
- **任意节点**：`"icon":"generic"` + `"ports":[["端口名","left"|"right",比例],…]` + `"glyph":"ƒ"` 可画任意子 VI / 函数节点（端口名可为中文）；`"label"` 支持 `\n` 多行，画在节点下方；`w/h` 默认 30×30，可指定 `46×30` 画成子 VI 盒子；`labelBelow:false` 时标签画在框内。

**structure（结构框）**
```json
{"id":"f1","type":"structure","subtype":"for","x":205,"y":85,"w":440,"h":235,
 "comment":"For Loop 行 i（自动索引）"}
```
- `subtype`: `for` / `while` / `case` / `event` / `sequence`
- `selector`: Case/Event 顶部的选择器文字（如 `"True"`、`"\"Idle\", Default"`、`"菜单选择"`）
- `comment`: 结构框左上内部注释（可选，画在 N 右边）
- For/While 提供端口：`while` 的 `stop` 端口（右下红圆，可接布尔停止线）；内部元素照常按场景坐标放置，跨结构边框的连线自动产生隧道方块。
- **六种结构均已换成 LabVIEW 2018 原生渲染像素皮肤**（见 §8）：`sequence`（帧号 0）、`case`（链状边框+选择器）、`event`、`for`（N/i）、`while`（i/停止端子+隧道）、`timed`（计时配置面板）。`timed` 为新增 subtype；`selector` 仍由 SVG 绘制在皮肤之上。

**text（文字注释）**
```json
{"id":"tx","type":"text","label":"列索引：0 ID · 1 用户名","x":40,"y":400,"size":12,"color":"#475569"}
```
- `label` 支持 `\n` 换行；`size` 默认 12。

### 3.3 连线 wire 格式

```json
{"id":"w1","from":["t1","value"],"to":["n1","array"],"dtype":"array2d_string"}
```
- `from`/`to`：`[itemId, portName]` 或 `"itemId:portName"`；端点必须是元素 id + 3.5 表中的端口名。
- `dtype`：决定导线颜色与粗细（见 3.4）；省略时按源/目标元素的 `dtype` 推断。
- `points`（可选）：自定义正交拐点数组 `[[x,y],[x,y],...]`（覆盖自动路由；含端点）。自动路由为 LabVIEW 式直角折线：水平端口间取中值 x 走 Z 线，其余走 L 线。
- 同一端口可连多条 wire（分支）；跨结构边框自动绘制隧道小方块（8×8 白底、线色描边）。
- 节点多端口（如 `replace_subset` 有 `array/index/new element/subarray/output array`）必须写对端口名。

### 3.4 数据类型 dtype

| dtype | 含义 | 导线颜色 | 线宽 | 端子/常量填充 | 徽标 |
|---|---|---|---|---|---|
| `dbl` | DBL 浮点 | `#FF8C00` | 2 | `#FFFDD0` | 1.23 |
| `int` | 整数 I32/U32 | `#0000FF` | 2 | `#DCEFFF` | # |
| `bool` | 布尔 | `#008000` | 2 | `#DDFFDD` | TF |
| `string` | 字符串 | `#FF00FF` | 2 | `#FFE2FF` | abc |
| `path` | 路径 | `#008080` | 2 | `#D8FFFF` | path |
| `err` / `cluster_error` | 错误簇（3 元素） | `#B06000` | 3 | `#FFF0C0` | err |
| `ref` / `ref_vi` | 引用 / VI 引用 | `#007A3D` | 2.2 | `#D8FFE8` | ref / VI |
| `array_dbl` | DBL 一维数组 | `#FF8C00` | 3.6 | `#FFFDD0` | [1.23] |
| `array_int` | 整数一维数组 | `#0000FF` | 3.6 | `#DCEFFF` | [#] |
| `array_bool` | 布尔一维数组 | `#008000` | 3.6 | `#DDFFDD` | [TF] |
| `array_string` | 字符串一维数组 | `#FF00FF` | 3.6 | `#FFE2FF` | [abc] |
| `array2d_string` | 二维字符串数组（表） | `#FF00FF` | 4.6 | `#FFE2FF` | [abc]² |
| `variant` | Variant | `#B06000` | 2.4 | `#FFF0C0` | var |

别名：`double/float→dbl`、`i32/u32/int32/uint32/integer→int`、`boolean→bool`、`str→string`、`array{double}→array_dbl`、`array{string}→array_string`、`array{bool}→array_bool`、`array2d/table→array2d_string`。未知值回退 `dbl`。

### 3.5 节点 icon 与端口名

| icon | 显示名 | 输入端口（side） | 输出端口 |
|---|---|---|---|
| `index_array` | Index Array | `array`(左.30) `index`(左.74) | `element` |
| `build_array` | Build Array | `array`(左.30) `element`(左.72) | `appended array` |
| `replace_subset` | Replace Array Subset | `array`(左.24) `index`(左.50) `new element/subarray`(左.78) | `output array` |
| `search_1d` | Search 1D Array | `array`(左.32) `element`(左.72) | `index` |
| `equal` / `not_equal` / `and` / `or` / `greater` / `add` / `select` | 比较/逻辑/算术 | `x`(左.32) `y`(左.72)（`select` 为 `t?`/`s?`/`f?`） | `result` |
| `increment` | Increment | `x` | `x+1` |
| `array_size` | Array Size | `array` | `size` |
| `property` | Property Node | `reference`(左.32) | `value`(右.45) `error`(右.80) |
| `invoke` | Invoke Node | `reference`(左.32) | `error` |
| `call_vi` | Run VI / Call VI | `input` | `output` `error out` |
| `read_key` | Read Key.vi | `config ref` `key` | `value` |
| `open_config` | Open Config Data.vi | `path` | `config ref` |
| `close_config` | Close Config Data.vi | `config ref` | `error out` |
| `concat` | Concatenate Strings | `string` | `concatenated` |
| `format` | Format Into String | `format` `value` | `result` |
| `wait_ms` | Wait (ms) | `ms` | `timer` |
| `build_waveform` | Build Waveform | `Y` `dt`(底.50) | `waveform` |
| `unbundle` | Unbundle By Name | `input cluster` | `field` |

端口说明：`side` 左/右/上/下，小数表示在线宽/高度方向的比例位置；节点瓦片固定 30×30，标签在 y+42。`getPorts(item)` 返回 `[{name,side,x,y}]`（场景坐标锚点）。

---

## 4. 程序化 API（`window.LVBlocks`）

页面加载后 `window.LVBlocks` 可用；`window` 会派发 `lvblocks:ready` / `lvblocks:change` 事件。

```js
LVBlocks.version                      // "1.0"
LVBlocks.getScene()                   // 返回当前场景 JSON 深拷贝
LVBlocks.setScene(scene) / load(scene)// 载入 JSON 对象或字符串并重绘
LVBlocks.clear()                      // 清空 items/wires
LVBlocks.add(item)                    // 添加一个元素；自动生成 id 并选中 → 返回 item
LVBlocks.addWire({from,to,dtype,points}) // 添加连线 → 返回 wire
LVBlocks.update(id, patch)            // 修改元素属性并重绘（如 {label:"新标签", x:100}）
LVBlocks.remove(id)                   // 删除元素及其所有连线
LVBlocks.getPorts(itemOrId)           // 端口列表及锚点坐标
LVBlocks.listDtypes() / listIcons()   // 可用类型 / 图标
LVBlocks.examples()                   // 内置示例名数组
LVBlocks.loadExample(name)            // 载入内置示例
LVBlocks.exportSVG()                  // 返回含 XML 声明的完整 SVG 字符串
LVBlocks.exportSVGFile(name)          // 浏览器下载 .svg
LVBlocks.exportPNGFile(name, scale, cb) // 浏览器下载 PNG（scale=2 默认）
LVBlocks.undo() / redo() / deleteSel()
LVBlocks.DT / NODE_LIB / NODE_PORTS  // 元数据常量
```

**外部加载场景（三种方式）**
1. 向页面注入全局：`window.__LV_SCENE__ = {…scene…}`（脚本在页面脚本前执行即可）。
2. URL 参数：`lvblockstudio.html?scene=<base64(encodeURIComponent(JSON))>`。
3. `window.postMessage`：
```js
iframe.contentWindow.postMessage({type:"lvblocks:load", scene}, "*");
// 页面回发 → {type:"lvblocks:loaded", ok:true}
// 查询 → {type:"lvblocks:get"} 回发 {type:"lvblocks:scene", scene}
```

**无头导出模式**：`window.__LV_EXPORT__ = true; window.__LV_SCENE__ = scene;`
页面隐藏工具栏/侧栏/属性栏，仅 1:1 输出场景画布（CLI 即用此模式）。

**典型 AI 用法**
```js
LVBlocks.clear();
const t=LVBlocks.add({type:"terminal",dir:"control",label:"表_00 信号总表",dtype:"array2d_string",x:20,y:36,w:160,h:42});
const f=LVBlocks.add({type:"structure",subtype:"for",x:205,y:85,w:440,h:235,comment:"For Loop 行 i"});
const n=LVBlocks.add({type:"node",icon:"index_array",x:250,y:130});
LVBlocks.addWire({from:[t.id,"value"],to:[n.id,"array"],dtype:"array2d_string"});
console.log(LVBlocks.exportSVG());
```

---

## 5. CLI（AI / 脚本批处理）

```bash
cd LVBlockStudio
python tools/lvblocks.py examples/01_界面索引刷新.json exports/out.png --scale 2
python tools/lvblocks.py examples/01_界面索引刷新.json exports/out.svg
python tools/lvblocks.py --print-examples
```
- 自动寻找 Edge / Chrome；找不到时 `--browser <exe路径>`；自定义应用路径 `--app`。
- PNG：无头打开 `lvblockstudio.html`（注入 `__LV_SCENE__` + `__LV_EXPORT__`），按场景 `width×height` × `--scale` 截图。
- SVG：无头调用 `LVBlocks.exportSVG()` 提取完整 `<svg>` 标记（内嵌字体名，不含外链资源）。
- 退出码 0 成功；输出文件即场景完整画布（白底，无编辑器 UI）。

---

## 6. AI 出图约定（建议写入新的系统提示）

1. 只产出 `更新/完整 scene JSON`，不直接改 HTML。
2. 先规划坐标：建议画布宽 960 / 高 240–460；端子放左/右，结构框包住内部元素；节点瓦片 30×30 + 标签 12 px 高，垂直间距 ≥ 60。
3. 结构坐标先于内部元素：先 `structure`，再把 `node/constant` 放其内部并保持 `x,y` 落在框内（隧道自动生成）。
4. 连线用 `[itemId, portName]`；端口名见 3.5；线型 `dtype` 与源元素一致；需要精确绕线时写 `points`。
5. 每生成一版就 `python tools/lvblocks.py scene.json out.png` 并查看 PNG 自检：文字重叠、超出画布、端口未连。
6. 命名规范：`表_00 信号总表` / `配置_*` / `实时_*` / `状态_*` / `控件引用`；全局变量用 `type:"global"`（读 `mode:"read"` / 写 `mode:"write"`）。
7. 同一张模板图可代表多个模块；出图后在图外（HTML/文档）标注“本图代表的模块（VI 文件名）”即可（见 `改造后项目_程序框图` 的用法）。

---

## 7. 把真实 VI 的 AIXML 转成本软件的场景

`tools/aixml2scene.py` 把 `vi2aixml.py` 导出的 AIXML 框图转成场景 JSON，并自动生成坐标：

```bash
# 1) 真实 VI -> AIXML（pylabview 自带工具）
PY="/c/Users/heiyashi/labview-mcp/bin/pylabview/python.exe"
V2A="/c/Users/heiyashi/labview-mcp/bin/scripts/aixml-pylabview/vi2aixml.py"
"$PY" "$V2A" "新型流体回路控制系统试验台.vi" shell.aixml.xml

# 2) AIXML -> LVBlockStudio 场景（自动布局 + 中文 mojibake 还原）
python tools/aixml2scene.py shell.aixml.xml examples/my_shell.json --title "试验台主界面"

# 3) 出 PNG / SVG
python tools/lvblocks.py examples/my_shell.json exports/my_shell.png --scale 2
```

**已实测例子**：`examples/05_流体试验台_AIXML.json`（55 个元素、35 条连线、2037×1028 画布）与 `exports/05_流体试验台_AIXML.png/.svg`。打开 `exports/05_流体试验台_AIXML_预览.html` 会直接在编辑器中预载该场景，可拖动、改标签、继续连线、再导出。

**转换规则**

| AIXML | 场景 JSON | 说明 |
|---|---|---|
| `Flat Sequence Frame` / `For Loop` / `While Loop` / `Case Structure` | `structure` | 子女按缩进归属；跨结构边框的线由隧道自动补小方块 |
| `Constant` / `Control` / `Indicator` | `constant` / `terminal` | 中文 mojibake 按 GBK 还原；数组常量显示摘要、完整值存 `value`/`tip` |
| `Node` / `Call` | `node`（`icon:"generic"` 或 `call_vi`） | 每个真实端子名变成 `ports` 端口；标签多行；无端口的 Call 用 VI 图标 |
| `Node _name="Global Variable"` | `global` | `element` 为全局变量端子名，按输入/输出判断读/写 |
| `Tunnel` | 信号别名 | 内外线直接连到真实节点，不单独画隧道元素 |

**自动布局**：最长路径分层（左→右）+ 相邻节点重心排序 + 每列按邻居居中堆叠；列距 48、行距 16。坐标为自动生成，可在编辑器里随意拖动覆盖。

**边界**：`vi2aixml.py` 对 `timeLoop`（Timed Loop）等节点导出不完整，流体主界面的主循环/事件结构不在本次 AIXML 内；转换结果忠实反映 AIXML 实际包含的部分（Flat Sequence 首帧 + 内嵌 For Loop + 前面板 9 个端子）。要让整张主循环也进入场景，需要更完整的 VI→AIXML 导出（后续可扩展 pylabview walker）。


---

## 8. 真实 LabVIEW 结构皮肤（升级）

用户反馈“手绘 SVG 外框和真实程序框图差距大”。现已把结构外框换成**从 LabVIEW 2018 原生渲染 PNG 里提取的真实像素**：

| subtype | 真实来源 | 保留的真实细节 |
|---|---|---|
| `sequence` | `初始配置文件读取.vi` 的最外层 Flat Sequence | 帧号 `0`、胶卷式边框纹理 |
| `case` | 同 VI 内部 Case 结构 | 链状粗边框、真实隧道方块（选择器文字仍可编辑） |
| `event` | `新型流体回路控制系统试验台.vi` 的 Event Structure | 事件结构外框与端子 |
| `for` | `模板_界面索引刷新.vi` 的 For Loop | 蓝色 `N`/`i`、边框隧道 |
| `while` | `模板_界面刷新循环.vi` 的 While Loop | 蓝色 `i`、红色停止端子、橙色隧道 |
| `timed` | 主界面的 Timed Loop | 蓝色外框、左上角计时配置面板（ms/dt/周期） |

**默认关闭**：真实皮肤以 base64 data URI 嵌在单文件 `lvblockstudio.html` 中，SVG/PNG 导出自带资源、无需外部文件；同时保留 `assets/skins/*.png` 可直接查看。渲染使用 **九宫格切片**：边框厚度固定，不随框大小变形；`for/while` 的 N/i/停止端子与 `case/event` 的选择器标签用 SVG 叠加，仍可编辑。要在某个结构或整张场景启用真实皮肤，给结构加 `"skin":true`，或在场景顶层加 `"skins":true`；默认不启用，避免字体比例不协调。

重新生成皮肤：

```bash
python tools/extract_skins.py     # 需要 assets/source/ 里的 LabVIEW 原生渲染 PNG
```

`examples/06_真实结构皮肤展示.json` / `exports/06_真实结构皮肤展示.png` 展示 6 种结构；`exports/06_真实结构皮肤展示_预览.html` 可打开后直接拖动编辑。AIXML 转换器已把 `Timed Loop` 映射为 `subtype:"timed"`。


---

## 9. 外部工具备选（GitHub 搜索结果）

如果你更想让 AI 直接产出可被 LabVIEW 打开的真实 VI，而不是“画出像 LabVIEW 的图”，这些项目更合适：

| 项目 | 能力 | 地址 |
|---|---|---|
| LVGPT | LLM 写 JSON/YAML graph IR → 生成 LabVIEW VI XML | https://github.com/wyxfhb/LVGPT |
| labview-mcp | AI 通过 MCP 直接创建/编辑/运行真实 VI（本机已装同类工具） | https://github.com/Zuehlke/labview-mcp |
| lvkit | 无 LabVIEW 解析 .vi，渲染忠实 SVG 框图，带 MCP | https://github.com/pragmatest-dev/lvkit |
| Solder | 开源 LabVIEW 克隆编辑器（front panel + block diagram，AGPL） | https://github.com/anlaco/solder |
| LabSpace | LabVIEW 风格类型化框图编辑器，浏览器可运行 | https://github.com/wieslawsoltes/LabSpace |
| draw.io MCP | 通用 AI 画图 MCP，可导出 .drawio/PNG/SVG，但没有 LabVIEW 节点语义 | https://github.com/jgraph/drawio-mcp |

结论：**要真正生成 VI** 用 LVGPT/labview-mcp + LabVIEW 渲染；**要 AI 口述后给可编辑示意图** 继续用本工具（或 draw.io MCP）。


**Solder 实测**（`exports/Solder_程序框图_实测.png` / `Solder_前面板_实测.png`）：
- 用其自带 `Temperature Monitor.ovi` 在本地浏览器渲染成功（该仓库要求 Node 24，本机 Node 22 下我用静态服务 + Electron API 桩绕过了桌面端）。
- 视觉上比我们自绘引擎更像 LabVIEW：橙 DBL / 绿布尔 / 蓝整数连线、带类型徽标的小端子、粗灰循环框、菜单栏/工具栏都接近。
- 局限：节点图标是简化字形而非 NI 原版位图；README 当前列出的结构只有 While / For / Case / Flat-Stacked Sequence，**没有 Event Structure 和 Timed Loop**，对本项目目标架构不够用。`.ovi` 本身是纯 JSON（nodes/wires/structures/layout），AI 生成是可行的，后续可写我们场景 → `.ovi` 的转换器。


## 10. 当前边界

- 这是**独立绘制的 LabVIEW 风格引擎**，不是 LabVIEW 本身；图标为 SVG 矢量近似（非 NI 原版位图），结构 chrome/线色/端子类型色/隧道/N-i 端子/选择器按 LabVIEW 2018 规范实现。
- 不支持真实 LV 语义/编译/运行；不解析 `.vi`。
- 结构内元素不随结构自动群组移动；需要整体移动时改坐标或后续扩展。
- 不提供多帧 Case 的画页堆叠/翻页导出（只画当前选择器标签）；需要多帧可复制 scene 改 `selector` 出多张。
- 如需新增节点图标/端口：在 `lvblockstudio.html` 的 `NODE_LIB`、`NODE_PORTS`、`glyph()` 增补，或通过 CSS/SVG 扩展（接口已稳定）。
