# 全局缓存重构 V2（精简版，LabVIEW 2018 / 32-bit）

核心只有 **3 个 VI**：一个全局变量 + 一个初始化 + 一个查询。之前拆出的 8 个辅助子 VI 已合并删除。

| 文件 | 作用 | 是否必须 |
|---|---|---|
| `AppGlobal.vi` | 真正的 LV2 全局 VI（Instrument Type = Global），唯一控件 `Cache`（Variant），存放整个缓存 | 必须 |
| `AppCache_Init.vi` | **唯一碰 INI/数据库的 VI**：读 `System Config.ini` 全部分区键值 + 数据库 28 张表 → 写入 `AppGlobal.Cache` | 必须，启动时调一次 |
| `AppCache_Get.vi` | 只读全局缓存：一次调用同时返回 INI 查询结果和表查询结果，不碰任何文件/数据库 | 必须，业务只调它 |
| `Test_AppCache_E2E.vi` | 自检/演示，接入时不需要放进工程 | 仅验证 |

AIXML 源在 `aixml/`，重建脚本在 `tools/`。

---

## 1. 端子

`AppCache_Init.vi`

| 方向 | 端子 | 类型 | 说明 |
|---|---|---|---|
| 入 | `IniPath` | path | `System Config.ini` 路径 |
| 入 | `DBPath` | string | `.accdb` 路径 |
| 入 | `Error In` | error cluster | |
| 出 | `Ready` | bool | 无错误且读到至少 1 张表 |
| 出 | `IniCount` | int32 | INI 记录条数（本机 39） |
| 出 | `TableCount` | int32 | 表数量（本机 28） |
| 出 | `Error Out` | error cluster | 出错时看 source 定位到哪张表/哪个阶段 |

`AppCache_Get.vi`

| 方向 | 端子 | 类型 | 说明 |
|---|---|---|---|
| 入 | `Section` | string | 查 INI 用 |
| 入 | `Key` | string | 查 INI 用 |
| 入 | `TableName` | string | 查表用 |
| 入 | `Error In` | error cluster | |
| 出 | `IniFound` | bool | Section+Key 是否存在 |
| 出 | `IniValue` | string | 值（未找到为空串） |
| 出 | `TableFound` | bool | 表是否存在 |
| 出 | `Data` | 2D string array | 整张表（行列同 `SELECT *`，单元格统一为字符串） |
| 出 | `RowCount` / `ColCount` | int32 | 表的行数/列数 |
| 出 | `Error Out` | error cluster | |

只用其中一项时，另一项对应的输入可留空、对应输出不接线即可。

---

## 2. 实测结果（LabVIEW 2018，Test_AppCache_E2E）

输入 `原有工程\System Config.ini` + `C:\temp\prod.accdb`（数据库副本）：

- `AllPass = True`，耗时约 0.66 s
- `Ready=True`，`IniCount=39`，`TableCount=28`，`Error Out` 无错误
- `[系统信息] 更新日期` → `2021.11.16`；`[The PC] 宿主机IP` → `192.168.0.200`
- `01_用户管理` → 2 行 × 6 列；`00 信号总表` → 140 行 × 14 列

完整记录见 [`docs/测试结果.txt`](docs/测试结果.txt)。

---

## 3. 怎么接进原工程（只需两处改动）

### 3.1 启动初始化（放原 `系统初始化.vi` 里一次）

调用 `AppCache_Init.vi`：
- `IniPath`：实际部署目录的 `System Config.ini`（原代码写死 `D:\资源配置\`，按实际路径传）
- `DBPath`：`产品测控数据库.accdb` 实际路径
- 出 `Ready` / `Error Out`：失败弹一次错并停止进主界面

不要在业务分支里重复调用 Init。

### 3.2 原读取点改调 `AppCache_Get.vi`

| 原工程位置 | 数量 | 改法 |
|---|---|---|
| `测试操作\支持文件\Ini File VIs(Mode)\Action Config Ini.vi`（及其内部 `Read SysConfig Ini.vi`） | 13 个调用 VI：`系统初始化.vi`、`协议控制\测试操作\ReadUDPConfig.vi`、`采集控制\TCP Q&A.vi`、`采集控制\TCP Send(The).vi`、`All Signal\Main(FrontPanel).vi`、`All Signal\Obtain Tab Config.vi`、`Log File\Action Log File*.vi`（4 个）、`XYGraph Init.vi`、`缓冲区[XYGraph].vi` | 把调 `Action Config Ini.vi` 改成 `AppCache_Get(Section, Key, TableName="")`，取 `IniValue`/`IniFound` |
| `协议控制\系统支持\Access\Access Link.vi` / `Access Read.vi` / `Access Read ALL.vi`（读库） | 协议解析、信号名称索引、XControl APSC、位状态监控等调用方 | 把 `SELECT *` 读表改成 `AppCache_Get(Section="", Key="", TableName="表名")`，取 `Data`/`RowCount`/`ColCount`；需要数值时对指定列 `Fract/Exp String To Number` 或 `Variant To Data` |
| `Access Write*.vi`（写库） | 写操作 | 保留原写路径（只读缓存不接管写库）；写完是否刷新缓存按业务决定，简单做法是下次启动生效 |

数据库表清单在 `AppCache_Init.vi` 的 `TableList` 常量（28 张业务表，不含 `~TMPCLP*` 临时表）；以后数据库加表/删表改这一个常量即可。

---

## 4. 缓存结构（放在 `AppGlobal.Cache` 的 Variant 内）

```
cluster{
    bool     Initialized,
    string   IniPath,
    string   DBPath,
    array{cluster{string.Section, string.Key, string.Value}}.Ini,   // 39 条
    array{cluster{string.Name, array.2{string}.Data}}.Tables        // 28 张表
}
```

`AppCache_Get` 内部用同一个类型常量做 `Variant To Data`，再按 `Section/Key` 或 `TableName` 过滤。

---

## 5. 边界与注意

- 本轮仍未改动 `原有工程\` 下任何文件；死代码/禁用分支的删除和入口切换等确认本模块后再做。
- 表数据统一是字符串二维数组；数值/时间列由调用方转换。
- 全局数据随 `AppGlobal.vi` 留在内存期间有效；主程序运行期间常驻。开发环境里跑 `AppCache_Init` 后保持运行的 VI 不关闭，再单独跑 `AppCache_Get` 即可；若由外部脚本单次调用并释放引用，LabVIEW 可能卸载全局 VI，下次需重新 Init。
- 只验证 LabVIEW 2018 32-bit；2026 未测。
- 工具链/坑点（同上一版）：AIXML 子 VI 必须写 `conIdx` 才能被调用；INI config 引用、DB connection 引用过循环必须走移位寄存器；全局 Variant 不要放 `array.2{variant}`（会 Error 91），表数据先转 `array.2{string}`；并行节点用 error 线串执行顺序；本机 LV2018 的 `DB Tools List Tables.vi` 对该库返回空，因此表清单写在常量里。
- 中文常量用 `gbk → latin-1` 写入 AIXML；`tools/gen_sources.py` 已封装。

---

## 6. 重新生成

```powershell
cd "新建工程\全局缓存重构"
python tools\gen_sources.py      # 改了表清单/结构后先生成 aixml\*.aixml.xml
python tools\build_vi2018.py     # 用 pylabview composer 重建 3 个 VI（LV2018 32-bit）
```

环境变量 `LABVIEW2018_ROOT`、`AIXML2VI`、`PYLVIEW_PYTHON` 可覆盖工具路径。
`AppGlobal.vi` 是二进制全局 VI 依赖，构建时复制到临时目录，不能由 AIXML 重建。
