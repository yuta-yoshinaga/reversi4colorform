#!/usr/bin/env bash
# Only Windows can build the installer, so check here what must not change and how the workflows use it.
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
python3 -I - "$ROOT" <<'PY'
import re
import sys
from pathlib import Path

root = Path(sys.argv[1])
raw = (root / 'installer/Reversi4colorForm.iss').read_bytes()
assert raw.isascii(), 'the .iss file must be ASCII'
iss = raw.decode().replace('\r\n', '\n').split('\n')
# Installed copies are found by these values, so a published one must never change.
for line in (
    'AppId={{268DA31E-E2FB-458F-93B4-B18AF000548C}',
    'AppName=Reversi4colorForm',
    'DefaultDirName={autopf}\\Reversi4colorForm',
    'PrivilegesRequired=lowest',
    'ArchitecturesAllowed=x64compatible',
    'MinVersion=10.0.14393',
    'OutputBaseFilename=Reversi4colorForm-Setup-{#AppVersion}',
):
    assert line in iss, line

text = '\n'.join(iss)
assert 'ArchitecturesInstallIn64BitMode' not in text, 'the install mode of a published installer must not change'
assert 'IsDotNetInstalled' not in text, 'the app brings its own .NET'
# Version 1 left this file behind.
assert re.search(r'^\[InstallDelete\]\nType: files; Name: "\{app\}\\Reversi4colorForm\.exe\.config"$', text, re.M), 'the old config must go'
assert re.findall(r'^Source: "([^"]+)"', text, re.M) == ['..\\artifacts\\app\\Reversi4colorForm.exe', '..\\artifacts\\app\\DOTNET-LICENSE.txt', '..\\artifacts\\app\\DOTNET-THIRD-PARTY-NOTICES.txt', '..\\LICENSE'], 'the shipped files'

def ordered(text, *parts):
    at = -1
    for part in parts:
        at = text.find(part, at + 1)
        assert at >= 0, f'missing or out of order: {part}'

ci = (root / '.github/workflows/ci.yml').read_text()
app_job = ci[ci.index('  windows-app:'):]
ordered(app_job, 'name: Windows App', 'build-app.ps1 -Version', 'smoke-app.ps1', '-Screenshot', 'try-forms.ps1', 'build-installer.ps1 -Version', 'test-installer.ps1', 'upload-artifact@')

release = (root / '.github/workflows/release-tag.yml').read_text()
# Users of 1.2.0 have .NET Framework files on the disk, so an update of the real installer is tried.
installer_test = (root / 'scripts/test-installer.ps1').read_text()
assert 'releases/download/1.2.0/Reversi4colorForm-Setup-1.2.0.exe' in installer_test
assert 'b414b6df3ee888ef6a0f781f9e3cb8fd5462c61cae55a7c8f62b0000b3921928' in installer_test.lower(), 'the old installer must be checked before it runs'
assert not re.search(r'shell: powershell\s*$', ci, re.M), 'Windows PowerShell cannot load .NET 10'
ordered(release, 'github-tag-action@', 'dry_run: true', 'build-app.ps1 -Version', 'smoke-app.ps1', 'build-installer.ps1 -Version', 'test-installer.ps1', 'upload-artifact@', 'download-artifact@', 'package-app.sh', 'release-action@')
assert release.count('github-tag-action@') == 1, 'the version must be computed once'
for line in ("tag_prefix: ''", 'artifactErrorsFailBuild: true', 'immutableCreate: true', 'artifacts: artifacts/release/*'):
    assert len(re.findall(rf'^\s*{re.escape(line)}\s*$', release, re.M)) == 1, line
assert release.count('contents: write') == 1, 'only the release job may write'
assert release.index('contents: write') > release.index('test-installer.ps1'), 'the build job must not write'
for name in ('scripts/build-installer.ps1', 'scripts/test-installer.ps1', 'installer/Reversi4colorForm.iss'):
    text = (root / name).read_text()
    assert 'ReversiForm' not in text and 'ReversiWpf' not in text, f'{name}: the name of another app'
# Windows paths ignore the case, but the names of the app and of its data folder differ only in it.
assert 'Y.Y Magic\\Reversi4ColorForm\\' in (root / 'scripts/test-installer.ps1').read_text(), 'the data folder of the app'
assert "if (-not $env:CI)" in (root / 'scripts/test-installer.ps1').read_text(), 'the installer test must refuse to run outside CI'
for name in ('ci.yml', 'release-tag.yml'):
    text = (root / '.github/workflows' / name).read_text()
    assert not re.search(r'^\s*(?:- )?run:.*\$\{\{ *(?:needs|steps)', text, re.M), f'{name}: pass the version through env'
sln = (root / 'Reversi4colorForm.sln').read_text(encoding='utf-8-sig').splitlines()
assert sum(line.startswith('Project(') for line in sln) == sln.count('EndProject') == 1, 'the solution is broken'
assert not (root / 'Setup').exists() and 'Setup' not in (root / 'Reversi4colorForm.sln').read_text(encoding='utf-8-sig'), 'the old setup project is back'
PY
echo 'windows installer: ok'
