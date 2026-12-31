#!/usr/bin/env bash
set -euo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
# Do not build the solution: dotnet cannot handle Setup.vdproj and emits warnings.
status=0
"$root/scripts/dotnet.sh" build "$root/Reversi4colorForm/Reversi4colorForm.csproj" --no-incremental -warnaserror || status=$?
"$root/scripts/dotnet.sh" build "$root/Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj" --no-incremental -warnaserror || status=$?
exit "$status"
