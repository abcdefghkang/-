import http.server, socketserver, os, json
ROOT = os.environ.get("SOLDER_ROOT", r"C:/temp/solder")
OVI = os.environ.get("SOLDER_OVI", os.path.join(ROOT, "examples", "temperature-monitor", "Temperature Monitor.ovi"))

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
            html = html.replace('<meta\n      http-equiv="Content-Security-Policy"\n      content="default-src \'self\'; style-src \'self\' \'unsafe-inline\'; img-src \'self\' data:"\n    />', '')
            import re
            html = re.sub(r'<meta\s+http-equiv="Content-Security-Policy"[^>]*>', '', html)
            info = {"id":"0","text":open(OVI, encoding="utf-8").read(),"key":"/temp/Temperature Monitor.ovi","name":"Temperature Monitor","untitledNumber":1,"oviLibRoot":"","instance":None}
            inject = "<script>window.onerror=function(m,s,l,c,e){document.title='ERR:'+m+' @'+l+':'+c;var d=document.createElement('pre');d.id='err';d.textContent=(e&&e.stack)||m;document.body.appendChild(d);};window.onunhandledrejection=function(e){document.title='REJ:'+e.reason;var d=document.createElement('pre');d.id='err';d.textContent='REJ:'+e.reason;document.body.appendChild(d);};</script><script>window.__OVI__=" + json.dumps(info, ensure_ascii=False) + ";window.solder=new Proxy({error:(m)=>{document.title='OVIERR:'+m;var d=document.createElement('pre');d.textContent='OVIERR:'+m;document.body.appendChild(d);},iniciar:async()=>window.__OVI__,textosDeSubOVIs:async()=>({texts:{}}),layout:{get:async()=>({}),onChanged:()=>{},isPageDocked:async()=>false,onRun:()=>{}},panelStyle:null,reservedKeys:async()=>[],onReserved:()=>{},io:{alTerminar:()=>{}},project:{windowList:async()=>[],create:()=>{},open:()=>{},activateWindow:()=>{}},options:{open:()=>{}},inicio:{mostrar:()=>{}},listaDeErrores:{fijarMostrarAvisos:()=>{},alCambiar:()=>{},mostrarAvisos:async()=>false},portapapeles:{alCambiar:()=>{},guardar:()=>{},leer:async()=>null}},{get(t,p){if(p in t)return t[p];return async()=>null;}});</script>"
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
