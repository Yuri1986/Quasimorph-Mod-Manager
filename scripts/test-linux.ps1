# Runs the default Linux tests (unit, integration, UI, smoke, WebScript) in the Docker test image.
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
docker compose -f docker/compose.yaml run --rm --build tests @args
exit $LASTEXITCODE
