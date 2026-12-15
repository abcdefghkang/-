const base = 'http://127.0.0.1:' + (process.env.CDP_PORT || '9223');
const url = process.env.SOLDER_URL || 'http://127.0.0.1:8791/editor/index.html?ventana=block-diagram';
let target;
try { target = await (await fetch(base + '/json/new?' + encodeURIComponent(url), {method:'PUT'})).json(); }
catch(e) { console.log('new target failed', e.message); }
if (!target) { const ts = await (await fetch(base+'/json')).json(); target = ts.find(t=>t.type==='page'); }
console.log('target', target.url);
const ws = new WebSocket(target.webSocketDebuggerUrl);
let id=0; const pending=new Map(); const logs=[];
ws.onmessage=e=>{const m=JSON.parse(e.data); if(m.id&&pending.has(m.id)){pending.get(m.id)(m);pending.delete(m.id);} if(m.method==='Runtime.exceptionThrown')logs.push('EXC '+(m.params.exceptionDetails.exception?.description||m.params.exceptionDetails.text)); if(m.method==='Log.entryAdded')logs.push('LOG '+m.params.entry.text+' '+(m.params.entry.url||'')); if(m.method==='Runtime.consoleAPICalled')logs.push('CON '+m.params.args.map(a=>a.value||a.description).join(' '));};
await new Promise(r=>ws.onopen=r);
const send=(method,params={})=>new Promise(res=>{const n=++id;pending.set(n,res);ws.send(JSON.stringify({id:n,method,params}));});
await send('Runtime.enable'); await send('Log.enable'); await send('Page.enable');
await new Promise(r=>setTimeout(r,10000));
const dom=await send('Runtime.evaluate',{expression:'({title:document.title,body:document.body.innerHTML.length,txt:document.body.innerText.slice(0,1500)})',returnByValue:true});
console.log('DOM',JSON.stringify(dom.result?.result?.value));
console.log('LOGS',logs.slice(0,60).join('\n'));
const shot=await send('Page.captureScreenshot',{format:'png'});
if(shot.result?.data){const b=Buffer.from(shot.result.data,'base64');await import('node:fs').then(fs=>fs.writeFileSync(process.env.OUT_PNG || 'C:/temp/solder_cdp2.png',b));console.log('png',b.length);}
ws.close();
