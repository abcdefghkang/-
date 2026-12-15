# -*- coding: utf-8 -*-
"""纯 Python TDMS 读写器（无第三方依赖，支持大端/小端、多 Segment、属性、字符串、时间戳）。

用法:
    python tdms_pure.py info  <file.tdms> [--segments] [--json <out.json>]
    python tdms_pure.py dump  <file.tdms> --csv <out.csv>
    python tdms_pure.py write <spec.json> <out.tdms>
    python tdms_pure.py selftest <dir>

实现依据: NI TDMS 格式规范 + npTDMS 的解析顺序（lead-in 28B / 元数据 / 原始数据）。
"""
import csv
import io
import json
import os
import struct
import sys

TOC = {
    'kTocMetaData': (1 << 1),
    'kTocNewObjList': (1 << 2),
    'kTocRawData': (1 << 3),
    'kTocInterleavedData': (1 << 5),
    'kTocBigEndian': (1 << 6),
    'kTocDAQmxRawData': (1 << 7),
}

TYPE_NAME = {
    0: 'void', 1: 'i8', 2: 'i16', 3: 'i32', 4: 'i64', 5: 'u8', 6: 'u16', 7: 'u32',
    8: 'u64', 9: 'f32', 10: 'f64', 11: 'ext', 0x19: 'f32u', 0x1a: 'f64u',
    0x1b: 'extu', 0x20: 'string', 0x21: 'bool', 0x44: 'timestamp',
    0x08000c: 'c64', 0x10000d: 'c128', 0xFFFFFFFF: 'daqmx_raw',
}
TYPE_SIZE = {1: 1, 2: 2, 3: 4, 4: 8, 5: 1, 6: 2, 7: 4, 8: 8, 9: 4, 10: 8,
             0x19: 4, 0x1a: 8, 0x21: 1, 0x44: 16, 0x08000c: 8, 0x10000d: 16}
STRUCT_FMT = {1: 'b', 2: 'h', 3: 'l', 4: 'q', 5: 'B', 6: 'H', 7: 'L', 8: 'Q',
              9: 'f', 10: 'd', 0x19: 'f', 0x1a: 'd', 0x21: 'b'}


def split_path(path):
    """按 TDMS 路径规则拆分：/'组名'/'通道名'，名称内的 ' 用 '' 转义。
    返回组件列表（根对象返回 []）。组名/通道名本身可以包含 '/'。"""
    comps = []
    i, n = 0, len(path)
    if path in ('', '/'):
        return comps
    while i < n:
        if path[i] != '/':
            raise ValueError('bad tdms path: %r' % path)
        i += 1
        if i < n and path[i] == "'":
            i += 1
            buf = []
            while i < n:
                if path[i] == "'":
                    if i + 1 < n and path[i + 1] == "'":
                        buf.append("'")
                        i += 2
                        continue
                    i += 1
                    break
                buf.append(path[i])
                i += 1
            comps.append(''.join(buf))
        else:
            comps.append('')
    return comps


def read_u32(buf, pos, endian):
    return struct.unpack_from(endian + 'L', buf, pos)[0], pos + 4


def read_u64(buf, pos, endian):
    return struct.unpack_from(endian + 'Q', buf, pos)[0], pos + 8


def read_string(buf, pos, endian):
    n, pos = read_u32(buf, pos, endian)
    raw = buf[pos:pos + n]
    pos += n
    for enc in ('utf-8', 'gbk', 'latin-1'):
        try:
            return raw.decode(enc), pos
        except UnicodeDecodeError:
            continue
    return raw.decode('utf-8', 'replace'), pos


def read_value(buf, pos, type_id, endian, type_dim=1):
    """读取单个属性值（含数组属性）。返回 (value, new_pos)"""
    if type_id == 0x20:
        return read_string(buf, pos, endian)
    if type_id == 0x44:
        frac, secs = struct.unpack_from(endian + 'Qq', buf, pos)
        return {'seconds_since_1904': secs, 'fraction': frac}, pos + 16
    if type_id in STRUCT_FMT:
        fmt = endian + STRUCT_FMT[type_id]
        size = TYPE_SIZE[type_id]
        if type_dim > 1:
            vals = struct.unpack_from('%d%s' % (type_dim, STRUCT_FMT[type_id]), buf, pos)
            return list(vals), pos + size * type_dim
        val = struct.unpack_from(fmt, buf, pos)[0]
        return val, pos + size
    raise ValueError('unsupported property type 0x%X' % type_id)


def read_values(buf, pos, obj, endian):
    """读取一段通道原始数据，返回 (values, new_pos)"""
    type_id = obj['type']
    n = obj['num_values']
    if type_id == 0x20:  # string: n 个 u32 偏移 + 连续字符串（偏移[0]=0 隐含）
        if n == 0:
            return [], pos
        arr = list(struct.unpack_from('%d%s' % (n, endian + 'L'), buf, pos))
        pos += 4 * n
        base = pos
        offsets = [0] + arr
        vals = []
        for i in range(n):
            start = base + offsets[i]
            end = base + offsets[i + 1]
            vals.append(buf[start:end].decode('utf-8', 'replace'))
        return vals, base + offsets[-1]
    if type_id == 0x44:
        out = []
        for _ in range(n):
            frac, secs = struct.unpack_from(endian + 'Qq', buf, pos)
            out.append({'seconds_since_1904': secs, 'fraction': frac})
            pos += 16
        return out, pos
    if type_id in STRUCT_FMT:
        fmt = endian + str(n) + STRUCT_FMT[type_id]
        vals = list(struct.unpack_from(fmt, buf, pos))
        return vals, pos + TYPE_SIZE[type_id] * n
    raise ValueError('unsupported data type 0x%X' % type_id)


class TdmsFile(object):
    def __init__(self):
        self.properties = {}          # 根对象属性
        self.objects = {}             # path -> dict(kind, props, type, num_values)
        self.segments = []            # 每个 segment 的统计
        self.endianness = None
        self.version = None

    # ---------- 读取 ----------
    @classmethod
    def read(cls, path, read_data=True, max_values=None):
        with io.open(path, 'rb') as fh:
            buf = fh.read()
        self = cls()
        tdms = self
        pos = 0
        size = len(buf)
        ordered = []          # 当前 segment 的对象路径顺序
        endian = '<'
        while pos + 28 <= size:
            tag = buf[pos:pos + 4]
            if tag not in (b'TDSm', b'TDSh'):
                break
            toc = struct.unpack_from('<l', buf, pos + 4)[0]
            endian = '>' if toc & TOC['kTocBigEndian'] else '<'
            version = struct.unpack_from(endian + 'l', buf, pos + 8)[0]
            next_off, raw_off = struct.unpack_from(endian + 'QQ', buf, pos + 12)
            if tdms.endianness is None:
                tdms.endianness = endian
                tdms.version = version
            lead_end = pos + 28
            data_pos = lead_end + raw_off
            if next_off == 0xFFFFFFFFFFFFFFFF or lead_end + next_off >= size:
                next_pos = size
                incomplete = True
            else:
                next_pos = lead_end + next_off
                incomplete = False

            seg = {'index': len(tdms.segments), 'position': pos, 'toc': toc, 'toc_flags': [
                k for k, v in TOC.items() if toc & v], 'version': version,
                'raw_data_offset': raw_off, 'data_pos': data_pos,
                'data_size': max(0, next_pos - data_pos), 'incomplete': incomplete,
                'num_objects_in_meta': 0, 'objects_with_data': 0,
                'data_objects': [], 'chunks': 0, 'chunk_size': 0, 'remainder': 0}

            # ---- 元数据 ----
            if toc & TOC['kTocMetaData']:
                p = lead_end
                n_obj, p = read_u32(buf, p, endian)
                seg['num_objects_in_meta'] = n_obj
                new_list = bool(toc & TOC['kTocNewObjList'])
                if new_list:
                    ordered = []
                for _ in range(n_obj):
                    path_str, p = read_string(buf, p, endian)
                    header, p = read_u32(buf, p, endian)
                    obj = tdms.objects.get(path_str)
                    if obj is None:
                        comps = split_path(path_str)
                        kind = {0: 'root', 1: 'group', 2: 'channel'}.get(len(comps), 'other')
                        obj = {'path': path_str, 'kind': kind,
                               'group': comps[0] if len(comps) >= 1 else None,
                               'name': comps[-1] if comps else '/',
                               'properties': {}, 'type': None, 'num_values': 0,
                               'has_data': False, 'values': []}
                        tdms.objects[path_str] = obj
                    if path_str not in ordered:
                        ordered.append(path_str)
                    if header == 0xFFFFFFFF:
                        obj['has_data'] = False
                    elif header == 0x00000000:
                        obj['has_data'] = True
                    else:
                        type_id, p = read_u32(buf, p, endian)
                        dim, p = read_u32(buf, p, endian)
                        n_val, p = read_u64(buf, p, endian)
                        obj['type'] = type_id
                        obj['type_dim'] = dim
                        obj['num_values'] = n_val
                        obj['has_data'] = True
                        extra = header - 20
                        if extra > 0:  # DAQmx 扩展信息
                            obj['daqmx_raw'] = buf[p:p + extra]
                            p += extra
                    n_props, p = read_u32(buf, p, endian)
                    props = {}
                    for _ in range(n_props):
                        name, p = read_string(buf, p, endian)
                        ptype, p = read_u32(buf, p, endian)
                        pval, p = read_value(buf, p, ptype, endian)
                        props[name] = pval
                    if props:
                        obj['properties'].update(props)
                        if obj['path'] == '/':
                            tdms.properties.update(props)

            # ---- 原始数据 ----
            data_objs = [tdms.objects[pth] for pth in ordered if tdms.objects[pth]['has_data']]
            seg['objects_with_data'] = len(data_objs)
            seg['data_objects'] = [{'path': o['path'], 'type': TYPE_NAME.get(o['type'], o['type']),
                                    'num_values': o['num_values']} for o in data_objs]
            if read_data and data_objs and seg['data_size'] > 0:
                if toc & TOC['kTocInterleavedData']:
                    widths = [TYPE_SIZE.get(o['type']) for o in data_objs]
                    if all(w is not None for w in widths) and len(set(o['num_values'] for o in data_objs)) == 1:
                        nv = data_objs[0]['num_values']
                        row = sum(widths)
                        n_chunks = seg['data_size'] // row if row else 0
                        seg['chunk_size'] = row
                        seg['chunks'] = n_chunks
                        for ci in range(n_chunks):
                            p = data_pos + ci * row
                            for o, w in zip(data_objs, widths):
                                obj = tdms.objects[o['path']]
                                obj['values'].extend(_unpack_n(buf, p, obj['type'], nv, endian))
                                p += w * nv
                    else:
                        seg['skipped'] = 'interleaved with unsized types'
                else:
                    chunk_size = sum(o['num_values'] * TYPE_SIZE.get(o['type'], 0) for o in data_objs)
                    seg['chunk_size'] = chunk_size
                    if chunk_size > 0:
                        n_chunks = seg['data_size'] // chunk_size
                        remainder = seg['data_size'] % chunk_size
                        seg['chunks'] = n_chunks + (1 if remainder else 0)
                        seg['remainder'] = remainder
                        p = data_pos
                        for ci in range(n_chunks + (1 if remainder else 0)):
                            if ci == n_chunks and remainder:
                                # 截断的尾块：按顺序尽量填
                                rest = remainder
                                for o in data_objs:
                                    obj = tdms.objects[o['path']]
                                    unit = TYPE_SIZE.get(o['type'], 0)
                                    if unit == 0:
                                        break
                                    take = min(obj['num_values'], rest // unit)
                                    vals, p = _read_limited(buf, p, obj, take, endian)
                                    obj['values'].extend(vals)
                                    rest -= take * unit
                                    if rest < unit:
                                        break
                                break
                            for o in data_objs:
                                obj = tdms.objects[o['path']]
                                vals, p = read_values(buf, p, obj, endian)
                                obj['values'].extend(vals)
                            if max_values is not None and len(tdms.objects[ordered[0]]['values']) > max_values:
                                break
            tdms.segments.append(seg)
            if next_pos <= pos:
                break
            pos = next_pos
        return self

    # ---------- 输出 ----------
    def groups(self):
        return [o for o in self.objects.values() if o['kind'] == 'group']

    def channels(self, group_name=None):
        chans = [o for o in self.objects.values() if o['kind'] == 'channel']
        if group_name is not None:
            chans = [c for c in chans if c['group'] == group_name]
        return chans

    def summary(self):
        groups = []
        for g in self.groups():
            chans = self.channels(g['name'])
            groups.append({
                'name': g['name'], 'path': g['path'],
                'properties': g['properties'],
                'n_channels': len(chans),
                'n_channels_with_data': sum(1 for c in chans if c['values']),
                'total_values': sum(len(c['values']) for c in chans),
                'first_channels': [
                    {'name': c['name'], 'type': TYPE_NAME.get(c['type'], c['type']),
                     'num_values': c['num_values'], 'n_read': len(c['values'])}
                    for c in chans[:3]],
            })
        return {
            'file': getattr(self, 'path', None),
            'endianness': self.endianness,
            'version': self.version,
            'root_properties': self.properties,
            'n_segments': len(self.segments),
            'n_objects': len(self.objects),
            'n_groups': len(self.groups()),
            'n_channels': len(self.channels()),
            'segments': self.segments,
            'groups': groups,
        }


def _unpack_n(buf, pos, type_id, n, endian):
    fmt = endian + str(n) + STRUCT_FMT[type_id]
    return list(struct.unpack_from(fmt, buf, pos))


def _read_limited(buf, pos, obj, count, endian):
    """读取 count 个值（可能少于 obj['num_values']）"""
    sub = dict(obj)
    sub['num_values'] = count
    return read_values(buf, pos, sub, endian)


# ---------- 写入 ----------
def write_tdms(path, root_properties, groups):
    """写一个单 Segment 的小端 TDMS 文件。

    groups: [{'name':..., 'properties':{}, 'channels':[{'name':..., 'type':'f64',
              'values':[...], 'properties':{}}]}]
    """
    def enc_string(s):
        b = s.encode('utf-8')
        return struct.pack('<L', len(b)) + b

    def enc_props(props):
        out = struct.pack('<L', len(props))
        for name, (type_id, value) in props.items():
            out += enc_string(name) + struct.pack('<L', type_id)
            if type_id == 0x20:
                out += enc_string(str(value))
            elif type_id == 10:
                out += struct.pack('<d', float(value))
            elif type_id == 9:
                out += struct.pack('<f', float(value))
            elif type_id == 3:
                out += struct.pack('<l', int(value))
            elif type_id == 2:
                out += struct.pack('<h', int(value))
            elif type_id == 5:
                out += struct.pack('<B', int(value))
            else:
                raise ValueError('write: unsupported property type 0x%X' % type_id)
        return out

    meta = b''
    data = b''
    objs = [('/', 'root', root_properties or {}, None, None)]
    for g in groups:
        objs.append(('/' + "'" + g['name'].replace("'", "''") + "'", 'group',
                     g.get('properties') or {}, None, None))
        for c in g['channels']:
            type_id = {'f64': 10, 'f32': 9, 'i32': 3, 'i16': 2, 'u8': 5}[c['type']]
            fmt = {10: 'd', 9: 'f', 3: 'l', 2: 'h', 5: 'B'}[type_id]
            vals = c['values']
            objs.append(('/' + "'" + g['name'].replace("'", "''") + "'" + '/' + "'" +
                          c['name'].replace("'", "''") + "'", 'channel',
                         c.get('properties') or {}, type_id, vals))
    meta += struct.pack('<L', len(objs))
    for (pth, kind, props, type_id, vals) in objs:
        meta += enc_string(pth)
        if type_id is None:
            meta += struct.pack('<L', 0xFFFFFFFF)
            meta += enc_props(props)
        else:
            meta += struct.pack('<L', 20)
            meta += struct.pack('<LLQ', type_id, 1, len(vals))
            meta += enc_props(props)
            fmt = {10: 'd', 9: 'f', 3: 'l', 2: 'h', 5: 'B'}[type_id]
            data += struct.pack('<%d%s' % (len(vals), fmt), *vals)
    raw_off = len(meta)
    leading = b'TDSm' + struct.pack('<l', TOC['kTocMetaData'] | TOC['kTocRawData'] |
                                    TOC['kTocNewObjList'])
    leading += struct.pack('<lQQ', 4713, raw_off + len(data), raw_off)
    with io.open(path, 'wb') as fh:
        fh.write(leading + meta + data)
    return path


def main(argv):
    sys.stdout.reconfigure(encoding='utf-8')
    if len(argv) < 2:
        print(__doc__)
        return 1
    cmd = argv[1]
    if cmd == 'info':
        path = argv[2]
        f = TdmsFile.read(path, read_data='--values' in argv)
        f.path = os.path.basename(path)
        s = f.summary()
        if '--segments' not in argv:
            s.pop('segments')
        json_out = None
        if '--json' in argv:
            json_out = argv[argv.index('--json') + 1]
            with io.open(json_out, 'w', encoding='utf-8') as fh:
                json.dump(s, fh, ensure_ascii=False, indent=1)
        print(json.dumps(s, ensure_ascii=False, indent=1))
        return 0
    if cmd == 'dump':
        path = argv[2]
        out = argv[argv.index('--csv') + 1] if '--csv' in argv else None
        f = TdmsFile.read(path, read_data=True)
        rows = []
        for c in f.channels():
            for i, v in enumerate(c['values']):
                rows.append({'channel': c['path'], 'index': i, 'value': v})
        if out:
            with io.open(out, 'w', encoding='utf-8-sig', newline='') as fh:
                w = csv.DictWriter(fh, fieldnames=['channel', 'index', 'value'])
                w.writeheader()
                w.writerows(rows)
            print('rows=%d -> %s' % (len(rows), out))
        else:
            for r in rows[:50]:
                print(r)
        return 0
    if cmd == 'write':
        spec_path, out_path = argv[2], argv[3]
        with io.open(spec_path, encoding='utf-8-sig') as fh:
            spec = json.load(fh)
        write_tdms(out_path, spec.get('properties', {}), spec['groups'])
        print('written', out_path)
        return 0
    print(__doc__)
    return 1


if __name__ == '__main__':
    sys.exit(main(sys.argv))
