# Installs an optional pre-commit hook that rejects commits whose C# code dotnet format would still change.
# Git for Windows runs hooks with its bundled bash, so the hook itself is a shell script.
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$hooksDir = git rev-parse --git-path hooks
New-Item -ItemType Directory -Force -Path $hooksDir | Out-Null
$hook = @'
#!/usr/bin/env bash
# Installed by scripts/install-git-hooks. Remove this file to disable.
if git diff --cached --name-only --diff-filter=ACMR | grep -q '\.cs$'; then
  dotnet format QMM.slnx --verify-no-changes --severity info || {
    echo "pre-commit: run scripts/cleanup.ps1 and stage the changes." >&2
    exit 1
  }
fi
'@
$path = Join-Path $hooksDir 'pre-commit'
[IO.File]::WriteAllText($path, $hook.Replace("`r`n", "`n"))
Write-Host "Installed $path"
