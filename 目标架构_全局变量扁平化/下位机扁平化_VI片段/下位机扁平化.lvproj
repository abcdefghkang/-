<?xml version='1.0' encoding='UTF-8'?>
<Project Type="Project" LVVersion="18008000">
	<Property Name="NI.LV.All.SourceOnly" Type="Bool">true</Property>
	<Property Name="NI.Project.Description" Type="Str">下位机扁平化 14 个 VI 片段：单一全局变量 + 初始化 + 采集/存盘/TCP 三循环 + 通道配置/数据转换/消息处理。去消息队列簇、去 variant、去自建簇。骨架片段，待填完整逻辑。</Property>
	<Item Name="我的电脑" Type="My Computer">
		<Property Name="server.app.propertiesEnabled" Type="Bool">true</Property>
		<Property Name="server.control.propertiesEnabled" Type="Bool">true</Property>
		<Property Name="server.tcp.enabled" Type="Bool">false</Property>
		<Property Name="server.tcp.port" Type="Int">0</Property>
		<Property Name="server.vi.callsEnabled" Type="Bool">true</Property>
		<Property Name="server.vi.propertiesEnabled" Type="Bool">true</Property>
		<Property Name="specify.custom.address" Type="Bool">false</Property>
		<Item Name="MainVI.vi" Type="VI" URL="./MainVI.vi"/>
		<Item Name="GlobalDef.vi" Type="VI" URL="./GlobalDef.vi"/>
		<Item Name="Init.vi" Type="VI" URL="./Init.vi"/>
		<Item Name="Acquire.vi" Type="VI" URL="./Acquire.vi"/>
		<Item Name="Store.vi" Type="VI" URL="./Store.vi"/>
		<Item Name="TCPService.vi" Type="VI" URL="./TCPService.vi"/>
		<Item Name="ParseConfig.vi" Type="VI" URL="./ParseConfig.vi"/>
		<Item Name="AIChannelCfg.vi" Type="VI" URL="./AIChannelCfg.vi"/>
		<Item Name="AOChannelCfg.vi" Type="VI" URL="./AOChannelCfg.vi"/>
		<Item Name="DIChannelCfg.vi" Type="VI" URL="./DIChannelCfg.vi"/>
		<Item Name="DOChannelCfg.vi" Type="VI" URL="./DOChannelCfg.vi"/>
		<Item Name="DataConvert.vi" Type="VI" URL="./DataConvert.vi"/>
		<Item Name="MsgProc.vi" Type="VI" URL="./MsgProc.vi"/>
		<Item Name="SysStatus.vi" Type="VI" URL="./SysStatus.vi"/>
		<Item Name="ReadCSV.vi" Type="VI" URL="./ReadCSV.vi"/>
		<Item Name="ReadAccess.vi" Type="VI" URL="./ReadAccess.vi"/>
		<Item Name="Dependencies" Type="Dependencies"/>
		<Item Name="程序生成规范" Type="Build"/>
	</Item>
</Project>
