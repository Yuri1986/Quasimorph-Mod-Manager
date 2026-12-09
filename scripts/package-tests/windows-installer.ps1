# Helpers for the Windows installer package tests (ADR 0014), dot-sourced by packages.yml and post-release.yml:
#   . scripts/package-tests/windows-installer.ps1
# The installer is QMM's Inno Setup wizard; these run it silently, as a user's setup would install and uninstall.

# QMM's uninstall entry: the installer's AppId + "_is1" (scripts/installer/windows/QMM.iss).
$QmmUninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6F0B2D4E-3C1A-4E8B-9D57-2A41C8E0B913}_is1'
# Velopack's own entry, which only its one-click Setup.exe writes; QMM's installer must never leave one.
$VelopackUninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\QuasimorphModManager'
# QMM's <AppData> (WindowsAppDataLocation).
$QmmAppData = Join-Path $env:LOCALAPPDATA 'QuasimorphModManager'
$QmmStartMenuShortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Quasimorph Mod Manager.lnk'
$QmmDesktopShortcut = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Quasimorph Mod Manager.lnk'

# Starts a setup program and waits for it, at most -Minutes. A setup that never exits (one that ignored its silent switch
# shows its wizard and waits for a click) is stopped with its child processes and fails here, instead of using up the job.
function Start-Installer([string] $FilePath, [string[]] $ArgumentList, [int] $Minutes = 10) {
    $process = Start-Process -FilePath $FilePath -ArgumentList $ArgumentList -PassThru
    # Reading Handle keeps the process handle open, so ExitCode is still known after the process exits.
    $null = $process.Handle
    if (-not $process.WaitForExit($Minutes * 60 * 1000)) {
        & taskkill.exe /T /F /PID $process.Id | Out-Null
        throw "$(Split-Path -Leaf $FilePath) did not finish within $Minutes minutes (a wizard waiting for input?)"
    }
    return $process
}

# True for QMM's Inno Setup installer (ADR 0014), false for the Velopack one-click Setup.exe of older releases. Inno pads
# the version resource's FileDescription with trailing spaces, so it is trimmed before comparing.
function Test-QmmInnoSetup([string] $Setup) {
    return "$((Get-Item $Setup).VersionInfo.FileDescription)".Trim() -eq 'Quasimorph Mod Manager Setup'
}

# Installs silently and returns the install folder from the uninstall entry. -Folder empty = the wizard's default;
# -Tasks empty = the wizard's default tasks (both shortcuts).
function Install-Qmm([string] $Setup, [string] $Folder = '', [string] $Tasks = 'startmenuicon') {
    $arguments = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$env:RUNNER_TEMP\qmm-setup.log`"")
    if ($Tasks) { $arguments += "/TASKS=`"$Tasks`"" }
    if ($Folder) { $arguments += "/DIR=`"$Folder`"" }
    $process = Start-Installer -FilePath (Get-Item $Setup).FullName -ArgumentList $arguments
    if ($process.ExitCode -ne 0) {
        Get-Content "$env:RUNNER_TEMP\qmm-setup.log" -ErrorAction SilentlyContinue | Select-Object -Last 40
        throw "The installer exited with $($process.ExitCode)"
    }
    $entry = Get-ItemProperty $QmmUninstallKey
    return $entry.InstallLocation.TrimEnd('\')
}

# Checks the installed folder, the shortcuts and the uninstall entry's version.
function Assert-QmmInstalled([string] $Root, [string] $Version, [bool] $StartMenu = $true, [bool] $Desktop = $false) {
    foreach ($item in 'current\QMM.exe', 'current\Assets\workshop.js', 'Update.exe', '.portable') {
        if (-not (Test-Path -LiteralPath (Join-Path $Root $item))) {
            Get-ChildItem -Force -Recurse $Root | Select-Object FullName
            throw "Missing $item in $Root"
        }
    }
    if ((Test-Path $QmmStartMenuShortcut) -ne $StartMenu) { throw "Start menu shortcut present: $(-not $StartMenu), expected $StartMenu" }
    if ((Test-Path $QmmDesktopShortcut) -ne $Desktop) { throw "Desktop shortcut present: $(-not $Desktop), expected $Desktop" }
    if (Test-Path $VelopackUninstallKey) { throw "Velopack wrote its own uninstall entry ($VelopackUninstallKey)" }
    $entry = Get-ItemProperty $QmmUninstallKey
    $entry | Format-List DisplayName, DisplayVersion, InstallLocation, UninstallString
    if ($entry.DisplayVersion -ne $Version) { throw "Uninstall entry has version '$($entry.DisplayVersion)', expected '$Version'" }
}

# Uninstalls silently through the entry's UninstallString and waits until the entry is gone.
function Uninstall-Qmm([switch] $DeleteData) {
    Get-Process QMM -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Seconds 2
    $uninstaller = (Get-ItemProperty $QmmUninstallKey).UninstallString.Trim('"')
    $arguments = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART')
    if ($DeleteData) { $arguments += '/DELETEDATA' }
    "Uninstall: $uninstaller $arguments"
    $process = Start-Process -FilePath $uninstaller -ArgumentList $arguments -PassThru -Wait
    "Exit code: $($process.ExitCode)"
    # The uninstaller runs a copy of itself from the temp folder, which may finish after the first one exits.
    foreach ($attempt in 1..60) { if (-not (Test-Path $QmmUninstallKey)) { break }; Start-Sleep -Seconds 2 }
    if (Test-Path $QmmUninstallKey) { throw 'The uninstall entry is still there' }
    Start-Sleep -Seconds 3
}

# Checks that the uninstall removed QMM's own files and shortcuts.
function Assert-QmmUninstalled([string] $Root) {
    foreach ($item in 'current', 'Update.exe', '.portable', 'QMM.exe', 'unins000.exe') {
        if (Test-Path -LiteralPath (Join-Path $Root $item)) { Get-ChildItem -Force -Recurse $Root | Select-Object FullName; throw "$item is still in $Root" }
    }
    if (Test-Path $QmmStartMenuShortcut) { throw 'The Start menu shortcut is still there' }
    if (Test-Path $QmmDesktopShortcut) { throw 'The desktop shortcut is still there' }
}
