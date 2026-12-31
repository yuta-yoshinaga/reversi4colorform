#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT

check_versions() {
  python3 -I - "$1" <<'PY'
import json, pathlib, re, sys
root = pathlib.Path(sys.argv[1])
tests = (root / "Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj").read_text()
wrapper = (root / "scripts/dotnet.sh").read_text()
app = (root / "Reversi4colorForm/Reversi4colorForm.csproj").read_text(encoding="utf-8-sig")
pin = json.loads((root / "global.json").read_text())["sdk"]
def require(pattern, source, label):
    match = re.search(pattern, source, re.MULTILINE)
    if not match:
        raise SystemExit(f"FAIL: cannot read {label}")
    return match.group(1).replace(r"\.", ".")
versions = [
    require(r"<TargetFramework>net([0-9]+\.[0-9]+)</TargetFramework>", tests, "test TargetFramework"),
    require(r"<TargetFramework>net([0-9]+\.[0-9]+)-windows</TargetFramework>", app, "app TargetFramework"),
    require(r"^([0-9]+\.[0-9]+)\.100$", pin["version"], "global.json"),
    require(r"^sdk_version=([0-9]+\.[0-9]+)$", wrapper, "SDK version variable"),
]
if "image=${REVERSI_DOTNET_IMAGE:-mcr.microsoft.com/dotnet/sdk:$sdk_version}" not in wrapper:
    raise SystemExit("FAIL: default SDK image does not use SDK version variable")
if 'grep -Eq "^${sdk_version//./\\\\.}\\\\."' not in wrapper:
    raise SystemExit("FAIL: host SDK check must escape the literal dot and require the major.minor boundary")
# Windows runners have newer SDKs too, and without this the newest one builds the release.
if pin != {"version": pin["version"], "rollForward": "latestFeature"}:
    raise SystemExit("FAIL: global.json must stay in one major.minor")
if len(set(versions)) != 1:
    raise SystemExit("FAIL: .NET major.minor versions disagree: " + ", ".join(versions))
PY
}

check_versions "$ROOT"
mkdir -p "$TMP/Reversi4colorForm.Tests" "$TMP/scripts" "$TMP/Reversi4colorForm"
cp "$ROOT/global.json" "$TMP/"
cp "$ROOT/Reversi4colorForm/Reversi4colorForm.csproj" "$TMP/Reversi4colorForm/"
cp "$ROOT/Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj" "$TMP/Reversi4colorForm.Tests/"
cp "$ROOT/scripts/dotnet.sh" "$TMP/scripts/"
check_versions "$TMP" || { echo 'FAIL: the good copy was refused'; exit 1; }
sed -i 's/net10\.0/net9.0/' "$TMP/Reversi4colorForm/Reversi4colorForm.csproj"
if check_versions "$TMP" >/dev/null 2>&1; then echo 'FAIL: changed app framework was accepted'; exit 1; fi
cp "$ROOT/Reversi4colorForm/Reversi4colorForm.csproj" "$TMP/Reversi4colorForm/"
sed -i 's/latestFeature/latestMajor/' "$TMP/global.json"
if check_versions "$TMP" >/dev/null 2>&1; then echo 'FAIL: a roll to another major was accepted'; exit 1; fi
cp "$ROOT/global.json" "$TMP/"
sed -i 's/net10\.0/net9.0/' "$TMP/Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj"
if check_versions "$TMP" >/dev/null 2>&1; then echo 'FAIL: changed test framework was accepted'; exit 1; fi
cp "$ROOT/Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj" "$TMP/Reversi4colorForm.Tests/"
python3 -I - "$TMP/scripts/dotnet.sh" <<'PYI'
from pathlib import Path
p = Path(__import__('sys').argv[1])
s = p.read_text().replace('mcr.microsoft.com/dotnet/sdk:$sdk_version}', 'mcr.microsoft.com/dotnet/sdk:9.0}')
p.write_text(s)
PYI
if check_versions "$TMP" >/dev/null 2>&1; then echo 'FAIL: changed default image was accepted'; exit 1; fi
cp "$ROOT/scripts/dotnet.sh" "$TMP/scripts/"
python3 -I - "$TMP/scripts/dotnet.sh" <<'PYM'
from pathlib import Path
p = Path(__import__('sys').argv[1])
p.write_text(p.read_text().replace('${sdk_version//./\\\\.}', '${sdk_version//./.}'))
PYM
if check_versions "$TMP" >/dev/null 2>&1; then echo 'FAIL: changed host SDK check was accepted'; exit 1; fi
echo 'dotnet versions: ok'
