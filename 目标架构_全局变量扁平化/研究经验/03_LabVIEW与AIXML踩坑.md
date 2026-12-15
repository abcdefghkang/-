# LabVIEW 与 AIXML 工具链踩坑

## 环境

- LabVIEW 2018（32-bit）。
- AIXML 工具：`/c/Users/heiyashi/labview-mcp/bin/pylabview/python.exe` + `bin/scripts/aixml-pylabview/vi2aixml.py`（VI → AIXML）。
- 构建：`tools/build_vi2018.py` 用 pylabview composer 从 AIXML 生成 LV2018 VI。
- 运行验证：LabVIEW MCP 的 `lvai_run_vi_and_read_values`。**不要用自写 COM runner**——读值过早会误判（应在 VI 真正执行完后读）。

## 子 VI 连接器

AIXML 里子 VI 调用点必须写：

```xml
<connection conIdx="..." connection="recommended" />
```

否则调用点找不到端子，报"子 VI 连接器找不到"。`conIdx` 对应连接器窗格的端子索引。

## 数据流与引用

1. **INI config ref / DB connection ref 过循环必须走移位寄存器**，并把更新后的引用传回。不这样做引用会失效。
2. **并行节点用 error 线串起执行顺序**。LabVIEW 数据流不保证并行分支的先后，涉及文件/DB 时必须用 error 链。
3. **Variant 全局不能放 `array.2{variant}`**（Error 91）。表数据统一用 `array.2{string}`。
4. AIXML input 的 type 由循环内**本地 Constant 直接连 Variant To Data**，避免跨 tunnel 丢 type。
5. 条件自动索引：`cond=eq` 的条件自动索引 Tunnel 过滤数组，再 Index Array 取第 0 项（用于 `AppCache_Get` 查表/查键）。

## 数据库

- `DB Tools List Tables.vi` 在目标 `.accdb` 上**返回空** → 表清单改用常量 VI（`AppCache_TableList.vi`）维护 28 张表名。
- 32 位 ACE ODBC 细节见 `01_全局缓存与DLL化.md`。

## 中文编码

- `vi2aixml.py` 导出 AIXML 时中文是 mojibake。`aixml2scene.py` 按 GBK 还原：**latin1/cp1252 优先于 mac_roman**。
- `aixml2vi.py` 反向编译时，把中文按 GBK 再编码成 mac_roman mojibake 才能被 LV2018 正确显示。

## 工具链边界

- `vi2aixml.py` **不导出 `timeLoop`**（Timed Loop）节点；主界面的主 While/Event 循环不在转换结果里，只有 Flat Sequence 首帧 + 内嵌 For Loop + 9 个前面板端子。
- AIXML 工具链**不支持 Call Library Function Node**（extFunc 是 reader gap）→ 不能在 LabVIEW 内自动生成 CLFN，只能手工在 LabVIEW 里"工具→导入→共享库"配置，或走 DLL + 手工 CLFN。
- 自定义簇不要用；目标架构 0 自建簇，仅错误簇（3 元素）保留。

## 原工程扫描结论

- INI：`Action Config Ini.vi`（13 个调用方）懒读 `D:\资源配置\System Config.ini`。
- 数据库访问集中在 `协议控制/系统支持/Access/Access Link|Read|Read ALL|Write|Write CMD.vi`，调用方含协议解析 / 信号名称索引 / XControl APSC 等。
- 本改造**未改动原工程任何文件**，所有新 VI 在 `新建工程/` 下。

## 验收数据汇总

| 实现 | 结果 |
|---|---|
| 全局缓存 V1 | AllPass, IniCount=39, TableCount=28, 0.6s |
| 全局缓存 V2 | AllPass, IniCount=39, TableCount=28, runMs≈660 |
| DLL 版 test_host | ALLPASS, INI 39, 表 28, 中文值正确, 00 信号总表 140x14 |
| 计量校准重构 | Test_Calib_E2E AllPass |
