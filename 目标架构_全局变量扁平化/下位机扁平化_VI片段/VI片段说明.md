# 下位机扁平化 · VI 片段（真实可构建）

这不是设计稿——下面的 `.vi` 是用 AIXML 工具链**真实构建成功、并反向导出验证过结构**的片段。

## 1. 已经给你做好的两个 VI

目录：`新建工程/下位机扁平化/`

| 文件 | 大小 | 作用 | 对应方案里的角色 |
|---|---|---|---|
| `DataConvert.vi` | 6319 B | DBL 数组 → 逗号分隔字符串，命令字+参数打包成 `array{string}` | 替代原 12 个 Convert VI，消息不用簇/variant |
| `MsgProc.vi` | 5599 B | 消息数组解码：`[0]`命令字、`[1]`参数，Equal? 判断是否 GetAI | `消息处理.vi` 的核心，证明消息扁平化 |
| `aixml/DataConvert.aixml.xml` | — | DataConvert 的源码 | 可改、可重建 |
| `aixml/MsgProc.aixml.xml` | — | MsgProc 的源码 | 可改、可重建 |
| `tools/build_vi.py` | — | 构建器：AIXML → .vi | 一条命令重建 |
| `tools/to_cn.py` | — | 中文名转换（见第 4 节限制） | — |

两个 VI 都能被 LabVIEW 2018 打开，能被 `vi2aixml.py` 反向导出（验证结构完整）。

## 2. DataConvert.vi 的代码片段（AIXML 源码）

```xml
<VI _name="DataConvert.vi" description="Convert DBL array to comma-separated string for TCP.">
  <Control _name="DBLArray" type="array{double}" uid="1" ... outputs="value:1.value" />
  <Control _name="Command" type="string" uid="2" ... outputs="value:2.value" />
  <Indicator _name="ResultString" type="string" uid="3" ... inputs="value:resultStr" />
  <Indicator _name="FullMessage" type="array{string}" uid="4" ... inputs="value:fullMsg" />
  <Constant _name="Comma" type="string" value="," outputs="value:comma" />
  <Constant _name="Digits" type="int32" value="6" outputs="value:digits" />

  <Structure _name="For Loop" uid="100">
    <Tunnel _id="In1" inputs="value:1.value" mode="index" outputs="value:element" />
    <Tunnel _id="In2" inputs="value:comma" outputs="value:commaIn" />
    <Tunnel _id="In3" inputs="value:digits" outputs="value:digitsIn" />
    <ShiftReg uid="102">
      <Left inputs="value:empty" outputs="value:acc" />
      <Right inputs="value:accNext" outputs="value:resultStr" />
    </ShiftReg>
    <Node _name="Number To Fractional String"
          inputs="number:element,precision (6):digitsIn"
          outputs="F-format string:numStr" />
    <Node _name="Concatenate Strings"
          inputs="string 1:acc,string 2:commaIn,string 3:numStr"
          outputs="concatenated string:accNext" />
  </Structure>
  <Node _name="Build Array" inputs="element:2.value,element:resultStr"
        outputs="appended array:fullMsg" />
</VI>
```

**框图逻辑**（LabVIEW 里看到的）：
```
DBL数组 ──[For Loop 自动索引]──┬─ Number To Fractional String ─┐
                               │                              ├─ Concatenate Strings ──[移位寄存器累积]── 字符串结果
逗号 ───────────────────────────┘                              │
命令字 ────────────────────────────────────────────────────────┴─ Build Array ── 完整消息 = [命令字, 数据字符串]
```

**关键点**：`完整消息` 是 `array{string}`，**不是 cluster、不是 variant**。这就是下位机消息扁平化的核心——原来 `Message Cluster={string, variant}`，现在就是个字符串数组。

## 3. MsgProc.vi 的代码片段

```xml
<VI _name="MsgProc.vi" description="Decode message: [0]=command,[1..]=params. No cluster/variant.">
  <Control _name="Message" type="array{string}" outputs="value:1.value" />
  <Indicator _name="Command" type="string" inputs="value:cmd" />
  <Indicator _name="IsGetAI" type="bool" inputs="value:isget" />
  <Indicator _name="FirstParam" type="string" inputs="value:param1" />
  <Constant _name="Zero" type="int32" value="0" outputs="value:zero" />
  <Constant _name="One" type="int32" value="1" outputs="value:one" />
  <Constant _name="GetAICmd" type="string" value="GetAI" outputs="value:getai" />
  <Node _name="Index Array" inputs="array:1.value,index:zero" outputs="element:cmd" />
  <Node _name="Equal?" inputs="x:cmd,y:getai" outputs="x = y?:isget" />
  <Node _name="Index Array" inputs="array:1.value,index:one" outputs="element:param1" />
</VI>
```

**框图逻辑**：
```
Message[array{string}]
   ├─ Index Array[0] → 命令字 (string)
   │      └─ Equal?("GetAI") → IsGetAI (bool)
   └─ Index Array[1] → 第一参数 (string)
```

没有 Unbundle By Name、没有 Variant To Data、没有 Message Cluster 簇——**原来层层解包的消息处理，现在就是两次 Index Array + 一次 Equal?**。

## 4. 构建方法（一条命令）

```bash
cd "新建工程/下位机扁平化"
python tools/build_vi.py DataConvert MsgProc
```

输出：`DataConvert.vi`、`MsgProc.vi`（LabVIEW 2018 32-bit）。构建器路径在 `tools/build_vi.py` 里，可通过环境变量 `LABVIEW2018_ROOT` / `AIXML2VI` / `PYLVIEW_PYTHON` 覆盖。

## 5. 重要限制：中文名 VI

**AIXML 方言不能直接构建中文名 VI**——composer 用 mac_roman 编码，中文字符会 `UnicodeEncodeError`。我实测过：
- 英文名（`DataConvert.vi` / `MsgProc.vi`）→ 构建成功 ✓
- 中文名（`数据转换.vi`）→ 直接写中文失败；`GBK→latin1` mojibake 也失败（0x80–0x9F 控制码 mac_roman 不认）

**解决方案（三选一）**：
1. **VI 用英文名，控件名也用英文**（本片段采用，最稳）；界面显示文字放在前面板标签里手工改。
2. **用 LabVIEW MCP 直接建中文名 VI**（`mcp__labview` 工具链），不经过 AIXML。
3. **构建后手工重命名**：先英文名构建，再在 LabVIEW 里 Save As 成中文名，内部控件名一并改。

方案文档里写的中文 VI 名（`全局变量.vi`/`初始化.vi`/`消息处理.vi`）建议按方式 2 或 3 落地；这两个演示片段用英文名证明技术路径可行。

## 6. AIXML 方言踩坑记录（这次实际遇到的）

| 错误 | 原因 | 正确写法 |
|---|---|---|
| `UNSUPPORTED: <ShiftRegister>` | 标签名错 | `<ShiftReg>` 包 `<Left>`/`<Right>` |
| `no terminal 'x'` | Number To Fractional String 端子名错 | `number` / `precision (6)` / 输出 `F-format string` |
| `net 'comma' crosses a diagram boundary` | 循环内用了外部常量 | 给循环加输入 Tunnel |
| `case tunnel: no typed wire reaches it` | Case 输出隧道缺 frame 内的 half | 每个 CaseFrame 加 `<Tunnel _id="Out1">` |
| `net 'zero' crosses a diagram boundary` | Case 内用外部常量 | 给 Case 加输入 Tunnel |
| `中文 UnicodeEncodeError` | mac_roman 编码 | 用英文名（见第 5 节） |

## 7. 下一步

这两个片段证明了"消息用数组、不用簇/variant"和"12 个转换 VI 合并成 1 个"技术上完全可行。要继续的话，按 `下位机扁平化方案_≤15VI.md` 的顺序：

1. 全局变量.vi（LabVIEW MCP 建，中文名，LV2 global）
2. 初始化.vi（AIXML 构建，英文名 `Init.vi` 再改名）
3. 采集/存盘/TCP 三循环
4. 把这两个片段正式并入（DataConvert → 数据转换，MsgProc → 消息处理）
