import http.server, os, json
ROOT = os.environ.get("SOLDER_ROOT", r"C:/temp/solder")
OVI = os.environ.get("SOLDER_OVI", os.path.join(ROOT, "examples", "temperature-monitor", "Temperature Monitor.ovi"))
# 可选：主进程本该返回给编辑器的依赖 OVI 文本（key = 绝对路径）。
GLOBAL_OVI = os.environ.get("SOLDER_GLOBAL_OVI", "")
# 可选：子VI 目录，里面所有 .ovi 也作为依赖文本返回
SUBVI_DIR = os.environ.get("SOLDER_SUBVI_DIR", "")

class H(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **kw):
        super().__init__(*a, directory=ROOT, **kw)
    def guess_type(self, path):
        if path.endswith(".mjs"): return "text/javascript"
        return super().guess_type(path)
    def do_GET(self):
        p = self.path.split("?")[0]
        if p == "/inventario.json": p = "/docs/schema/inventario-labview.json"
        elif p == "/blocks.json": p = "/docs/schema/blocks.json"
        elif p == "/properties.json": p = "/docs/schema/properties.json"
        if p == "/editor/index.html":
            html = open(os.path.join(ROOT, "editor", "index.html"), encoding="utf-8").read()
            import re
            html = re.sub(r'<meta\s+http-equiv="Content-Security-Policy"[^>]*>', '', html)
            main_text = open(OVI, encoding="utf-8").read()
            info = {"id":"0","text":main_text,"key":OVI.replace("\\","/"),"name":os.path.basename(OVI),"untitledNumber":1,"oviLibRoot":"","instance":None}
            # textosDeSubOVIs 返回真实依赖文本（模拟官方主进程扫描 config.global/config.vi）
            texts = {}
            if GLOBAL_OVI and os.path.exists(GLOBAL_OVI):
                gt = open(GLOBAL_OVI, encoding="utf-8").read()
                # 提供多种 key 变体：编辑器 resolveRelative 可能产出绝对/相对、正斜杠/反斜杠
                gposix = GLOBAL_OVI.replace("\\","/")
                texts[gposix] = gt
                texts[GLOBAL_OVI] = gt
                texts[os.path.basename(GLOBAL_OVI)] = gt
                # 相对于主 VI 所在目录
                texts[os.path.join(os.path.dirname(OVI), os.path.basename(GLOBAL_OVI)).replace("\\","/")] = gt
            # 子VI 目录下所有 .ovi（主 VI 里 config.vi = 子VI/xxx.ovi）
            if SUBVI_DIR and os.path.isdir(SUBVI_DIR):
                for fn in os.listdir(SUBVI_DIR):
                    if fn.lower().endswith(".ovi"):
                        fp = os.path.join(SUBVI_DIR, fn)
                        st = open(fp, encoding="utf-8").read()
                        fposix = fp.replace("\\", "/")
                        texts[fposix] = st
                        texts[fn] = st
                        # 相对主VI目录：子VI/xxx.ovi
                        texts[os.path.join(os.path.dirname(OVI), SUBVI_DIR.replace('/','\\'), fn).replace("\\","/")] = st
                        texts[("子VI/" + fn)] = st
            texts_js = json.dumps(texts, ensure_ascii=False)
            inject = (
                "<script>window.onerror=function(m,s,l,c,e){document.title='ERR:'+m+' @'+l+':'+c;var d=document.createElement('pre');d.id='err';d.textContent=(e&&e.stack)||m;document.body.appendChild(d);};"
                "window.onunhandledrejection=function(e){document.title='REJ:'+e.reason;var d=document.createElement('pre');d.id='err';d.textContent='REJ:'+e.reason;document.body.appendChild(d);};</script>"
                "<script>window.__OVI__=" + json.dumps(info, ensure_ascii=False) + ";window.__TEXTS__=" + texts_js + ";"
                "window.solder=new Proxy({error:(m)=>{document.title='OVIERR:'+m;var d=document.createElement('pre');d.textContent='OVIERR:'+m;document.body.appendChild(d);},cerrar:()=>{},"
                "iniciar:async()=>window.__OVI__,textosDeSubOVIs:async()=>({texts:window.__TEXTS__}),textosDeOVI:async(k)=>({texts:{[k]:window.__TEXTS__[k]}}),"
                "layout:{get:async()=>({}),onChanged:()=>{},isPageDocked:async()=>false,onRun:()=>{}},panelStyle:null,reservedKeys:async()=>[],onReserved:()=>{},"
                "io:{alTerminar:()=>{}},project:{windowList:async()=>[],create:()=>{},open:()=>{},activateWindow:()=>{}},options:{open:()=>{}},inicio:{mostrar:()=>{}},"
                "listaDeErrores:{fijarMostrarAvisos:()=>{},alCambiar:()=>{},mostrarAvisos:async()=>false},portapapeles:{alCambiar:()=>{},guardar:()=>{},leer:async()=>null}},"
                "{get(t,p){if(p in t)return t[p];return async()=>null;}});</script>"
            )
            html = html.replace("</head>", inject + "</head>")
            data = html.encode("utf-8")
            self.send_response(200); self.send_header("Content-Type","text/html; charset=utf-8"); self.send_header("Content-Length",str(len(data))); self.end_headers(); self.wfile.write(data); return
        if p.endswith("chosen.css") and not os.path.exists(os.path.join(ROOT, p.lstrip("/"))):
            alt = p.replace("chosen.css", "plain.css")
            if os.path.exists(os.path.join(ROOT, alt.lstrip("/"))): p = alt
        self.path = p
        return super().do_GET()
    def log_message(self, *a): pass
with http.server.ThreadingHTTPServer(("127.0.0.1", int(os.environ.get("SOLDER_PORT", "8791"))), H) as httpd:
    print("serving", flush=True); httpd.serve_forever()
