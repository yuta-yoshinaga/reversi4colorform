# Start the app, wait for its main window, and close it. A crash shows another title or none.
param([Parameter(Mandatory)][string]$Exe, [string]$Title = 'Reversi4Color', [int]$TimeoutSeconds = 30)
$ErrorActionPreference = 'Stop'
$process = Start-Process (Resolve-Path $Exe) -PassThru
try {
  $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
  do {
    Start-Sleep -Milliseconds 500
    $process.Refresh()
    if ($process.HasExited) { throw "smoke-app: the process ended at once (exit $($process.ExitCode))" }
  } until ($process.MainWindowTitle -eq $Title -or (Get-Date) -gt $deadline)
  # An error dialog may follow the first window.
  Start-Sleep -Seconds 3
  $process.Refresh()
  if ($process.HasExited) { throw "smoke-app: the process ended after its window opened (exit $($process.ExitCode))" }
  if ($process.MainWindowTitle -ne $Title) { throw "smoke-app: the window title is '$($process.MainWindowTitle)', not '$Title'" }
  if (-not $process.Responding) { throw 'smoke-app: the window does not respond' }
  [void]$process.CloseMainWindow()
  if (-not $process.WaitForExit(10000)) { throw 'smoke-app: the window did not close' }
  Write-Output "smoke-app: ok (window '$Title')"
} finally {
  if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
}
exit 0
