from __future__ import annotations
from .panels import Panel
from .variants import LVType

def action_data_states():
    """Front panel, not on the connector pane:
  Controls (local variables, set to their saved default):
    信号类型: int = 0
"""
action_data_states.window_title = 'Action Data States.vi'
action_data_states.window_bounds = (278, 82, 588, 227)
action_data_states.vi_name = 'Action Data States.vi'
action_data_states.is_reentrant = False
action_data_states.reentrancy_type = None
action_data_states.priority = 2
action_data_states.window_behavior = 1
action_data_states.vi_type = 2
action_data_states.help_url = ''
action_data_states.clone_name = None
action_data_states.panel = Panel(action_data_states, controls={'信号类型': '信号类型'}, types={'信号类型': LVType(22, 'enum{<Write AI>, <Write DI>, <Read AI>, <Read DI>, <Write AO>, <Write DO>, <Read AO>, <Read DO>, <Read SysMath>}', (106, 22, 9, 2620, 22386, 26996, 25888, 16713, 15882, 15447, 29289, 29797, 8260, 18750, 2364, 21093, 24932, 8257, 18750, 2364, 21093, 24932, 8260, 18750, 2620, 22386, 26996, 25888, 16719, 15882, 15447, 29289, 29797, 8260, 20286, 2364, 21093, 24932, 8257, 20286, 2364, 21093, 24932, 8260, 20286, 3644, 21093, 24932, 8275, 31091, 19809, 29800, 15872))}, defaults={'信号类型': lambda: 0}, saved={'信号类型': {'strings': ['<Write AI>', '<Write DI>', '<Read AI>', '<Read DI>', '<Write AO>', '<Write DO>', '<Read AO>', '<Read DO>', '<Read SysMath>']}}, classes={'信号类型': 'Enum'}, layout={'panes': ((('c', '信号类型', 27, 30, 73, 170),),), 'clusters': {}})