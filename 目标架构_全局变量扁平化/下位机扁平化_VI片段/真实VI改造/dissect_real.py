import sys, asyncio, os, json
L=os.environ['L']; sys.path.insert(0, os.path.join(L,'tools'))
from mcp_client import connect
from collections import Counter
P=r'C:/Users/heiyashi/Desktop/新建文件夹 (5)\原有工程\产品测控软件2\产品测控软件 - 副本\下位机程序\采集控制\采集控制.vi'
async def main():
    async with connect() as lv:
        await lv.call('open_vi', path=P)
        d=await lv.call('inspect_vi', path=P)
        objs=d.get('objects',[])
        # SubVI 名字统计
        subvis=[]
        for o in objs:
            if o.get('class')=='SubVI':
                nm=o.get('label') or o.get('name') or o.get('vi_name') or ''
                subvis.append(str(nm))
        print('=== 31 个 SubVI ===')
        for k,v in Counter(subvis).most_common(): print(f'  {v}x  {k}')
        # Function 名字
        fns=[str(o.get('label') or o.get('name') or '') for o in objs if o.get('class')=='Function']
        print('=== 21 个 Function ===')
        for k,v in Counter(fns).most_common(): print(f'  {v}x  {k}')
        # 看一个对象的完整字段结构（了解怎么读标签）
        print('=== 对象字段样本 ===')
        for o in objs:
            if o.get('class')=='SubVI':
                print(json.dumps({k:v for k,v in o.items() if k!='terminals'},ensure_ascii=False)[:600]); break
asyncio.run(main())
