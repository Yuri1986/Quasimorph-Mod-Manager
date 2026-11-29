# Formats the whole solution with dotnet format (the cleanup step CI checks with git diff --exit-code).
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
dotnet format QMM.slnx --severity info
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet format QMM.slnx --verify-no-changes --severity info
exit $LASTEXITCODE
