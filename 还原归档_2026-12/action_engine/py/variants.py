"""The value of a LabVIEW variant."""

from __future__ import annotations

import importlib
import math
import struct
from dataclasses import dataclass, field
from datetime import UTC
from typing import Any


@dataclass(frozen=True, eq=False)
class LVType:
    """A LabVIEW type: the type-descriptor ``code``, its ``name`` for messages
    and, where it has one, the bytes of its type string. Two types are equal by
    what they record: the type string where there is one, the ``name`` only for a
    type that has none. A refnum also records
    what its code does not: its kind (``refnum_kind``, ``Queue``, ``LVObjCtl``,
    ...), the VI Server class of a generic reference (``server_class``, its class
    name: ``VI``, ``Application``, ``Boolean``; none for a number no
    row names) and the type of what a typed refnum refers to (``strict``).
    An instance of a type definition records the definition's name
    (``typedef_name``) and whether that definition is a strict one
    (``strict_typedef``); every other type has none."""

    code: int
    name: str
    type_string: tuple[int, ...] | None = None
    refnum_kind: str | None = None
    server_class: str | None = None
    strict: LVType | None = None
    typedef_name: str | None = None
    strict_typedef: bool = False

    def _identity(self) -> tuple:
        return (
            self.code,
            self.name if self.type_string is None else None,
            self.type_string,
            self.refnum_kind,
            self.server_class,
            self.strict,
            self.typedef_name,
            self.strict_typedef,
        )

    def __eq__(self, other: object) -> bool:
        if not isinstance(other, LVType):
            return NotImplemented
        return self._identity() == other._identity()

    def __hash__(self) -> int:
        return hash(self._identity())


@dataclass
class Variant:
    """A variant: the data, its type (None for an empty variant), its named
    attributes, each a variant, and its ``name``, the label of the control or
    indicator the data was made from ("" when it came from no labelled data). The
    name is not part of what two variants are equal by."""

    value: Any = None
    type: LVType | None = None
    attributes: dict[str, Variant] = field(default_factory=dict)
    name: str = field(default="", compare=False)

    def __copy__(self) -> Variant:
        return Variant(self.value, self.type, dict(self.attributes), self.name)


LV_I8 = LVType(1, 'I8', (4, 1))
LV_I16 = LVType(2, 'I16', (4, 2))
LV_I32 = LVType(3, 'I32', (4, 3))
LV_I64 = LVType(4, 'I64', (4, 4))
LV_U8 = LVType(5, 'U8', (4, 5))
LV_U16 = LVType(6, 'U16', (4, 6))
LV_U32 = LVType(7, 'U32', (4, 7))
LV_U64 = LVType(8, 'U64', (4, 8))
LV_SGL = LVType(9, 'SGL', (4, 9))
LV_DBL = LVType(10, 'DBL', (4, 10))
LV_EXT = LVType(11, 'EXT', (4, 11))
LV_CSG = LVType(12, 'CSG', (4, 12))
LV_CDB = LVType(13, 'CDB', (4, 13))
LV_CXT = LVType(14, 'CXT', (4, 14))
LV_TF = LVType(33, 'TF', (4, 33))
LV_String = LVType(48, 'String', (8, 48, -1, -1))
LV_Path = LVType(50, 'Path', None)
LV_Error = LVType(80, 'Error', (44, 80, 3, 12, 16417, 1651, 29793, 29813, 29440, 10, 16387, 1123, 28516, 25856, 16, 16432, -1, -1, 1651, 28533, 29283, 25856))


# The reader of a variant's type string (the inverse of the encoder that wrote it).
# The name of each number and enum type, by code.
_NUMBER_NAMES = {1: 'NumInt8', 2: 'NumInt16', 3: 'NumInt32', 4: 'NumInt64', 5: 'NumUInt8', 6: 'NumUInt16', 7: 'NumUInt32', 8: 'NumUInt64', 9: 'NumFloat32', 10: 'NumFloat64', 11: 'NumFloatExt', 12: 'NumComplex64', 13: 'NumComplex128', 14: 'NumComplexExt', 21: 'UnitUInt8', 22: 'UnitUInt16', 23: 'UnitUInt32'}
_ENUM_CODES = [21, 22, 23]
_BOOLEAN_CODE = 33
_STRING_CODE = 48
_ARRAY_CODE = 64
_CLUSTER_CODE = 80
_REFNUM_CODE = 112
_VARIANT_CODE = 83
_CLASS_REFNUM_KIND = 30
_MEASURE_CODE = 84
_TIMESTAMP_FLAVOR = 6
_VARIABLE_SIZE = 65535
_SCALARS = {1: LV_I8, 2: LV_I16, 3: LV_I32, 4: LV_I64, 5: LV_U8, 6: LV_U16, 7: LV_U32, 8: LV_U64, 9: LV_SGL, 10: LV_DBL, 11: LV_EXT, 12: LV_CSG, 13: LV_CDB, 14: LV_CXT, 33: LV_TF, 48: LV_String}


@dataclass(frozen=True)
class TypeInfo:
    """What a type records: its ``kind`` (``number``, ``enum``, ``boolean``,
    ``string``, ``array``, ``cluster``, ``refnum``, ``timestamp``, ``void`` or
    ``other``), the
    ``type`` itself, the name of a number (``NumInt32``), the ``name`` the
    descriptor records, an array's ``dimensions`` (``(variable, size)`` each), its
    ``element`` type, a cluster's member ``fields``, an enum's ``items`` and a
    refnum's ``refnum`` kind code."""

    kind: str
    type: LVType | None
    number: str | None = None
    name: str | None = None
    dimensions: tuple[tuple[bool, int], ...] = ()
    element: LVType | None = None
    fields: tuple[LVType, ...] = ()
    items: tuple[str, ...] = ()
    refnum: int | None = None


def _kind_of(code: int) -> str:
    if code in _ENUM_CODES:
        return "enum"
    if code in _NUMBER_NAMES:
        return "number"
    if code == _BOOLEAN_CODE:
        return "boolean"
    if code == _STRING_CODE:
        return "string"
    if code == _ARRAY_CODE:
        return "array"
    if code == _CLUSTER_CODE:
        return "cluster"
    if code == _REFNUM_CODE:
        return "refnum"
    return "void" if code == 0 else "other"


def _signed(word: int) -> int:
    return word - 0x10000 if word & 0x8000 else word


def _pascal(data: bytes, pos: int) -> tuple[str, int]:
    length = data[pos]
    if pos + 1 + length > len(data):
        raise ValueError("a name runs past the end of its descriptor")
    return data[pos + 1 : pos + 1 + length].decode("latin-1"), pos + 1 + length


def _trailing_name(words: list[int], start: int, end: int) -> str | None:
    """The Pascal name a descriptor appends after its type-specific words
    (``words[start:end]``), or None."""
    data = struct.pack(f">{end - start}H", *words[start:end])
    if not data or data[0] == 0:
        return None
    return _pascal(data, 0)[0]


def _member(words: list[int], pos: int) -> tuple[LVType, int]:
    """The type of the descriptor at word ``pos`` and the word after it."""
    if pos >= len(words):
        raise ValueError("the type string ends inside a descriptor")
    size = words[pos]
    length = size // 2
    if size < 4 or size % 2 or pos + length > len(words):
        raise ValueError(f"a descriptor has a size of {size} bytes it cannot hold")
    own = tuple(_signed(w) for w in words[pos : pos + length])
    code = words[pos + 1] & 0xFF
    scalar = _SCALARS.get(code)
    if scalar is not None and scalar.type_string == own:
        return scalar, pos + length
    info = _read_words(words[pos : pos + length], code)
    return LVType(code, info.name or _label(info), own), pos + length


def _label(info: TypeInfo) -> str:
    if info.kind == "array" and info.element is not None:
        return "[" * len(info.dimensions) + info.element.name + "]" * len(
            info.dimensions
        )
    return {
        "cluster": "cluster",
        "enum": "enum",
        "timestamp": "MeasureData",
    }.get(info.kind, info.kind)


def _read_words(words: list[int], code: int) -> TypeInfo:
    """The ``TypeInfo`` of the descriptor held by ``words`` (its size word first)."""
    kind = _kind_of(code)
    body = 2
    if code == _MEASURE_CODE and len(words) > body and (
        words[body] == _TIMESTAMP_FLAVOR
    ):
        # The subtype word, the inline cluster of four integers (its own size
        # word first, in bytes) and the name.
        if len(words) <= body + 1 or body + 1 + words[body + 1] // 2 > len(words):
            raise ValueError("a time stamp descriptor ends inside its cluster")
        return TypeInfo(
            "timestamp",
            None,
            name=_trailing_name(words, body + 1 + words[body + 1] // 2, len(words)),
        )
    if kind in ("number", "boolean"):
        return TypeInfo(
            kind,
            None,
            number=_NUMBER_NAMES.get(code),
            name=_trailing_name(words, body, len(words)),
        )
    if kind == "string":
        return TypeInfo(
            kind, None, name=_trailing_name(words, body + 2, len(words))
        )
    if kind == "array":
        count = words[body]
        pos = body + 1
        dimensions = []
        for _ in range(count):
            size = (words[pos] << 16) | words[pos + 1]
            pos += 2
            variable = size == (_VARIABLE_SIZE << 16 | _VARIABLE_SIZE)
            if not variable and size >> 24:
                raise ValueError(
                    f"an array dimension has the flags {size >> 24:#x}, which "
                    "this reader does not know"
                )
            dimensions.append((variable, 0 if variable else size))
        element, pos = _member(words, pos)
        return TypeInfo(
            kind,
            None,
            dimensions=tuple(dimensions),
            element=element,
            name=_trailing_name(words, pos, len(words)),
        )
    if kind == "cluster":
        count = words[body]
        pos = body + 1
        fields = []
        for _ in range(count):
            member, pos = _member(words, pos)
            fields.append(member)
        return TypeInfo(
            kind,
            None,
            fields=tuple(fields),
            name=_trailing_name(words, pos, len(words)),
        )
    if kind == "enum":
        count = words[body]
        data = struct.pack(f">{len(words) - body - 1}H", *words[body + 1 :])
        items = []
        pos = 0
        for _ in range(count):
            item, pos = _pascal(data, pos)
            items.append(item)
        pos += pos % 2
        name = _pascal(data, pos)[0] if pos < len(data) and data[pos] else None
        return TypeInfo(kind, None, number=_NUMBER_NAMES.get(code), name=name,
                        items=tuple(items))
    if kind == "refnum":
        return TypeInfo(kind, None, refnum=words[body] if len(words) > body else None)
    return TypeInfo(kind, None)


def read_type(lv_type: LVType | None) -> TypeInfo:
    """What ``lv_type`` records (``TypeInfo``); None is the empty variant's, of
    kind ``void``. A type the type string is needed for (an array, a cluster, an
    enum) and that has none raises ``NotImplementedError`` naming it."""
    if lv_type is None:
        return TypeInfo("void", None)
    kind = _kind_of(lv_type.code)
    if lv_type.type_string is None:
        if kind in ("array", "cluster", "enum"):
            raise NotImplementedError(
                f"the type {lv_type.name!r} (descriptor code {lv_type.code}) "
                "records no type string, so what it holds cannot be read"
            )
        return TypeInfo(
            kind, lv_type, number=_NUMBER_NAMES.get(lv_type.code)
        )
    words = [w & 0xFFFF for w in lv_type.type_string]
    if len(words) < 2 or words[0] != 2 * len(words):
        raise ValueError(
            f"the type string of {lv_type.name!r} has a size of "
            f"{words[0] if words else 0} bytes it cannot hold"
        )
    code = words[1] & 0xFF if len(words) > 1 else lv_type.code
    info = _read_words(words, code)
    return TypeInfo(**{**info.__dict__, "type": lv_type})


def type_default(lv_type: LVType) -> Any:
    """The default of a value of ``lv_type``: what a variant holding the type alone
    stands for (0, False, an empty string or array, a cluster of its members'
    defaults, an empty variant for a Variant; None for the rest)."""
    info = read_type(lv_type)
    if info.kind in ("number", "enum"):
        name = info.number or ""
        if "Float" in name:
            return 0.0
        if "Complex" in name:
            return 0j
        return 0
    if info.kind == "boolean":
        return False
    if info.kind == "string":
        return ""
    if info.kind == "array":
        return []
    if info.kind == "cluster":
        return tuple(type_default(member) for member in info.fields)
    if lv_type.code == _VARIANT_CODE:
        return Variant()
    return None


# The reader of flattened data by a type known when the code runs.
_FLAT_NUMBERS = {'NumComplex128': ('dd', 16), 'NumComplex64': ('ff', 8), 'NumFloat32': ('f', 4), 'NumFloat64': ('d', 8), 'NumInt16': ('h', 2), 'NumInt32': ('i', 4), 'NumInt64': ('q', 8), 'NumInt8': ('b', 1), 'NumUInt16': ('H', 2), 'NumUInt32': ('I', 4), 'NumUInt64': ('Q', 8), 'NumUInt8': ('B', 1)}
_UNIT_PREFIX = 'Unit'
_NUMBER_PREFIX = 'Num'
_EXTENDED_NUMBERS = ("NumFloatExt", "NumComplexExt")


def _read_extended(data, pos):
    head = struct.unpack_from('>H', data, pos)[0]
    fraction = int.from_bytes(data[pos + 2:pos + 16], 'big')
    sign = -1.0 if head & 0x8000 else 1.0
    exponent = head & 0x7FFF
    if exponent == 0x7FFF:
        return (math.nan if fraction else sign * math.inf), pos + 16
    if exponent == 0:
        return sign * 0.0, pos + 16
    try:
        value = math.ldexp(fraction + (1 << 112), exponent - 16383 - 112)
    except OverflowError:
        value = math.inf
    return sign * value, pos + 16


def _read_timestamp(data, pos, order):
    hightime = importlib.import_module("hightime")
    seconds, fraction = struct.unpack_from(order + 'qQ', data, pos)
    yoctoseconds = (10**24 * fraction + 2**63) // 2**64
    try:
        value = (
            hightime.datetime(1904, 1, 1, tzinfo=UTC)
            + hightime.timedelta(seconds=seconds)
            + hightime.timedelta(yoctoseconds=yoctoseconds)
        )
    except OverflowError:
        value = None
    return value, pos + 16


def _unreadable(lv_type: LVType) -> NotImplementedError:
    return NotImplementedError(
        f"flattened data of the type {lv_type.name!r} (descriptor code "
        f"{lv_type.code}) is not read"
    )


def _number_name(info: TypeInfo) -> str:
    name = info.number or ""
    if name.startswith(_UNIT_PREFIX):
        return _NUMBER_PREFIX + name[len(_UNIT_PREFIX):]
    return name


def _fixed_size(lv_type: LVType) -> int | None:
    """The flattened size in bytes of ``lv_type``, or None when it varies."""
    info = read_type(lv_type)
    if info.kind == "boolean":
        return 1
    if info.kind == "timestamp":
        return 16
    if info.kind in ("number", "enum"):
        name = _number_name(info)
        if name == "NumFloatExt":
            return 16
        if name == "NumComplexExt":
            return 32
        return _FLAT_NUMBERS[name][1] if name in _FLAT_NUMBERS else None
    if info.kind == "cluster":
        sizes = [_fixed_size(member) for member in info.fields]
        return None if None in sizes else sum(sizes)
    return None


def _reshape(items: list, sizes: list[int]) -> list:
    """``items`` as nested lists of the given ``sizes``, outermost first."""
    if len(sizes) == 1:
        return items
    stride = 1
    for size in sizes[1:]:
        stride *= size
    return [
        _reshape(items[i * stride:(i + 1) * stride], sizes[1:])
        for i in range(sizes[0])
    ]


def _unflatten_value(
    data: bytes, pos: int, lv_type: LVType, order: str, prefix: bool
) -> tuple[Any, int]:
    """The value of ``lv_type`` flattened in ``data`` at ``pos``, and the position
    after it. ``order`` is the byte-order prefix of a ``struct`` format; a string
    or array that is the whole value carries no size when ``prefix`` is false."""
    info = read_type(lv_type)
    if info.kind in ("number", "enum"):
        name = _number_name(info)
        if name in _EXTENDED_NUMBERS:
            value, pos = _read_extended(data, pos)
            if name == "NumComplexExt":
                imaginary, pos = _read_extended(data, pos)
                value = complex(value, imaginary)
            return value, pos
        if name not in _FLAT_NUMBERS:
            raise _unreadable(lv_type)
        code, width = _FLAT_NUMBERS[name]
        value = struct.unpack_from(order + code, data, pos)
        return (complex(*value) if len(code) == 2 else value[0]), pos + width
    if info.kind == "boolean":
        return struct.unpack_from(order + "?", data, pos)[0], pos + 1
    if info.kind == "timestamp":
        return _read_timestamp(data, pos, order)
    if info.kind == "string":
        if not prefix:
            return data[pos:].decode("latin-1"), len(data)
        count = struct.unpack_from(order + "i", data, pos)[0]
        pos += 4
        if count < 0 or pos + count > len(data):
            raise struct.error("a string runs past the end of the data")
        return data[pos:pos + count].decode("latin-1"), pos + count
    if info.kind == "array":
        dimensions = len(info.dimensions)
        element = info.element
        if prefix or dimensions > 1:
            sizes = list(
                struct.unpack_from(order + "i" * dimensions, data, pos)
            )
            pos += 4 * dimensions
        else:
            width = _fixed_size(element)
            if not width:
                raise NotImplementedError(
                    "flattened data of an array of variable-size elements "
                    f"({getattr(element, 'kind', element)!r}) without sizes is "
                    "not read"
                )
            sizes = [(len(data) - pos) // width]
        count = 1
        for size in sizes:
            count *= size
        items = []
        for _ in range(count):
            item, pos = _unflatten_value(data, pos, element, order, True)
            items.append(item)
        return _reshape(items, sizes), pos
    if info.kind == "cluster":
        values = []
        for member in info.fields:
            value, pos = _unflatten_value(data, pos, member, order, True)
            values.append(value)
        return tuple(values), pos
    if info.kind == "refnum" and info.refnum == _CLASS_REFNUM_KIND:
        # An object of a class is read into the class its data names (the
        # package's ``lv_classes`` module), in the byte order given.
        return importlib.import_module(".lv_classes", __package__).unflatten_class(
            data, pos, None, order
        )
    raise _unreadable(lv_type)


def unflatten_data(
    data: bytes, lv_type: LVType, order: str = ">", prefix: bool = True
) -> Any:
    """The value of ``lv_type`` that ``data`` holds in LabVIEW's flattened form
    (``order`` is ``>``, ``=`` or ``<``)."""
    return _unflatten_value(data, 0, lv_type, order, prefix)[0]


def type_from_string(type_string: Any) -> LVType:
    """The ``LVType`` a type string (a list of 16-bit numbers) describes."""
    words = [w & 0xFFFF for w in type_string]
    if len(words) < 2 or words[0] != 2 * len(words):
        raise ValueError(
            f"the type string has a size of {words[0] if words else 0} bytes "
            f"it cannot hold in {len(words)} words"
        )
    return _member(words, 0)[0]


_NAME_FLAG = 0x4000


def _split_label(type_string: Any) -> tuple[list[int], str]:
    """The type string without the name that ends it, and that name ("" when it
    has none): the name flag cleared in the type code, the Pascal string dropped
    and the size word not counting it."""
    words = [w & 0xFFFF for w in type_string]
    if len(words) < 2 or not words[1] & _NAME_FLAG:
        return words, ""
    label = read_type(type_from_string(type_string)).name or ""
    raw = label.encode("latin-1")
    count = (len(raw) + 2) // 2
    words = words[: len(words) - count]
    words[0] -= 2 * count
    words[1] &= ~_NAME_FLAG
    return words, label


def variant_from_flattened(data: str, type_string: Any) -> Variant:
    """A variant of the type ``type_string`` describes, holding the value the
    flattened string ``data`` has (big-endian, sizes prepended). The name that ends
    the type string is the variant's ``name``, not part of its type."""
    words, label = _split_label(type_string)
    lv_type = type_from_string(words)
    value = unflatten_data(data.encode("latin-1"), lv_type)
    return Variant(value, lv_type, {}, label)


def variant_of_member(value: Any, lv_type: LVType) -> Variant:
    """A variant holding ``value``, a member of a cluster or an element of an array
    of type ``lv_type`` (``read_type``'s ``fields`` and ``element``). The label
    that ends the member's type string is the variant's ``name``, not part of its
    type, as ``variant_from_flattened`` reads it."""
    if lv_type.type_string is None:
        return Variant(value, lv_type)
    words, label = _split_label(lv_type.type_string)
    if not label:
        return Variant(value, lv_type)
    return Variant(value, type_from_string(words), {}, label)


# The writer of flattened data by a variant's type (the inverse of the reader).
def _flatten_timestamp(value, order):
    hightime = importlib.import_module("hightime")
    delta = value - hightime.datetime(1904, 1, 1, tzinfo=UTC)
    seconds = delta.days * 86400 + delta.seconds
    yoctoseconds = (
        delta.microseconds * 10**18 + delta.femtoseconds * 10**9 + delta.yoctoseconds
    )
    fraction = (yoctoseconds * 2**64 + 10**24 // 2) // 10**24
    if fraction == 2**64:
        seconds, fraction = seconds + 1, 0
    return struct.pack(order + 'qQ', seconds, fraction)


def _unwritable(lv_type: LVType) -> NotImplementedError:
    return NotImplementedError(
        f"flattened data of the type {lv_type.name!r} (descriptor code "
        f"{lv_type.code}) is not written"
    )


def cluster_members(value: Any) -> list:
    """The members of the cluster value ``value`` in order: those of a tuple or
    list; an error cluster's value is a LabVIEWError, whose members are its
    status, code and source."""
    if hasattr(value, "status") and hasattr(value, "code"):
        return [value.status, value.code, value.source]
    return list(value)


def _array_sizes(value: Any, dimensions: int) -> list[int]:
    """The size of each of ``dimensions`` nested lists of ``value``, outermost
    first (0 below an empty list)."""
    sizes = []
    for _ in range(dimensions):
        sizes.append(len(value))
        value = value[0] if len(value) else []
    return sizes


def _array_items(value: Any, dimensions: int) -> list:
    """The elements of ``dimensions`` nested lists, row by row."""
    if dimensions == 1:
        return list(value)
    return [item for row in value for item in _array_items(row, dimensions - 1)]


def _flatten_value(value: Any, lv_type: LVType) -> bytes:
    """The bytes of ``value`` of the type ``lv_type`` in LabVIEW's flattened form
    (big-endian, sizes prepended). A variant that holds no value (``None``) is
    the type's default: zero, False, an empty string or array, a cluster of
    defaults."""
    info = read_type(lv_type)
    if value is None and info.kind in ("number", "enum"):
        value = 0
    elif value is None and info.kind == "boolean":
        value = False
    elif value is None and info.kind == "string":
        value = ""
    elif value is None and info.kind == "array":
        value = []
    elif value is None and info.kind == "cluster":
        value = [None] * len(info.fields)
    if info.kind == "timestamp":
        # The default time stamp is 1904-01-01 00:00:00 UTC: zero seconds.
        return bytes(16) if value is None else _flatten_timestamp(value, ">")
    if info.kind in ("number", "enum"):
        name = _number_name(info)
        if name not in _FLAT_NUMBERS:
            raise _unwritable(lv_type)
        code = _FLAT_NUMBERS[name][0]
        if len(code) == 2:
            return struct.pack(">" + code, value.real, value.imag)
        return struct.pack(">" + code, value)
    if info.kind == "boolean":
        return struct.pack(">?", bool(value))
    if info.kind == "string":
        data = value if isinstance(value, bytes) else str(value).encode("latin-1")
        return struct.pack(">i", len(data)) + data
    if info.kind == "array":
        dimensions = len(info.dimensions)
        sizes = _array_sizes(value, dimensions)
        parts = [struct.pack(">" + "i" * dimensions, *sizes)]
        for item in _array_items(value, dimensions):
            parts.append(_flatten_value(item, info.element))
        return b"".join(parts)
    if info.kind == "cluster":
        members = cluster_members(value)
        if len(members) != len(info.fields):
            raise ValueError(
                f"a cluster of {len(info.fields)} members was given "
                f"{len(members)} values"
            )
        return b"".join(
            _flatten_value(item, member)
            for item, member in zip(members, info.fields)
        )
    is_class = info.kind == "refnum" and info.refnum == _CLASS_REFNUM_KIND
    if is_class and value is not None:
        # An object of a class is flattened by its own class (the package's
        # ``lv_classes`` module).
        return importlib.import_module(".lv_classes", __package__).flatten_class(value)
    raise _unwritable(lv_type)


def _labelled(numbers: tuple[int, ...], label: str) -> list[int]:
    """The type string ``numbers`` ending in ``label``: the name flag set in the
    type code, the label after the descriptor as a Pascal string padded to an even
    number of bytes, and the size word counting it."""
    raw = label.encode("latin-1")
    if len(raw) > 0xFF:
        raise ValueError("a label longer than 255 bytes")
    text = bytes([len(raw)]) + raw
    if len(text) % 2:
        text += b"\x00"
    words = [w & 0xFFFF for w in numbers]
    words[0] += len(text)
    words[1] |= _NAME_FLAG
    words += struct.unpack(f">{len(text) // 2}H", text)
    return [w - 0x10000 if w & 0x8000 else w for w in words]


def variant_to_flattened(variant: Variant) -> tuple[list[int], str]:
    """The type string (a list of 16-bit numbers) the variant's type records, ending
    in the variant's name when it has one, and its value flattened, as a ``latin-1``
    string."""
    lv_type = variant.type
    if lv_type is None or lv_type.type_string is None:
        raise NotImplementedError(
            "Variant To Flattened String: the variant holds "
            + ("no type" if lv_type is None else repr(lv_type.name))
            + ", which records no type string"
        )
    data = _flatten_value(variant.value, lv_type)
    if variant.name:
        return _labelled(lv_type.type_string, variant.name), data.decode("latin-1")
    return list(lv_type.type_string), data.decode("latin-1")


# The converter of a value to a LabVIEW type: Variant To Data's conversion of a
# cluster or an array down to its members (NI, Variant To Data: the data comes out
# as the type wired to the type input).
_NUMBER_CODES = tuple(c for c in _NUMBER_NAMES if c not in _ENUM_CODES)
_INCOMPATIBLE = (
    "The data type of the variant is not compatible with the data type wired to "
    "the type input."
)


def _bare_variant(value: Any) -> Variant:
    """A value that is not a variant, made one where its Python type is its
    LabVIEW type (a Boolean, a double or a string); any other has no recorded
    type to make one of."""
    if isinstance(value, bool):
        return Variant(value, LV_TF)
    if isinstance(value, float):
        return Variant(value, LV_DBL)
    if isinstance(value, str):
        return Variant(value, LV_String)
    raise TypeError(_INCOMPATIBLE)


def _number(value: Any, info: TypeInfo) -> Any:
    name = info.number or ""
    if info.kind == "enum" or "Int" in name:
        return round(value)
    return complex(value) if "Complex" in name else float(value)


def convert_to_type(value: Any, lv_type: LVType) -> Any:
    """``value`` as a value of ``lv_type``, as Variant To Data converts a variant
    to the type wired to its ``type`` input. A ``Variant`` holding the value is
    read as its value first, and its type must be one ``lv_type`` takes (a number
    for a number type, the same code for any other); an empty variant takes none.
    A cluster is converted to a tuple of its members, each converted to the field's
    type; an array to a list of its elements converted to the element's type; a
    number as LabVIEW coerces it (an integer type takes it rounded to the nearest
    integer, ties to even); a Variant type takes the value as a ``Variant``.
    Anything that does not fit raises the ``TypeError`` the node maps to error 91.
    """
    if lv_type.code == _VARIANT_CODE:
        return value if isinstance(value, Variant) else _bare_variant(value)
    # A variant of a variant (a Variant member of a cluster read as a variant of its
    # own type, JSONtext's Array of Variants to Cluster round trip) is read through
    # to its data: "a single Variant to Data node resolved the nested wrapping"
    # (https://lavag.org/topic/14464-control-valueset-fails-for-empty-variant-values/).
    while (
        isinstance(value, Variant)
        and value.type is not None
        and value.type.code == _VARIANT_CODE
        and isinstance(value.value, Variant)
    ):
        value = value.value
    if isinstance(value, Variant):
        accepted = (
            _NUMBER_CODES + (lv_type.code,)
            if _kind_of(lv_type.code) in ("number", "enum")
            else (lv_type.code,)
        )
        if value.type is None or value.type.code not in accepted:
            raise TypeError(_INCOMPATIBLE)
        value = value.value
    info = read_type(lv_type) if lv_type.type_string is not None else None
    if info is None or info.kind not in ("cluster", "array", "number", "enum"):
        return value
    if info.kind in ("number", "enum"):
        return _number(value, info)
    if info.kind == "cluster":
        if not isinstance(value, (tuple, list)) or len(value) != len(info.fields):
            raise TypeError(_INCOMPATIBLE)
        return tuple(convert_to_type(m, f) for m, f in zip(value, info.fields))
    if not isinstance(value, (tuple, list)) or info.element is None:
        raise TypeError(_INCOMPATIBLE)
    return _convert_rows(value, info.element, len(info.dimensions))


def _convert_rows(rows: Any, element: LVType, dimensions: int) -> list:
    """The ``dimensions`` nested lists ``rows`` hold, each element converted to
    ``element``."""
    if dimensions == 1:
        return [convert_to_type(item, element) for item in rows]
    if not isinstance(rows, (tuple, list)):
        raise TypeError(_INCOMPATIBLE)
    return [_convert_rows(row, element, dimensions - 1) for row in rows]
