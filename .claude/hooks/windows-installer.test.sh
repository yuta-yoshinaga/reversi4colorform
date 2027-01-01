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
assert re.findall(r'^Source: "([^"]+)"', text, re.M) == ['{#AppDir}\\Reversi4colorForm.exe', '{#AppDir}\\DOTNET-LICENSE.txt', '{#AppDir}\\DOTNET-THIRD-PARTY-NOTICES.txt', '..\\LICENSE'], 'the shipped files'

# Released apps update themselves by these names and arguments, so they must never change.
run = [line for line in iss if line.startswith('Filename: "{app}\\Reversi4colorForm.exe";')]
assert run == [
    'Filename: "{app}\\Reversi4colorForm.exe"; Description: "{cm:LaunchProgram,Reversi4colorForm}"; Flags: nowait postinstall skipifsilent; Check: not IsUpdate',
    'Filename: "{app}\\Reversi4colorForm.exe"; Flags: nowait; Check: IsUpdate',
], run
assert "ExpandConstant('{param:UPDATE|0}') = '1'" in text
assert 'function PrepareToInstall(var NeedsRestart: Boolean): String;' in text
updater = (root / 'Reversi4colorForm/Model/ReversiUpdater.cs').read_text()
for literal in ('Reversi4colorForm-Setup-', '/UPDATE=1', 'https://api.github.com/repos/yuta-yoshinaga/reversi4colorform/releases/latest'):
    assert literal in updater, literal
assert '{268DA31E-E2FB-458F-93B4-B18AF000548C}_is1' in (root / 'Reversi4colorForm/UpdateHost.cs').read_text()
# The installer closes programs that hold the app. On a CI machine that can freeze the machine, so only tests turn it off.
assert '#define CloseApps "yes"' in text and 'CloseApplications={#CloseApps}' in iss
for name in ('ci.yml', 'release-tag.yml'):
    workflow = (root / '.github/workflows' / name).read_text()
    for line in workflow.splitlines():
        if '-CloseApps' in line:
            assert '-Version 99.0.0' in line, (name, 'a published installer must close programs', line)
    assert './scripts/build-app.ps1 -Version 99.0.0 -OutDir artifacts/next/app' in workflow, name
    assert './scripts/build-installer.ps1 -Version 99.0.0 -AppDir artifacts/next/app -OutDir artifacts/next/installer -CloseApps no' in workflow, name
    assert '-NextInstaller artifacts/next/installer/Reversi4colorForm-Setup-99.0.0.exe -NextVersion 99.0.0 -NextApp artifacts/next/app' in workflow, name
assert "'/NOCLOSEAPPLICATIONS'" in (root / 'scripts/test-installer.ps1').read_text()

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
for line in installer_test.splitlines():
    if re.search(r'\bInvoke-WebRequest\b', line):
        assert re.search(r'-ConnectionTimeoutSeconds\s+\d+', line), f'missing connection timeout: {line.strip()}'
        assert re.search(r'-OperationTimeoutSeconds\s+\d+', line), f'missing operation timeout: {line.strip()}'

def check_installer_timeout(workflow, name):
    lines = workflow.splitlines()
    jobs = [i for i, line in enumerate(lines) if re.match(r'^  [\w-]+:$', line)]
    for index, start in enumerate(jobs):
        end = jobs[index + 1] if index + 1 < len(jobs) else len(lines)
        job = '\n'.join(lines[start:end])
        steps = re.split(r'^      - ', job, flags=re.M)
        step = next((part for part in steps if part.startswith('name: Test the installer\n')), None)
        if step is not None:
            job_timeout = re.search(r'^    timeout-minutes: (\d+)$', job, re.M)
            step_timeout = re.search(r'^        timeout-minutes: (\d+)$', step, re.M)
            assert job_timeout, f'{name}: installer job has no timeout'
            assert step_timeout, f'{name}: installer step has no timeout'
            assert int(step_timeout.group(1)) < int(job_timeout.group(1)), f'{name}: installer step timeout must be lower than its job timeout'
            return
    raise AssertionError(f'{name}: missing Test the installer step')

check_installer_timeout(ci, 'ci.yml')
check_installer_timeout(release, 'release-tag.yml')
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
