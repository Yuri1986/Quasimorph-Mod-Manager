# PostToolUse hook: runs dotnet format on the .cs file that Claude just edited or wrote.
# Input: the hook JSON on stdin (tool_input.file_path). Non-.cs files are ignored.
$ErrorActionPreference = 'Stop'

$payload = [Console]::In.ReadToEnd() | ConvertFrom-Json
$file = $payload.tool_input.file_path
if (-not $file -or -not $file.EndsWith('.cs') -or -not (Test-Path -LiteralPath $file)) { exit 0 }

$root = if ($env:CLAUDE_PROJECT_DIR) { $env:CLAUDE_PROJECT_DIR } else { (git rev-parse --show-toplevel) }
$root = (Resolve-Path -LiteralPath $root).Path
$full = (Resolve-Path -LiteralPath $file).Path

# dotnet format's --include only honours paths relative to the solution folder.
$relative = [IO.Path]::GetRelativePath($root, $full)

Push-Location $root
try {
    $output = dotnet format QMM.slnx --severity info --include $relative 2>&1
    if ($LASTEXITCODE -ne 0) {
        [Console]::Error.WriteLine("dotnet format failed for ${relative}:`n$output")
        exit 2
    }
}
finally {
    Pop-Location
}
