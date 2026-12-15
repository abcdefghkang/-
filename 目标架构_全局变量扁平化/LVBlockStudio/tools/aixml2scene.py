#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
aixml2scene.py — 把 vi2aixml 导出的 AIXML 框图转成 LVBlockStudio 场景 JSON。

用法:
    python tools/aixml2scene.py <input.aixml.xml> <output.json> [--title 标题] [--note 备注]

转换内容:
  - Structure (Flat Sequence Frame / For Loop / While Loop / Case Structure / Event Structure) -> structure 元素 + 内部自动布局
  - Constant / Control / Indicator -> constant / terminal 元素（中文 mojibake 自动还原）
  - Node（Index Array / Property Node / Invoke Node / Insert Menu Items / 任意子 VI 函数…）-> node 元素（通用图标 + 逐端口定义）
  - Global Variable -> global 元素（写/读）
  - Call target=xxx.vi -> call_vi 节点
  - Tunnel -> 信号别名，导线直接连到内外真实端点，跨结构边框的隧道由 LVBlockStudio 自动绘制
坐标由分层布局（longest-path 分层 + barycenter 排序）自动生成，AIXML 本身不带坐标。
"""
import sys, os, re, json, math, argparse
import xml.etree.ElementTree as ET


# ------------------------------------------------------------------ decoding
def dec(t):
    """vi2aixml 的中文是 GBK 字节按 latin1 或 mac_roman 单字节显示的 mojibake，这里两种都试，按汉字数量取优。"""
    if t is None:
        return t
    if all(ord(c) < 128 for c in t):
        return t
    best = (0, t)
    for enc in ("latin1", "cp1252", "mac_roman"):
        try:
            u = t.encode(enc).decode("gbk")
        except Exception:
            continue
        score = sum(1 for ch in u if "\u4e00" <= ch <= "\u9fff") * 2 - u.count("\ufffd") * 5
        if score > best[0]:
            best = (score, u)
    return best[1] if best[0] > 0 else t


def parse_pairs(s):
    """'port:signal,port:signal' -> [(port, signal)]（保留重复端口，调用方去重）"""
    if not s:
        return []
    out = []
    for seg in s.split(","):
        seg = seg.strip()
        if not seg:
            continue
        if ":" in seg:
            k, v = seg.split(":", 1)
        else:
            k, v = seg, ""
        out.append((k.strip(), v.strip()))
    return out


def pretty_port(name):
    return name.replace("\\3A", ":").replace("\\3a", ":")


# ------------------------------------------------------------------ type / text helpers
def map_dtype(t):
    t = (t or "").strip()
    if t == "bool":
        return "bool"
    if t == "string":
        return "string"
    if t in ("double", "timestamp", "single", "float"):
        return "dbl"
    if t.startswith("array{string"):
        return "array_string"
    if t == "array{double}":
        return "array_dbl"
    if t == "array{bool}":
        return "array_bool"
    if t.startswith("array{int"):
        return "array_int"
    if t.startswith("array{ref") or t.startswith("ref{"):
        return "ref"
    if "error" in t.lower():
        return "err"
    return "dbl"


def tw(s, size=11.5):
    """估算文本像素宽度（中文约 1em，ASCII 约 0.55em）。"""
    tot = 0.0
    for ch in s:
        if ord(ch) < 128:
            tot += size * (0.58 if ch.isalnum() or ch in "._-/%()[]#@+*" else 0.42)
        else:
            tot += size
    return tot


def wrap_label(s, units=13.0, max_lines=3):
    """按显示宽度折行（中文 1、ASCII 0.56）。"""
    out = []
    for part in str(s).split("\n"):
        cur, w = "", 0.0
        for ch in part:
            cw = 1.0 if ord(ch) > 127 else 0.56
            if w + cw > units and cur:
                out.append(cur)
                cur, w = "", 0.0
            cur += ch
            w += cw
        if cur:
            out.append(cur)
    if len(out) > max_lines:
        out = out[:max_lines]
        out[-1] = out[-1][:-1] + "…"
    return "\n".join(out)


def short_const_value(val, name, dtype):
    """数组常量显示成一行摘要；完整值放到 tip。"""
    v = val if val is not None else ""
    if v.startswith("[") and v.endswith("]"):
        inner = v[1:-1].strip()
        if not inner:
            return "[]" if dtype != "string" else '""'
        items = [x.strip() for x in inner.split(",") if x.strip()]
        if len(items) > 3:
            shown = items[0][:12] + " …共%d项" % len(items)
        else:
            shown = ", ".join(items)
        disp = "[" + shown + "]"
        return disp if len(disp) <= 30 else disp[:28] + "…]"
    if v == "":
        return '""' if dtype == "string" else "—"
    if len(v) > 28:
        return v[:26] + "…"
    return v


# node presentation: name -> (glyph, gsize)
GLYPH = {
    "Format Date/Time String": ("⇄", 15),
    "Get Date/Time In Seconds": ("◷", 16),
    "Subtract": ("−", 17),
    "VI Server Reference": ("▣", 13),
    "Insert Into Array": ("⊞", 15),
    "Property Node": ("⚙", 15),
    "Invoke Node": ("▶", 15),
    "Static VI Reference": ("VI", 10),
    "Current VI's Menubar": ("≡", 16),
    "Delete Menu Items": ("⌫", 14),
    "Insert Menu Items": ("⊞", 15),
    "Two Button Dialog": ("?", 16),
}


def port_dtype(node_name, port, is_out):
    p = port.lower()
    n = node_name or ""
    if n == "Format Date/Time String":
        return "string"
    if n in ("Get Date/Time In Seconds", "Subtract"):
        return "dbl"
    if n == "VI Server Reference":
        return "ref"
    if n == "Static VI Reference":
        return "ref_vi"
    if n == "Invoke Node":
        return "ref_vi" if "ref" in p else "ref"
    if n == "Current VI's Menubar" or "Menu Items" in n:
        if "tags" in p or "names" in p or p == "menu tag":
            return "string"
        return "ref"
    if n == "Two Button Dialog":
        return "bool" if "button?" in p else "string"
    if n == "Insert Into Array":
        return "int" if "index" in p else "ref"
    if n == "Property Node":
        return "ref" if p == "reference" else "dbl"
    return None


# ------------------------------------------------------------------ converter
class Converter:
    def __init__(self, xml_path, title=None, note=None):
        self.xml_path = xml_path
        self.title = title or os.path.splitext(os.path.basename(xml_path))[0]
        self.note = note
        self.items = []          # scene items (ordered)
        self.by_id = {}
        self.parent = {}         # item id -> container id
        self.children = {"root": []}
        self.counter = {"n": 0, "c": 0, "t": 0, "g": 0, "f": 0, "x": 0}
        self.sig_owner = {}      # signal -> (item id, port)
        self.alias = {}          # inner signal -> outer signal (tunnels)
        self.inputs = []         # (item id, port, signal)
        self.port_dtype = {}     # (item id, port) -> dtype
        self.wires = []          # {"from":[id,port], "to":[id,port], "dtype":..}
        self.eff = {}            # item id -> (w, h) effective layout size
        self.local = {}          # container id -> {child id: (x,y)}
        self.container_off = {}  # container id -> (padL, padT)
        self.container_size = {} # container id -> (w,h)
        self.struct_item = {}    # container id -> structure item id
        self.warnings = []
        self.root = ET.parse(xml_path).getroot()

    # ---------------- ids
    def nid(self, prefix):
        self.counter[prefix] = self.counter.get(prefix, 0) + 1
        return "%s%d" % (prefix, self.counter[prefix])

    def add_item(self, item, container, parent_uid=None):
        self.items.append(item)
        self.by_id[item["id"]] = item
        self.parent[item["id"]] = container
        if container != "root":
            self.children.setdefault(container, []).append(item["id"])
        else:
            self.children["root"].append(item["id"])
        return item

    # ---------------- build tree
    def build(self):
        self.walk(self.root, "root", None)
        self.resolve_wires()
        self.layout_container("root")
        return self.finish()

    def new_container(self, struct_item):
        cid = struct_item["id"]
        self.children.setdefault(cid, [])
        self.struct_item[cid] = cid
        return cid

    def walk(self, el, container, owner_uid):
        for c in list(el):
            tag = c.tag
            if tag == "Structure":
                self.build_structure(c, container)
            elif tag == "Diagram":
                self.walk(c, container, owner_uid)
            elif tag == "Tunnel":
                self.register_tunnel(c)
            elif tag in ("Constant", "Control", "Indicator", "Node", "Call", "Global"):
                self.build_leaf(c, container)
            # VI / Pane / other tags ignored

    def register_tunnel(self, c):
        ins = parse_pairs(self.attrib_plain(c, "inputs"))
        outs = parse_pairs(self.attrib_plain(c, "outputs"))
        for (_, osig) in ins:
            for (_, isig) in outs:
                if osig and isig:
                    self.alias[isig] = osig

    def attrib_plain(self, el, key, default=""):
        v = el.attrib.get(key, default)
        return dec(v) if v else default

    def build_structure(self, c, container):
        raw_name = c.attrib.get("_name", "")
        sub = {"Flat Sequence Frame": "sequence", "For Loop": "for", "While Loop": "while",
               "Case Structure": "case", "Event Structure": "event",
               "Timed Loop": "timed", "Timed Structure": "timed"}.get(dec(raw_name) or raw_name)
        if sub is None:
            # fallback by raw name (mojibake-safe)
            sub = "structure"
        sid = self.nid("f")
        item = {"id": sid, "type": "structure", "subtype": sub, "x": 0, "y": 0, "w": 80, "h": 60}
        name = dec(raw_name)
        if sub == "for":
            item["comment"] = ""
        if sub == "case":
            sel = dec(c.attrib.get("selector", "") or "")
            if sel:
                item["selector"] = sel
        self.add_item(item, container)
        cid = self.new_container(item)
        # children: diagrams (sequence/case frames) or direct nodes (for/while loops)
        has_diagram = False
        for d in list(c):
            if d.tag == "Diagram":
                if len(list(d)):          # skip empty trailing frames
                    has_diagram = True
                    self.walk(d, cid, sid)
            elif d.tag in ("Tunnel",):
                self.register_tunnel(d)
            elif d.tag in ("Constant", "Control", "Indicator", "Node", "Call", "Global", "Structure"):
                self.walk_single(d, cid)
            elif d.tag == "Condition":
                pass
        # tunnel elements can also live inside Diagram (already handled in walk)
        # ensure empty structs still get a minimal container size

    def walk_single(self, c, container):
        tag = c.tag
        if tag == "Structure":
            self.build_structure(c, container)
        elif tag == "Tunnel":
            self.register_tunnel(c)
        else:
            self.build_leaf(c, container)

    def build_leaf(self, c, container):
        tag = c.tag
        if tag == "Constant":
            self.build_constant(c, container)
        elif tag in ("Control", "Indicator"):
            self.build_terminal(c, container, "control" if tag == "Control" else "indicator")
        elif tag == "Node":
            self.build_node(c, container)
        elif tag == "Call":
            self.build_call(c, container)
        elif tag == "Global":
            self.build_global_node(c, container)

    # ---------------- leaf builders
    def build_constant(self, c, container):
        name = dec(c.attrib.get("_name", ""))
        typ = dec(c.attrib.get("type", ""))
        val = dec(c.attrib.get("value", "")) if c.attrib.get("value") is not None else ""
        dtype = map_dtype(typ)
        disp = short_const_value(val, name, dtype)
        if len(disp) > 34:
            disp = disp[:32] + "…"
        iid = self.nid("c")
        w = max(34, int(round(tw(disp, 12.0) * 1.08 + 26)))
        item = {"id": iid, "type": "constant", "dtype": dtype, "value": val, "display": disp,
                "label": pretty_port(name), "x": 0, "y": 0, "w": w, "h": 24}
        if len(val) > 28 or (val.startswith("[") and len(val) > 34):
            item["tip"] = name + " = " + val if name else val
        self.add_item(item, container)
        self.port_dtype[(iid, "value")] = dtype
        for (port, sig) in parse_pairs(self.attrib_plain(c, "outputs")):
            if sig:
                self.sig_owner[sig] = (iid, "value")

    def build_terminal(self, c, container, direction):
        name = dec(c.attrib.get("_name", ""))
        typ = dec(c.attrib.get("type", ""))
        dtype = map_dtype(typ)
        iid = self.nid("t")
        w = max(70, min(230, int(round(tw(name, 12) + 62))))
        item = {"id": iid, "type": "terminal", "dir": direction, "label": name, "dtype": dtype,
                "x": 0, "y": 0, "w": w, "h": 38}
        self.add_item(item, container)
        self.port_dtype[(iid, "value")] = dtype
        for (port, sig) in parse_pairs(self.attrib_plain(c, "inputs")):
            if sig:
                self.inputs.append((iid, "value", sig))
        for (port, sig) in parse_pairs(self.attrib_plain(c, "outputs")):
            if sig:
                self.sig_owner[sig] = (iid, "value")

    def build_call(self, c, container):
        target = dec(c.attrib.get("target", "")) or "SubVI"
        iid = self.nid("n")
        item = {"id": iid, "type": "node", "icon": "call_vi", "label": wrap_label(target, 14, 2),
                "x": 0, "y": 0, "w": 46, "h": 30}
        self.add_item(item, container)
        for (port, sig) in parse_pairs(self.attrib_plain(c, "inputs")):
            if sig:
                self.inputs.append((iid, "input", sig))
        for (port, sig) in parse_pairs(self.attrib_plain(c, "outputs")):
            if sig:
                self.sig_owner[sig] = (iid, "output")

    def build_global_node(self, c, container):
        name = dec(c.attrib.get("_name", ""))
        elem = dec(c.attrib.get("element", "")) or name
        ins = [(p, s) for (p, s) in parse_pairs(self.attrib_plain(c, "inputs")) if s]
        outs = [(p, s) for (p, s) in parse_pairs(self.attrib_plain(c, "outputs")) if s]
        mode = "write" if (ins and not outs) else ("read" if (outs and not ins) else "write")
        iid = self.nid("g")
        w = max(110, min(230, int(round(tw(elem, 12) + 62))))
        item = {"id": iid, "type": "global", "mode": mode, "label": elem, "dtype": "bool",
                "x": 0, "y": 0, "w": w, "h": 42}
        self.add_item(item, container)
        if mode == "write":
            for (port, sig) in ins:
                self.inputs.append((iid, "value", sig))
            # fallback: 无 inputs 属性时，用 element 名作为端口名匹配 input signal 名
            if not ins:
                pass
        else:
            for (port, sig) in outs:
                self.sig_owner[sig] = (iid, "value")

    def build_node(self, c, container):
        name = dec(c.attrib.get("_name", ""))
        target = dec(c.attrib.get("target", ""))
        element = dec(c.attrib.get("element", ""))
        typ = dec(c.attrib.get("type", ""))

        if name == "Global Variable":
            # 某些导出把 Global Variable 写在 <Node> 里
            self.build_global_node(c, container)
            return

        ins = [(pretty_port(p), s) for (p, s) in parse_pairs(self.attrib_plain(c, "inputs")) if s]
        outs = [(pretty_port(p), s) for (p, s) in parse_pairs(self.attrib_plain(c, "outputs")) if s]
        # 去重端口名
        def uniq(pairs):
            cnt = {}
            res = []
            for nm, sig in pairs:
                nm = nm or "value"
                if nm in cnt:
                    cnt[nm] += 1
                    res.append(("%s #%d" % (nm, cnt[nm]), sig))
                else:
                    cnt[nm] = 1
                    res.append((nm, sig))
            return res
        ins = uniq(ins)
        outs = uniq(outs)

        iid = self.nid("n")
        glyph, gsize = GLYPH.get(name, ("ƒ", 15))
        label = name or "Node"
        w, h = 30, 30
        if name == "Static VI Reference" and target:
            label = "Static VI Reference\n" + target
        elif name == "Invoke Node" and target:
            label = "Invoke Node\n" + target
        elif name == "VI Server Reference":
            label = element or "VI Ref"
        elif name == "Property Node" and ins:
            # 属性字段名取冒号后的短名（如 X Scale.Offset and Multiplier:Offset -> Offset）
            fields = [p.rsplit(":", 1)[-1] for (p, _) in ins if p != "reference"]
            if fields:
                label = "Property Node\n" + fields[0][:14]
        label = wrap_label(label, 18, 2)

        ports = []
        for i, (nm, _) in enumerate(ins):
            ports.append([nm, "left", round((i + 1.0) / (len(ins) + 1.0), 4)])
        for i, (nm, _) in enumerate(outs):
            ports.append([nm, "right", round((i + 1.0) / (len(outs) + 1.0), 4)])

        item = {"id": iid, "type": "node", "icon": "generic", "label": label, "glyph": glyph,
                "gsize": gsize, "x": 0, "y": 0, "w": w, "h": h}
        if name == "VI Server Reference":
            item["fill"] = "#E8F4FF"
            item["gcolor"] = "#1d4ed8"
        if name == "Property Node":
            item["fill"] = "#FFF4E6"
            item["gcolor"] = "#b45309"
        if ins or outs:
            item["ports"] = ports
        self.add_item(item, container)

        for (nm, sig) in ins:
            self.inputs.append((iid, nm, sig))
            dt = port_dtype(name, nm, False)
            if dt:
                self.port_dtype[(iid, nm)] = dt
        for (nm, sig) in outs:
            self.sig_owner[sig] = (iid, nm)
            dt = port_dtype(name, nm, True)
            if dt:
                self.port_dtype[(iid, nm)] = dt

    # ---------------- wires
    def resolve_sig(self, sig):
        seen = set()
        while sig in self.alias and sig not in seen:
            seen.add(sig)
            sig = self.alias[sig]
        return sig

    def resolve_wires(self):
        for (cid, cport, sig) in self.inputs:
            root = self.resolve_sig(sig)
            prod = self.sig_owner.get(root)
            if not prod:
                continue
            pid, pport = prod
            if pid == cid:
                continue
            dt = (self.port_dtype.get((pid, pport)) or self.port_dtype.get((cid, cport))
                  or self.by_id[pid].get("dtype") or self.by_id[cid].get("dtype") or "dbl")
            self.wires.append({"from": [pid, pport], "to": [cid, cport], "dtype": dt})
        # infer global dtype from incoming wire
        for w in self.wires:
            tid = w["to"][0]
            it = self.by_id[tid]
            if it["type"] == "global":
                it["dtype"] = w["dtype"]
        # drop invalid endpoints (ports not defined on node)
        cleaned = []
        for w in self.wires:
            pid, pport = w["from"]
            cid, cport = w["to"]
            if self.port_exists(pid, pport) and self.port_exists(cid, cport):
                cleaned.append(w)
            else:
                self.warnings.append("drop wire %s.%s -> %s.%s" % (pid, pport, cid, cport))
        self.wires = cleaned

    def port_exists(self, iid, port):
        it = self.by_id.get(iid)
        if not it:
            return False
        if it["type"] == "node":
            if not it.get("ports"):
                return port in ("input", "output", "error out")
            return any(p[0] == port for p in it["ports"])
        return port in ("value",)

    # ---------------- sizes
    def calc_eff(self, iid):
        it = self.by_id[iid]
        t = it["type"]
        if t == "structure":
            return (it.get("w", 80), it.get("h", 60))
        if t == "node":
            w, h = it.get("w", 30), it.get("h", 30)
            if it.get("labelBelow") is False:
                return (w, h)
            lines = [l for l in str(it.get("label", "")).split("\n") if l != ""] if it.get("label") else []
            lw = max([tw(l, 10.8) for l in lines] + [0])
            return (max(w, int(round(lw)) + 8), h + (14 * len(lines) + 8 if lines else 0))
        if t == "constant":
            return (it.get("w", 30), it.get("h", 24))
        if t in ("terminal", "global"):
            return (it.get("w", 120), it.get("h", 40))
        return (it.get("w", 40), it.get("h", 20))

    # ---------------- layout
    def child_under(self, cid, iid):
        if iid == cid:
            return None
        p = self.parent.get(iid)
        guard = 0
        while p is not None and guard < 100:
            if p == cid:
                return iid
            iid = p
            p = self.parent.get(iid)
            guard += 1
        return None

    def edges_for(self, cid, kids):
        if cid == "__rootmain__":
            cid = "root"
        kset = set(kids)
        edges = set()
        for w in self.wires:
            a = self.child_under(cid, w["from"][0])
            b = self.child_under(cid, w["to"][0])
            if a in kset and b in kset and a != b:
                edges.add((a, b))
        return edges

    def layout_container(self, cid):
        kids = list(self.children.get(cid, []))
        if cid != "root":
            # structures inside first
            for k in kids:
                if self.by_id[k]["type"] == "structure":
                    self.layout_container(k)
        else:
            for k in kids:
                if self.by_id[k]["type"] == "structure":
                    self.layout_container(k)

        for k in kids:
            self.eff[k] = self.calc_eff(k)

        if cid == "root":
            self.layout_root(kids)
            return

        self.arrange(cid, kids, ROW_GAP=16, COL_GAP=48, pad_top=0)

        # container bbox
        if kids:
            iw = max(self.local[cid][k][0] + self.eff[k][0] for k in kids)
            ih = max(self.local[cid][k][1] + self.eff[k][1] for k in kids)
        else:
            iw, ih = 80, 30
        it = self.by_id[cid]
        sub = it.get("subtype", "for")
        if sub == "sequence":
            pl, pr, pt, pb = 20, 20, 18, 18
        elif sub in ("for", "while"):
            pl, pr, pt, pb = 24, 22, 26, 22
        else:
            pl, pr, pt, pb = 16, 16, 20, 16
        self.container_off[cid] = (pl, pt)
        it["w"] = int(math.ceil(iw + pl + pr))
        it["h"] = int(math.ceil(ih + pt + pb))
        self.eff[cid] = (it["w"], it["h"])

    def arrange(self, cid, kids, ROW_GAP=18, COL_GAP=54, pad_top=0):
        if not kids:
            self.local[cid] = {}
            return
        edges = self.edges_for(cid, kids)
        preds = {k: set() for k in kids}
        succs = {k: set() for k in kids}
        for a, b in edges:
            succs[a].add(b)
            preds[b].add(a)
        # Kahn topological order
        indeg = {k: len(preds[k]) for k in kids}
        queue = [k for k in kids if indeg[k] == 0]
        order = []
        while queue:
            n = queue.pop(0)
            order.append(n)
            for m in succs[n]:
                indeg[m] -= 1
                if indeg[m] == 0:
                    queue.append(m)
        order += [k for k in kids if k not in order]
        layer = {}
        for n in order:
            ps = [layer[p] for p in preds[n] if p in layer]
            layer[n] = (max(ps) + 1) if ps else 0
        # pull source nodes (no preds, has succs) to just before their earliest consumer
        for k in kids:
            if not preds[k] and succs[k]:
                mn = min(layer[s] for s in succs[k])
                layer[k] = max(0, mn - 1)

        keys = sorted(set(layer.values()))
        cols = {l: [k for k in kids if layer[k] == l] for l in keys}

        # barycenter ordering (few sweeps)
        posi = {k: i for l in keys for i, k in enumerate(cols[l])}
        for _ in range(4):
            for l in keys:
                col = cols[l]
                scored = []
                for i, k in enumerate(col):
                    ns = [posi[p] for p in preds[k] if p in posi] or [posi[s] for s in succs[k] if s in posi]
                    bary = sum(ns) / len(ns) if ns else posi[k]
                    scored.append((bary, i, k))
                scored.sort()
                cols[l] = [k for _, _, k in scored]
                for i, k in enumerate(cols[l]):
                    posi[k] = i
            for l in reversed(keys):
                col = cols[l]
                scored = []
                for i, k in enumerate(col):
                    ns = [posi[s] for s in succs[k] if s in posi] or [posi[p] for p in preds[k] if p in posi]
                    bary = sum(ns) / len(ns) if ns else posi[k]
                    scored.append((bary, i, k))
                scored.sort()
                cols[l] = [k for _, _, k in scored]
                for i, k in enumerate(cols[l]):
                    posi[k] = i

        # x positions by column
        colw = {l: max(self.eff[k][0] for k in cols[l]) for l in keys}
        xs = {}
        cur = 0.0
        for l in keys:
            for k in cols[l]:
                xs[k] = cur + (colw[l] - self.eff[k][0]) / 2.0
            cur += colw[l] + COL_GAP

        # y positions: initial stack then barycenter relaxation
        ys = {}
        for l in keys:
            y = 0.0
            for k in cols[l]:
                ys[k] = y
                y += self.eff[k][1] + ROW_GAP
        for _ in range(4):
            for l in keys:
                col = cols[l]
                desired = {}
                for k in col:
                    ns = [n for n in preds[k] if n in ys] + [n for n in succs[k] if n in ys]
                    if ns:
                        desired[k] = sum(ys[n] + self.eff[n][1] / 2.0 for n in ns) / len(ns) - self.eff[k][1] / 2.0
                    else:
                        desired[k] = ys[k]
                ordered = sorted(col, key=lambda k: (desired[k], col.index(k)))
                total = sum(self.eff[k][1] for k in ordered) + ROW_GAP * (len(ordered) - 1)
                want = sum(desired[k] + self.eff[k][1] / 2.0 for k in ordered) / len(ordered)
                y = want - total / 2.0
                for k in ordered:
                    ys[k] = y
                    y += self.eff[k][1] + ROW_GAP
        # normalize to start at 0
        miny = min(ys[k] for k in kids)
        for k in kids:
            ys[k] -= miny
        self.local[cid] = {k: (xs[k], ys[k]) for k in kids}

    def layout_root(self, kids):
        # main = structure or has any wired endpoint inside its subtree; alone = everything else
        wired_uid = set()
        for w in self.wires:
            wired_uid.add(w["from"][0])
            wired_uid.add(w["to"][0])
        def has_wire(k):
            if k in wired_uid:
                return True
            for d in self.children.get(k, []):
                if has_wire(d):
                    return True
            return False
        main = [k for k in kids if self.by_id[k]["type"] == "structure" or has_wire(k)]
        alone = [k for k in kids if k not in main]
        for k in kids:
            self.eff[k] = self.calc_eff(k)
        # layout main block at (0,0) with a synthetic container
        self.local["root"] = {}
        main_w = main_h = 0
        if main:
            self.local["__rootmain__"] = {}
            self.arrange("__rootmain__", main, ROW_GAP=20, COL_GAP=48)
            loc = self.local["__rootmain__"]
            for k in main:
                self.local["root"][k] = loc[k]
            main_w = max(loc[k][0] + self.eff[k][0] for k in main)
            main_h = max(loc[k][1] + self.eff[k][1] for k in main)
        # alone grid to the right of main
        grid_x = main_w + (54 if main else 0)
        if alone:
            n = len(alone)
            ncol = 1 if n <= 3 else 2
            nrow = int(math.ceil(n / float(ncol)))
            cell_w = max(self.eff[k][0] for k in alone)
            cell_h = max(self.eff[k][1] for k in alone) + 14
            for idx, k in enumerate(alone):
                c = idx // nrow
                r = idx % nrow
                x = grid_x + c * (cell_w + 26)
                y = r * cell_h
                self.local["root"][k] = (x, y)
        self.root_blocks = {"main": main, "alone": alone}

    # ---------------- finish scene
    def place(self, cid, ox, oy, out):
        for k, (lx, ly) in self.local.get(cid, {}).items():
            it = self.by_id[k]
            x, y = ox + lx, oy + ly
            out.append((k, x, y))
            if it["type"] == "structure":
                pl, pt = self.container_off.get(k, (0, 0))
                self.place(k, x + pl, y + pt, out)

    def finish(self):
        out = []
        # compute main/alone again for sizes (already in local['root'])
        maxx = maxy = 0
        placed = []
        self.place("root", 0, 0, placed)
        for k, x, y in placed:
            it = self.by_id[k]
            it["x"] = round(x)
            it["y"] = round(y)
            maxx = max(maxx, x + self.eff[k][0])
            maxy = max(maxy, y + self.eff[k][1])

        TOP = 46.0
        LEFT = 30.0
        # shift placed items by TOP/LEFT
        for it in self.items:
            it["x"] = round(it["x"] + LEFT)
            it["y"] = round(it["y"] + TOP)
        maxx += LEFT * 2
        maxy += TOP + 56
        W = int(max(1000, math.ceil(maxx)))
        H = int(max(420, math.ceil(maxy)))

        items = [dict(it) for it in self.items]
        # title text
        title_txt = self.title + " · 程序框图（AIXML 解析 → LVBlockStudio）"
        items.insert(0, {"id": "title", "type": "text", "label": title_txt, "x": 26, "y": 12,
                         "size": 13.5, "color": "#1864ab"})
        note = self.note or ("AIXML 源：" + os.path.basename(self.xml_path)
                             + "  · 自动布局：分层 + barycenter 排序 · 共 %d 个节点/端子/常量，%d 条连线"
                             % (len(self.items), len(self.wires)))
        items.append({"id": "note", "type": "text", "label": note, "x": 26, "y": H - 26,
                      "size": 11.5, "color": "#64748b"})
        scene = {"version": "1.0", "title": self.title, "width": W, "height": H,
                 "items": items, "wires": self.wires}
        self.scene = scene
        return scene


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("input")
    ap.add_argument("output")
    ap.add_argument("--title", default=None)
    ap.add_argument("--note", default=None)
    a = ap.parse_args()
    cv = Converter(a.input, a.title, a.note)
    scene = cv.build()
    os.makedirs(os.path.dirname(os.path.abspath(a.output)), exist_ok=True)
    with open(a.output, "w", encoding="utf-8") as f:
        json.dump(scene, f, ensure_ascii=False, indent=1)
    print("wrote", a.output, "items", len(scene["items"]), "wires", len(scene["wires"]),
          "size", scene["width"], "x", scene["height"])
    for w in cv.warnings[:20]:
        print("WARN", w)


if __name__ == "__main__":
    main()
