# -*- coding: utf-8 -*-
"""最小 TDMS 元数据读取器（自动识别字节序），用于验证结构理解。"""
import struct, sys

TYPES = {1: ('i1', 1), 2: ('i2', 2), 3: ('i4', 4), 4: ('i8', 8), 5: ('u1', 1), 6: ('u2', 2),
         7: ('u4', 4), 8: ('u8', 8), 9: ('f4', 4), 10: ('f8', 8), 0x20: ('str', 0),
         0x21: ('bool', 1), 0x44: ('ts', 16)}

def rval(f, t, n, E):
    if t == 0x20:
        out = []
        for _ in range(n):
            ln = struct.unpack(E + 'I', f.read(4))[0]
            out.append(f.read(ln).decode('utf-8', 'replace'))
        return out
    fmt, sz = TYPES.get(t, ('?', 1))
    if fmt == 'ts':
        f.read(16 * n)
        return ['<ts>'] * n
    if sz == 0:
        return ['?'] * n
    raw = f.read(sz * n)
    return list(struct.unpack(E + '%d%s' % (n, fmt), raw))

def parse(path):
    fh = open(path, 'rb')
    lead = fh.read(28)
    if lead[:4] != b'TDSm':
        print('不是 TDMS:', path); return
    toc = struct.unpack('<I', lead[4:8])[0]
    v_le = struct.unpack('<I', lead[8:12])[0]
    v_be = struct.unpack('>I', lead[8:12])[0]
    ver, nxt, raw_off = (v_le, *struct.unpack('<QQ', lead[12:28])) if v_le < 0x10000 else (v_be, *struct.unpack('>QQ', lead[12:28]))
    print('== %s\n 段1 toc=0x%04X ver=0x%X next=%d rawOff=%d' % (path.split('\\')[-1], toc, ver, nxt, raw_off))
    seg = 1
    while True:
        if not (toc & 2):
            break
        p0 = fh.tell()
        raw4 = fh.read(4)
        n_le = struct.unpack('<I', raw4)[0]
        n_be = struct.unpack('>I', raw4)[0]
        E = '<' if n_le <= 512 else '>'
        nobj = n_le if E == '<' else n_be
        print('   字节序=%s 对象数=%d' % ('LE' if E == '<' else 'BE', nobj))
        for _ in range(nobj):
            pl = struct.unpack(E + 'I', fh.read(4))[0]
            if pl > 4096:
                print('   [异常] 路径长度', pl); return
            opath = fh.read(pl).decode('utf-8', 'replace')
            rdi = struct.unpack(E + 'I', fh.read(4))[0]
            nd = None
            if rdi not in (0xFFFFFFFF, 0x00001269, 0x00001268, 0x69120000):
                dt, dim, nv = struct.unpack(E + 'IIQ', fh.read(20))
                nd = (TYPES.get(dt, ('?', 0))[0], nv)
            nprop = struct.unpack(E + 'I', fh.read(4))[0]
            props = []
            for _ in range(nprop):
                nl = struct.unpack(E + 'I', fh.read(4))[0]
                name = fh.read(nl).decode('utf-8', 'replace')
                t = struct.unpack(E + 'I', fh.read(4))[0]
                n = struct.unpack(E + 'I', fh.read(4))[0]
                v = rval(fh, t, n, E)
                props.append((name, v[0] if n == 1 else v))
            print('   %-44s %s%s' % (opath, ('数据=%s×%d ' % nd) if nd else '',
                                     ('属性=' + str(props)[:240]) if props else ''))
        if nxt == 0:
            break
        seg += 1
        fh.seek(nxt)
        lead = fh.read(28)
        if lead[:4] != b'TDSm':
            break
        toc = struct.unpack('<I', lead[4:8])[0]
        v_le = struct.unpack('<I', lead[8:12])[0]
        nxt = struct.unpack('<Q', lead[12:20])[0] if v_le < 0x10000 else struct.unpack('>Q', lead[12:20])[0]
        print(' 段%d toc=0x%04X next=%d' % (seg, toc, nxt))
    print()
    fh.close()

for p in sys.argv[1:]:
    parse(p)
