# Install, update, start and uninstall the app. Only for CI: it changes the Windows of the current user.
param(
  [Parameter(Mandatory)][string]$Installer,
  [Parameter(Mandatory)][string]$Version,
  [Parameter(Mandatory)][string]$LogDir,
  [Parameter(Mandatory)][string]$NextInstaller,
  [Parameter(Mandatory)][string]$NextVersion,
  [Parameter(Mandatory)][string]$NextApp
)
$ErrorActionPreference = 'Stop'
if (-not $env:CI) { throw 'test-installer: run this only in CI' }
$realHttpsProxy = $env:HTTPS_PROXY
# Nothing listens on this port, so no app started here may ask GitHub for a newer release.
$env:HTTPS_PROXY = 'http://127.0.0.1:9'
$root = Split-Path $PSScriptRoot -Parent
$app = Join-Path $env:LOCALAPPDATA 'Programs\Reversi4colorForm'
$data = Join-Path $env:ProgramData 'Y.Y Magic\Reversi4ColorForm\'
$settings = Join-Path $data 'AppSetting.xml'
$shipped = [ordered]@{
  'LICENSE' = "$root\LICENSE"
  'Reversi4colorForm.exe' = "$root\artifacts\app\Reversi4colorForm.exe"
  'DOTNET-LICENSE.txt' = "$root\artifacts\app\DOTNET-LICENSE.txt"
  'DOTNET-THIRD-PARTY-NOTICES.txt' = "$root\artifacts\app\DOTNET-THIRD-PARTY-NOTICES.txt"
}
$shortcuts = @(
  (Join-Path ([Environment]::GetFolderPath('Programs')) 'Reversi4colorForm.lnk'),
  (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Reversi4colorForm.lnk')
)
New-Item -ItemType Directory -Force $LogDir | Out-Null

function Assert($condition, $message) {
  if (-not $condition) { throw "test-installer: FAILED: $message" }
  Write-Host "ok: $message"
}
function Entries {
  @('HKCU:\Software', 'HKLM:\Software', 'HKLM:\Software\WOW6432Node' | ForEach-Object {
    Get-ItemProperty "$_\Microsoft\Windows\CurrentVersion\Uninstall\*" -ErrorAction SilentlyContinue
  } | Where-Object { $_.PSObject.Properties['DisplayName'] -and $_.DisplayName -like '*Reversi4colorForm*' })
}
# A program of the CI machine sometimes holds the new exe. The installer would close it, and then the whole
# machine stops responding. So the installer must not close any program here.
# PowerShell does not wait for a GUI program by itself.
function Run($file, $log, [switch]$MustFail, [switch]$Update) {
  $arguments = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/NOCLOSEAPPLICATIONS', "/LOG=`"$LogDir\$log`"")
  if ($Update) { $arguments += '/UPDATE=1' }
  $process = Start-Process $file -PassThru -ArgumentList $arguments
  if (-not $process.WaitForExit(120000)) { $process.Kill(); throw "test-installer: FAILED: $log did not end in 2 minutes" }
  Assert (($process.ExitCode -ne 0) -eq [bool]$MustFail) "$log exit code is $($process.ExitCode)"
}
function AssertInstalled([string]$ExpectedVersion = $Version, [string]$ExpectedExe = $shipped['Reversi4colorForm.exe']) {
  $names = @(Get-ChildItem $app -Recurse -File -Force | Where-Object { $_.Name -notlike 'unins*' } | ForEach-Object { $_.Name } | Sort-Object)
  Assert (($names -join ',') -eq (@($shipped.Keys | Sort-Object) -join ',')) "the folder of the user holds the shipped files ($($names -join ', '))"
  foreach ($name in $shipped.Keys) {
    $source = if ($name -eq 'Reversi4colorForm.exe') { $ExpectedExe } else { $shipped[$name] }
    Assert ((Get-FileHash "$app\$name").Hash -eq (Get-FileHash $source).Hash) "$name equals the build"
  }
  $entries = @(Entries)
  Assert ($entries.Count -eq 1) "there is one entry in the list of apps ($($entries.Count))"
  Assert ($entries[0].DisplayVersion -eq $ExpectedVersion) "the entry shows $ExpectedVersion"
  Assert ([IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($entries[0].InstallLocation)) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($app))) "the app is registered at $app"
  Assert ($entries[0].PSPath -like '*HKEY_CURRENT_USER*') 'the entry belongs to the user, so no administrator is needed'
  foreach ($shortcut in $shortcuts) {
    Assert (Test-Path $shortcut) "$shortcut exists"
    Assert ((New-Object -ComObject WScript.Shell).CreateShortcut($shortcut).TargetPath -eq "$app\Reversi4colorForm.exe") "$shortcut starts the app"
  }
}

Assert (-not (Test-Path $app)) 'nothing is installed yet'
$fileVersion = (Get-Item $Installer).VersionInfo.FileVersion.Trim()
Assert ($fileVersion -in $Version, "$Version.0") "the installer has version $Version ($fileVersion)"
$exeVersion = (Get-Item $shipped['Reversi4colorForm.exe']).VersionInfo.FileVersion.Trim()
Assert ($exeVersion -eq "$Version.0") "Reversi4colorForm.exe has version $Version ($exeVersion)"

# Update a real 1.2.0 installation, including its settings, to the self-contained app.
$legacyInstaller = Join-Path (Split-Path $LogDir -Parent) 'Reversi4colorForm-Setup-1.2.0.exe'
$legacyUrl = 'https://github.com/yuta-yoshinaga/reversi4colorform/releases/download/1.2.0/Reversi4colorForm-Setup-1.2.0.exe'
Write-Host 'test-installer: downloading 1.2.0'
$env:HTTPS_PROXY = $realHttpsProxy
# The default has no time limit.
for ($attempt = 1; $attempt -le 3; $attempt++) {
  try {
    Invoke-WebRequest $legacyUrl -OutFile $legacyInstaller -ConnectionTimeoutSeconds 30 -OperationTimeoutSeconds 60
    break
  } catch {
    Write-Host "test-installer: download attempt $attempt failed: $($_.Exception.Message)"
    if ($attempt -eq 3) { throw }
    Start-Sleep -Seconds 5
  }
}
Assert ((Get-FileHash $legacyInstaller -Algorithm SHA256).Hash.ToLowerInvariant() -eq 'b414b6df3ee888ef6a0f781f9e3cb8fd5462c61cae55a7c8f62b0000b3921928') 'the 1.2.0 installer matches its SHA-256'
$env:HTTPS_PROXY = 'http://127.0.0.1:9'
Run $legacyInstaller 'install-1.2.0.log'
& "$PSScriptRoot/smoke-app.ps1" "$app\Reversi4colorForm.exe"
Assert (Test-Path $settings) 'the old app wrote AppSetting.xml'
$originalSettings = [IO.File]::ReadAllBytes($settings)
try {
  [xml]$settingsXml = [IO.File]::ReadAllText($settings)
  $strength = $settingsXml.SelectSingleNode("//*[local-name()='mType']")
  Assert ($null -ne $strength) 'AppSetting.xml has the strength element'
  $strength.InnerText = '2'
  [IO.File]::WriteAllText($settings, $settingsXml.OuterXml, [Text.UTF8Encoding]::new($false))
  Run $Installer 'upgrade.log'
  AssertInstalled
  $game = Start-Process "$app\Reversi4colorForm.exe" -PassThru
  try {
    foreach ($i in 1..60) {
      $game.Refresh()
      if ($game.HasExited -or $game.MainWindowHandle -ne 0) { break }
      Start-Sleep -Milliseconds 500
    }
    $strong = -join @([char]0x5F37, [char]0x3044)
    $wins = [char]0x52DD
    $draws = [char]0x5206
    $losses = [char]0x6557
    $title = "Reversi4Color - $strong 0$wins 0$draws 0$losses"
    Assert (-not $game.HasExited -and $game.MainWindowHandle -ne 0) 'the upgraded app opens'
    Assert ($game.MainWindowTitle -eq $title) "the old strength appears in the window title ($($game.MainWindowTitle))"
    [void]$game.CloseMainWindow()
    Assert ($game.WaitForExit(10000)) 'the upgraded app closes'
  } finally {
    if (-not $game.HasExited) { $game.Kill() }
  }
  [xml]$retainedSettings = [IO.File]::ReadAllText($settings)
  Assert ($retainedSettings.SelectSingleNode("//*[local-name()='mType']").InnerText -eq '2') 'the strength stays in AppSetting.xml'
} finally {
  [IO.File]::WriteAllBytes($settings, $originalSettings)
}

# The plain install is now a repeated install after the real upgrade.
Run $Installer 'install.log'
AssertInstalled

# A repeated update must replace a changed shipped file.
[IO.File]::WriteAllText("$app\DOTNET-LICENSE.txt", 'old')
Run $Installer 'update.log'
AssertInstalled
& "$PSScriptRoot/smoke-app.ps1" "$app\Reversi4colorForm.exe"

# The app uses its normal requests and windows to download and apply the next installer.
$nextInstallerPath = (Resolve-Path $NextInstaller).Path
$nextAppPath = (Resolve-Path $NextApp).Path
$nextVersionFound = (Get-Item $nextAppPath).VersionInfo.FileVersion.Trim()
Assert ($nextVersionFound -eq "$NextVersion.0") "the next app has version $NextVersion ($nextVersionFound)"
$exePath = (Resolve-Path "$app\Reversi4colorForm.exe").Path
$env:HTTPS_PROXY = $realHttpsProxy
dotnet run --project (Join-Path $root 'tools/UpdateTest/UpdateTest.csproj') -c Release -- update $exePath $nextInstallerPath $NextVersion
Assert ($LASTEXITCODE -eq 0) 'the installed app updates itself'
$env:HTTPS_PROXY = 'http://127.0.0.1:9'
AssertInstalled $NextVersion $nextAppPath

# An update must refuse a locked app before deleting any installed file.
$locked = [IO.File]::Open("$app\Reversi4colorForm.exe", 'Open', 'Read', 'Read')
[IO.File]::WriteAllText("$app\Reversi4colorForm.exe.config", 'planted')
try {
  Run $Installer 'update-locked.log' -MustFail -Update
  Assert (Test-Path "$app\Reversi4colorForm.exe.config") 'a refused update deletes nothing'
} finally { $locked.Dispose() }
Remove-Item "$app\Reversi4colorForm.exe.config" -Force
AssertInstalled $NextVersion $nextAppPath

# If the lock is released shortly, the updater waits for it and completes the install.
$locked = [IO.File]::Open("$app\Reversi4colorForm.exe", 'Open', 'Read', 'Read')
$release = Start-ThreadJob { Start-Sleep -Seconds 5; ($using:locked).Dispose() }
Run $Installer 'update-late.log' -Update
$release | Receive-Job -Wait -AutoRemoveJob
AssertInstalled
$restarted = $null
foreach ($i in 1..60) {
  $restarted = Get-Process -Name 'Reversi4colorForm' -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
  if ($restarted) { break }
  Start-Sleep -Milliseconds 500
}
Assert ($null -ne $restarted) 'the app opens after the installer waits for the lock'
[void]$restarted.CloseMainWindow()
Assert ($restarted.WaitForExit(15000)) 'the restarted app closes'

# Windows cannot delete a running program, so the uninstaller must not start its work.
$game = Start-Process "$app\Reversi4colorForm.exe" -PassThru
try {
  foreach ($i in 1..60) {
    $game.Refresh()
    if ($game.HasExited -or $game.MainWindowHandle -ne 0) { break }
    Start-Sleep -Milliseconds 500
  }
  Assert (-not $game.HasExited -and $game.MainWindowHandle -ne 0) 'the installed app is open'
  Run "$app\unins000.exe" 'uninstall-while-open.log' -MustFail
  Start-Sleep -Seconds 2
  AssertInstalled
  Assert (-not $game.HasExited) 'the open game goes on'
  [void]$game.CloseMainWindow()
  Assert ($game.WaitForExit(10000)) 'the app ends when its window closes'
} finally {
  if (-not $game.HasExited) { $game.Kill() }
}

$record = Join-Path (Split-Path $settings -Parent) 'Record.xml'
$recordCreatedByTest = -not (Test-Path $record)
if ($recordCreatedByTest) { [IO.File]::WriteAllText($record, '<ReversiRecord />') }

# The app has just ended, and a program of the CI machine may still read its exe. Only our own lock must be left for the next check.
$free = $false
foreach ($i in 1..60) {
  try { [IO.File]::Open("$app\Reversi4colorForm.exe", 'Open', 'ReadWrite', 'None').Dispose(); $free = $true; break }
  catch { Start-Sleep -Milliseconds 500 }
}
Assert $free 'nothing uses the exe before it is uninstalled'

# The exe can stay locked for a moment after the app has ended. The uninstaller must wait for that.
$lock = [IO.File]::Open("$app\Reversi4colorForm.exe", 'Open', 'Read', 'Read')
$release = Start-ThreadJob { Start-Sleep -Milliseconds 1500; ($using:lock).Dispose() }
while ($release.State -eq 'NotStarted') { Start-Sleep -Milliseconds 50 } # The 1.5 seconds start with the job.
Run "$app\unins000.exe" 'uninstall.log'
$release | Receive-Job -Wait -AutoRemoveJob
# The uninstaller goes on in a copy of itself for a moment.
foreach ($i in 1..60) {
  $left = @(@($app) + $shortcuts | Where-Object { Test-Path $_ }) + @(Entries | ForEach-Object { $_.PSPath })
  if (-not $left) { break }
  Start-Sleep -Milliseconds 500
}
Assert (-not $left) "the uninstaller removes everything ($left)"
Assert (Test-Path $settings) 'the settings stay'
if ($recordCreatedByTest) { Assert (Test-Path $record) 'the record stays' }
Write-Output 'test-installer: ok'
exit 0
