#!/usr/bin/env bash
set -euo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
# Build the app, unit tests, and Windows UI Automation test one by one; the test projects are not in the solution.
status=0
"$root/scripts/dotnet.sh" build "$root/Reversi4colorForm/Reversi4colorForm.csproj" --no-incremental -warnaserror || status=$?
"$root/scripts/dotnet.sh" build "$root/Reversi4colorForm.Tests/Reversi4colorForm.Tests.csproj" --no-incremental -warnaserror || status=$?
"$root/scripts/dotnet.sh" build "$root/tools/UpdateTest/UpdateTest.csproj" --no-incremental -warnaserror || status=$?
exit "$status"
