from __future__ import annotations
from .panels import Panel
from .variants import LVType

def signal_type():
    """Front panel, not on the connector pane:
  Controls (local variables, set to their saved default):
    signal_type: int = 4
"""
    signal_type = 4
signal_type.window_title = 'Signal Type.vi'
signal_type.window_bounds = (431, 188, 741, 333)
signal_type.vi_name = 'Signal Type.vi'
signal_type.is_reentrant = False
signal_type.reentrancy_type = None
signal_type.priority = 2
signal_type.window_behavior = 1
signal_type.vi_type = 2
signal_type.help_url = ''
signal_type.clone_name = None
signal_type.panel = Panel(signal_type, controls={'signal_type': 'Signal Type'}, types={'signal_type': LVType(22, 'enum{AI, DI, AO, DO, SysMath, Other}', (32, 22, 6, 577, 18690, 17481, 577, 20226, 17487, 1875, 31091, 19809, 29800, 1359, 29800, 25970))}, defaults={'signal_type': lambda: 4}, saved={'signal_type': {'strings': ['AI', 'DI', 'AO', 'DO', 'SysMath', 'Other']}}, classes={'signal_type': 'Enum'}, layout={'panes': ((('c', 'signal_type', 27, 30, 73, 130),),), 'clusters': {}})