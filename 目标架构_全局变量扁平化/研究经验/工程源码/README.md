# 工程源码索引

这里保存改造过程中实际产出、并在 LabVIEW 2018 / Solder 上验证过的工程源码。与上层文档配套阅读。

## 全局缓存重构/

纯 LabVIEW LV2 全局缓存实现（V1 八 VI + V2 精简保留在 README 里）。

- `AppGlobal.vi`：唯一 LV2 全局，Cache(Variant)。
- `AppCache_Init.vi`：启动时一次读 INI + 28 表。
- `AppCache_Get.vi`：只读接口，一次返回 IniFound/IniValue + TableFound/Data/RowCount/ColCount。
- `Test_AppCache_E2E.vi`：自检，实测 AllPass（INI 39 / 表 28）。
- `aixml/`：对应的 AIXML 源，`tools/`：生成器与构建器。

## 全局缓存 DLL/

用户提议的 DLL 化实现。

- `src/AppCacheDll.cpp/.h/.def`：无 CRT freestanding C++，8 个 stdcall 导出。
- `x86/AppCacheDll.dll`：已编译 32-bit DLL（12KB）。
- `test/test_host.cpp` + `test_host.exe` + `result.txt`：实测 ALLPASS。
- `tools/build_dll.py`：编译脚本。

## 计量校准重构/

同一缓存模式在计量校准模块的应用，`Test_Calib_E2E.vi` 实测 AllPass。

## LVBlockStudio_tools/

自研绘图引擎的全部工具脚本（`目标架构_全局变量扁平化/LVBlockStudio/` 有完整版含 HTML 和资源）：

- `lvblocks.py`：场景 JSON → PNG/SVG CLI。
- `aixml2scene.py`：AIXML → 场景 JSON（中文 mojibake 还原）。
- `extract_skins.py`：从真实渲染 PNG 提取结构皮肤。
- `gen_solder_*.py` / `check_solder_wires.mjs` / `solder_*.py|mjs`：Solder 工程生成、断线检查、预览与 CDP 截图。
- `gen_solder_init_flat_backup.py`：Flat Sequence 改造前的平铺版备份。

> 所有 VI 用 LabVIEW 2018 32-bit 打开；DLL 为 x86；Solder 演示工程在 `../../Solder工程/`。
