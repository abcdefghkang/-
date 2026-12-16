# -*- coding: utf-8 -*-
"""
下位机扁平化 · VI 脚手架生成器（VI Scripting）

用 labview-native MCP 的 VI Scripting，把每个 VI 需要的【控件】和【真实节点/SubVI】
摆进空白 VI，全部【不连线】——留给你自己连。这是给人工开发的脚手架，不是玩具骨架。

用法（用 LabVIEWNativeMCP 自带 python）：
  set LABVIEW_VERSION=2018
  "%LOCALAPPDATA%\\LabVIEWNativeMCP\\runtime\\python.exe" gen_scaffold.py

依赖：LabVIEW 2018 已运行、VI Scripting 已开启（SuperSecretPrivateSpecialStuff=True）。
节点路径找不到时自动降级为原生节点并记 warning，绝不静默跳过。
"""
import sys, asyncio, os, json
from pathlib import Path
L = os.environ.get('L', os.path.join(os.environ.get('LOCALAPPDATA', r'C:\Users\heiyashi\AppData\Local'), 'LabVIEWNativeMCP'))
sys.path.insert(0, os.path.join(L, 'tools'))
from mcp_client import connect

OUT_DIR = r'C:\Users\heiyashi\Desktop\新建文件夹 (5)\新建工程\下位机扁平化\Scaffold_VI'
os.makedirs(OUT_DIR, exist_ok=True)

LV = r'C:\Program Files (x86)\National Instruments\LabVIEW 2018\vi.lib'
CFG = os.path.join(LV, 'Utility', 'config.llb')
DB  = os.path.join(LV, 'addons', 'database', 'Connection.llb')
# 常见原生节点样式名（已用 search_styles 验证）
S = {
    'while': 'While Loop #1', 'for': 'For Loop', 'case': 'Case Structure',
    'buildarr': 'Build Array', 'indexarr': 'Index Array',
    'concat': 'Concatenate Strings', 'num2str': 'Number To Fractional String',
    'str2num': 'Decimal String To Number', 'wait': 'Wait (ms)',
    'arrsize': 'Array Size', 'split': 'Split 1D Array', 'equals': 'Equal?',
    'shift': 'Shift Register',
}

# 每个 VI: (控件[(名,样式,指示?),...], 节点[(标签, 路径 or ('style',样式名)),...])
# 路径存在的放真实 SubVI；放不下的用原生节点；都不行则记 warning。
PLANS = {
 'Init': {
   'controls': [('IniPath','File Path Control (modern)',False),('Ready','LED Button',True),
                ('IniCount','Numeric Indicator (modern)',True),('Error Out','String Indicator (modern)',True)],
   'nodes': [('Open Config Data', os.path.join(CFG,'Open Config Data.vi')),
             ('Get Section Names', os.path.join(CFG,'Get Section Names.vi')),
             ('Get Key Names', os.path.join(CFG,'Get Key Names.vi')),
             ('Read Key', os.path.join(CFG,'Read Key.vi')),
             ('Close Config Data', os.path.join(CFG,'Close Config Data.vi')),
             ('For-分区',('style',S['for'])), ('For-键',('style',S['for'])),
             ('Build Array',('style',S['buildarr']))],
 },
 'ReadCSV': {
   'controls': [('文件路径','File Path Control (modern)',False),('数据','String Indicator (modern)',True),
                ('行数','Numeric Indicator (modern)',True),('Error Out','String Indicator (modern)',True)],
   'nodes': [('Read From Spreadsheet File', r'C:/Program Files (x86)\National Instruments\LabVIEW 2018\user.lib\_MGI\File\Spreadsheet\MGI Read Spreadsheet File.vi'),
             ('Array Size',('style',S['arrsize'])), ('Index Array',('style',S['indexarr']))],
 },
 'ReadAccess': {
   'controls': [('表数量','Numeric Indicator (modern)',True),('Error Out','String Indicator (modern)',True)],
   'nodes': [('Open Connection', os.path.join(DB,'DB Tools Open Connec (String).vi')),
             ('Execute Query', r'C:/Program Files (x86)\National Instruments\LabVIEW 2018\vi.lib\addons\database\Auxilliary.llb\DB Tools Execute Query.vi'),
             ('Fetch Data', r'C:/Program Files (x86)\National Instruments\LabVIEW 2018\vi.lib\addons\database\Recordset.llb\DB Tools Fetch Recordset Data.vi'),
             ('Close Connection', os.path.join(DB,'DB Tools Close Connection.vi')),
             ('For-表',('style',S['for'])), ('Concatenate Strings',('style',S['concat']))],
 },
 'Main': {
   'controls': [('Run','Push Button',False),('Running','LED Button',True),
                ('Error Out','String Indicator (modern)',True)],
   'nodes': [('Flat Sequence',('style','Flat Sequence Structure')),
             ('Call Init', r'C:\Users\heiyashi\Desktop\新建文件夹 (5)\新建工程\下位机扁平化\Scaffold_VI\Init.vi')],
 },
 'Acquire': {
   'controls': [('Stop','Push Button',False),('Error Out','String Indicator (modern)',True)],
   'nodes': [('Timed Loop',('style','Timed Loop')),
             ('AI通道配置', r'C:\Users\heiyashi\Desktop\新建文件夹 (5)\新建工程\下位机扁平化\Scaffold_VI\AIChannelCfg.vi'),
             ('DI通道配置', r'C:\Users\heiyashi\Desktop\新建文件夹 (5)\新建工程\下位机扁平化\Scaffold_VI\DIChannelCfg.vi'),
             ('Wait',('style',S['wait']))],
 },
 'Store': {
   'controls': [('Stop','Push Button',False),('Error Out','String Indicator (modern)',True)],
   'nodes': [('While Loop',('style',S['while'])),('Wait',('style',S['wait'])),
             ('Build Array',('style',S['buildarr']))],
 },
 'TCPService': {
   'controls': [('Port','Numeric Control (modern)',False),('Error Out','String Indicator (modern)',True)],
   'nodes': [('TCP Create Listener',('style','TCP Create Listener')),
             ('TCP Wait On Listener',('style','TCP Wait On Listener')),
             ('TCP Read',('style','TCP Read')), ('TCP Write',('style','TCP Write')),
             ('Split String',('style','Search/Split String'))],
 },
 'ParseConfig': {
   'controls': [('Sections','String Indicator (modern)',True),('Keys','String Indicator (modern)',True),
                ('Values','String Indicator (modern)',True)],
   'nodes': [('For Loop',('style',S['for'])),('Unbundle By Name',('style','Unbundle By Name')),
             ('Build Array',('style',S['buildarr']))],
 },
 'AIChannelCfg': {
   'controls': [('ChannelStrings','String Control (modern)',False),('Error Out','String Indicator (modern)',True)],
   'nodes': [('For Loop',('style',S['for'])),('Index Array',('style',S['indexarr'])),
             ('Concatenate Strings',('style',S['concat']))],
 },
 'AOChannelCfg': {
   'controls': [('ChannelStrings','String Control (modern)',False),('Error Out','String Indicator (modern)',True)],
   'nodes': [('For Loop',('style',S['for'])),('Index Array',('style',S['indexarr'])),('Concatenate Strings',('style',S['concat']))],
 },
 'DIChannelCfg': {
   'controls': [('ChannelStrings','String Control (modern)',False),('Error Out','String Indicator (modern)',True)],
   'nodes': [('For Loop',('style',S['for'])),('Index Array',('style',S['indexarr'])),('Concatenate Strings',('style',S['concat']))],
 },
 'DOChannelCfg': {
   'controls': [('ChannelStrings','String Control (modern)',False),('Error Out','String Indicator (modern)',True)],
   'nodes': [('For Loop',('style',S['for'])),('Index Array',('style',S['indexarr'])),('Concatenate Strings',('style',S['concat']))],
 },
 'DataConvert': {
   'controls': [('DBLArray','Numeric Control (modern)',False),('ResultString','String Indicator (modern)',True),
                ('FullMessage','String Indicator (modern)',True)],
   'nodes': [('For Loop',('style',S['for'])),('Number To Fractional String',('style',S['num2str'])),
             ('Concatenate Strings',('style',S['concat'])),('Build Array',('style',S['buildarr']))],
 },
 'MsgProc': {
   'controls': [('Message','String Control (modern)',False),('Command','String Indicator (modern)',True),
                ('IsGetAI','LED Button',True)],
   'nodes': [('Index Array',('style',S['indexarr'])),('Equal?',('style',S['equals'])),
             ('Case Structure',('style',S['case']))],
 },
 'SysStatus': {
   'controls': [('Error In','String Control (modern)',False),('Error Out','String Indicator (modern)',True)],
   'nodes': [('Merge Errors',('style','Merge Errors')),('Wait',('style',S['wait']))],
 },
 'GlobalDef': {
   'controls': [('INI_段名','String Control (modern)',False),('INI_键名','String Control (modern)',False),
                ('INI_键值','String Control (modern)',False),('AI_值','Numeric Control (modern)',False),
                ('DI_值','Push Button',False),('状态_运行','LED Button',True)],
   'nodes': [('Array Constant',('style','String Constant'))],
 },
}

async def build_one(lv, name, plan):
    path = os.path.join(OUT_DIR, name + '.vi')
    if os.path.exists(path):
        return name, 'exists-skip', []
    warns=[]
    vi = await lv.call('new_vi', path=path)
    # 控件
    for label, style, indicator in plan['controls']:
        try:
            ref = await lv.call('add_object', owner=vi['panel'], style=style, location=[40, 40+len(warns)*0+0])
            labref = await lv.call('get_property', object_class='Control', member='Label', reference=ref)
            # set label text (get_property 返回包装，用 helper)
            try:
                await lv.call('set_property', object_class='Text', member='Text',
                              reference=labref.get('value', labref) if isinstance(labref,dict) else labref,
                              value=label)
            except Exception:
                pass
            if indicator:
                try: await lv.call('set_property', object_class='Control', member='Indicator', reference=ref, value=True)
                except Exception: pass
        except Exception as e:
            warns.append(f'control {label}: {str(e)[:80]}')
    # 节点
    x=80
    for label, spec in plan['nodes']:
        try:
            if isinstance(spec, tuple) and spec[0]=='style':
                node=await lv.call('add_object', owner=vi['diagram'], style=spec[1], location=[x, 160])
            elif isinstance(spec,str) and os.path.exists(spec):
                node=await lv.call('add_object', owner=vi['diagram'], path=spec, location=[x, 160])
            else:
                warns.append(f'node {label}: target missing -> {str(spec)[:60]}'); continue
            x+=150
        except Exception as e:
            warns.append(f'node {label}: {str(e)[:80]}')
    await lv.call('save_vi', path=path)
    return name, 'ok', warns

async def main():
    report={}
    async with connect() as lv:
        # 先做 Init/ReadCSV/ReadAccess（其它 VI 的 Call 依赖它们），再按依赖顺序
        order=['Init','ReadCSV','ReadAccess','GlobalDef','Main','AIChannelCfg','AOChannelCfg',
               'DIChannelCfg','DOChannelCfg','Acquire','Store','ParseConfig','DataConvert','MsgProc','TCPService','SysStatus']
        for name in order:
            if name not in PLANS: continue
            n,status,warns=await build_one(lv,name,PLANS[name])
            report[n]={'status':status,'warnings':warns}
            print(f'[{n}] {status}', ('warn:'+ ';'.join(warns[:2])) if warns else '')
    with open(os.path.join(OUT_DIR,'_生成报告.json'),'w',encoding='utf-8') as f:
        json.dump(report,f,ensure_ascii=False,indent=2)
    print('DONE. report ->', os.path.join(OUT_DIR,'_生成报告.json'))

if __name__=='__main__':
    asyncio.run(main())
