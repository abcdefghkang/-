from __future__ import annotations
from dataclasses import dataclass
from .live_io import LiveIO, NO_LIVE_IO
from .panels import Panel
from .panels import Tags
from .variants import LVType, LV_String, Variant
from enum import Enum
import re

@dataclass(frozen=True)
class ObtainSignalTypeResult:
    signal_id_out: str
    signal_type: int

class ObtainSignalTypeValue(str, Enum):
    SIGNAL_ID_IN = 'signal_id_in'
    SIGNAL_ID_OUT = 'signal_id_out'
    SIGNAL_TYPE = 'signal_type'

class NullCharacterError(ValueError):
    """LabVIEW error -4702."""

def obtain_signal_type(signal_id_in: str, *, live_io: LiveIO=NO_LIVE_IO) -> ObtainSignalTypeResult:
    signal_type = 0
    live_io.write(ObtainSignalTypeValue.SIGNAL_TYPE, signal_type)
    signal_id_out = signal_id_in
    live_io.write(ObtainSignalTypeValue.SIGNAL_ID_OUT, signal_id_out)
    string = None
    raise NotImplementedError("The VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\ngap kind: missing_vi\nVI: Obtain Signal Type.vi\nnode: Action Config Ini.vi\nThe VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\n  Terminals the call wires:\n    - input index=0 type=String\n    - output index=4 type=String\n    - input index=11 type=String")
    string_2 = None
    raise NotImplementedError("The VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\ngap kind: missing_vi\nVI: Obtain Signal Type.vi\nnode: Action Config Ini.vi\nThe VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\n  Terminals the call wires:\n    - input index=0 type=String\n    - output index=4 type=String\n    - input index=11 type=String")
    string_3 = None
    raise NotImplementedError("The VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\ngap kind: missing_vi\nVI: Obtain Signal Type.vi\nnode: Action Config Ini.vi\nThe VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\n  Terminals the call wires:\n    - input index=0 type=String\n    - output index=4 type=String\n    - input index=11 type=String")
    string_4 = None
    raise NotImplementedError("The VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\ngap kind: missing_vi\nVI: Obtain Signal Type.vi\nnode: Action Config Ini.vi\nThe VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\n  Terminals the call wires:\n    - input index=0 type=String\n    - output index=4 type=String\n    - input index=11 type=String")
    string_5 = None
    raise NotImplementedError("The VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\ngap kind: missing_vi\nVI: Obtain Signal Type.vi\nnode: Action Config Ini.vi\nThe VI 'Action Config Ini.vi' (Action Config Ini.vi) was not found at the path its caller records; put it there (a <userlib>/<vilib>/<instrlib> path needs that folder named with --userlib/--vilib/--instrlib) and generate again\n  Terminals the call wires:\n    - input index=0 type=String\n    - output index=4 type=String\n    - input index=11 type=String")
    input_string = signal_id_in
    if '\x00' in input_string or '\x00' in string:
        raise NullCharacterError('Match Regular Expression: the strings contain a null character')
    match = re.compile(string, (re.I if False else 0) | (re.M if False else 0)).search(input_string, max(0, 0))
    if match is None:
        before_match = input_string
        whole_match = ''
        after_match = ''
        offset_past_match = -1
    else:
        before_match = input_string[:match.start()]
        whole_match = match.group(0)
        after_match = input_string[match.end():]
        offset_past_match = match.end()
    if offset_past_match >= 0:
        signal_type_2 = 0
    else:
        input_string_2 = signal_id_in
        if '\x00' in input_string_2 or '\x00' in string_2:
            raise NullCharacterError('Match Regular Expression: the strings contain a null character')
        match_2 = re.compile(string_2, (re.I if False else 0) | (re.M if False else 0)).search(input_string_2, max(0, 0))
        if match_2 is None:
            before_match_2 = input_string_2
            whole_match_2 = ''
            after_match_2 = ''
            offset_past_match_2 = -1
        else:
            before_match_2 = input_string_2[:match_2.start()]
            whole_match_2 = match_2.group(0)
            after_match_2 = input_string_2[match_2.end():]
            offset_past_match_2 = match_2.end()
        if offset_past_match_2 >= 0:
            case_output_4 = 1
        else:
            input_string_3 = signal_id_in
            if '\x00' in input_string_3 or '\x00' in string_3:
                raise NullCharacterError('Match Regular Expression: the strings contain a null character')
            match_3 = re.compile(string_3, (re.I if False else 0) | (re.M if False else 0)).search(input_string_3, max(0, 0))
            if match_3 is None:
                before_match_3 = input_string_3
                whole_match_3 = ''
                after_match_3 = ''
                offset_past_match_3 = -1
            else:
                before_match_3 = input_string_3[:match_3.start()]
                whole_match_3 = match_3.group(0)
                after_match_3 = input_string_3[match_3.end():]
                offset_past_match_3 = match_3.end()
            if offset_past_match_3 >= 0:
                case_output_3 = 2
            else:
                input_string_4 = signal_id_in
                if '\x00' in input_string_4 or '\x00' in string_4:
                    raise NullCharacterError('Match Regular Expression: the strings contain a null character')
                match_4 = re.compile(string_4, (re.I if False else 0) | (re.M if False else 0)).search(input_string_4, max(0, 0))
                if match_4 is None:
                    before_match_4 = input_string_4
                    whole_match_4 = ''
                    after_match_4 = ''
                    offset_past_match_4 = -1
                else:
                    before_match_4 = input_string_4[:match_4.start()]
                    whole_match_4 = match_4.group(0)
                    after_match_4 = input_string_4[match_4.end():]
                    offset_past_match_4 = match_4.end()
                if offset_past_match_4 >= 0:
                    case_output_2 = 3
                else:
                    input_string_5 = signal_id_in
                    if '\x00' in input_string_5 or '\x00' in string_5:
                        raise NullCharacterError('Match Regular Expression: the strings contain a null character')
                    match_5 = re.compile(string_5, (re.I if False else 0) | (re.M if False else 0)).search(input_string_5, max(0, 0))
                    if match_5 is None:
                        before_match_5 = input_string_5
                        whole_match_5 = ''
                        after_match_5 = ''
                        offset_past_match_5 = -1
                    else:
                        before_match_5 = input_string_5[:match_5.start()]
                        whole_match_5 = match_5.group(0)
                        after_match_5 = input_string_5[match_5.end():]
                        offset_past_match_5 = match_5.end()
                    if offset_past_match_5 >= 0:
                        case_output = 4
                    else:
                        case_output = 5
                    case_output_2 = case_output
                case_output_3 = case_output_2
            case_output_4 = case_output_3
        signal_type_2 = case_output_4
    signal_type = signal_type_2
    live_io.write(ObtainSignalTypeValue.SIGNAL_TYPE, signal_type)
    return ObtainSignalTypeResult(signal_id_out=signal_id_out, signal_type=signal_type)
obtain_signal_type.window_title = 'Obtain Signal Type.vi'
obtain_signal_type.window_bounds = (481, 362, 933, 655)
obtain_signal_type.vi_name = 'Obtain Signal Type.vi'
obtain_signal_type.is_reentrant = False
obtain_signal_type.reentrancy_type = None
obtain_signal_type.priority = 2
obtain_signal_type.window_behavior = 1
obtain_signal_type.vi_type = 1
obtain_signal_type.help_url = ''
obtain_signal_type.clone_name = None
obtain_signal_type.tags = Tags('Obtain Signal Type.vi', {'NI_IconEditor': Variant('12008024\r\x00\x00\x00\x00\x01\x17\x15Load & Unload.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\n\x00\x00"\x14\x00d\x01dPTH0\x00\x00\x00\x04\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x03\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0c¸\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x01ð\x00\x00\x01P\x00\x00\x00Où\x80\x00E&@\x00B\'À\x00B&\x00\x00ä9À\x00\x0cp\x00\x00\x00\x00\x00\x00\x00\x00\x06¼ôÌù°åd\x01\x00\x00\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x07ñ\x00\x00\x00\x01\x00\x00\x00\x04\x00\x00\x07Õ\x00(\x00\x00\x07Ï\x00\x00\x07S\x00\x07\x00\x07\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿÿÿÿÀÀÀ\x00\x00\x00\x00\x00\x00/S//S/\x00\x00\x00\x00\x00\x00ÀÀÀÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ/S/\x00\x00\x00\x80\x80\x80ÀÀÀÿÿýÿÿýÀÀÀ\x80\x80\x80\x00\x00\x00/S/ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ/S//S/ÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý/S//S/ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÀÀÀ\x00\x00\x00ÀÀÀÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý¿¿¿\x00\x00\x00\x00\x00\x00??????\x00\x00\x00\x00\x00\x00¿¿¿ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x80\x80\x80ÿÿýÿÿý\x00\x00\x00\x00\x00\x00ÿÿýÿÿý???\x00\x00\x00\x7f\x7f\x7f¿¿¿ÿÿýÿÿý¿¿¿\x7f\x7f\x7f\x00\x00\x00???ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÀÀÀÿÿý\x00\x00\x00ÿÿýÿÿý\x00\x00\x00??????ÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý??????ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿýÿÿý\x00\x00\x00ÿÿýÿÿý¿¿¿\x00\x00\x00¿¿¿ÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý\x00\x00\x00¿¿¿ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÿÿýÿÿýÿÿýÿÿýÿÿý\x00\x00\x00\x7f\x7f\x7fÿÿýÿÿý\x00\x00\x00\x00\x00\x00ÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý\x7f\x7f\x7f???ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÀÀÀÿÿýÿÿýÿÿýÿÿý\x00\x00\x00¿¿¿ÿÿý\x00\x00\x00ÿÿýÿÿý\x00\x00\x00ÿÿýÿÿýÿÿýÿÿýÿÿý¿¿¿\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x80\x80\x80ÿÿýÿÿýÿÿýÿÿý\x00\x00\x00ÿÿýÿÿý\x00\x00\x00üþüÿÿý\x00\x00\x00ÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÀÀÀ\x00\x00\x00ÿÿýÿÿýÿÿýÿÿý\x00\x00\x00ÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý\x00\x00\x00ÿÿýÿÿý\x00\x00\x00ÿÿýÿÿý\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ/S//S/ÿÿýÿÿýÿÿý\x00\x00\x00¿¿¿ÿÿýÿÿýÿÿýÿÿýÿÿý\x00\x00\x00ÿÿýÿÿý\x00\x00\x00ÿÿý¿¿¿\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00/S/\x80\x80\x80ÀÀÀ\x00\x00\x00\x7f\x7f\x7fÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý\x00\x00\x00\x00\x00\x00ÿÿýÿÿý\x7f\x7f\x7f???ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÀÀÀ\x00\x00\x00\x00\x00\x00¿¿¿\x00\x00\x00ÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý???¿¿¿ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ??????ÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿýÿÿý???\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x00\x00\x00???\x7f\x7f\x7f¿¿¿ÿÿýÿÿý¿¿¿\x7f\x7f\x7f???\x00\x00\x00ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ¿¿¿\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00¿¿¿ÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x1fà\x00\x7f?ð\x00\x7f\x7fø\x00\x7fÿÿ\x80\x7fÿÿÀ\x7fÿÿà\x7fÿÿð\x7fÿÿð\x7fÿÿð\x7fÿÿð\x7fÿÿð\x7f\x7fÿð\x7f?ÿð\x7f\x1fÿð\x7f\x01ÿà\x7f\x00ÿÀ\x7f\x00\x7f\x80\x7f\x00\x00\x00\x7f\x00\x00\x00\x7f\x00\x00\x00\x7f\x00\x00\x00\x7f\x00\x00\x00\x7f\x00\x00\x00\x7f\x00\x00\x00\x7f\x00\x00\x00\x7f\x00\x00\x00\x08ºÏ²¢Í¼²ãd\x01\x00\x00\x00\x00\x00\x01\x0f\rLayer.lvclass\x00\x00\x01\x00\x00\x00\x00\x00\x07\x00\x00\x0c¸\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0c\x9e\x00(\x00\x00\x0c\x98\x00\x00\x0c\x00\x00\x00\x00\x00\x00 \x00 \x00\x18\x00\x00\x00\x00\x00ÿÿÿ\x00\x00ÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿ\x00\x00\x00ÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿÌÿÿ\x00\x00\x00ÿÿÿÿÿÿÿÿÿ\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00ÿÿÿÿÿÿ?ÿÿü\x7fÿÿþÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿÿ\x7fÿÿþ?ÿÿü\x00\x00\x00\x06¼ôÌù°åd\x01\x00\x00\x00\x00\x00\x03Sig\x00\x00\x00\x04Type\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x0bSmall Fonts\x00\x01\x0b\x01\x00', LV_String, {})})
obtain_signal_type.panel = Panel(obtain_signal_type, controls={'signal_id_in': 'Signal ID In'}, indicators={'signal_id_out': 'Signal ID Out', 'signal_type': 'Signal Type'}, results={'signal_id_out': 'signal_id_out', 'signal_type': 'signal_type'}, types={'signal_id_in': LV_String, 'signal_id_out': LV_String, 'signal_type': LVType(22, 'Signal Type.ctl', (32, 22, 6, 577, 18690, 17481, 577, 20226, 17487, 1875, 31091, 19809, 29800, 1359, 29800, 25970), typedef_name='Signal Type.ctl')}, defaults={'signal_id_in': lambda: '', 'signal_id_out': lambda: '', 'signal_type': lambda: 4}, saved={'signal_type': {'strings': ['AI', 'DI', 'AO', 'DO', 'SysMath', 'Other']}}, classes={'signal_id_in': 'String', 'signal_id_out': 'String', 'signal_type': 'Enum'}, layout={'panes': ((('c', 'signal_type', 108, 218, 135, 360), ('c', 'signal_id_out', 33, 218, 75, 365), ('c', 'signal_id_in', 33, 21, 75, 168)),), 'clusters': {}})