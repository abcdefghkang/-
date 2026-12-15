<?xml version='1.0' encoding='UTF-8'?>
<Project Type="Project" LVVersion="18008000">
	<Property Name="NI.LV.All.SourceOnly" Type="Bool">true</Property>
	<Property Name="NI.Project.Description" Type="Str">计量校准后端重构：初始化一次读库，后续全部走 LV2 全局缓存。</Property>
	<Item Name="我的电脑" Type="My Computer">
		<Property Name="server.app.propertiesEnabled" Type="Bool">true</Property>
		<Property Name="server.control.propertiesEnabled" Type="Bool">true</Property>
		<Property Name="server.tcp.enabled" Type="Bool">false</Property>
		<Property Name="server.tcp.port" Type="Int">0</Property>
		<Property Name="server.tcp.serviceName" Type="Str">我的电脑/VI服务器</Property>
		<Property Name="server.tcp.serviceName.default" Type="Str">我的电脑/VI服务器</Property>
		<Property Name="server.vi.callsEnabled" Type="Bool">true</Property>
		<Property Name="server.vi.propertiesEnabled" Type="Bool">true</Property>
		<Property Name="specify.custom.address" Type="Bool">false</Property>
		<Item Name="CalibGlobal.vi" Type="VI" URL="../CalibGlobal.vi"/>
		<Item Name="CalibCacheRead.vi" Type="VI" URL="../CalibCacheRead.vi"/>
		<Item Name="CalibCacheWrite.vi" Type="VI" URL="../CalibCacheWrite.vi"/>
		<Item Name="Calib_Init.vi" Type="VI" URL="../Calib_Init.vi"/>
		<Item Name="Calib_GetSignal.vi" Type="VI" URL="../Calib_GetSignal.vi"/>
		<Item Name="Calib_Fit.vi" Type="VI" URL="../Calib_Fit.vi"/>
		<Item Name="Calib_SaveCoeff.vi" Type="VI" URL="../Calib_SaveCoeff.vi"/>
		<Item Name="Calib_Apply.vi" Type="VI" URL="../Calib_Apply.vi"/>
		<Item Name="Test_Calib_E2E.vi" Type="VI" URL="../Test_Calib_E2E.vi"/>
		<Item Name="CalibConsole.vi" Type="VI" URL="../CalibConsole.vi"/>
		<Item Name="Dependencies" Type="Dependencies"/>
		<Item Name="程序生成规范" Type="Build"/>
	</Item>
</Project>
