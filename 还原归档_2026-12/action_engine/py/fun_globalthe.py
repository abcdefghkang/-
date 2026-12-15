from __future__ import annotations
from dataclasses import dataclass
from .live_io import LiveIO, NO_LIVE_IO
from .lv2g_board_resourcethe import lv2g_board_resourcethe
from .lv2g_testresourcethe import lv2g_testresourcethe
from .panels import Panel
from .panels import Tags
from .variants import LVType, LV_String, Variant
from enum import Enum
DBL_TYPE = LVType(64, '[DBL]', (14, 64, 1, -1, -1, 4, 10))
TF_TYPE = LVType(64, '[TF]', (14, 64, 1, -1, -1, 4, 33))

@dataclass(frozen=True)
class FunGlobaltheResult:
    ai_out: list[float]
    di_out: list[bool]
    ao_out: list[float]
    do_out: list[bool]
    sysmath_out: list[float]

class FunGlobaltheValue(str, Enum):
    AI_IN = 'ai_in'
    DI_IN = 'di_in'
    AO_IN = 'ao_in'
    DO_IN = 'do_in'
    ACTION = 'action'
    SYSMATH_IN = 'sysmath_in'
    AI_OUT = 'ai_out'
    DI_OUT = 'di_out'
    AO_OUT = 'ao_out'
    DO_OUT = 'do_out'
    SYSMATH_OUT = 'sysmath_out'
_lv_first_call_fun_globalthe_921 = True
_lv_state_fun_globalthe_186 = []
_lv_state_fun_globalthe_2454 = []
_lv_state_fun_globalthe_285 = []
_lv_state_fun_globalthe_434 = []
_lv_state_fun_globalthe_901 = []

def fun_globalthe(*, ai_in: list[float] | None=None, di_in: list[bool] | None=None, ao_in: list[float] | None=None, do_in: list[bool] | None=None, action: int=0, sysmath_in: list[float] | None=None, live_io: LiveIO=NO_LIVE_IO) -> FunGlobaltheResult:
    if ai_in is None:
        ai_in = []
    if di_in is None:
        di_in = []
    if ao_in is None:
        ao_in = []
    if do_in is None:
        do_in = []
    if sysmath_in is None:
        sysmath_in = []
    ai_out = ai_in
    live_io.write(FunGlobaltheValue.AI_OUT, ai_out)
    di_out = di_in
    live_io.write(FunGlobaltheValue.DI_OUT, di_out)
    do_out = do_in
    live_io.write(FunGlobaltheValue.DO_OUT, do_out)
    sysmath_out = sysmath_in
    live_io.write(FunGlobaltheValue.SYSMATH_OUT, sysmath_out)
    ao_out = ao_in
    live_io.write(FunGlobaltheValue.AO_OUT, ao_out)
    global _lv_state_fun_globalthe_186
    di_out_2 = _lv_state_fun_globalthe_186
    global _lv_state_fun_globalthe_434
    do_out_2 = _lv_state_fun_globalthe_434
    global _lv_state_fun_globalthe_285
    ao_out_2 = _lv_state_fun_globalthe_285
    global _lv_state_fun_globalthe_2454
    ai_out_2 = _lv_state_fun_globalthe_2454
    global _lv_state_fun_globalthe_901
    sysmath_out_2 = _lv_state_fun_globalthe_901
    case_output_10 = False
    while True:
        global _lv_first_call_fun_globalthe_921
        first_call = _lv_first_call_fun_globalthe_921
        _lv_first_call_fun_globalthe_921 = False
        case_output_6 = []
        case_output_7 = []
        case_output_8 = []
        case_output_9 = []
        case_output_10 = False
        if first_call:
            lv2g_testresourcethe_result = lv2g_testresourcethe(action=0)
            lv2g_board_resourcethe_result = lv2g_board_resourcethe()
            lv2g_board_resourcethe_result_2 = lv2g_board_resourcethe()
            lv2g_board_resourcethe_result_3 = lv2g_board_resourcethe()
            lv2g_board_resourcethe_result_4 = lv2g_board_resourcethe()
            size = len(lv2g_testresourcethe_result.test_resourcesysmath.软件id)
            sum_ = sum(lv2g_board_resourcethe_result.板卡资源.do板卡资源[3])
            sum__2 = sum(lv2g_board_resourcethe_result_2.板卡资源.ao板卡资源[3])
            sum__3 = sum(lv2g_board_resourcethe_result_3.板卡资源.di板卡资源[3])
            sum__4 = sum(lv2g_board_resourcethe_result_4.板卡资源.ai板卡资源[3])
            initialized_array = [0.0 for _ in range(size)]
            initialized_array_2 = [False for _ in range(sum_)]
            initialized_array_3 = [0.0 for _ in range(sum__2)]
            initialized_array_4 = [False for _ in range(sum__3)]
            initialized_array_5 = [0.0 for _ in range(sum__4)]
            case_output_6 = initialized_array_4
            case_output_7 = initialized_array_2
            case_output_8 = initialized_array_3
            case_output_9 = initialized_array_5
            case_output_10 = True
            case_output_11 = initialized_array
        else:
            case_output = []
            case_output_2 = []
            case_output_3 = []
            case_output_4 = []
            match action:
                case 1:
                    ai_in = live_io.read(FunGlobaltheValue.AI_IN, ai_in)
                    case_output = ai_in
                    case_output_2 = di_out_2
                    case_output_3 = ao_out_2
                    case_output_4 = do_out_2
                    case_output_5 = sysmath_out_2
                case 2:
                    di_in = live_io.read(FunGlobaltheValue.DI_IN, di_in)
                    case_output = ai_out_2
                    case_output_2 = di_in
                    case_output_3 = ao_out_2
                    case_output_4 = do_out_2
                    case_output_5 = sysmath_out_2
                case 3:
                    sysmath_in = live_io.read(FunGlobaltheValue.SYSMATH_IN, sysmath_in)
                    case_output = ai_out_2
                    case_output_2 = di_out_2
                    case_output_3 = ao_out_2
                    case_output_4 = do_out_2
                    case_output_5 = sysmath_in
                case 4:
                    sysmath_in = live_io.read(FunGlobaltheValue.SYSMATH_IN, sysmath_in)
                    ai_in = live_io.read(FunGlobaltheValue.AI_IN, ai_in)
                    di_in = live_io.read(FunGlobaltheValue.DI_IN, di_in)
                    case_output = ai_in
                    case_output_2 = di_in
                    case_output_3 = ao_out_2
                    case_output_4 = do_out_2
                    case_output_5 = sysmath_in
                case 5:
                    ao_in = live_io.read(FunGlobaltheValue.AO_IN, ao_in)
                    case_output = ai_out_2
                    case_output_2 = di_out_2
                    case_output_3 = ao_in
                    case_output_4 = do_out_2
                    case_output_5 = sysmath_out_2
                case 6:
                    do_in = live_io.read(FunGlobaltheValue.DO_IN, do_in)
                    case_output = ai_out_2
                    case_output_2 = di_out_2
                    case_output_3 = ao_out_2
                    case_output_4 = do_in
                    case_output_5 = sysmath_out_2
                case 7:
                    ao_in = live_io.read(FunGlobaltheValue.AO_IN, ao_in)
                    do_in = live_io.read(FunGlobaltheValue.DO_IN, do_in)
                    case_output = ai_out_2
                    case_output_2 = di_out_2
                    case_output_3 = ao_in
                    case_output_4 = do_in
                    case_output_5 = sysmath_out_2
                case _:
                    case_output = ai_out_2
                    case_output_2 = di_out_2
                    case_output_3 = ao_out_2
                    case_output_4 = do_out_2
                    case_output_5 = sysmath_out_2
            case_output_6 = case_output_2
            case_output_7 = case_output_4
            case_output_8 = case_output_3
            case_output_9 = case_output
            case_output_11 = case_output_5
        di_out_2_updated = case_output_6
        do_out_2_updated = case_output_7
        ao_out_2_updated = case_output_8
        ai_out_2_updated = case_output_9
        sysmath_out_2_updated = case_output_11
        di_out_2 = di_out_2_updated
        do_out_2 = do_out_2_updated
        ao_out_2 = ao_out_2_updated
        ai_out_2 = ai_out_2_updated
        sysmath_out_2 = sysmath_out_2_updated
        if not case_output_10:
            break
    _lv_state_fun_globalthe_186 = di_out_2
    _lv_state_fun_globalthe_434 = do_out_2
    _lv_state_fun_globalthe_285 = ao_out_2
    _lv_state_fun_globalthe_2454 = ai_out_2
    _lv_state_fun_globalthe_901 = sysmath_out_2
    di_out = di_out_2
    live_io.write(FunGlobaltheValue.DI_OUT, di_out)
    do_out = do_out_2
    live_io.write(FunGlobaltheValue.DO_OUT, do_out)
    ao_out = ao_out_2
    live_io.write(FunGlobaltheValue.AO_OUT, ao_out)
    ai_out = ai_out_2
    live_io.write(FunGlobaltheValue.AI_OUT, ai_out)
    sysmath_out = sysmath_out_2
    live_io.write(FunGlobaltheValue.SYSMATH_OUT, sysmath_out)
    return FunGlobaltheResult(ai_out=ai_out, di_out=di_out, ao_out=ao_out, do_out=do_out, sysmath_out=sysmath_out)
fun_globalthe.window_title = 'Fun Global(The).vi'
fun_globalthe.window_bounds = (558, 458, 1285, 835)
fun_globalthe.vi_name = 'Fun Global(The).vi'
fun_globalthe.is_reentrant = False
fun_globalthe.reentrancy_type = None
fun_globalthe.priority = 2
fun_globalthe.window_behavior = 1
fun_globalthe.vi_type = 1
fun_globalthe.help_url = ''
fun_globalthe.clone_name = None
fun_globalthe.tags = Tags('Fun Global(The).vi', {'NI_IconEditor': Variant('12018005\r\x00\x00\x00\x00\x01\x17\x15Load & Unload.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\n\x00\x00&Ú\x00d\x01dPTH0\x00\x00\x00\x04\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x03\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0c¸\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x01ÿÿ\x80\x01ÿÿ\x80\x01ÿÿ\x80\x01ÿÿ\x80\x01ÿÿ\x80\x01ÿÿ\x80\x01ÿÿ\x80\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x06¼ôÌù°åd\x01\x00\x00\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0c¸\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0eÁ\x80`\x10@\x80 \x10Næ \x10Q\x99 \x17Q\x97 \x12Q\x99 \x0cîçð\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x06¼ôÌù°åd\x01\x00\x00\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0c¸\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00Ìÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ?ÿÿü\x7fÿÿþÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x7fÿÿþ?ÿÿü\x00\x00\x00\x06¼ôÌù°åd\x01\x00\x00\x00\x00\x00\x03Glo\x00\x00\x00\x03bal\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0bSmall Fonts\x00\x01\x0b\x01\x00', LV_String, {})})
fun_globalthe.panel = Panel(fun_globalthe, controls={'ai_in': 'AI In', 'di_in': 'DI In', 'ao_in': 'AO In', 'do_in': 'DO In', 'action': 'Action', 'sysmath_in': 'Sysmath In'}, indicators={'ai_out': 'AI Out', 'di_out': 'DI Out', 'ao_out': 'AO Out', 'do_out': 'DO Out', 'sysmath_out': 'SysMath_Out'}, results={'ai_out': 'ai_out', 'di_out': 'di_out', 'ao_out': 'ao_out', 'do_out': 'do_out', 'sysmath_out': 'sysmath_out'}, types={'ai_in': DBL_TYPE, 'di_in': TF_TYPE, 'ao_in': DBL_TYPE, 'do_in': TF_TYPE, 'action': LVType(22, 'enum{<Read Buffer>, <Write AI>, <Write DI>, <Write Sysmath>, <Write AI & DI & Sysmath>, <Write AO>, <Write DO>, <Write AO & DO>}', (122, 22, 8, 3388, 21093, 24932, 8258, 30054, 26213, 29246, 2620, 22386, 26996, 25888, 16713, 15882, 15447, 29289, 29797, 8260, 18750, 3900, 22386, 26996, 25888, 21369, 29549, 24948, 26686, 6460, 22386, 26996, 25888, 16713, 8230, 8260, 18720, 9760, 21369, 29549, 24948, 26686, 2620, 22386, 26996, 25888, 16719, 15882, 15447, 29289, 29797, 8260, 20286, 3900, 22386, 26996, 25888, 16719, 8230, 8260, 20286)), 'sysmath_in': DBL_TYPE, 'ai_out': DBL_TYPE, 'di_out': TF_TYPE, 'ao_out': DBL_TYPE, 'do_out': TF_TYPE, 'sysmath_out': DBL_TYPE}, defaults={'ai_in': lambda: [], 'di_in': lambda: [], 'ao_in': lambda: [], 'do_in': lambda: [], 'sysmath_in': lambda: [], 'ai_out': lambda: [], 'di_out': lambda: [], 'ao_out': lambda: [], 'do_out': lambda: [], 'sysmath_out': lambda: []}, saved={'ai_in': {'index_values': [0]}, 'di_in': {'index_values': [0]}, 'ao_in': {'index_values': [0]}, 'do_in': {'index_values': [0]}, 'action': {'strings': ['<Read Buffer>', '<Write AI>', '<Write DI>', '<Write Sysmath>', '<Write AI & DI & Sysmath>', '<Write AO>', '<Write DO>', '<Write AO & DO>']}, 'sysmath_in': {'index_values': [0]}, 'ai_out': {'index_values': [0]}, 'di_out': {'index_values': [0]}, 'ao_out': {'index_values': [0]}, 'do_out': {'index_values': [31]}, 'sysmath_out': {'index_values': [0]}}, elements={'ai_in': ('Digital', None, {}), 'di_in': ('Boolean', None, {}), 'ao_in': ('Digital', None, {}), 'do_in': ('Boolean', None, {}), 'sysmath_in': ('Digital', None, {}), 'ai_out': ('Digital', None, {}), 'di_out': ('Boolean', None, {}), 'ao_out': ('Digital', None, {}), 'do_out': ('Boolean', None, {}), 'sysmath_out': ('Digital', None, {})}, classes={'ai_in': 'Array', 'di_in': 'Array', 'ao_in': 'Array', 'do_in': 'Array', 'action': 'Enum', 'sysmath_in': 'Array', 'ai_out': 'Array', 'di_out': 'Array', 'ao_out': 'Array', 'do_out': 'Array', 'sysmath_out': 'Array'}, layout={'panes': ((('c', 'action', -33, -79, 13, 96), ('c', 'sysmath_in', 224, 179, 279, 293), ('c', 'sysmath_out', 221, 367, 275, 486), ('c', 'di_in', 37, 179, 95, 288), ('c', 'ai_in', -19, 179, 36, 293), ('c', 'do_in', 156, 179, 214, 288), ('c', 'ao_in', 100, 179, 155, 293), ('c', 'ai_out', -18, 367, 36, 470), ('c', 'ao_out', 101, 367, 155, 470), ('c', 'do_out', 158, 367, 214, 455), ('c', 'di_out', 39, 367, 95, 449)),), 'clusters': {}}, order=['di_out', 'do_out', 'ao_out', 'ai_out', 'ao_in', 'do_in', 'ai_in', 'di_in', 'sysmath_out', 'sysmath_in', 'action'])