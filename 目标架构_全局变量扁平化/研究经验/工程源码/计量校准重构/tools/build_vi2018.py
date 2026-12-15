"""Rebuild the calibration VIs from the AIXML sources (LabVIEW 2018, 32-bit).

The composer only runs reliably with an ASCII build path, so inputs are copied
to a temporary directory and the successful VIs are copied back afterwards.
CalibGlobal.vi is a true LV2 global; it is copied into the build directory as
a dependency because the AIXML dialect cannot create a Global VI.

Environment overrides:
  LABVIEW2018_ROOT  LabVIEW 2018 installation directory
  AIXML2VI          path to aixml2vi.py
  PYLVIEW_PYTHON    Python bundled with the LabVIEW MCP/pylabview install
"""

import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[1]
SOURCE = PROJECT / "aixml"

BUILD_ORDER = [
    "CalibCacheWrite",
    "CalibCacheRead",
    "Calib_Init",
    "Calib_GetSignal",
    "Calib_Fit",
    "Calib_SaveCoeff",
    "Calib_Apply",
    "Test_Calib_E2E",
    "CalibConsole",
]

LV_ROOT = Path(os.environ.get("LABVIEW2018_ROOT", r"C:\Program Files (x86)\National Instruments\LabVIEW 2018"))
COMPOSER = Path(os.environ.get(
    "AIXML2VI",
    r"C:\Users\heiyashi\labview-mcp\bin\scripts\aixml-pylabview\aixml2vi.py",
))
PYTHON = Path(os.environ.get(
    "PYLVIEW_PYTHON",
    r"C:\Users\heiyashi\labview-mcp\bin\pylabview\python.exe",
))


def main() -> int:
    for p, label in ((LV_ROOT, "LabVIEW 2018"), (COMPOSER, "aixml2vi.py"), (PYTHON, "pylabview python")):
        if not p.exists():
            print(f"missing {label}: {p}", file=sys.stderr)
            return 2
    missing = [name for name in BUILD_ORDER if not (SOURCE / (name + ".aixml.xml")).exists()]
    if missing:
        print("missing AIXML sources: " + ", ".join(missing), file=sys.stderr)
        return 2
    if not (PROJECT / "CalibGlobal.vi").exists():
        print("missing dependency CalibGlobal.vi", file=sys.stderr)
        return 2

    env = os.environ.copy()
    env["AIXML2VI_TRY_WIRES"] = "Refnum.DataLog"

    with tempfile.TemporaryDirectory(prefix="calibbuild_") as tmp_name:
        tmp = Path(tmp_name)
        shutil.copyfile(PROJECT / "CalibGlobal.vi", tmp / "CalibGlobal.vi")
        for name in BUILD_ORDER:
            src = tmp / (name + ".aixml.xml")
            out = tmp / (name + ".vi")
            shutil.copyfile(SOURCE / (name + ".aixml.xml"), src)
            print(f"[{name}] composing ...", flush=True)
            proc = subprocess.run(
                [
                    str(PYTHON),
                    str(COMPOSER),
                    "--labview-root",
                    str(LV_ROOT),
                    "--lv-version",
                    "18",
                    str(src),
                    str(out),
                ],
                env=env,
                capture_output=True,
                text=True,
                encoding="utf-8",
                errors="replace",
            )
            if proc.returncode != 0 or not out.exists():
                sys.stdout.write(proc.stdout or "")
                sys.stderr.write(proc.stderr or "")
                print(f"[{name}] FAILED (exit {proc.returncode})", file=sys.stderr)
                return 1
            print(f"[{name}] {out.stat().st_size} bytes", flush=True)

        for name in BUILD_ORDER:
            shutil.copyfile(tmp / (name + ".vi"), PROJECT / (name + ".vi"))
            print(f"[{name}] installed", flush=True)

    print("done", flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
