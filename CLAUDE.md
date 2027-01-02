# Reversi4colorForm

## Overview

Reversi4colorForm is a four-player (black, white, blue, and red) Reversi Windows Forms application targeting `net10.0-windows`. The default board is 12x12. The UI runs on Windows only. The shipped app is a self-contained x64 executable of about 52 MB and needs no installed .NET.

## Required tools

- Docker or a host .NET SDK 10. `scripts/dotnet.sh` selects the host SDK when available and otherwise uses Docker. Building the app to ship uses the .NET SDK.
- Bash, Python 3, jq, and git.
- Compiling works on Linux. Running and packaging the app require Windows; building the installer also requires Inno Setup 6.

## Commands

```sh
bash scripts/lint.sh
bash scripts/test.sh
bash scripts/test.sh --filter FullyQualifiedName~MoveFlipsEveryOtherColor
bash .claude/skills/coverage-gate/scripts/coverage-gate.sh
bash scripts/hooks-test.sh
bash scripts/shared-hooks.sh check # requires network access
bash .claude/receipt-check.sh
```

Run `bash scripts/lint.sh` once after cloning. The first run downloads the NuGet packages and can take several minutes, longer than the 180 seconds that `csharp-build-guard.sh` gets before a commit. Later runs take about 10 seconds.

## Architecture

- `Reversi4colorForm/Storage/` contains UI-independent file storage and game result updates.
- `Reversi4colorForm/Model/` contains UI-independent game logic: `MyReversi` manages the board and rules, `ReversiPlay` manages turns, undo, saved games and CPU play, `ReversiSearch` chooses the moves of the two stronger CPUs with random games, `ReversiRecord` and `ReversiSave` are the files kept between starts, and `ReversiSetting`, `ReversiConst`, `HslColor`, and related classes hold settings, constants, color and game data.
- `FormMain` and `SettingForm` provide the UI. `ReversiPlay` calls the UI through the `viewMsgDlg`, `drawSingle`, `curColMsg`, `curStsMsg`, `lastMove`, `moves`, and `gameResult` delegates. The form calls `ReversiPlay` in a `Task`, never on the UI thread: a move holds a lock while the delegates wait for the UI thread.
- `Model/ReversiUpdater` checks GitHub Releases; `UpdateHost` connects it to Windows Forms, and `Program.Main` starts the check after the main form renders. The installer asset name, digest, tag form, and `/UPDATE=1` are release contracts and must never change.
- `tools/UpdateTest` exercises a real self-update only in CI. Build the test version `99.0.0` with `-CloseApps no` because closing another program can freeze a CI machine; every installer intended for release must use `-CloseApps yes`.
- `Reversi4colorForm/Reversi4colorForm.csproj` is an SDK-style project targeting `net10.0-windows`; new source files are included automatically. `global.json` keeps the .NET SDK on version 10. `scripts/build-app.ps1` publishes the self-contained x64 app; `-Version X.Y.Z` passes the version to the build without changing source files. `Program.ConfigureLook()` sets the default font of the system (MS UI Gothic 9 on a Japanese Windows) and the DPI mode, as version 1 had them; do not replace it with `ApplicationConfiguration.Initialize`. `scripts/try-forms.ps1` runs in pwsh against the built DLL. `scripts/smoke-app.ps1` starts the shipped executable, and these run on Windows only in the `Windows App` job. That job keeps the built app as the artifact `app` and pictures of its windows as `screen` for 14 days; look at the pictures after a change to the forms. `scripts/build-installer.ps1 -Version X.Y.Z` uses Inno Setup 6 to package the built app with `installer/Reversi4colorForm.iss`; `scripts/test-installer.ps1` installs, updates from the published 1.2.0, starts, and uninstalls the shipped executable in CI only. The zip and installer also include `DOTNET-LICENSE.txt` and `DOTNET-THIRD-PARTY-NOTICES.txt`. Once published, never change the AppId, app name, or install folder in the installer. Compile with `scripts/lint.sh`, not with `Reversi4colorForm.sln`: the test project is intentionally outside the solution.
- `.github/workflows/api-docs.yml` generates the API documentation from the comments with `Doxygen/Doxyfile.doxy` and publishes it to https://yuta-yoshinaga.github.io/reversi4colorform/ on every push to `develop`. Pull requests only generate it. Warnings do not fail it, because many old comments are incomplete; describe new members anyway. Do not commit `Doxygen/html/`.
- Files listed in `.claude/hooks/shared-hooks.manifest` are shared copies from repo-standards at the revision in `scripts/shared-hooks.conf`. Update their source there first, then use `bash scripts/shared-hooks.sh sync <commit>` with a commit from its `main`; CI checks for differences. `csharp-build-guard.sh` is specific to this repository.
- In this repository, some files of `Model/` are copies of reversiform; `scripts/check_design.py` of repo-standards has the list, and CI fails when one differs from `develop` there. Change them in the source, then run `check_design.py sync reversi4colorform`.

## Testing

Tests use xUnit and cover `Model` and `Storage`. Avoid random CPU moves and assumptions about the opening move when the player is white. Arrange boards directly with helpers such as `setMasuStsForcibly`, or compare against values calculated by hand. When using `ReversiPlay`, set `mMode=1` (no CPU) and `mGameSpd=0` (no delay); after `reset()`, set `mPlayLock=0`. The coverage gate requires 80% of changed executable lines in changed `Model` and `Storage` files.

## Self-review checklist

1. Run `bash scripts/lint.sh` and `bash scripts/test.sh` for C# changes.
2. Run the coverage gate for `Model` or `Storage` changes and review its changed-line result.
3. Run `bash scripts/hooks-test.sh` for hook, workflow, or repository instruction changes.
4. Review the diff for unintended files and confirm documented paths and commands exist.
5. CI only opens the windows and plays a few moves (`scripts/try-forms.ps1`). Say so when a change to the forms was not tried by hand on Windows.

## Git workflow

- Renovate updates GitHub Actions, NuGet packages, the Doxygen release, and even-major .NET SDK long-term versions. It opens pull requests on Mondays, and CI tests them. Merging a Renovate pull request needs an instruction from the user. A Doxygen pull request changes the release and `DOXYGEN_SHA256` together. Renovate updates `scripts/dotnet.sh`, `global.json`, and both project files by itself. By hand, update only the texts that name .NET 10 and the `net10.0-windows` path in `scripts/build-app.ps1` and `.github/workflows/ci.yml` when advancing the .NET version. .NET 10 is supported until November 2028, and a .NET security fix reaches users only with a new app release. No pull request check tries `release-tag.yml`, so read its changes before merging.
- `develop` is the default branch and the target for pull requests.
- `develop` and `master` require the four jobs of `ci.yml` and the two CodeQL checks (`Analyze (csharp, none)` and `CodeQL`) to pass; `develop` also requires `Build API Docs`, which does not run for `master`. When a job is renamed, change the required checks in the branch protection too. Administrators can bypass them; do not do that without an explicit instruction.
- The default `GITHUB_TOKEN` permission is read-only. A workflow that writes must declare its own `permissions`.
- GitHub disables a workflow with a schedule after a long time without activity. When the CodeQL checks are missing on a pull request, run `gh workflow enable codeql-analysis.yml` and push again.
- Pushes and pull request merges require an explicit instruction from the user in that session.
- A push to `master` creates a version tag without a `v` prefix and a GitHub Release (`.github/workflows/release-tag.yml`). Confirm a merge into `master` separately with the user. No pull request check tries this workflow. The release has four files: the zip from `scripts/package-app.sh` and its `.sha256` file, plus `Reversi4colorForm-Setup-X.Y.Z.exe` and its `.sha256` file. The workflow computes the version first, then builds the app and installer and tests the installer; only after those steps succeed does it create the tag and release. If the upload fails after the release was created, attach the files by hand with `gh release upload`, because a rerun makes no release.

## Commit message format

Use Conventional Commits: `<type>[optional scope]: <description>`. Use a lowercase imperative description without a trailing period. Common types are `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, and `chore`. Mark breaking changes with `!` or a `BREAKING CHANGE:` footer. The hooks refuse `git add -A` and `git commit -a`: add the files with `git add <file>` first.

## Core principles

- Find the root cause and keep changes focused.
- Add or update a unit test with implementation changes.
- Keep tests deterministic and failures clear.
- Preserve encoding, byte order marks, line endings, tabs, and spacing in legacy files.

## Skill routing

- Coverage analysis and improvement: `.claude/skills/coverage-gate/SKILL.md`.
- Preparing and landing a pull request: `.claude/skills/land-pr/SKILL.md`. Merge only after an explicit instruction in the current session.
- Demonstrating that a test catches a regression: `.claude/skills/mutation-proof/SKILL.md`.
- Reviewing tests for assertions that pass without checking behavior: `vacuous-test-hunter` agent.
- Repository acceptance check: run `.claude/receipt-check.sh` directly.
- C# development rules: `.claude/rules/csharp.md`.
