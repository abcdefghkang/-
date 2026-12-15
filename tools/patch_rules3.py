# -*- coding: utf-8 -*-
p = 'tools/build_vi_semantic_index.py'
s = open(p, encoding='utf-8').read()
add = """ (('StrTo','字符串','Hex','Normal'), '字符串格式转换'),
 (('信号类型',), '信号类型识别'),
 (('延迟前面板','改变标题','颜色','标题更新','背景'), 'UI 外观与刷新控制'),
 (('数值计算','计数器'), '数值计算与帧计数'),
 (('设备类型','设备状态'), '设备类型与状态判定'),
 (('Start up','启动界面'), '启动画面'),
 (('board status','Customized error','错误'), '板卡自检状态与自定义错误文案'),
 (('公式节点',), '公式节点调试样例'),
"""
s = s.replace('RULES = [\n', 'RULES = [\n' + add, 1)
open(p, 'w', encoding='utf-8').write(s)
print('final rules added')
