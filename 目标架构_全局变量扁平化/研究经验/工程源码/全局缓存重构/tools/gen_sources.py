# -*- coding: utf-8 -*-
"""Generate the AIXML sources for the app-wide global cache (minimal version).

Only three VIs are needed: AppGlobal (data), AppCache_Init (read INI + DB once),
AppCache_Get (lookup INI key / table from the global).  Test_AppCache_E2E is
only the self test.

LabVIEW 2018 stores legacy strings as GBK bytes.  AIXML text is UTF-8, so a
Chinese literal is written as the Latin-1 decoding of its GBK bytes; the
pylabview composer turns that back into the original GBK bytes.
"""
from pathlib import Path
import re

OUT = Path(__file__).resolve().parents[1] / "aixml"
OUT.mkdir(parents=True, exist_ok=True)


def m(s: str) -> str:
    return s.encode("gbk").decode("latin-1")


ERR = "cluster{bool.status,int32.code,string.source}"
INIREC = "cluster{string.Section,string.Key,string.Value}"
TABLECLU = "cluster{string.Name,array.2{string}.Data}"
STATE = (
    "cluster{bool.Initialized,string.IniPath,string.DBPath,"
    "array{cluster{string.Section,string.Key,string.Value}}.Ini,"
    "array{cluster{string.Name,array.2{string}.Data}}.Tables}"
)
ERR_DEF = "[false,0,&quot;&quot;]"
INIREC_DEF = "[&quot;&quot;,&quot;&quot;,&quot;&quot;]"
TABLE_DEF = "[&quot;&quot;,[]]"
STATE_DEF = "[false,&quot;&quot;,&quot;&quot;,[],[]]"

TABLES = [
    "00 信号总表",
    "01 传感器配置表",
    "01 串口配置",
    "01 存储文件配置表",
    "01 发送至产品运转数据表",
    "01 发送至设备运转数据表",
    "01 控件曲线配置表",
    "01 控件数值配置表",
    "01 控件仪表配置表",
    "01 软件配置表",
    "01 系统校准配置",
    "01 信号总表",
    "01_用户管理",
    "02 板卡资源定义",
    "02 硬件配置表",
    "04 软件信息查询总表",
    "04 软件信息查询总表111",
    "04 软件信息查询总表222",
    "板卡类别",
    "板卡连接器影射表",
    "单位定义表",
    "调理箱内部插头影射表",
    "断连板索引影射表",
    "模块端口定义",
    "软件控件类别",
    "线缆颜色表",
    "线型定义表",
    "粘贴错误",
]

files = {}

# ---------------------------------------------------------------------------
files["AppCache_Init"] = f'''<VI _name="AppCache_Init.vi" description="Startup loader: read System Config.ini (all sections/keys) and all database tables once, then store the cache in AppGlobal.vi. Only VI that touches INI/database.">
  <Control _name="IniPath" type="path" uid="1" uid_parent="root" outputs="value:1.value" value="" />
  <Control _name="DBPath" type="string" uid="2" uid_parent="root" outputs="value:2.value" value="" />
  <Control _name="Error In" type="{ERR}" uid="3" uid_parent="root" outputs="value:3.value" value="{ERR_DEF}" />
  <Indicator _name="Ready" type="bool" uid="4" uid_parent="root" inputs="value:readyBool" value="false" />
  <Indicator _name="IniCount" type="int32" uid="5" uid_parent="root" inputs="value:iniCountNet" value="0" />
  <Indicator _name="TableCount" type="int32" uid="6" uid_parent="root" inputs="value:tblCount" value="0" />
  <Indicator _name="Error Out" type="{ERR}" uid="7" uid_parent="root" inputs="value:dbErr" value="{ERR_DEF}" />
  <Constant _name="CreateIfNeeded" type="bool" uid="10" uid_parent="root" value="false" outputs="value:createFlag" />
  <Constant _name="EmptyRecs" type="array{{{INIREC}}}" uid="11" uid_parent="root" value="[]" outputs="value:accInit" />
  <Constant _name="RecSeed" type="{INIREC}" uid="12" uid_parent="root" value="{INIREC_DEF}" outputs="value:recSeed" />
  <Constant _name="TableSeed" type="{TABLECLU}" uid="13" uid_parent="root" value="{TABLE_DEF}" outputs="value:seed" />
  <Constant _name="StateSeed" type="{STATE}" uid="14" uid_parent="root" value="{STATE_DEF}" outputs="value:stateSeed" />
  <Constant _name="TrueConst" type="bool" uid="15" uid_parent="root" value="true" outputs="value:trueC" />
  <Constant _name="FalseConst" type="bool" uid="16" uid_parent="root" value="false" outputs="value:falseC" />
  <Constant _name="OpenPrefix" type="string" uid="17" uid_parent="root" value="Provider=Microsoft.ACE.OLEDB.12.0;Persist Security Info=False;Data Source=" outputs="value:openP" />
  <Constant _name="SelPrefix" type="string" uid="18" uid_parent="root" value="SELECT * FROM [" outputs="value:selP" />
  <Constant _name="SelSuffix" type="string" uid="19" uid_parent="root" value="]" outputs="value:selS" />
  <Constant _name="TableList" type="array{{string}}" uid="20" uid_parent="root" value="[{",".join(m(t) for t in TABLES)}]" outputs="value:tblList" />

  <Call uid="30" uid_parent="root" target="NI_LVConfig.lvlib:Open Config Data.vi" inputs="error in (no error):3.value,create file if necessary (T):createFlag,configuration file path:1.value" outputs="error out:openErr,file created?:,refnum:cfgRef" />
  <Call uid="31" uid_parent="root" target="NI_LVConfig.lvlib:Get Section Names.vi" inputs="error in (no error):openErr,refnum:cfgRef" outputs="error out:secErr,section names:sections,refnum out:cfgRef2" />
  <Structure _name="For Loop" count="" maxin="" maxout="" uid="200" uid_parent="root">
    <Tunnel _id="In1" inputs="value:sections" mode="index" outputs="value:secName" uid="201" uid_parent="200" />
    <Tunnel _id="In3" inputs="value:secErr" outputs="value:secErrOuter" uid="202" uid_parent="200" />
    <Tunnel _id="In4" inputs="value:recSeed" outputs="value:recSeedOuter" uid="203" uid_parent="200" />
    <Call uid="210" uid_parent="200" target="NI_LVConfig.lvlib:Get Key Names.vi" inputs="error in (no error):secErrOuter,section:secName,refnum:outerRefIn" outputs="error out:getErr,key names:keys,section exists?:,refnum out:keysRef" />
    <Structure _name="For Loop" count="" maxin="" maxout="" uid="220" uid_parent="200">
      <Tunnel _id="In1" inputs="value:keys" mode="index" outputs="value:keyName" uid="221" uid_parent="220" />
      <Tunnel _id="In2" inputs="value:secName" outputs="value:secNameInner" uid="222" uid_parent="220" />
      <Tunnel _id="In3" inputs="value:getErr" outputs="value:getErrInner" uid="223" uid_parent="220" />
      <Tunnel _id="In4" inputs="value:recSeedOuter" outputs="value:recSeedInner" uid="224" uid_parent="220" />
      <Call uid="230" uid_parent="220" adapt="true" instance="NI_LVConfig.lvlib:Read Key (String).vi" target="NI_LVConfig.lvlib:Read Key.vi" inputs="read raw string? (F):,section:secNameInner,error in (no error):getErrInner,default value:,key:keyName,refnum:innerRefIn" outputs="error out:,value:val,found?:,refnum out:readRefOut" />
      <Node _name="Bundle By Name" uid="240" uid_parent="220" fields="Section,Key,Value" inputs="input cluster:recSeedInner,Section:secNameInner,Key:keyName,Value:val" outputs="output cluster:rec" />
      <Tunnel _id="Out1" inputs="value:rec" mode="index" outputs="value:secRecs" uid="250" uid_parent="220" />
      <ShiftReg uid="226" uid_parent="220">
        <Left inputs="value:keysRef" outputs="value:innerRefIn" uid="227" uid_parent="226" />
        <Right inputs="value:readRefOut" outputs="value:afterInnerRef" uid="228" uid_parent="226" />
      </ShiftReg>
    </Structure>
    <Node _name="Build Array" concat="true" uid="260" uid_parent="200" inputs="array:accIn,array:secRecs" outputs="appended array:accNext" />
    <ShiftReg uid="270" uid_parent="200">
      <Left inputs="value:accInit" outputs="value:accIn" uid="271" uid_parent="270" />
      <Right inputs="value:accNext" outputs="value:iniRecs" uid="272" uid_parent="270" />
    </ShiftReg>
    <ShiftReg uid="280" uid_parent="200">
      <Left inputs="value:cfgRef2" outputs="value:outerRefIn" uid="281" uid_parent="280" />
      <Right inputs="value:afterInnerRef" outputs="value:afterAllRef" uid="282" uid_parent="280" />
    </ShiftReg>
  </Structure>
  <Call uid="40" uid_parent="root" target="NI_LVConfig.lvlib:Close Config Data.vi" inputs="error in (no error):secErr,write file if changed (T):,refnum:afterAllRef" outputs="error out:closeErr,file path:" />
  <Node _name="Array Size" uid="41" uid_parent="root" inputs="array:iniRecs" outputs="size(s):iniCountNet" />

  <Node _name="Concatenate Strings" uid="50" uid_parent="root" inputs="string:openP,string:2.value" outputs="concatenated string:connstr" />
  <Call uid="51" uid_parent="root" target="NI_Database_API.lvlib:DB Tools Open Connec (String).vi" inputs="connection information:connstr,error in (no error):closeErr" outputs="connection reference:conn,error out:openDbErr" />
  <Structure _name="For Loop" count="" maxin="" maxout="" uid="300" uid_parent="root">
    <Tunnel _id="In1" inputs="value:tblList" mode="index" outputs="value:tname" uid="301" uid_parent="300" />
    <Tunnel _id="In2" inputs="value:selP" outputs="value:selPIn" uid="302" uid_parent="300" />
    <Tunnel _id="In3" inputs="value:selS" outputs="value:selSIn" uid="303" uid_parent="300" />
    <Tunnel _id="In5" inputs="value:seed" outputs="value:seedIn" uid="305" uid_parent="300" />
    <ShiftReg uid="306" uid_parent="300">
      <Left inputs="value:conn" outputs="value:connIn" uid="307" uid_parent="306" />
      <Right inputs="value:connIn" outputs="value:connOut" uid="308" uid_parent="306" />
    </ShiftReg>
    <ShiftReg uid="309" uid_parent="300">
      <Left inputs="value:openDbErr" outputs="value:errLoopIn" uid="310" uid_parent="309" />
      <Right inputs="value:freeErr" outputs="value:errAfter" uid="311" uid_parent="309" />
    </ShiftReg>
    <Constant _name="Shape2D" type="array.2{{string}}" uid="312" uid_parent="300" value="[]" outputs="value:shapeLocal" />
    <Node _name="Concatenate Strings" uid="313" uid_parent="300" inputs="string:selPIn,string:tname,string:selSIn" outputs="concatenated string:sql" />
    <Call uid="320" uid_parent="300" adapt="true" instance="NI_Database_API.lvlib:Conn Execute.vi" target="NI_Database_API.lvlib:DB Tools Execute Query.vi" inputs="cache size (1):,error in (no error):errLoopIn,cursor type:,SQL query:sql,connection reference:connIn" outputs="error out:execErr,recordset reference:rs" />
    <Call uid="330" uid_parent="300" adapt="true" instance="NI_Database_API.lvlib:Rec Fetch Recordset Data (R).vi" target="NI_Database_API.lvlib:DB Tools Fetch Recordset Data.vi" inputs="error in (no error):execErr,recordset reference:rs" outputs="error out:fetchErr,recordset data:rdata,recordset reference out:rsOut" />
    <Node _name="Variant To Data" uid="335" uid_parent="300" inputs="Variant:rdata,type:shapeLocal,error in:fetchErr" outputs="data:strData,error out:convErr" />
    <Call uid="340" uid_parent="300" adapt="true" instance="NI_Database_API.lvlib:Rec Destroy - Connection.vi" target="NI_Database_API.lvlib:DB Tools Free Object.vi" inputs="error in (no error):convErr,recordset reference:rsOut" outputs="error out:freeErr" />
    <Node _name="Bundle By Name" uid="350" uid_parent="300" fields="Name,Data" inputs="input cluster:seedIn,Name:tname,Data:strData" outputs="output cluster:recT" />
    <Tunnel _id="Out1" inputs="value:recT" mode="index" outputs="value:tblArr" uid="360" uid_parent="300" />
  </Structure>
  <Call uid="52" uid_parent="root" target="NI_Database_API.lvlib:DB Tools Close Connection.vi" inputs="connection reference:connOut,error in (no error):errAfter" outputs="error out:dbErr" />
  <Node _name="Array Size" uid="53" uid_parent="root" inputs="array:tblArr" outputs="size(s):tblCount" />

  <Node _name="Path To String" uid="60" uid_parent="root" inputs="path:1.value" outputs="string:iniPathStr" />
  <Node _name="Bundle By Name" uid="61" uid_parent="root" fields="Initialized,IniPath,DBPath,Ini,Tables" inputs="input cluster:stateSeed,Initialized:trueC,IniPath:iniPathStr,DBPath:2.value,Ini:iniRecs,Tables:tblArr" outputs="output cluster:state" />
  <Node _name="To Variant" uid="62" uid_parent="root" inputs="anything:state" outputs="Variant:stateVar" />
  <Node _name="Global Variable" uid="63" uid_parent="root" target="AppGlobal.vi" element="Cache" inputs="Cache:stateVar" />
  <Node _name="Unbundle By Name" uid="64" uid_parent="root" fields="status" inputs="input cluster:dbErr" outputs="status:errStatus" />
  <Node _name="Equal?" uid="65" uid_parent="root" inputs="x:errStatus,y:falseC" outputs="x = y?:noErrBool" />
  <Node _name="Greater Than 0?" uid="66" uid_parent="root" inputs="x:tblCount" outputs="x &gt; 0?:hasTables" />
  <Node _name="And" uid="67" uid_parent="root" inputs="x:noErrBool,y:hasTables" outputs="x .and. y?:readyBool" />
</VI>
'''

# ---------------------------------------------------------------------------
files["AppCache_Get"] = f'''<VI _name="AppCache_Get.vi" description="Look up an INI key (Section+Key) and a table (TableName) in the global cache. Never touches INI files or the database.">
  <Control _name="Section" type="string" uid="1" uid_parent="root" outputs="value:1.value" value="" />
  <Control _name="Key" type="string" uid="2" uid_parent="root" outputs="value:2.value" value="" />
  <Control _name="TableName" type="string" uid="3" uid_parent="root" outputs="value:3.value" value="" />
  <Control _name="Error In" type="{ERR}" uid="4" uid_parent="root" outputs="value:4.value" value="{ERR_DEF}" />
  <Indicator _name="IniFound" type="bool" uid="5" uid_parent="root" inputs="value:iniFoundNet" value="false" />
  <Indicator _name="IniValue" type="string" uid="6" uid_parent="root" inputs="value:iniValNet" value="" />
  <Indicator _name="TableFound" type="bool" uid="7" uid_parent="root" inputs="value:tblFoundNet" value="false" />
  <Indicator _name="Data" type="array.2{{string}}" uid="8" uid_parent="root" inputs="value:dataNet" value="[]" />
  <Indicator _name="RowCount" type="int32" uid="9" uid_parent="root" inputs="value:rows" value="0" />
  <Indicator _name="ColCount" type="int32" uid="10" uid_parent="root" inputs="value:cols" value="0" />
  <Indicator _name="Error Out" type="{ERR}" uid="11" uid_parent="root" inputs="value:stErr" value="{ERR_DEF}" />
  <Constant _name="StateSeed" type="{STATE}" uid="20" uid_parent="root" value="{STATE_DEF}" outputs="value:seed" />
  <Constant _name="Zero" type="int32" uid="21" uid_parent="root" value="0" outputs="value:zero" />
  <Constant _name="One" type="int32" uid="22" uid_parent="root" value="1" outputs="value:one" />
  <Node _name="Global Variable" uid="30" uid_parent="root" target="AppGlobal.vi" element="Cache" outputs="Cache:cache" />
  <Node _name="Variant To Data" uid="31" uid_parent="root" inputs="Variant:cache,type:seed,error in:4.value" outputs="data:state,error out:stErr" />
  <Node _name="Unbundle By Name" uid="32" uid_parent="root" fields="Ini,Tables" inputs="input cluster:state" outputs="Ini:iniRecs,Tables:tableRecs" />

  <Structure _name="For Loop" count="" maxin="" maxout="" uid="100" uid_parent="root">
    <Tunnel _id="In1" inputs="value:iniRecs" mode="index" outputs="value:rec" uid="101" uid_parent="100" />
    <Tunnel _id="In2" inputs="value:1.value" outputs="value:secIn" uid="102" uid_parent="100" />
    <Tunnel _id="In3" inputs="value:2.value" outputs="value:keyIn" uid="103" uid_parent="100" />
    <Node _name="Unbundle By Name" uid="110" uid_parent="100" fields="Section,Key,Value" inputs="input cluster:rec" outputs="Section:rSec,Key:rKey,Value:rVal" />
    <Node _name="Equal?" uid="111" uid_parent="100" inputs="x:rSec,y:secIn" outputs="x = y?:eqSec" />
    <Node _name="Equal?" uid="112" uid_parent="100" inputs="x:rKey,y:keyIn" outputs="x = y?:eqKey" />
    <Node _name="And" uid="113" uid_parent="100" inputs="x:eqSec,y:eqKey" outputs="x .and. y?:eqBoth" />
    <Tunnel _id="Out1" inputs="value:rVal" mode="index" cond="eqBoth" outputs="value:matches" uid="120" uid_parent="100" />
  </Structure>
  <Node _name="Array Size" uid="130" uid_parent="root" inputs="array:matches" outputs="size(s):mcount" />
  <Node _name="Greater Than 0?" uid="131" uid_parent="root" inputs="x:mcount" outputs="x &gt; 0?:iniFoundNet" />
  <Node _name="Index Array" uid="132" uid_parent="root" inputs="array:matches,index:zero" outputs="element:iniValNet" />

  <Structure _name="For Loop" count="" maxin="" maxout="" uid="200" uid_parent="root">
    <Tunnel _id="In1" inputs="value:tableRecs" mode="index" outputs="value:trec" uid="201" uid_parent="200" />
    <Tunnel _id="In2" inputs="value:3.value" outputs="value:nameIn" uid="202" uid_parent="200" />
    <Node _name="Unbundle By Name" uid="210" uid_parent="200" fields="Name" inputs="input cluster:trec" outputs="Name:tName" />
    <Node _name="Equal?" uid="211" uid_parent="200" inputs="x:tName,y:nameIn" outputs="x = y?:eqT" />
    <Tunnel _id="Out1" inputs="value:trec" mode="index" cond="eqT" outputs="value:tmatched" uid="220" uid_parent="200" />
  </Structure>
  <Node _name="Array Size" uid="230" uid_parent="root" inputs="array:tmatched" outputs="size(s):tmcount" />
  <Node _name="Greater Than 0?" uid="231" uid_parent="root" inputs="x:tmcount" outputs="x &gt; 0?:tblFoundNet" />
  <Node _name="Index Array" uid="232" uid_parent="root" inputs="array:tmatched,index:zero" outputs="element:tRecOut" />
  <Node _name="Unbundle By Name" uid="233" uid_parent="root" fields="Data" inputs="input cluster:tRecOut" outputs="Data:dataNet" />
  <Node _name="Array Size" uid="234" uid_parent="root" inputs="array:dataNet" outputs="size(s):sizes" />
  <Node _name="Index Array" uid="235" uid_parent="root" inputs="array:sizes,index:zero" outputs="element:rows" />
  <Node _name="Index Array" uid="236" uid_parent="root" inputs="array:sizes,index:one" outputs="element:cols" />
</VI>
'''

# ---------------------------------------------------------------------------
files["Test_AppCache_E2E"] = f'''<VI _name="Test_AppCache_E2E.vi" description="Self test for the global cache: init once from INI + database, then read INI keys and table rows through AppCache_Get only. Not needed by the application.">
  <Control _name="IniPath" type="path" uid="1" uid_parent="root" outputs="value:1.value" value="" />
  <Control _name="DBPath" type="string" uid="2" uid_parent="root" outputs="value:2.value" value="" />
  <Indicator _name="Ready" type="bool" uid="10" uid_parent="root" inputs="value:ready" value="false" />
  <Indicator _name="IniCount" type="int32" uid="11" uid_parent="root" inputs="value:icount" value="0" />
  <Indicator _name="TableCount" type="int32" uid="12" uid_parent="root" inputs="value:tcount" value="0" />
  <Indicator _name="IniValue" type="string" uid="13" uid_parent="root" inputs="value:v1" value="" />
  <Indicator _name="IniFound" type="bool" uid="14" uid_parent="root" inputs="value:f1" value="false" />
  <Indicator _name="IniValue2" type="string" uid="15" uid_parent="root" inputs="value:v2" value="" />
  <Indicator _name="IniFound2" type="bool" uid="16" uid_parent="root" inputs="value:f2" value="false" />
  <Indicator _name="UserRows" type="int32" uid="17" uid_parent="root" inputs="value:ur" value="0" />
  <Indicator _name="UserCols" type="int32" uid="18" uid_parent="root" inputs="value:uc" value="0" />
  <Indicator _name="SignalRows" type="int32" uid="19" uid_parent="root" inputs="value:sr" value="0" />
  <Indicator _name="SignalCols" type="int32" uid="20" uid_parent="root" inputs="value:sc" value="0" />
  <Indicator _name="AllPass" type="bool" uid="21" uid_parent="root" inputs="value:allPass" value="false" />
  <Indicator _name="Error Out" type="{ERR}" uid="22" uid_parent="root" inputs="value:te2" value="{ERR_DEF}" />
  <Constant _name="NoErr" type="{ERR}" uid="30" uid_parent="root" value="{ERR_DEF}" outputs="value:noerr" />
  <Constant _name="Sec1" type="string" uid="31" uid_parent="root" value="{m('系统信息')}" outputs="value:sec1" />
  <Constant _name="Key1" type="string" uid="32" uid_parent="root" value="{m('更新日期')}" outputs="value:key1" />
  <Constant _name="Sec2" type="string" uid="33" uid_parent="root" value="The PC" outputs="value:sec2" />
  <Constant _name="Key2" type="string" uid="34" uid_parent="root" value="{m('宿主机IP')}" outputs="value:key2" />
  <Constant _name="Tbl1" type="string" uid="35" uid_parent="root" value="{m('01_用户管理')}" outputs="value:tbl1" />
  <Constant _name="Tbl2" type="string" uid="36" uid_parent="root" value="{m('00 信号总表')}" outputs="value:tbl2" />
  <Constant _name="ExpV1" type="string" uid="37" uid_parent="root" value="2021.11.16" outputs="value:expV1" />
  <Constant _name="ExpV2" type="string" uid="38" uid_parent="root" value="192.168.0.200" outputs="value:expV2" />
  <Constant _name="C2" type="int32" uid="39" uid_parent="root" value="2" outputs="value:c2" />
  <Constant _name="C6" type="int32" uid="40" uid_parent="root" value="6" outputs="value:c6" />
  <Constant _name="C140" type="int32" uid="41" uid_parent="root" value="140" outputs="value:c140" />
  <Call uid="50" uid_parent="root" target="AppCache_Init.vi" inputs="IniPath:1.value,DBPath:2.value,Error In:noerr" outputs="Ready:ready,IniCount:icount,TableCount:tcount,Error Out:initErr" />
  <Call uid="51" uid_parent="root" target="AppCache_Get.vi" inputs="Section:sec1,Key:key1,TableName:tbl1,Error In:initErr" outputs="IniFound:f1,IniValue:v1,TableFound:tf1,Data:d1,RowCount:ur,ColCount:uc,Error Out:ge1" />
  <Call uid="52" uid_parent="root" target="AppCache_Get.vi" inputs="Section:sec2,Key:key2,TableName:tbl2,Error In:ge1" outputs="IniFound:f2,IniValue:v2,TableFound:tf2,Data:d2,RowCount:sr,ColCount:sc,Error Out:te2" />
  <Node _name="Equal?" uid="60" uid_parent="root" inputs="x:v1,y:expV1" outputs="x = y?:eqv1" />
  <Node _name="Equal?" uid="61" uid_parent="root" inputs="x:v2,y:expV2" outputs="x = y?:eqv2" />
  <Node _name="Equal?" uid="62" uid_parent="root" inputs="x:ur,y:c2" outputs="x = y?:equr" />
  <Node _name="Equal?" uid="63" uid_parent="root" inputs="x:uc,y:c6" outputs="x = y?:equc" />
  <Node _name="Equal?" uid="64" uid_parent="root" inputs="x:sr,y:c140" outputs="x = y?:eqsr" />
  <Node _name="And" uid="70" uid_parent="root" inputs="x:ready,y:f1" outputs="x .and. y?:a1" />
  <Node _name="And" uid="71" uid_parent="root" inputs="x:a1,y:f2" outputs="x .and. y?:a2" />
  <Node _name="And" uid="72" uid_parent="root" inputs="x:a2,y:tf1" outputs="x .and. y?:a3" />
  <Node _name="And" uid="73" uid_parent="root" inputs="x:a3,y:tf2" outputs="x .and. y?:a4" />
  <Node _name="And" uid="74" uid_parent="root" inputs="x:a4,y:eqv1" outputs="x .and. y?:a5" />
  <Node _name="And" uid="75" uid_parent="root" inputs="x:a5,y:eqv2" outputs="x .and. y?:a6" />
  <Node _name="And" uid="76" uid_parent="root" inputs="x:a6,y:equr" outputs="x .and. y?:a7" />
  <Node _name="And" uid="77" uid_parent="root" inputs="x:a7,y:equc" outputs="x .and. y?:a8" />
  <Node _name="And" uid="78" uid_parent="root" inputs="x:a8,y:eqsr" outputs="x .and. y?:allPass" />
</VI>
'''

for name, text in files.items():
    # Bind terminals to the connector pane; without conIdx callers see an empty pane.
    counter = [0]

    def add_conidx(mo):
        i = counter[0]
        counter[0] += 1
        head = mo.group(0)
        if "conIdx=" in head:
            return head
        return head[:-2] + f' conIdx="{i}" connection="recommended" />'

    text = re.sub(r"<(?:Control|Indicator) [^>]*/>", add_conidx, text)
    p = OUT / (name + ".aixml.xml")
    p.write_text(text, encoding="utf-8")
    print("wrote", p.name, len(text), "terminals", counter[0])
