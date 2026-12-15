# -*- coding: utf-8 -*-
p = 'tools/build_vi_semantic_index.py'
s = open(p, encoding='utf-8').read()
start = s.index('def role(')
end = s.index('\ndef main():', start)
new = '''def author_role(desc):
    if not desc: return ''
    d = desc.replace('\\\\n', ' ')
    for pat in (r'(?:测试功能|功能说明|功能)[：:]\\s*([^。；;]{3,90})',
                r'^([A-Z][^.]{8,90}\\.)'):
        m = re.search(pat, d)
        if m:
            return '作者描述：' + m.group(1).strip()
    return ''

def role(name, path, key, sig='', desc='', callees=()):
    ar = author_role(desc)
    if ar: return ar, 'author', 'high'
    n = (name + ' ' + sig).lower()
    for kws, d in RULES:
        for k in kws:
            if k.lower() in n:
                return d, 'name+signature', 'high'
    c = ' '.join(callees).lower()
    for kws, d in RULES:
        for k in kws:
            if k.lower() in c:
                return d + '（由被调 VI 判定）', 'callee', 'medium'
    if 'XControl' in path: return 'XControl 内部成员 VI', 'path', 'medium'
    if '下位机' in path: return 'RT 下位机：实时任务/状态机成员', 'path', 'medium'
    if '协议控制' in path: return '协议控制业务 VI（签名与调用见下）', 'path', 'low'
    if '429通信' in path: return 'ARINC429 相关支持 VI', 'path', 'low'
    if '系统支持' in path or '支持文件' in path: return '通用支持函数（工具/缓冲/索引）', 'path', 'low'
    return '业务/工具 VI（签名/控件/调用见下）', 'fallback', 'low'
'''
s = s[:start] + new + s[end:]
s = s.replace("'role': role(v['name'], v['path'], key, ' '.join(ins + outs)),",
              "'role': role(v['name'], v['path'], key, ' '.join(ins + outs), DESC.get(key, ''), C[key])[0],\n          'role_source': role(v['name'], v['path'], key, ' '.join(ins + outs), DESC.get(key, ''), C[key])[1],\n          'role_confidence': role(v['name'], v['path'], key, ' '.join(ins + outs), DESC.get(key, ''), C[key])[2],")
s = s.replace("lines += ['- **职责**：%s' % r['role'], '']",
              "lines += ['- **职责**：%s（依据：%s，置信度 %s）' % (r['role'], r.get('role_source', ''), r.get('role_confidence', '')), '']")
open(p, 'w', encoding='utf-8').write(s)
print('patched role review')
