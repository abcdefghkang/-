# -*- coding: utf-8 -*-
# 续：协议字典、数据层、设备层、日志、缺口、索引、装配
import os, json, csv, re, html, collections

proto2 = '''<h4>9.3.1　串口通道配置表（12 行）</h4>
<p>同一对物理串口在不同协议版本下复用，靠“协议版本”列区分：</p>
<table><thead><tr><th>ID</th><th>端口名</th><th>端口</th><th>波特率</th><th>数据位</th><th>停止位</th><th>校验</th><th>协议版本</th></tr></thead><tbody>
<tr><td class="n">1/2</td><td>全(4B)/全(4C)</td><td class="n">COM7 / COM8</td><td class="n">115200</td><td class="n">8</td><td class="n">2</td><td class="n">1</td><td>全</td></tr>
<tr><td class="n">7/8</td><td>1B(4B)/1B(4C)</td><td class="n">COM7 / COM8</td><td class="n">115200</td><td class="n">8</td><td class="n">2</td><td class="n">1</td><td>1B</td></tr>
<tr><td class="n">10–17</td><td>1B(4B)/1B(4C)</td><td class="n">COM7 / COM8</td><td class="n">115200</td><td class="n">8</td><td class="n">2</td><td class="n">1</td><td>128 / 20A / 20A_C / 2A</td></tr>
</tbody></table>
<p class="src">注：表内“端口名”统一写作 1B(4B)/1B(4C)，是历史复制未改名；实际由“协议版本”列区分。</p>

<h4>9.3.2　串口消息描述表（12 行，帧格式定义）</h4>
<table><thead><tr><th>MsgID</th><th>方向</th><th>描述</th><th>帧头</th><th>帧头2</th><th>长度(字节)</th><th>协议版本</th></tr></thead><tbody>
<tr><td class="n">100 / 101</td><td>R / T</td><td>接收/发送 APSC(4B)</td><td class="n">AA55</td><td class="n">0000</td><td class="n">90 / 56</td><td>全</td></tr>
<tr><td class="n">200 / 201</td><td>R / T</td><td>接收/发送 APSC(4B)</td><td class="n">AA55</td><td class="n">0000</td><td class="n">98 / 58</td><td>1B</td></tr>
<tr><td class="n">300/301 · 400/401 · 500/501 · 600/601</td><td>R / T</td><td>接收/发送 APSC(4B)</td><td class="n">AA55</td><td class="n">0000</td><td class="n">128 / 64</td><td>128 · 20A · 20A_C · 2A</td></tr>
</tbody></table>

<h4>9.3.3　协议版本加载（1 行）</h4>
<p>表内仅一条记录：<code>1B | 0</code>。含义是“当前激活协议 = 1B，偏移/索引 0”。这解释了 <code>协议版本加载.vi</code> 为什么只读一行却要查库 —— 它把“当前协议”持久化在数据库里，重启后仍然生效。</p>

<h4>9.3.4　APS 系统运行命令表（408 行，节选 20A 段）</h4>
<p>列：<b>命令ID | 命令名称 | 命令值 | 备注 | 起始位 | 位长 | 协议版本 | 命令类别</b>。命令值 0x00–0x0A 正好构成 APSC 的完整操作集：</p>
<table><thead><tr><th>ID</th><th>命令名称</th><th>值</th><th>起始位</th><th>位长</th><th>协议</th></tr></thead><tbody>
<tr><td class="n">137</td><td>无命令（预留）</td><td class="n">0x00</td><td class="n">8</td><td class="n">48</td><td>全</td></tr>
<tr><td class="n">205</td><td>无命令</td><td class="n">0x00</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">206</td><td>辅助动力自动起动请求</td><td class="n">0x01</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">207</td><td>辅助动力自动停车</td><td class="n">0x02</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">208</td><td>打开左 ATS 引气关断阀</td><td class="n">0x03</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">209</td><td>打开右 ATS 引气关断阀</td><td class="n">0x04</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">210</td><td>环控使用 APU 引气需求</td><td class="n">0x05</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">211</td><td>GMP 启动 APU</td><td class="n">0x06</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">212</td><td>GMP 停转 APU</td><td class="n">0x07</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">213</td><td>APU 冷运转</td><td class="n">0x08</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">214</td><td>APU 假起动</td><td class="n">0x09</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
<tr><td class="n">215</td><td>50% 磨合（地面测试设备用）</td><td class="n">0x0A</td><td class="n">8</td><td class="n">48</td><td>20A</td></tr>
</tbody></table>
<p>另外还有类别 <b>读取APS</b> 与 <b>设置APS</b> 两大段（对应界面“读取 APS 系统及关键 LRU / 设置 APS 系统及关键 LRU”两个 XControl 与 8 个专用 VI）。</p>

<h4>9.3.5　协议信号解析定义表（1 869 行）—— 全工程最核心的字典</h4>
<p>列：<b>信号ID | … | 起始位 | 字节偏移 | 信号名称 | | 位宽 | 位置 | 单位 | 系数 | | 类别 | 数据类型 | 有效 | | 顺序 | …</b>。信号 ID 的编号规则即寻址规则：<code>A0xxx</code> = 模拟量，<code>B0xxx</code> = 故障字/位。节选：</p>
<table><thead><tr><th>信号ID</th><th>名称</th><th>位宽</th><th>字节偏移</th><th>单位</th><th>系数</th><th>类别</th><th>类型</th><th>顺序</th></tr></thead><tbody>
<tr><td class="n">A0239</td><td>APSC 供电电压</td><td class="n">8</td><td class="n">280</td><td>V</td><td class="n">0.5</td><td>模拟量</td><td>U8</td><td class="n">0</td></tr>
<tr><td class="n">A0240</td><td>功率输出用电电流监测</td><td class="n">16</td><td class="n">288</td><td>A</td><td class="n">0.1</td><td>模拟量</td><td>U16</td><td class="n">1</td></tr>
<tr><td class="n">A0241</td><td>APU 转速</td><td class="n">16</td><td class="n">304</td><td>%</td><td class="n">0.1</td><td>模拟量</td><td>U16</td><td class="n">2</td></tr>
<tr><td class="n">A0242</td><td>APU 进口温度</td><td class="n">16</td><td class="n">320</td><td>℃</td><td class="n">1</td><td>模拟量</td><td>I16</td><td class="n">3</td></tr>
<tr><td class="n">A0243</td><td>APU 进口压力</td><td class="n">8</td><td class="n">336</td><td>Kpa</td><td class="n">1</td><td>模拟量</td><td>U8</td><td class="n">4</td></tr>
<tr><td class="n">A0244</td><td>冷端补偿温度</td><td class="n">16</td><td class="n">344</td><td>℃</td><td class="n">1</td><td>模拟量</td><td>I16</td><td class="n">5</td></tr>
<tr><td class="n">A0245</td><td>燃油压力</td><td class="n">8</td><td class="n">360</td><td>Kpa</td><td class="n">10</td><td>模拟量</td><td>U8</td><td class="n">6</td></tr>
<tr><td class="n">A0246</td><td>主燃油伺服电流</td><td class="n">8</td><td class="n">368</td><td>mA</td><td class="n">1</td><td>模拟量</td><td>U8</td><td class="n">7</td></tr>
<tr><td class="n">A0247</td><td>APU 排气温度</td><td class="n">16</td><td class="n">376</td><td>℃</td><td class="n">1</td><td>模拟量</td><td>I16</td><td class="n">8</td></tr>
<tr><td class="n">A0248</td><td>EPU 转速</td><td class="n">16</td><td class="n">392</td><td>%</td><td class="n">0.1</td><td>模拟量</td><td>U16</td><td class="n">9</td></tr>
<tr><td class="n">B0390</td><td>EPU 排气温度传感器故障</td><td class="n">1</td><td class="n">134</td><td></td><td class="n">1</td><td>故障字</td><td></td><td></td></tr>
<tr><td class="n">B0391</td><td>EPU 压力传感器故障</td><td class="n">1</td><td class="n">135</td><td></td><td class="n">1</td><td>故障字</td><td></td><td></td></tr>
</tbody></table>
<div class="note"><b>关键机制：</b>“字节偏移 + 位宽 + 数据类型 + 系数”四元组就是解帧算法的全部参数。因此协议改动<b>不需要改框图</b>，只改这张表。<code>信号偏移.vi</code>（被调 35 次）正是按此表做偏移换算；<code>Calculate Signal Index.vi</code> 则把“第几路信号”换算成数组下标。</div>

<h4>9.3.6　HMC 码数据包定义（2 × 200 行）</h4>
<p><code>HMC码0</code> 从“HMC故障第1字节 bit0”开始，覆盖 <b>防喘阀输出电流/回绕故障（上电BIT / 周期BIT / 维护BIT）、空气减压阀开/关线圈故障</b>等；<code>HMC码1</code> 从“HMC故障第26字节”起，覆盖 <b>电子控制器 GIO 模块多路 AD 开关、硬件保护逻辑、局部总线瞬态/永久故障、PCI 总线测试、PMC8245 子卡 RAM/NVRAM/CPU、IOM 模块 ±15V/+5V 电源</b>等。两表合计 400 条 = 50 字节位图，正好对应两帧 4B/4C 的 HMC 域。</p>
<table><thead><tr><th>表</th><th>字节</th><th>位</th><th>故障含义</th></tr></thead><tbody>
<tr><td>HMC码0</td><td class="n">第1字节</td><td class="n">bit0</td><td>防喘阀输出电流故障（上电BIT）</td></tr>
<tr><td>HMC码0</td><td class="n">第1字节</td><td class="n">bit1</td><td>防喘阀输出回绕故障（上电BIT）</td></tr>
<tr><td>HMC码0</td><td class="n">第2字节</td><td class="n">bit0</td><td>空气减压阀不能关闭故障</td></tr>
<tr><td>HMC码1</td><td class="n">第26字节</td><td class="n">bit0</td><td>电子控制器 GIO 模块多路 AD 开关4故障</td></tr>
<tr><td>HMC码1</td><td class="n">第26字节</td><td class="n">bit6</td><td>PMC8245 子卡 RAM 存储器故障（周期故障）</td></tr>
<tr><td>HMC码1</td><td class="n">第27字节</td><td class="n">bit3</td><td>IOM 模块 -15V 电源故障</td></tr>
</tbody></table>

<h4>9.3.7　EVENT 数据包（128 行）</h4>
<p>12 个字段循环 128 次，构成事件包结构：<b>帧头1 / 帧头2 / 帧计数 / 帧长度 / 数据包标识 / 帧计数反馈 / 保留×2 / EVENT 总包数 / 当前包序号 / 当前包 EVENT 有效负载（高字节）/（低字节）</b>。界面上 <code>EVENT数据包(1B)&lt;4B&gt;</code> 与 <code>&lt;4C&gt;</code> 两个 XControl 就是它的可视化和组包入口。</p>

<h4>9.3.8　循环故障码（430 行）</h4>
<p>三列：<b>序号 | 英文信号名 | 位序号 | 中文故障名</b>。英文名直接来自 APSC 控制器固件的位定义，是最可靠的“原始线索”，例如：</p>
<table><thead><tr><th>序号</th><th>英文信号名</th><th>位</th><th>中文</th></tr></thead><tbody>
<tr><td class="n">1</td><td><code>REV</code></td><td class="n">0</td><td>备用</td></tr>
<tr><td class="n">2</td><td><code>APU_Speed1_Wild</code></td><td class="n">1</td><td>APU 转速1 偏差过大故障</td></tr>
<tr><td class="n">3</td><td><code>APU_SPD1_OPEN_BIT</code></td><td class="n">2</td><td>APU 转速传感器1 开路故障</td></tr>
<tr><td class="n">4</td><td><code>APU_N1FailureFlag</code></td><td class="n">3</td><td>APU 转速1 异常瞬时故障</td></tr>
<tr><td class="n">5</td><td><code>APU_N1FailContFlag</code></td><td class="n">4</td><td>APU 转速1 异常永久故障</td></tr>
<tr><td class="n">6</td><td><code>APU_OverSpeed1Test</code></td><td class="n">5</td><td>APU 转速1 超速注入测试故障</td></tr>
<tr><td class="n">7</td><td><code>APU_Speed1REFFlag</code></td><td class="n">6</td><td>APU 转速1 参考转速注入测试故障</td></tr>
<tr><td class="n">8</td><td><code>APU_SPD1Flag</code></td><td class="n">7</td><td>APU 转速1 故障</td></tr>
<tr><td class="n">9–12</td><td><code>APU_Speed2_Wild / SPD2_OPEN_BIT / N2FailureFlag / N21FailContFlag</code></td><td class="n">8–11</td><td>转速2 同构四连</td></tr>
</tbody></table>

<h4>9.3.9　ARINC 429 字格式与信号</h4>
<p>429 部分不复用 RIU 的“字节偏移”字典，而是每个协议版本各存一份信号名清单（框图字符串常量里可完整解出）。字格式为经典 32 位：<b>Label（8 位，倒序）| SDI/有效位 | Data 11–29（19 位）| SSM（符号/状态矩阵）| Parity（奇校验）</b>；界面文本给出 <code>ARINC429A</code> / <code>ARINC429B</code>、SSM 语义 <code>故障 / 测试 / 正常</code>。</p>
<p>按版本解出的信号组：<b>1B / 128 / 20A / 20A_C / 2A / 全</b> 各一组，每组包含 APU 转速、排气温度、进口温度/压力、燃油压力/流量、发电机电压/电流、ATS 阀位、状态字与故障字等（清单见 <code>06_字符串与报文常量.csv</code> 中“429”相关行）。</p>
'''
parts['__PROTO__'] = parts['__PROTO__'] + proto2

# ---------------- DATA ----------------
tables = [('01_用户管理', 2, '登录/用户管理，字段：ID、用户名、密码、角色、创建时间；现有 test/123（测试员）、admin/123（管理员）'),
          ('APS系统运行命令表', 408, '命令ID/名称/值/备注/起始位/位长/协议版本/命令类别'),
          ('EVENT数据包', 128, '12 字段 × 128 包的事件结构定义'),
          ('HMC码0数据包定义', 200, '第 1–25 字节位定义（防喘阀/减压阀）'),
          ('HMC码1数据包定义', 200, '第 26–50 字节位定义（GIO/PCI/PMC8245/IOM 电源）'),
          ('串口通道配置表', 12, 'COM7/COM8 × 6 种协议版本 × 4B/4C'),
          ('串口消息描述表', 12, 'MsgID 100–601，帧头 AA55，长度 90/56、98/58、128/64'),
          ('协议版本加载', 1, '当前激活协议（1B）'),
          ('协议信号解析定义表', 1869, 'A0xxx 模拟量 + B0xxx 故障位，偏移/位宽/系数/类型'),
          ('循环故障码', 430, '英文信号名 ↔ 中文故障名 ↔ 位序号'),
          ('粘贴错误', 42, '历史误粘贴残留的孤立信号 ID（H1249…H1273），运行时不参与')]
drows = [[e(a), b, e(c)] for a, b, c in tables]
parts['__DATA__'] = '<h3>10.1　TestData.mdb（7.9 MB，Jet 4.0 / Access 2003 格式）</h3>' + \
 tbl(['表', '行数', '内容与作用'], drows) + \
 '''<h3>10.2　数据库连接方式（框图字符串证据）</h3>
<pre>Provider=Microsoft.Jet.OLEDB.4.0;Data Source=D:\\资源配置\\产品测控数据库.accdb;Jet OLEDB:Database Password=xw137512;
Provider=Microsoft.ACE.OLEDB.12.0;Data Source=...\\TestData.mdb;...
User ID=Admin</pre>
<p>即：<b>程序同时使用两个库</b> —— <code>TestData.mdb</code>（协议/故障码字典，随程序发布）与 <code>产品测控数据库.accdb</code>（运行数据：串口配置 <code>01 串口配置</code>、试验信息统计、日志）。SQL 常量可直接解出：</p>
<pre>select * from [01 串口配置] where [名称]='APSC电源控制'
UPDATE [试验信息统计表] SET 寄存器=... WHERE ...
INSERT INTO ... (记录时间, 操作, 结果) VALUES (...)</pre>
<div class="note"><b>双库结构已核实</b>：<code>TestData.mdb</code>（11 表，协议/故障码字典，随程序发布）与 <code>产品测控数据库.accdb</code>（37 表，串口/板卡/通道/曲线/存储/校准台账，见 §10.5）。<code>C:\\TestConfigFile\\*.CSV</code> 是旧版读取路径，新版已数据库驱动，可不提供。</div>

<h3>10.3　AI/DI/DO/AO 通道配置（172 路）</h3>
''' + (lambda: (lambda rows: (
 '''<p>四个 CSV 共 20 列：<b>序号 | 信号ID | 信号名称 | 单位 | 板卡号 | 通道号 | AIMax | AIMin | 传感器Max | 传感器Min | 校准K | 校准B | Gk | Gb | Kk | Bb | 信号100% | 参数名 | 公式 | 可见 | 保存</b>。合计 <b>AI 44（32 路采集 + 12 路计算量）+ DI 96 + DO 32 + AO 0</b>。</p>''' +
 tbl(['类型', '序号', '信号ID', '信号名称', '单位', '板卡', '通道', '传感器Max', '传感器Min', '校准K', '校准B', '参数名', '公式'],
     [[r[0], r[1], e(r[2]), e(r[3]), e(r[4]), e(r[5]), e(r[6]), e(r[9]), e(r[10]), e(r[11]), e(r[12]), e(r[18]), e(r[19])]
      for r in rows if r[0] in ('AI',)]) +
 '<p class="src">DI/DO 共 128 路明细见 <code>08_IO配置汇总.csv</code>（含每路“信号名称/板卡/通道/参数名/公式”）。</p><div class="note warn">CSV 的板卡号（AI=Dev1、DI=Dev4/Dev5、DO=Dev4）与 <code>产品测控数据库.accdb\\02 板卡资源定义</code>、RT 侧 INI（AI=Dev7、DI=Dev5/Dev6、DO=Dev6）<b>不是同一套</b>。CSV 对应旧台架，数据库对应 PXIe-1082 现行机箱；现场以数据库为准，CSV 仅作信号清单用。</div>'
 ))(list(csv.reader(open(os.path.join(DATA, '08_IO配置汇总.csv'), encoding='utf-8-sig')))[1:]))() + \
 '''<h3>10.4　System Config.ini（RT 侧）</h3>
<table><thead><tr><th>键</th><th>值</th><th>含义</th></tr></thead><tbody>
<tr><td><code>System Tag</code></td><td class="n">4</td><td>系统型号标记 = DEV_PXI（对应 <code>DEV_PXI.rtexe</code> 部署）</td></tr>
<tr><td><code>IP Address</code></td><td class="n">192.168.0.200</td><td>RT 目标地址（与 aliases 的 .201 不一致，见 §13）</td></tr>
<tr><td><code>Port</code></td><td class="n">6001</td><td>TCP 数据服务器端口（与 LV2G 协议对应）</td></tr>
<tr><td><code>存储路径</code></td><td class="n">C:\\TestData</td><td>TDMS 试验数据根目录</td></tr>
<tr><td><code>设备数据存储路径</code></td><td class="n">C:\\TestData\\Dev_</td><td>按设备分文件前缀</td></tr>
<tr><td><code>AI/AO/DI/DO 任务</code></td><td class="n">Dev7/ai0:31 · Dev6/port0:7 · Dev5/port0:7 · Dev6/port4:7</td><td>DAQmx 任务串（与 CSV 中 Dev1/Dev4/Dev5 编号不一致，见 §13）</td></tr>
</tbody></table>'''

# ---------------- DEV ----------------
parts['__DEV__'] = '''<h3>11.1　ARINC429 板卡：神州飞航 AEC429-PCI-S3</h3>
<p>驱动库 <code>AEC429A.dll</code>（2013-08-06）+ <code>AEC429A_lib.h</code>（2009 年，Astro Explorer China）。C API 共 23 个函数，LabVIEW 侧按功能一一封装：</p>
''' + tbl(['C API', '功能', '对应 LV VI'], [
 ['<code>AEC429A_Open(dwCardNo, pCardType)</code>', '打开板卡，返回卡类型', 'Open429.vi'],
 ['<code>AEC429A_Close(dwCardNo)</code>', '关闭板卡', 'Close429.vi'],
 ['<code>AEC429A_Reset(dwCardNo)</code>', '复位', 'Reset429.vi'],
 ['<code>AEC429A_SetRxCfgWord / SetTxCfgWord</code>', '设置收/发通道配置字（速率、奇偶、字长）', 'SetRxCfgWord.vi / SetTxCfgWord.vi'],
 ['<code>AEC429A_RxRead / TxWrite / TxStart</code>', '接收读取 / 发送写入 / 启动发送', 'RxRead429.vi / TxWrite429.vi / TxStart429.vi'],
 ['<code>GetCardSN / SetLabelFilter / AddTimeTag / EnableTimerMode</code>', '卡序列号、Label 过滤、时间戳、定时发送', 'GetCardSN.vi / SetLabelFilter.vi / AddTimeTag.vi / EnableTimerMode.vi'],
 ['结构体 <code>RXCFGWORD / TXCFGWORD / CARDTYPE / ST_DEVDSC</code>', '通道配置与设备描述', '簇控件 / TypeDef'],
]) + '''<h3>11.2　其他设备</h3>
<div class="grid2">
<div class="box"><h4>TDK-Lambda GEN 程控电源</h4><p><code>设备驱动\\TDK\\GENser.llb</code> + <code>GENser Readme</code>。通过串口（GENser 协议）设置/回读电压电流，对应主界面“电压设置 / APSC供电电压(V) / APSC供电电流(A) / APSC电源”。</p></div>
<div class="box"><h4>光盾模块（Modbus RTU）</h4><p><code>光盾模块ModbusRTU\\CRC(16).vi</code>、<code>光盾控制组包.vi</code>、<code>Modbus 03/10 功能码</code>。CRC16 只在此设备使用，与 RIU 总线的“校验和1/2”不同。</p></div>
<div class="box"><h4>起动电机（变频器）</h4><p><code>起动电机串口_LV2</code>、<code>电机起动状态_LV2</code>、<code>电机实时数据_LV2</code>、<code>起动电机启停控制</code>、<code>数据解析</code>、<code>数据存储</code>；参数簇：<b>电机转速设定 / 目标转速设定 / 正转起动 / 反转起动 / 故障复位 / 自由停机</b>；回读簇：<b>运行频率 / 设定频率 / 母线电压 / 输出电流 / 输出电压 / 反馈转速</b>。</p></div>
<div class="box"><h4>注册码（软件授权）</h4><p><code>PcSerialNo.dll</code>（取本机硬盘/主板序列号）+ <code>RegisterCodeVerifyDLL.dll</code>（<code>RegCodeCheck(const char* pcRegisterCode)</code>）。<code>license.dat</code>（11 KB）+ <code>注册码.zip</code>、<code>TempWmicBatchFile.bat</code>（<code>wmic</code> 取序列号）。<br>实测 <code>license.dat</code> 首条记录明文：<b>公司名称 = 西安翔迅科技有限责任公司 / 陕西省西安市太白北路56号 / 029-88151333</b>；其后数十条同样字段被滚动异或混淆成乱码（说明写入时做了加密/掩码，不是简单追加文本）。校验失败则阻止启动，属<b>强授权锁</b>。</p></div>
<div class="box"><h4>PXI 机箱</h4><p>NI PXIe-8840 控制器；DAQmx 设备 <code>Dev4/5/6/7</code>（DI 96、DO 32、AI 32、AO 0）。<code>获取PXI序列号.vi</code> 用于绑定机箱。</p></div>
<div class="box"><h4>串口调试助手（内置）</h4><p><code>串口调试助手(单/双)</code> 带全局 VI 与 3 通道实例，是现场排障工具，随程序发布。</p></div>
</div>'''

# ---------------- LOGSTR ----------------
log_open = os.path.join(TMP, 'C_strings.txt')
logs = []
if os.path.exists(log_open):
    txt = open(log_open, encoding='utf-8-sig', errors='replace').read()
    for line in txt.splitlines():
        m = re.match(r'\s*\d+\|(.*)', line)
        if not m: continue
        s = m.group(1)
        s = re.sub(r'^[\x00-\x1f"\'\s\d]+', '', s).strip()
        if s.startswith('用户') or s.startswith('初始化完成'):
            if s not in logs:
                logs.append(s)
parts['__LOGSTR__'] = '<p>共 <b>%d</b> 条（已去除长度前缀与引号）：</p><ol>%s</ol>' % (
    len(logs), ''.join('<li><code>%s</code></li>' % e(s) for s in logs))

# ---------------- GAPS ----------------
parts['__GAPS__'] = '''<div class="grid2">
<div class="box"><h4>解析完成度</h4><ul>
<li>lvkit：<b>728 / 728</b> VI 已索引，<code>status=Partial</code>，仅 1 条问题：<code>子面板(Program)\\辅助液压泵负载.vi</code> 前面板“key binding (object uid 36)”读不出。</li>
<li>pylabview：14 个窗口 VI 全部导出成功；其中 3 个（起动电机控制 / All Signal / RT MainVI）静态控件为 0，属实现方式而非解析失败。</li>
<li>typdef：108 个 .ctl 已解出字段树；部分控件 <code>class="typeDef"</code> 仅给出引用名（未展开到断言级）。</li>
<li>llb：6 个库中 <code>系统支持.llb</code>、<code>GENser.llb</code>、<code>串口操作.llb</code>、<code>Formula.llb</code> 等被索引器按需展开，未在库内的成员仅以依赖形式出现。</li>
</ul></div>
<div class="box"><h4>外部依赖状态（已补齐 / 仍需部署）</h4><ul>
<li>✅ <code>产品测控数据库.accdb</code>（37 表）—— 已随本次提供，见 §10.5。</li>
<li>✅ <code>产品System Config.ini</code>（PC 侧，Tag 0/3）—— 已随本次提供，见 §10.6。</li>
<li>✅ <code>TestData.mdb</code>（11 表，协议字典）—— 工程内自带。</li>
<li>⚠️ 部署期路径需在目标机建立：<code>D:\\资源配置\\</code>、<code>C:\\TestData</code>、<code>F:\\测试记录\\</code>、<code>F:\\操作日志</code>、<code>E:\\下位机数据\\</code>。</li>
<li>⚠️ <code>license.dat</code> 授权数据 + <code>PcSerialNo.dll</code> 绑定的机器序列号（换机需重新授权）。</li>
<li>○ <code>C:\\TestConfigFile\\*.CSV</code> —— 旧版读取路径，新版已改为数据库驱动，<b>可不提供</b>。</li>
<li>⚠️ NI-DAQmx / NI-VISA 运行时；LabVIEW 2018 32-bit（<code>LVVersion 18008000</code>）。</li>
</ul></div>
</div>

<h3>13.1　本次对旧结论的纠正</h3>
<table><thead><tr><th>旧说法</th><th>证据</th><th>更正</th></tr></thead><tbody>
<tr><td>“DI 96 = Dev5×64 + Dev4×32；AI 32 在 Dev7”</td><td>AI/DI/DO CSV vs <code>02 板卡资源定义</code>/RT INI</td><td><b>存在两套并存的板卡编号</b>：CSV 为 <code>AI Dev1×32(+12 计算)</code>、<code>DI Dev4×32+Dev5×64</code>、<code>DO Dev4×32</code>；数据库与 RT INI 为 <code>AI Dev7×32(PXIe-4302)</code>、<code>DI Dev5×32(PXI-6515-X4)+Dev6×32</code>、<code>DO Dev6×32</code>。前者是旧台架配置，后者是 PXIe-1082 现行配置</td></tr>
<tr><td>“帧长 98/64 与 90/56 混用”</td><td>串口消息描述表</td><td><b>全=90/56，1B=98/58，128/20A/20A_C/2A=128/64</b>（R/T）</td></tr>
<tr><td>“协议版本 2019/2034”</td><td>版本选择面板 7 个布尔 + 命令表“协议版本”列</td><td>工程内部版本名为 <b>全 / 1B / 128 / 20A / 20A_C / 2A / 090</b>；2019/2034 是外部文档对 APSC 协议的另外编号</td></tr>
<tr><td>“AO 有 1 路”</td><td>AO Config.csv 仅表头</td><td><b>AO 为 0 路</b>，模拟输出全部由 429/串口命令代替</td></tr>
<tr><td>“数据库只有 accdb”</td><td>资源配置目录 + 本次提供的 accdb</td><td>实际<b>双库</b>：TestData.mdb（11 表字典，随包）+ 产品测控数据库.accdb（<b>37 表</b>台账/配置）；另有 7 张 <code>~TMPCLP*</code> 残留表</td></tr>
<tr><td>“串口只有 COM7/COM8”</td><td><code>01 串口配置</code> 8 行</td><td>实为 <b>6 个端口</b>：COM7/COM8（RIU 4B/4C，115200）、COM9/COM10（38400）、<b>COM11 程控电源（9600，GEN Addr=6）</b>、COM12（9600）、COM13（115200）</td></tr>
</tbody></table>

<h3>13.2　风险点（对后续任何改造有效）</h3>
<ol>
<li><b>界面即数据源</b>：Property Node 1241 次、Event Data Node 309 次，业务值大量直接读控件，重命名控件会断链。</li>
<li><b>同名同构代码双份</b>：上位机与下位机各有一套 <code>Bus Protocol VIs</code> / <code>Sys Msg VIs</code>，改协议必须两处同步。</li>
<li><b>路径硬编码</b>：<code>D:\\资源配置\\</code>、<code>C:\\TestConfigFile\\</code>、<code>C:\\TestData</code> 分布在多个 VI 常量里。</li>
<li><b>XControl 版本绑定</b>：114 个 VI 的 APSC(1B) 表单族把位定义“焊”在界面上，协议改版需整族复制（工程里已能看到 4B/4C 两套并存）。</li>
<li><b>授权强耦合</b>：注册码 DLL 校验在启动链最前，无授权无法进入主界面。</li>
</ol>'''

# ---------------- INDEX ----------------
rows = [['01_VI清单.csv', '728 个 VI 的全字段元数据（路径/类型/窗口/调用者/影响分/重入/执行优先级…）'],
        ['02_调用关系.csv', '19 000+ 条调用边（调用方 → 被调 VI/路径）'],
        ['03_连接器端子.csv', '3 522 个端子（方向/类型/枚举/簇字段）'],
        ['04_事件清单.csv', '343 个事件结构条目（事件类型/帧/动态索引）'],
        ['05_自定义控件.csv / 07_…字段.csv', '108 个 .ctl 及其嵌套字段'],
        ['06_字符串与报文常量.csv', 'GBK 解码后的框图文案、SQL、路径、AA55 报文'],
        ['08_IO配置汇总.csv', '172 路 AI/DI/DO/AO 完整配置'],
        ['09_数据库表清单.csv', 'TestData.mdb 11 表与样例行'],
        ['12_产品测控数据库accdb_表清单.csv', '产品测控数据库.accdb 37 表的行数/列名/首行'],
        ['13_AIXML统计.csv', 'Zuehlke AIXML 逐 VI 的控件/常量/节点/结构/调用/隧道统计'],
        ['10_前面板几何/*.json', '14 个窗口的控件包围盒（像素）'],
        ['11_索引摘要.json', 'lvkit 索引统计与按目录 VI 计数'],
        ['00_文件清单.csv', '990 个文件（含体积与修改时间）']]
parts['__INDEX__'] = tblraw(['文件', '内容'], [[('<code>原工程还原_数据\\%s</code>' % e(a), ''), (e(b), '')] for a, b in rows]) + \
 '<p class="src">全部明细均落在 <code>c:\\Users\\heiyashi\\Desktop\\161\\产品测控软件\\原工程还原_数据\\</code>。</p>'

# ---------------- assemble ----------------
shell = open(os.path.join(TMP, 'shell.html'), encoding='utf-8').read()
for k, v in parts.items():
    shell = shell.replace('<!--%s-->' % k, v)
missing = re.findall(r'<!--(__[A-Z]+__)-->', shell)
open(OUT, 'w', encoding='utf-8').write(shell)
print('written', OUT, len(shell), 'bytes; missing placeholders:', missing)
