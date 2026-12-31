# Adding, updating or removing one app must leave the others exactly as they were. In a DESKTOPGLOW_HOME sandbox
# (build\sandbox-neighbours, registry under HKCU\Software\DesktopGlow-Sandbox): installs an older setup when -Old names one,
# updates over it, then adds and removes only -App and compares every file and registry value of the others.
# Writes build\neighbours-report.txt. Run it from a regular terminal (MSIX virtualizes HKCU).
#
# Usage: powershell -ExecutionPolicy Bypass -File ferramentas\test-neighbours.ps1 [-App leme] [-Folder Leme] [-Old <older setup exe>]
param([string]$App = 'leme', [string]$Folder = 'Leme', [string]$Old = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$new = Join-Path $root 'dist\DesktopGlow-Setup.exe'
$box = Join-Path $root 'build\sandbox-neighbours'
$report = Join-Path $root 'build\neighbours-report.txt'
$regRoot = 'HKCU:\Software\DesktopGlow-Sandbox'
$emojiTestKey = 'HKCU:\Software\IlhaEmojiTest'
$emojiTestKeyBefore = Test-Path $emojiTestKey
$lines = New-Object System.Collections.Generic.List[string]
$failed = 0
$local = Join-Path $box 'local\Programs'
$keys = @('ilha', 'orla', 'leme', 'soleira', 'relogio', 'fundoVivo', 'cursors', 'gearHub', 'acervo', 'lume', 'afinador', 'ilhaEmoji')

function Check([string]$name, [bool]$ok, [string]$why = '') {
    if ($ok) { $script:lines.Add("ok    $name") } else { $script:lines.Add("FAIL  $name $why"); $script:failed++ }
}
function Run([string]$file, [string[]]$arguments) {
    $p = Start-Process $file -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
    return $p.ExitCode
}
function Write-Options([string]$name, [string[]]$on) {
    $o = [ordered]@{}
    foreach ($k in $keys) { $o[$k] = ($on -contains $k) }
    $o['ilhaEmojiApply'] = $true; $o['cursorScheme'] = 'white'; $o['desktopShortcuts'] = $true; $o['launchWhenDone'] = $false; $o['appLanguage'] = 'pt'
    $file = Join-Path $box "$name.json"
    [IO.File]::WriteAllText($file, ($o | ConvertTo-Json))
    return "`"$file`""
}
# every file (hash) and registry value of the sandbox, but the ones of $App and of the setup itself
function Snapshot {
    $s = @{}
    foreach ($f in Get-ChildItem $box -Recurse -File -Force) {
        $rel = $f.FullName.Substring($box.Length + 1)
        if ($rel -match "^local\\Programs\\($Folder|DesktopGlow)\\" -or $rel -match "^home\\\.$App\\" -or $rel -match "\\$Folder\.lnk$" -or $rel -match '^DesktopGlow\\' -or $rel -notmatch '\\') { continue }
        $s["file $rel"] = (Get-FileHash $f.FullName).Hash
    }
    foreach ($k in Get-ChildItem $regRoot -Recurse) {
        if ($k.PSChildName -eq 'DesktopGlow') { continue }
        foreach ($v in $k.GetValueNames()) {
            if ($v -eq $Folder) { continue }
            $s["reg $($k.Name)\$v"] = [string]$k.GetValue($v, '', 'DoNotExpandEnvironmentNames')
        }
    }
    return $s
}
function Compare-Snapshots($a, $b) {
    $diff = @($a.Keys | Where-Object { -not $b.ContainsKey($_) } | ForEach-Object { "gone: $_" })
    $diff += @($b.Keys | Where-Object { -not $a.ContainsKey($_) } | ForEach-Object { "new: $_" })
    $diff += @($a.Keys | Where-Object { $b.ContainsKey($_) -and $a[$_] -ne $b[$_] } | ForEach-Object { "changed: $_" })
    return $diff
}
function Versions { return ([IO.File]::ReadAllText("$local\DesktopGlow\installed.json") | ConvertFrom-Json).components }

if (Test-Path $box) { Remove-Item $box -Recurse -Force }
if (Test-Path $regRoot) { Remove-Item $regRoot -Recurse -Force }
New-Item -ItemType Directory -Force $box | Out-Null
$env:DESKTOPGLOW_HOME = $box
try {
    $all = Write-Options 'all' $keys
    $others = Write-Options 'others' ($keys | Where-Object { $_ -ne $App })
    $one = Write-Options 'one' @($App)

    if ($Old) {
        Check 'older setup: install exit 0' ((Run $Old @('--install-silent', $others, '--lang', 'pt')) -eq 0)
        $before = Versions
        $lines.Add("      older: $(($before.PSObject.Properties | ForEach-Object { "$($_.Name) $($_.Value.version)" }) -join ', ')")
        [IO.File]::WriteAllText("$local\RelogioMond\dados\keep.txt", 'x')
        $ilhaCfg = "$box\home\.ilha\config.json"
        $c = [IO.File]::ReadAllText($ilhaCfg) | ConvertFrom-Json
        $c | Add-Member tema 'mine' -Force
        [IO.File]::WriteAllText($ilhaCfg, ($c | ConvertTo-Json -Depth 20))
    }
    # the update (or, without -Old, a clean install) of the others, without $App
    Check 'others: install over it, exit 0' ((Run $new @('--install-silent', $others, '--lang', 'pt')) -eq 0)
    $v = Versions
    $lines.Add("      now: $(($v.PSObject.Properties | ForEach-Object { "$($_.Name) $($_.Value.version)" }) -join ', ')")
    Check "$App was not chosen and is not there" (-not (Test-Path "$local\$Folder"))
    if ($Old) {
        foreach ($p in $before.PSObject.Properties) { Check "$($p.Name): $($p.Value.version) -> $($v.($p.Name).version)" ([version]$v.($p.Name).version -ge [version]$p.Value.version) }
        foreach ($f in @('Orla', 'Acervo', 'Afinador')) { Check "$f has one version folder" (@(Get-ChildItem "$local\$f" -Directory).Count -eq 1) }
        Check 'the clock kept its data' (Test-Path "$local\RelogioMond\dados\keep.txt")
        Check 'the ilha kept a setting of the person' (([IO.File]::ReadAllText($ilhaCfg) | ConvertFrom-Json).tema -eq 'mine')
    }

    $a = Snapshot
    Check "add only ${App}: exit 0" ((Run $new @('--install-silent', $one, '--lang', 'pt')) -eq 0)
    Check "$App is there" (Test-Path "$local\$Folder")
    $b = Snapshot
    $d = Compare-Snapshots $a $b
    Check "adding $App left the others alone ($($a.Count) files and values)" ($d.Count -eq 0) (($d | Select-Object -First 12) -join '; ')
    Check 'the setup still knows all of them' (@((Versions).PSObject.Properties).Count -eq $keys.Count)

    $un = "$local\DesktopGlow\Uninstall.exe"
    Check "remove only ${App}: exit 0" ((Run $un @('--uninstall-silent', '--only', $App)) -eq 0)
    Check "$App is gone, with its shortcut and Run entry" (-not (Test-Path "$local\$Folder") -and -not (Test-Path "$box\startmenu\$Folder.lnk") -and $null -eq (Get-Item "$regRoot\Software\Microsoft\Windows\CurrentVersion\Run").GetValue($Folder))
    $d = Compare-Snapshots $a (Snapshot)
    Check "removing $App left the others alone" ($d.Count -eq 0) (($d | Select-Object -First 12) -join '; ')
    Check 'the setup still knows the others, and the uninstaller stays' (@((Versions).PSObject.Properties).Count -eq $keys.Count - 1 -and (Test-Path $un))
    Check 'remove everything: exit 0' ((Run $un @('--uninstall-silent')) -eq 0)
} finally {
    $ErrorActionPreference = 'Continue'  # schtasks says "not found" on stderr
    foreach ($n in @('Ilha', 'Relogio Mond', 'Fundo Vivo', 'Gear Hub')) { schtasks /delete /tn "Desktop Glow Sandbox - $n" /f 2>$null | Out-Null }
    Remove-Item $regRoot -Recurse -Force -ErrorAction SilentlyContinue
    if (-not $emojiTestKeyBefore) { Remove-Item $emojiTestKey -Recurse -Force -ErrorAction SilentlyContinue }
}
$lines.Add($(if ($failed -eq 0) { 'all passed' } else { "$failed failed" }))
[IO.File]::WriteAllLines($report, $lines)
if ($failed -eq 0) { Remove-Item $box -Recurse -Force -ErrorAction SilentlyContinue }
Write-Host "Neighbours test: $($lines[$lines.Count - 1]) (report in $report)"
