#!/usr/bin/env bash
# The version of .NET Framework is written in many places, and most of them are not compiled: check that they agree.
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
python3 -I - "$ROOT" <<'PY'
import re, subprocess, sys
from pathlib import Path
root = Path(sys.argv[1])
read = lambda name: (root / name).read_text(encoding='utf-8-sig')
version = '4.8'
moniker = 'net' + version.replace('.', '')
for name, text, count in (
    ('Reversi4colorForm/Reversi4colorForm.csproj', f'<TargetFrameworkVersion>v{version}</TargetFrameworkVersion>', 1),
    ('Reversi4colorForm/App.config', f'sku=".NETFramework,Version=v{version}"', 1),
    ('installer/Reversi4colorForm.iss', f'IsDotNetInstalled({moniker}, 0)', 1),
    ('installer/Reversi4colorForm.iss', f"['.NET Framework', '{version}']", 1),
    ('README.md', f'.NET Framework {version} ', 1),
    ('CLAUDE.md', f'.NET Framework {version}.', 1),
    ('.claude/rules/csharp.md', f'.NET Framework {version} ', 1),
    ('.agents/rules/10-csharp.md', f'.NET Framework {version} ', 1),
):
    assert read(name).count(text) == count, f'{name}: expected {count} of {text}'
old = subprocess.run(['git', '-C', str(root), 'grep', '-nIE', r'4\.6\.1|net461', '--', '.', ':!.claude/hooks/dotnet-framework.test.sh'], capture_output=True, text=True)
assert old.returncode == 1, 'the old version is still named:\n' + old.stdout + old.stderr
# The two packages below support the version now, so nothing holds them back.
renovate = read('renovate.json')
for package in ('Microsoft.NETFramework.ReferenceAssemblies', 'System.Resources.Extensions'):
    assert package not in renovate, f'renovate.json: {package} is held back'
targets = read('Directory.Build.targets')
assert re.search(r'<HintPath>\$\(PkgSystem_Resources_Extensions\)/lib/net462/', targets), 'the folder of the package for .NET Framework'
major = int(re.search(r'"System\.Resources\.Extensions" Version="(\d+)\.', targets).group(1))
assert major >= 11, 'System.Resources.Extensions is old'
PY
echo 'dotnet framework: ok'
