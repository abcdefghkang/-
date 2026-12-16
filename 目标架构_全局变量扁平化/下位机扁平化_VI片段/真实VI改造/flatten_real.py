import sys, asyncio, os
from collections import Counter
L=os.environ['L']; sys.path.insert(0, os.path.join(L,'tools'))
from mcp_client import connect
P=r'C:/Users/heiyashi/Desktop/新建文件夹 (5)\新建工程\下位机扁平化\真实VI改造\采集控制_改造中.vi'
# 扁平化要删的：消息队列 Enqueue/Dequeue、variant 转换、队列清空/释放、FunGlobal
KILL_SUBVI = ['03.Enqueue Message.vi','03.Dequeue Message.vi','FunGlobal.vi',
              '02.Del Q Element.vi','02.Obtain Message Queue.vi','03.Create All Message Queues.vi']
KILL_FUNC = ['转换为变体','变体至数据转换','清空队列','释放采集队列引用']
async def main():
    async with connect() as lv:
        await lv.call('open_vi', path=P)
        d=await lv.call('inspect_vi', path=P)
        objs=d.get('objects',[])
        kill=[]
        for o in objs:
            k=o.get('class'); nm=str(o.get('label') or '')
            if k=='SubVI' and nm in KILL_SUBVI: kill.append((o['reference'],f'SubVI:{nm}'))
            if k=='Function' and nm in KILL_FUNC: kill.append((o['reference'],f'Func:{nm}'))
        print(f'TOTAL 对象 {len(objs)}, 待删 {len(kill)}:')
        for ref,nm in kill: print('  DEL',nm)
        if os.environ.get('APPLY')=='1' and kill:
            r=await lv.call('delete_objects', references=[x[0] for x in kill], clean_wires=True)
            print('DELETE RESULT:', str(r)[:400])
            await lv.call('save_vi', path=P)
            print('SAVED', os.path.getsize(P),'bytes')
            d2=await lv.call('inspect_vi', path=P)
            print('AFTER 对象数:', len(d2.get('objects',[])))
        else:
            print('DRY RUN only (set APPLY=1 to execute)')
asyncio.run(main())
