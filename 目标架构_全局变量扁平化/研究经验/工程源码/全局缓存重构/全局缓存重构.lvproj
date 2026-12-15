<?xml version='1.0' encoding='UTF-8'?>
<Project Type="Project" LVVersion="18008000">
	<Property Name="NI.LV.All.SourceOnly" Type="Bool">true</Property>
	<Property Name="NI.Project.Description" Type="Str">全局缓存重构（精简版）：启动时一次性读取 System Config.ini 与数据库全部表到 LV2 全局变量，后续只调 AppCache_Get 读缓存。</Property>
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
		<Item Name="AppGlobal.vi" Type="VI" URL="../AppGlobal.vi"/>
		<Item Name="AppCache_Init.vi" Type="VI" URL="../AppCache_Init.vi"/>
		<Item Name="AppCache_Get.vi" Type="VI" URL="../AppCache_Get.vi"/>
		<Item Name="Test_AppCache_E2E.vi" Type="VI" URL="../Test_AppCache_E2E.vi"/>
		<Item Name="Dependencies" Type="Dependencies"/>
		<Item Name="程序生成规范" Type="Build"/>
	</Item>
</Project>
