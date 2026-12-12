from __future__ import annotations
from .panels import Panel
from .variants import LVType

def action_db_states():
    """Front panel, not on the connector pane:
  Controls (local variables, set to their saved default):
    _action_db_states: int = 0
"""
action_db_states.window_title = 'Action DB States.vi'
action_db_states.window_bounds = (278, 82, 588, 227)
action_db_states.vi_name = 'Action DB States.vi'
action_db_states.is_reentrant = False
action_db_states.reentrancy_type = None
action_db_states.priority = 2
action_db_states.window_behavior = 1
action_db_states.vi_type = 2
action_db_states.help_url = ''
action_db_states.clone_name = None
action_db_states.panel = Panel(action_db_states, controls={'_action_db_states': ' Action DB States'}, types={'_action_db_states': LVType(22, 'enum{<Open>, <Select>, <Update>, <Close>}', (40, 22, 4, 1596, 20336, 25966, 15880, 15443, 25964, 25955, 29758, 2108, 21872, 25697, 29797, 15879, 15427, 27759, 29541, 15872))}, defaults={'_action_db_states': lambda: 0}, saved={'_action_db_states': {'strings': ['<Open>', '<Select>', '<Update>', '<Close>']}}, classes={'_action_db_states': 'Enum'}, layout={'panes': ((('c', '_action_db_states', 27, 30, 86, 150),),), 'clusters': {}})