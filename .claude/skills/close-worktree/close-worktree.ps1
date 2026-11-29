# Close a merged worktree: remove its folder and local branch, then fast-forward the main folder to origin/main.
# Usage: close-worktree.ps1 <branch-or-worktree-path> [-Force]
param(
    [Parameter(Mandatory = $true)][string]$Target,
    [switch]$Force
)
$ErrorActionPreference = 'Stop'

function Fail([string]$message) {
    [Console]::Error.WriteLine("close-worktree: $message")
    exit 1
}

function Invoke-Git {
    $output = & git @args
    if ($LASTEXITCODE -ne 0) { Fail "git $($args -join ' ') failed" }
    return $output
}

function Normalize([string]$path) {
    if (-not $path -or -not (Test-Path -LiteralPath $path)) { return $path }
    return (Resolve-Path -LiteralPath $path).Path.TrimEnd('\', '/').ToLowerInvariant()
}

$porcelain = Invoke-Git worktree list --porcelain
$mainDir = ($porcelain | Where-Object { $_ -like 'worktree *' } | Select-Object -First 1).Substring(9)
Set-Location -LiteralPath $mainDir

$worktrees = @()
$current = $null
foreach ($line in $porcelain) {
    if ($line -like 'worktree *') { $current = @{ Path = $line.Substring(9); Branch = $null } ; $worktrees += $current }
    elseif ($line -like 'branch refs/heads/*') { $current.Branch = $line.Substring(18) }
}

$targetNorm = Normalize $Target
$wt = $worktrees | Where-Object { $_.Branch -eq $Target -or (Normalize $_.Path) -eq $targetNorm } | Select-Object -First 1
if (-not $wt) { Fail "no worktree found for '$Target' (see: git worktree list)" }
if ((Normalize $wt.Path) -eq (Normalize $mainDir)) { Fail 'refusing to remove the main folder' }
if ($wt.Branch -eq 'main') { Fail 'refusing to close a worktree on main' }

Write-Host "Worktree: $($wt.Path)"
Write-Host "Branch:   $($wt.Branch)"

Invoke-Git fetch origin --prune --quiet | Out-Null

if (-not $Force) {
    if (git -C $wt.Path status --porcelain) { Fail 'the worktree has uncommitted or untracked changes' }

    $merged = $null
    if (Get-Command gh -ErrorAction SilentlyContinue) {
        $state = gh pr view $wt.Branch --json state --jq .state 2>$null
        if ($state -eq 'MERGED') { $merged = 'pull request merged' }
    }
    if (-not $merged) {
        git merge-base --is-ancestor $wt.Branch origin/main
        if ($LASTEXITCODE -eq 0) { $merged = 'branch tip is in origin/main' }
    }
    if (-not $merged) {
        # Squash or rebase merge: merging the branch into origin/main again must change nothing.
        $mergedTree = git merge-tree --write-tree origin/main $wt.Branch 2>$null | Select-Object -First 1
        if ($LASTEXITCODE -eq 0 -and $mergedTree -eq (git rev-parse 'origin/main^{tree}')) {
            $merged = "all of the branch's changes are already in origin/main"
        }
    }
    if (-not $merged) { Fail "branch '$($wt.Branch)' isn't merged into origin/main (use -Force only if its work may be discarded)" }
    Write-Host "Merged:   $merged"
}

if ($Force) { Invoke-Git worktree remove --force $wt.Path | Out-Null } else { Invoke-Git worktree remove $wt.Path | Out-Null }
if (Test-Path -LiteralPath $wt.Path) { Remove-Item -LiteralPath $wt.Path -Recurse -Force }
Invoke-Git worktree prune | Out-Null
Invoke-Git branch -D $wt.Branch | Out-Null
Write-Host "Removed the worktree folder and branch '$($wt.Branch)'."

if ((Invoke-Git rev-parse --abbrev-ref HEAD) -ne 'main') { Fail "the main folder isn't on main; not fast-forwarding" }
if (git status --porcelain) { Fail 'the main folder has local changes; not fast-forwarding' }
Invoke-Git merge --ff-only --quiet origin/main | Out-Null
Write-Host "main is now at: $(Invoke-Git log -1 --oneline)"
