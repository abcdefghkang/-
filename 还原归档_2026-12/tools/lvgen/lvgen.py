# -*- coding: utf-8 -*-
"""最小 VI 生成器：用 LabVIEW 自带 VI Scripting（COM）从零搭 VI 并实跑验证。

用法（必须用 32 位 Python 连接 32 位 LabVIEW 2018）：
    set LABVIEW_VERSION=2018
    python lvgen.py probe
    python lvgen.py demo  <out.vi>
"""
import os
import sys
import traceback

sys.stdout.reconfigure(encoding='utf-8')
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'tools'))

os.environ.setdefault('LABVIEW_VERSION', '2018')
os.environ.setdefault('LABVIEW_HOME', r'C:\Program Files (x86)\National Instruments\LabVIEW 2018')

import lvscript  # noqa: E402


def probe():
    s = lvscript.Session()
    print('LabVIEW:', lvscript._installation_identity(lvscript.LV))
    print('root   :', lvscript.ROOT)
    print('workers:', lvscript.WORKERS)
    st = s.search_styles('', limit=5)
    print('styles  :', st['total'], 'first:', [x['name'] for x in st['matches']])
    return s


def build_demo(s, path):
    """生成 y = x*k + b（三个输入控件 + 一个指示器），并运行验证。"""
    s.new_vi(path)
    panel = s.prop_get('VI', 'Panel', s.vi(path))
    diagram = s.diagram(path)

    def label(ref, text):
        s.prop_set('Text', 'Text', s.prop_get('Control', 'Label', ref), text)

    ctl = {}
    for j, (name, value) in enumerate([('X', 5.0), ('K', 2.0), ('B', 3.0)]):
        ref = s.new_object(panel, 'Numeric Control (modern)', (30, 40 + j * 70))
        label(ref, name)
        s.prop_set('Control', 'Value', ref, value)
        s.prop_set('Control', 'DefVal', ref, value)
        ctl[name] = s.prop_get('Control', 'Terminal', ref)
    yctl = s.new_object(panel, 'Numeric Indicator (modern)', (30, 250))
    label(yctl, 'Y')
    yt = s.prop_get('Control', 'Terminal', yctl)

    mul = s.new_object(diagram, 'Multiply', (220, 60))
    add = s.new_object(diagram, 'Add', (340, 100))
    t_mul = s._terminals(mul)
    t_add = s._terminals(add)
    print('terminals mul:', list(t_mul), 'add:', list(t_add))

    def wire(src, dst):
        s.method('Terminal', 'Connect Wire', dst, **{'Wire Source': src, 'Auto Route? (F)': True})

    wire(ctl['X'], t_mul['x'])
    wire(ctl['K'], t_mul['y'])
    wire(t_mul['x*y'], t_add['x'])
    wire(ctl['B'], t_add['y'])
    wire(t_add['x+y'], yt)

    s.method('Diagram', 'CleanUp', diagram)
    s.save(path)
    got = s.run(path, {'X': 5.0, 'K': 2.0, 'B': 3.0}, ['Y'])
    print('run X=5,K=2,B=3 ->', got)
    return got


def _controls(s, panel, specs, start_y=40, step=64):
    """按 (name, value, indicator) 列表批量放控件，返回 {name: terminal_ref}。"""
    out = {}
    y = start_y
    for name, value, indicator in specs:
        style = 'Numeric Indicator (modern)' if indicator else 'Numeric Control (modern)'
        ref = s.new_object(panel, style, (30, y))
        s.prop_set('Text', 'Text', s.prop_get('Control', 'Label', ref), name)
        if value is not None:
            s.prop_set('Control', 'Value', ref, value)
            s.prop_set('Control', 'DefVal', ref, value)
        out[name] = s.prop_get('Control', 'Terminal', ref)
        y += step
    return out


def build_gk_gb(s, path):
    """项目内核公式：Gk=(SImax-SImin)/(AImax-AImin)，Gb=SImin-Gk*AImin。"""
    s.new_vi(path)
    panel = s.prop_get('VI', 'Panel', s.vi(path))
    diagram = s.diagram(path)
    t = _controls(s, panel, [('SImax', 100.0, False), ('SImin', 0.0, False),
                             ('AImax', 5.0, False), ('AImin', 0.0, False),
                             ('Gk', None, True), ('Gb', None, True)])

    sub1 = s.new_object(diagram, 'Subtract', (240, 40))
    sub2 = s.new_object(diagram, 'Subtract', (240, 120))
    div = s.new_object(diagram, 'Divide', (380, 60))
    mul = s.new_object(diagram, 'Multiply', (500, 140))
    sub3 = s.new_object(diagram, 'Subtract', (620, 200))

    t1, t2, t3, t4, t5 = (s._terminals(x) for x in (sub1, sub2, div, mul, sub3))

    def wire(src, dst):
        s.method('Terminal', 'Connect Wire', dst, **{'Wire Source': src, 'Auto Route? (F)': True})

    wire(t['SImax'], t1['x'])
    wire(t['SImin'], t1['y'])
    wire(t['AImax'], t2['x'])
    wire(t['AImin'], t2['y'])
    wire(t1['x-y'], t3['x'])
    wire(t2['x-y'], t3['y'])
    wire(t3['x/y'], t['Gk'])
    wire(t3['x/y'], t4['x'])
    wire(t['AImin'], t4['y'])
    wire(t['SImin'], t5['x'])
    wire(t4['x*y'], t5['y'])
    wire(t5['x-y'], t['Gb'])

    s.method('Diagram', 'CleanUp', diagram)
    s.save(path)
    cases = [({'SImax': 100.0, 'SImin': 0.0, 'AImax': 5.0, 'AImin': 0.0}, 20.0, 0.0),
             ({'SImax': 10.0, 'SImin': -10.0, 'AImax': 5.0, 'AImin': 1.0}, 5.0, -15.0)]
    for inputs, gk, gb in cases:
        got = s.run(path, inputs, ['Gk', 'Gb'])
        ok = abs(got['Gk'] - gk) < 1e-9 and abs(got['Gb'] - gb) < 1e-9
        print('run %s -> %s  expect Gk=%s Gb=%s  %s' % (inputs, got, gk, gb, 'OK' if ok else 'MISMATCH'))
        if not ok:
            return got
    return got


BUILDERS = {'demo': build_demo, 'gk_gb': build_gk_gb}


def main():
    cmd = sys.argv[1] if len(sys.argv) > 1 else 'probe'
    s = None
    try:
        s = probe()
        if cmd in BUILDERS:
            path = os.path.abspath(sys.argv[2])
            os.makedirs(os.path.dirname(path), exist_ok=True)
            if os.path.exists(path):
                os.remove(path)
            got = BUILDERS[cmd](s, path)
            print('VI:', path)
            if cmd == 'demo':
                print('OK' if abs(got.get('Y', 0) - 13.0) < 1e-9 else 'MISMATCH')
    except Exception:
        traceback.print_exc()
        return 1
    finally:
        # 释放 Automation 实例，避免下次连接报 0x80040111（ClassFactory 无法供应请求的类）
        if s is not None:
            try:
                s.app.Quit()
            except Exception:
                pass
    return 0


if __name__ == '__main__':
    sys.exit(main())
