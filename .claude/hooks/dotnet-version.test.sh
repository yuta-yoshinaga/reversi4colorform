#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT

check_versions() {
  python3 -I - "$1" <<'PY'
import pathlib, re, sys
root = pathlib.Path(sys.argv[1])
tests = (root / "Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj").read_text()
wrapper = (root / "scripts/dotnet.sh").read_text()
def require(pattern, source, label):
    match = re.search(pattern, source, re.MULTILINE)
    if not match:
        raise SystemExit(f"FAIL: cannot read {label}")
    return match.group(1).replace(r"\.", ".")
versions = [
    require(r"<TargetFramework>net([0-9]+\.[0-9]+)</TargetFramework>", tests, "test TargetFramework"),
    require(r"image=\$\{REVERSI_DOTNET_IMAGE:-mcr\.microsoft\.com/dotnet/sdk:([0-9]+\.[0-9]+)\}", wrapper, "default SDK image"),
    require(r"grep -Eq '\^([0-9]+\\\.[0-9]+)\\\.'", wrapper, "host SDK check"),
]
if len(set(versions)) != 1:
    raise SystemExit("FAIL: .NET major.minor versions disagree: " + ", ".join(versions))
PY
}

check_versions "$ROOT"
mkdir -p "$TMP/Reversi4colorForm.Tests" "$TMP/scripts"
cp "$ROOT/Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj" "$TMP/Reversi4colorForm.Tests/"
cp "$ROOT/scripts/dotnet.sh" "$TMP/scripts/"
sed -i 's/net10\.0/net9.0/' "$TMP/Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj"
if check_versions "$TMP" >/dev/null 2>&1; then echo 'FAIL: changed test framework was accepted'; exit 1; fi
cp "$ROOT/Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj" "$TMP/Reversi4colorForm.Tests/"
sed -i 's#sdk:10\.0#sdk:9.0#' "$TMP/scripts/dotnet.sh"
if check_versions "$TMP" >/dev/null 2>&1; then echo 'FAIL: changed default image was accepted'; exit 1; fi
cp "$ROOT/scripts/dotnet.sh" "$TMP/scripts/"
python3 -I - "$TMP/scripts/dotnet.sh" <<'PYM'
from pathlib import Path
p = Path(__import__('sys').argv[1])
p.write_text(p.read_text().replace("^10\\.0\\.", "^9\\.0\\."))
PYM
if check_versions "$TMP" >/dev/null 2>&1; then echo 'FAIL: changed host SDK check was accepted'; exit 1; fi
echo 'dotnet versions: ok'
