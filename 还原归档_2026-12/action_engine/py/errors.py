"""The value of a LabVIEW error wire."""

from __future__ import annotations

from dataclasses import dataclass


@dataclass
class LabVIEWError(Exception):
    """A LabVIEW error cluster that holds an error or a warning: ``status`` is
    True when an error occurred, False for a warning; ``code``, ``source`` and
    ``message`` say which. No error at all is ``None``, not a LabVIEWError."""

    code: int = 0
    source: str = ""
    message: str = ""
    status: bool = True

    def __post_init__(self) -> None:
        super().__init__(self.code, self.source, self.message)

    def __str__(self) -> str:
        if self.message:
            return f"Error {self.code}: {self.message} (source: {self.source})"
        if self.source:
            return f"Error {self.code} at {self.source}"
        return f"Error {self.code}"
