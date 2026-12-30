# Does the antivirus flag Acervo when this setup installs it? Installs only Acervo into build\av-test (the
# DESKTOPGLOW_HOME sandbox), the way the setup always does: it unpacks the exes into Programs\Acervo\<version> itself. The setup itself then opens the installed exe (DESKTOPGLOW_ACERVO_PROBE: the "unpack and
# open" chain), and after it this script opens the exe the Start menu shortcut points to. Both run off screen with
# the data in a throwaway folder (acervo.exe --shots: takes its own photos and exits). Writes
# build\av-test\report.txt. On 10/12/2026 the result was clean (desktop-glow/CLAUDE.md); if it ever is not, the way
# out is to install through Acervo's own install.ps1 (its -Root, -ShortcutDir, -RunKey, -Settings, -NoTray exist for that).
#
# A behaviour detector that flags the exe kills it and may delete it: the report then shows no photos, an odd exit
# code or the exe gone. The antivirus also shows its own notice on screen.
# Run it from a regular terminal, not from the Claude app's shell (MSIX virtualizes HKCU).
#
# Usage: powershell -ExecutionPolicy Bypass -File ferramentas\test-antivirus.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$setup = Join-Path $root 'dist\DesktopGlow-Setup.exe'
$box = Join-Path $root 'build\av-test'
$regRoot = 'HKCU:\Software\DesktopGlow-Sandbox'
$lines = New-Object System.Collections.Generic.List[string]
function Note([string]$t) { $script:lines.Add($t); Write-Host $t }

if (Test-Path $box) { Remove-Item $box -Recurse -Force }
New-Item -ItemType Directory -Force $box | Out-Null
if (Test-Path $regRoot) { Remove-Item $regRoot -Recurse -Force }

$options = Join-Path $box 'options.json'
$o = [ordered]@{
    ilha = $false; relogio = $false; fundoVivo = $false; cursors = $false; gearHub = $false; acervo = $true; orla = $false; leme = $false; lume = $false
    acervoStartup = $true; startMenu = $true; desktopShortcuts = $false; launchWhenDone = $false; installMissing = $false; priority = $false
}
[IO.File]::WriteAllText($options, ($o | ConvertTo-Json))

Note "$(Get-Date -Format 'dd/MM/yyyy HH:mm:ss')"
Note "setup: $setup ($((Get-FileHash $setup -Algorithm SHA256).Hash.Substring(0, 16)))"
$probe = Join-Path $box 'shots-opened-by-setup'
$env:DESKTOPGLOW_HOME = $box
$env:DESKTOPGLOW_ACERVO_PROBE = $probe
$env:ACERVO_HOME = Join-Path $box 'acervo-data'
$env:ACERVO_NO_TRAY = '1'
try {
    $p = Start-Process $setup -ArgumentList "--install-silent `"$options`"" -Wait -PassThru -WindowStyle Hidden
    Note "setup exit: $($p.ExitCode)"
} finally {
    Remove-Item Env:DESKTOPGLOW_HOME, Env:DESKTOPGLOW_ACERVO_PROBE, Env:ACERVO_HOME, Env:ACERVO_NO_TRAY -ErrorAction SilentlyContinue
}
$probeLine = Get-Content (Join-Path $box 'DesktopGlow\setup.log') -ErrorAction SilentlyContinue | Where-Object { $_ -match 'probe:' } | Select-Object -Last 1
Note "opened by the setup: $probeLine   photos: $(@(Get-ChildItem $probe -Filter *.png -ErrorAction SilentlyContinue).Count)"
Start-Sleep -Seconds 5

$lnk = Join-Path $box 'startmenu\Acervo.lnk'
if (-not (Test-Path $lnk)) { Note 'FAIL  no Acervo.lnk'; $lines | Set-Content (Join-Path $box 'report.txt'); exit 1 }
$target = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk).TargetPath
Note "shortcut -> $target"
Note "exe there after 5 s: $(Test-Path $target)"
$run = Get-ItemProperty -Path "$regRoot\Software\Microsoft\Windows\CurrentVersion\Run" -Name Acervo -ErrorAction SilentlyContinue
Note "Run Acervo: $($run.Acervo)"

$shots = Join-Path $box 'shots'
$env:ACERVO_HOME = Join-Path $box 'acervo-data'
$env:ACERVO_NO_TRAY = '1'
try {
    $t0 = Get-Date
    $p = Start-Process $target -ArgumentList "--shots `"$shots`"" -WorkingDirectory (Split-Path $target) -PassThru
    if (-not $p.WaitForExit(180000)) { $p.Kill(); Note 'acervo: still running after 180 s, killed' }
    Note ("acervo exit: {0} after {1:N1} s" -f $p.ExitCode, ((Get-Date) - $t0).TotalSeconds)
} finally {
    Remove-Item Env:ACERVO_HOME, Env:ACERVO_NO_TRAY -ErrorAction SilentlyContinue
}
$photos = @(Get-ChildItem $shots -Filter *.png -ErrorAction SilentlyContinue)
Note "photos: $($photos.Count)   report.json: $(Test-Path (Join-Path $shots 'report.json'))"
Note "exe there after running: $(Test-Path $target)"

if (Test-Path $regRoot) { Remove-Item $regRoot -Recurse -Force }
$lines | Set-Content (Join-Path $box 'report.txt') -Encoding UTF8
