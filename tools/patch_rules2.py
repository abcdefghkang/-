# -*- coding: utf-8 -*-
p = 'tools/build_vi_semantic_index.py'
s = open(p, encoding='utf-8').read()
add = """ (('Formula','Variable','Operator','Parameter','Prameter','表达式','变量','GetValue','Calculate','PressureToHeight','X乘以','GetArrayMaxOrMin'), '公式/表达式引擎：变量解析、参数校验与数值计算'),
 (('排序','Sort','数组','Array','StrArr','索引'), '数组与索引处理：排序、查找、索引计算'),
 (('文件夹','Folder','路径','Path','目录','Directory'), '文件系统：路径获取与目录创建'),
 (('Ping','System Exec','Exec'), '系统命令与网络探测'),
 (('图像','JPEG','BMP','截图','图像'), '图像/截图：前面板或波形图像导出'),
 (('SigName','Unit','信号名称','信号索引','搜索信号'), '信号名称/单位索引与检索'),
 (('丢失帧','422Rec','协议重排','Transfer','提示判断'), '协议帧处理：收发、重排与丢失帧统计'),
 (('Word_LabVIEW','Word'), 'Word 报表生成与写入'),
 (('Father Cluster','Traverse for GObjects','Get Father'), 'UI 控件树遍历与引用获取'),
 (('Action','动作'), 'Action 引擎：配置/数据库/界面动作分发'),
 (('搜索','Search'), '检索与查找工具'),
"""
s = s.replace('RULES = [\n', 'RULES = [\n' + add, 1)
open(p, 'w', encoding='utf-8').write(s)
print('rules added')
