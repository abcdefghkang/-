# -*- coding: utf-8 -*-
import os, subprocess, sys, csv, time
ROOT = r"C:/Users/heiyashi/Desktop/新建文件夹 (2)/产品测控软件2/产品测控软件 - 副本"
PY = r"C:/Users/heiyashi/labview-mcp/bin/pylabview/python.exe"
OUT = os.path.join(os.getcwd(), "_full_fphb")
os.makedirs(OUT, exist_ok=True)
vis=[]
for dp,_,fs in os.walk(ROOT):
    for f in fs:
        if f.lower().endswith('.vi'):
            p=os.path.join(dp,f); rel=os.path.relpath(p,ROOT)
            key=rel.replace('\\','__').replace('/','__')[:-3]
            vis.append((key,p))
print('total',len(vis),flush=True)
ok=bad=skip=0
t0=time.time()
for i,(key,p) in enumerate(vis):
    dst=os.path.join(OUT,key+'.xml')
    fb=os.path.join(OUT,key+'_FPHb.xml')
    if os.path.exists(fb): skip+=1; continue
    try:
        r=subprocess.run([PY,'-m','pylabview.readRSRC','-i',p,'-x','-m',dst],capture_output=True,timeout=120)
        if os.path.exists(fb): ok+=1
        else: bad+=1
    except Exception: bad+=1
    if (i+1)%50==0: print(i+1,'ok',ok,'bad',bad,'sec',int(time.time()-t0),flush=True)
print('DONE ok',ok,'bad',bad,'skip',skip,'sec',int(time.time()-t0),flush=True)
