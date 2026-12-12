from __future__ import annotations
from dataclasses import dataclass
from .fun_globalthe import fun_globalthe
from .live_io import LiveIO, NO_LIVE_IO
from .lv2g_testresourcethe import lv2g_testresourcethe
from .panels import Panel
from .panels import Tags
from .variants import LVType, LV_DBL, LV_String, LV_TF, Variant
from enum import Enum
from types import SimpleNamespace
import copy

@dataclass(frozen=True)
class ActionDatatheResult:
    ai_out: float
    di_out: bool
    ao_out: float
    do_out: bool
    sysmath_out: float

class ActionDatatheValue(str, Enum):
    AI_IN = 'ai_in'
    DI_IN = 'di_in'
    AO_IN = 'ao_in'
    DO_IN = 'do_in'
    信号类型 = '信号类型'
    软件ID = '软件id'
    AI_OUT = 'ai_out'
    DI_OUT = 'di_out'
    AO_OUT = 'ao_out'
    DO_OUT = 'do_out'
    SYSMATH_OUT = 'sysmath_out'

def _formula_action_datathe_2296(*, k, b, x):
    y = k * x + b
    return {'y': y}

def _formula_action_datathe_5397(*, k, b, x):
    y = k * x + b
    return {'y': y}
_lv_first_call_action_datathe_2053 = True
_lv_state_action_datathe_1581 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
_lv_state_action_datathe_2376 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
_lv_state_action_datathe_2534 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
_lv_state_action_datathe_2690 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
_lv_state_action_datathe_2773 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])

def action_datathe(*, ai_in: float=0.0, di_in: bool=False, ao_in: float=0.0, do_in: bool=False, 信号类型: int=0, 软件id: str='', live_io: LiveIO=NO_LIVE_IO) -> ActionDatatheResult:
    ai_out = 0.0
    di_out = False
    ao_out = 0.0
    do_out = False
    sysmath_out = 0.0
    global _lv_state_action_datathe_1581
    state = _lv_state_action_datathe_1581
    global _lv_state_action_datathe_2376
    state_2 = _lv_state_action_datathe_2376
    global _lv_state_action_datathe_2534
    state_3 = _lv_state_action_datathe_2534
    global _lv_state_action_datathe_2690
    state_4 = _lv_state_action_datathe_2690
    global _lv_state_action_datathe_2773
    state_5 = _lv_state_action_datathe_2773
    case_output_9 = False
    while True:
        global _lv_first_call_action_datathe_2053
        first_call = _lv_first_call_action_datathe_2053
        _lv_first_call_action_datathe_2053 = False
        case_output_6 = 0.0
        case_output_7 = False
        case_output_8 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
        case_output_9 = False
        case_output_10 = 0.0
        case_output_11 = False
        case_output_12 = 0.0
        case_output_13 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
        case_output_14 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
        case_output_15 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
        case_output_16 = SimpleNamespace(序号str=[], 序号i16=[], 软件id=[], 所属设备=[], 信号名称=[], 分组简称=[], 单位=[], 精度=[], aimaxstr=[], aiminstr=[], 传感器maxstr=[], 传感器minstr=[], 信号100str=[], 硬件id=[], 板卡号str=[], 通道号str=[], 通道名称=[], 断点序号=[], 设备端=[], 校准系数kstr=[], 校准系数bstr=[], 参数代号=[], 公式=[], 信号类型=[], aimaxf64=[], aiminf64=[], 传感器maxf64=[], 传感器minf64=[], 传感器=[], 信号100f64=[], 板卡号i32=[], 通道号i32=[], 缓冲索引_i32=[], 校准系数kf64=[], 校准系数bf64=[], gkstr=[], gkf64=[], gbstr=[], gbf64=[], kkstr=[], kkf64=[], bbstr=[], bbf64=[])
        if first_call:
            lv2g_testresourcethe_result = lv2g_testresourcethe(action=0)
            case_output_8 = lv2g_testresourcethe_result.test_resourceai
            case_output_9 = True
            case_output_13 = lv2g_testresourcethe_result.test_resourcedi
            case_output_14 = lv2g_testresourcethe_result.test_resourceao
            case_output_15 = lv2g_testresourcethe_result.test_resourcesysmath
            case_output_16 = lv2g_testresourcethe_result.test_resourcedo
        else:
            case_output = 0.0
            case_output_2 = False
            case_output_3 = 0.0
            case_output_4 = False
            case_output_5 = 0.0
            match 信号类型:
                case 0:
                    ai_in = live_io.read(ActionDatatheValue.AI_IN, ai_in)
                    fun_globalthe_result = fun_globalthe(action=0)
                    index_of_element = next((i for i in range(int(0), len(state.软件id)) if state.软件id[i] == 软件id), -1)
                    indexed_array = state.缓冲索引_i32
                    array_index_0 = index_of_element
                    element_0 = indexed_array[array_index_0] if 0 <= array_index_0 < len(indexed_array) else 0
                    indexed_array_2 = state.校准系数bf64
                    array_index_0_2 = index_of_element
                    element_0_2 = indexed_array_2[array_index_0_2] if 0 <= array_index_0_2 < len(indexed_array_2) else 0.0
                    indexed_array_3 = state.gkf64
                    array_index_0_3 = index_of_element
                    element_0_3 = indexed_array_3[array_index_0_3] if 0 <= array_index_0_3 < len(indexed_array_3) else 0.0
                    formula_result = _formula_action_datathe_2296(k=element_0_2, b=element_0_3, x=ai_in)
                    y = formula_result['y']
                    output_array = copy.copy(fun_globalthe_result.ai_out)
                    if 0 <= element_0 < len(output_array):
                        output_array[element_0] = y
                    fun_globalthe_result_2 = fun_globalthe(ai_in=output_array, action=1)
                case 1:
                    di_in = live_io.read(ActionDatatheValue.DI_IN, di_in)
                    fun_globalthe_result_3 = fun_globalthe(action=0)
                    index_of_element_2 = next((i for i in range(int(0), len(state_2.软件id)) if state_2.软件id[i] == 软件id), -1)
                    indexed_array_4 = state_2.缓冲索引_i32
                    array_index_0_4 = index_of_element_2
                    element_0_4 = indexed_array_4[array_index_0_4] if 0 <= array_index_0_4 < len(indexed_array_4) else 0
                    output_array_2 = copy.copy(fun_globalthe_result_3.di_out)
                    if 0 <= element_0_4 < len(output_array_2):
                        output_array_2[element_0_4] = di_in
                    fun_globalthe_result_4 = fun_globalthe(di_in=output_array_2, action=2)
                case 2:
                    fun_globalthe_result_5 = fun_globalthe(action=0)
                    index_of_element_3 = next((i for i in range(int(0), len(state.软件id)) if state.软件id[i] == 软件id), -1)
                    indexed_array_5 = state.缓冲索引_i32
                    array_index_0_5 = index_of_element_3
                    element_0_5 = indexed_array_5[array_index_0_5] if 0 <= array_index_0_5 < len(indexed_array_5) else 0
                    indexed_array_6 = fun_globalthe_result_5.ai_out
                    array_index_0_6 = element_0_5
                    element_0_6 = indexed_array_6[array_index_0_6] if 0 <= array_index_0_6 < len(indexed_array_6) else 0.0
                    case_output = element_0_6
                case 3:
                    fun_globalthe_result_6 = fun_globalthe(action=0)
                    index_of_element_4 = next((i for i in range(int(0), len(state_2.软件id)) if state_2.软件id[i] == 软件id), -1)
                    indexed_array_7 = state_2.缓冲索引_i32
                    array_index_0_7 = index_of_element_4
                    element_0_7 = indexed_array_7[array_index_0_7] if 0 <= array_index_0_7 < len(indexed_array_7) else 0
                    indexed_array_8 = fun_globalthe_result_6.di_out
                    array_index_0_8 = element_0_7
                    element_0_8 = indexed_array_8[array_index_0_8] if 0 <= array_index_0_8 < len(indexed_array_8) else False
                    case_output_2 = element_0_8
                case 4:
                    ao_in = live_io.read(ActionDatatheValue.AO_IN, ao_in)
                    fun_globalthe_result_7 = fun_globalthe(action=0)
                    index_of_element_5 = next((i for i in range(int(0), len(state_3.软件id)) if state_3.软件id[i] == 软件id), -1)
                    indexed_array_9 = state_3.缓冲索引_i32
                    array_index_0_9 = index_of_element_5
                    element_0_9 = indexed_array_9[array_index_0_9] if 0 <= array_index_0_9 < len(indexed_array_9) else 0
                    output_array_3 = copy.copy(fun_globalthe_result_7.ao_out)
                    if 0 <= element_0_9 < len(output_array_3):
                        output_array_3[element_0_9] = ao_in
                    fun_globalthe_result_8 = fun_globalthe(ao_in=output_array_3, action=5)
                case 5:
                    do_in = live_io.read(ActionDatatheValue.DO_IN, do_in)
                    fun_globalthe_result_9 = fun_globalthe(action=0)
                    index_of_element_6 = next((i for i in range(int(0), len(state_4.软件id)) if state_4.软件id[i] == 软件id), -1)
                    indexed_array_10 = state_4.缓冲索引_i32
                    array_index_0_10 = index_of_element_6
                    element_0_10 = indexed_array_10[array_index_0_10] if 0 <= array_index_0_10 < len(indexed_array_10) else 0
                    output_array_4 = copy.copy(fun_globalthe_result_9.do_out)
                    if 0 <= element_0_10 < len(output_array_4):
                        output_array_4[element_0_10] = do_in
                    fun_globalthe_result_10 = fun_globalthe(do_in=output_array_4, action=6)
                case 6:
                    fun_globalthe_result_11 = fun_globalthe(action=0)
                    indexed_array_11 = state_3.校准系数bf64
                    array_index_0_11 = 0
                    element_0_11 = indexed_array_11[array_index_0_11] if 0 <= array_index_0_11 < len(indexed_array_11) else 0.0
                    index_of_element_7 = next((i for i in range(int(0), len(state_3.软件id)) if state_3.软件id[i] == 软件id), -1)
                    indexed_array_12 = state_3.gkf64
                    array_index_0_12 = 0
                    element_0_12 = indexed_array_12[array_index_0_12] if 0 <= array_index_0_12 < len(indexed_array_12) else 0.0
                    indexed_array_13 = state_3.缓冲索引_i32
                    array_index_0_13 = index_of_element_7
                    element_0_13 = indexed_array_13[array_index_0_13] if 0 <= array_index_0_13 < len(indexed_array_13) else 0
                    indexed_array_14 = fun_globalthe_result_11.ao_out
                    array_index_0_14 = element_0_13
                    element_0_14 = indexed_array_14[array_index_0_14] if 0 <= array_index_0_14 < len(indexed_array_14) else 0.0
                    formula_result_2 = _formula_action_datathe_5397(k=element_0_11, b=element_0_12, x=element_0_14)
                    y_2 = formula_result_2['y']
                    case_output_3 = y_2
                case 7:
                    fun_globalthe_result_12 = fun_globalthe(action=0)
                    index_of_element_8 = next((i for i in range(int(0), len(state_4.软件id)) if state_4.软件id[i] == 软件id), -1)
                    indexed_array_15 = state_4.缓冲索引_i32
                    array_index_0_15 = index_of_element_8
                    element_0_15 = indexed_array_15[array_index_0_15] if 0 <= array_index_0_15 < len(indexed_array_15) else 0
                    indexed_array_16 = fun_globalthe_result_12.do_out
                    array_index_0_16 = element_0_15
                    element_0_16 = indexed_array_16[array_index_0_16] if 0 <= array_index_0_16 < len(indexed_array_16) else False
                    case_output_4 = element_0_16
                case 8:
                    fun_globalthe_result_13 = fun_globalthe(action=0)
                    index_of_element_9 = next((i for i in range(int(0), len(state_5.软件id)) if state_5.软件id[i] == 软件id), -1)
                    indexed_array_17 = state_5.缓冲索引_i32
                    array_index_0_17 = index_of_element_9
                    element_0_17 = indexed_array_17[array_index_0_17] if 0 <= array_index_0_17 < len(indexed_array_17) else 0
                    indexed_array_18 = fun_globalthe_result_13.sysmath_out
                    array_index_0_18 = element_0_17
                    element_0_18 = indexed_array_18[array_index_0_18] if 0 <= array_index_0_18 < len(indexed_array_18) else 0.0
                    case_output_5 = element_0_18
            case_output_6 = case_output
            case_output_7 = case_output_2
            case_output_8 = state
            case_output_10 = case_output_3
            case_output_11 = case_output_4
            case_output_12 = case_output_5
            case_output_13 = state_2
            case_output_14 = state_3
            case_output_15 = state_5
            case_output_16 = state_4
        state_updated = case_output_8
        state_2_updated = case_output_13
        state_3_updated = case_output_14
        state_4_updated = case_output_16
        state_5_updated = case_output_15
        state = state_updated
        state_2 = state_2_updated
        state_3 = state_3_updated
        state_4 = state_4_updated
        state_5 = state_5_updated
        if not case_output_9:
            break
    _lv_state_action_datathe_1581 = state
    _lv_state_action_datathe_2376 = state_2
    _lv_state_action_datathe_2534 = state_3
    _lv_state_action_datathe_2690 = state_4
    _lv_state_action_datathe_2773 = state_5
    ai_out = case_output_6
    live_io.write(ActionDatatheValue.AI_OUT, ai_out)
    di_out = case_output_7
    live_io.write(ActionDatatheValue.DI_OUT, di_out)
    ao_out = case_output_10
    live_io.write(ActionDatatheValue.AO_OUT, ao_out)
    do_out = case_output_11
    live_io.write(ActionDatatheValue.DO_OUT, do_out)
    sysmath_out = case_output_12
    live_io.write(ActionDatatheValue.SYSMATH_OUT, sysmath_out)
    return ActionDatatheResult(ai_out=ai_out, di_out=di_out, ao_out=ao_out, do_out=do_out, sysmath_out=sysmath_out)
action_datathe.window_title = 'Action Data(The).vi'
action_datathe.window_bounds = (70, 318, 861, 704)
action_datathe.vi_name = 'Action Data(The).vi'
action_datathe.is_reentrant = False
action_datathe.reentrancy_type = None
action_datathe.priority = 2
action_datathe.window_behavior = 1
action_datathe.vi_type = 1
action_datathe.help_url = ''
action_datathe.clone_name = None
action_datathe.tags = Tags('Action Data(The).vi', {'NI_IconEditor': Variant('12018005\r\x00\x00\x00\x00\x01\x17\x15Load & Unload.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\n\x00\x003¨\x00d\x01dPTH0\x00\x00\x00\x04\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x04\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0c¸\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x01÷o\x80\x01RD\x80\x00BD\x00\x00CÇ\x00\x00BD\x00\x00BD\x80\x00ço\x80\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x06¼ôÌù°åd\x01\x00\x00\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0c¸\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ?ÿÿü\x7fÿÿþÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x7fÿÿþ?ÿÿü\x00\x00\x00\x06¼ôÌù°åd\x01\x00\x00\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0cº\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿý\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿý\x80\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x80ÿÿÿ\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x80\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x80ÿÿÿ\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x80\x00\x00\x80\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x80\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x80\x00\x00\x80\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿý\x80\x00\x00ÿÿÿ\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00\x00\x00\x80\x00\x00\x80\x80\x00\x00x\x9aÿ\x80\x00\x00ÿÿý\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿÿ\x80\x00\x00ÿÿý\x80\x00\x00x\x9aÿx\x9aÿx\x9aÿx\x9aÿ\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333ÿÿÿÿÿÿÿÿÿ\x80\x00\x00ÿÿÿ\x80\x00\x00ÿÿý\x80\x00\x00x\x9aÿ\x80\x00\x00x\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿ\x00\x00\x80\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333ÿÿÿÿÿÿ\x80\x00\x00ÿÿý\x80\x00\x00x\x9aÿ\x80\x00\x00x\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿ\x80\x00\x00ÿÿý\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333\x00\x00\x80\x00\x00\x80x\x9aÿ\x80\x00\x00x\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿ\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333x\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿ\x00\x00\x80\x00\x00\x80\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333x\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿ\x80\x00\x00ÿÿý\x80\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333x\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿx\x9aÿ\x80\x00\x00\x00\x00\x80\x00\x00\x80ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿ333333333333333333333333333333333333333333333333333333333333333333333333333ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ333ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ?ÿÿü@\x00\x00\x02\x80\x00\x00\x01\x80@\x00\x01\x80à\x00!\x80@\x00q\x80\x10\x00!\x80\n\x00\x81\x80\x06\x05\x01\x90\x0e\x06\x01\x90\x00\x87\x01\x90\x01Ð\x01\x90\x07ø\x01\x90/ð\x01\x91\x7fø\x01\x93ÿü\x01\x9fÿø\x01\x9fÿÿ\x01\x9fÿÿ\x81\x9fÿÿÁ¿ÿÿá\x90\x00\x00\x01ÿÿÿÿ\x80\x00\x00\x01\x88¸à\x01\x8a¤\x90!\x8a¤\x97q\x878\x91!\x85(\x97!\x85$ç1@\x00\x00\x02?ÿÿü\x00\x00\x00\x08ºÏ²¢Í¼²ãd\x01\x00\x00\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0c¸\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ?ÿÿü\x7fÿÿþÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x7fÿÿþ?ÿÿü\x00\x00\x00\x06¼ôÌù°åd\x01\x00\x00\x00\x00\x00\x01w\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x04ºÚÌå\x00\x01\t\x01\x01', LV_String, {})})
action_datathe.panel = Panel(action_datathe, controls={'ai_in': 'AI In', 'di_in': 'DI In', 'ao_in': 'AO In', 'do_in': 'DO In', '信号类型': '信号类型', '软件id': '软件ID'}, indicators={'ai_out': 'AI Out', 'di_out': 'DI Out', 'ao_out': 'AO Out', 'do_out': 'DO Out', 'sysmath_out': 'SysMath Out'}, results={'ai_out': 'ai_out', 'di_out': 'di_out', 'ao_out': 'ao_out', 'do_out': 'do_out', 'sysmath_out': 'sysmath_out'}, types={'ai_in': LV_DBL, 'di_in': LV_TF, 'ao_in': LV_DBL, 'do_in': LV_TF, '信号类型': LVType(22, 'Action Data States.ctl', (106, 22, 9, 2620, 22386, 26996, 25888, 16713, 15882, 15447, 29289, 29797, 8260, 18750, 2364, 21093, 24932, 8257, 18750, 2364, 21093, 24932, 8260, 18750, 2620, 22386, 26996, 25888, 16719, 15882, 15447, 29289, 29797, 8260, 20286, 2364, 21093, 24932, 8257, 20286, 2364, 21093, 24932, 8260, 20286, 3644, 21093, 24932, 8275, 31091, 19809, 29800, 15872), typedef_name='Action Data States.ctl'), '软件id': LV_String, 'ai_out': LV_DBL, 'di_out': LV_TF, 'ao_out': LV_DBL, 'do_out': LV_TF, 'sysmath_out': LV_DBL}, defaults={'ai_out': lambda: 0.0, 'di_out': lambda: False, 'ao_out': lambda: 0.0, 'do_out': lambda: False, 'sysmath_out': lambda: 0.0}, saved={'信号类型': {'strings': ['<Write AI>', '<Write DI>', '<Read AI>', '<Read DI>', '<Write AO>', '<Write DO>', '<Read AO>', '<Read DO>', '<Read SysMath>']}}, classes={'ai_in': 'Digital', 'di_in': 'Boolean', 'ao_in': 'Digital', 'do_in': 'Boolean', '信号类型': 'Enum', '软件id': 'String', 'ai_out': 'Digital', 'di_out': 'Boolean', 'ao_out': 'Digital', 'do_out': 'Boolean', 'sysmath_out': 'Digital'}, layout={'panes': ((('c', 'sysmath_out', 269, 754, 315, 831), ('c', 'ai_in', 89, 636, 135, 701), ('c', 'di_in', 130, 641, 175, 701), ('c', 'do_out', 221, 754, 259, 801), ('c', 'ao_out', 173, 754, 219, 808), ('c', 'di_out', 131, 754, 169, 795), ('c', 'ai_out', 89, 754, 135, 808), ('c', '信号类型', 107, 475, 135, 572), ('c', 'ao_in', 173, 631, 219, 696), ('c', '软件id', 137, 476, 183, 576), ('c', 'do_in', 214, 636, 259, 696)),), 'clusters': {}}, order=['do_in', '软件id', 'ao_in', '信号类型', 'ai_out', 'di_out', 'ao_out', 'do_out', 'di_in', 'ai_in', 'sysmath_out'])