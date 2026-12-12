# -*- coding: utf-8 -*-
import json, os, glob, re, collections
FP = r'C:\Users\heiyashi\AppData\Local\Temp\lvread\fp'
NAME = {'riu':'RIU总线_MainVI','mon':'产品参数监控','curve':'产品参数曲线','calib':'系统校准(APSC)',
        'm429':'429_88_Main','ver':'电子控制器协议版本选择','login':'登录','start':'Start up VI',
        'user':'用户管理','about':'关于','board':'板卡自检','motor':'起动电机控制',
        'allsig':'All Signal Main(FrontPanel)','rtmain':'下位机 MainVI'}
for k in ['riu','mon','curve','calib','m429','ver','login','start','user','about','board','motor','allsig','rtmain']:
    x = os.path.join(FP, k + '_FPHb.xml')
    txt = open(x, encoding='utf-8', errors='replace').read()
    m = re.search(r'<paneHierarchy class="pane" uid="\d+">\s*<objFlags>\d+</objFlags>\s*<howGrow>\d+</howGrow>\s*<bounds>\((-?\d+), (-?\d+), (-?\d+), (-?\d+)\)</bounds>', txt)
    size = ''
    if m:
        t, l, b, r = map(int, m.groups())
        size = '%dx%d' % (r - l, b - t)
    man = os.path.join(FP, k + '_manifest.json')
    cs = json.load(open(man, encoding='utf-8')) if os.path.exists(man) else []
    print('\n### %s (%s)  面板尺寸=%s  顶层控件=%d' % (k, NAME[k], size, len(cs)))
    for c in sorted(cs, key=lambda z: (z['y'], z['x'])):
        print('   x=%-5d y=%-5d w=%-4d h=%-4d %-12s %s' % (c['x'], c['y'], c['w'], c['h'], c['cls'], c['text'][:40]))
