# Installs, reinstalls and uninstalls the whole pack inside build\sandbox, with the registry redirected to
# HKCU\Software\DesktopGlow-Sandbox (DESKTOPGLOW_HOME mode: nothing is closed, opened or reloaded on the PC).
# Writes build\sandbox-report.txt. Run it from a regular terminal, not from the Claude app's shell (MSIX virtualizes HKCU).
#
# Usage: powershell -ExecutionPolicy Bypass -File ferramentas\test-sandbox.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Get-ChildItem (Join-Path $root 'dist') -Filter 'DesktopGlow-Setup*.exe' | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
$bare = Join-Path $root 'build\ui\DesktopGlow.exe'
$box = Join-Path $root 'build\sandbox'
$report = Join-Path $root 'build\sandbox-report.txt'
$regRoot = 'HKCU:\Software\DesktopGlow-Sandbox'
$lines = New-Object System.Collections.Generic.List[string]
$failed = 0

function Check([string]$name, [bool]$ok) {
    if ($ok) { $script:lines.Add("ok    $name") } else { $script:lines.Add("FAIL  $name"); $script:failed++ }
}
function RegValue([string]$path, [string]$name) {
    $k = Get-Item -LiteralPath "$regRoot\$path" -ErrorAction SilentlyContinue
    if (-not $k) { return $null }
    return $k.GetValue($name, $null, 'DoNotExpandEnvironmentNames')
}
function Run([string]$file, [string[]]$arguments) {
    $p = Start-Process $file -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
    return $p.ExitCode
}

if (Test-Path $box) { Remove-Item $box -Recurse -Force }
New-Item -ItemType Directory -Force (Join-Path $box 'home\.ilha') | Out-Null
if (Test-Path $regRoot) { Remove-Item $regRoot -Recurse -Force }
# settings the person already had: the install must keep "tema" and change only what the setup sets
[IO.File]::WriteAllText((Join-Path $box 'home\.ilha\config.json'), '{ "tema": "x", "colada": false }')
# the same for Gear Hub: "ramColor" stays, "startWithWindows" and "language" are the setup's
New-Item -ItemType Directory -Force (Join-Path $box 'home\.gear-hub') | Out-Null
[IO.File]::WriteAllText((Join-Path $box 'home\.gear-hub\settings.json'), '{ "startWithWindows": false, "language": "pt", "ramColor": "fixed:#ff8800" }')
# Acervo: "theme" stays; Lume: the setup writes only Settings.language, the rest of Settings and the file stays
New-Item -ItemType Directory -Force (Join-Path $box 'home\.acervo'), (Join-Path $box 'roaming\Lume'), (Join-Path $box 'local\Lume') | Out-Null
[IO.File]::WriteAllText((Join-Path $box 'home\.acervo\settings.json'), '{ "startWithWindows": false, "language": "pt", "theme": "x" }')
[IO.File]::WriteAllText((Join-Path $box 'roaming\Lume\config.json'), '{ "Settings": { "language": "pt", "alwaysOnTop": true }, "Width": 480 }')
[IO.File]::WriteAllText((Join-Path $box 'roaming\Lume\history.json'), '[]')
[IO.File]::WriteAllText((Join-Path $box 'local\Lume\keep.txt'), 'webview profile')
# Afinador: "restore_point" and the saved originals (store.json) stay; Island Emoji: "imported" stays
New-Item -ItemType Directory -Force (Join-Path $box 'home\.afinador'), (Join-Path $box 'home\.ilha-emoji') | Out-Null
[IO.File]::WriteAllText((Join-Path $box 'home\.afinador\settings.json'), '{ "language": "pt", "restore_point": false }')
[IO.File]::WriteAllText((Join-Path $box 'home\.afinador\store.json'), '{ "originals": {} }')
[IO.File]::WriteAllText((Join-Path $box 'home\.ilha-emoji\settings.json'), '{ "language": "pt", "imported": "x" }')
# Orla: "frost" stays, the setup writes only "lang"; the history file is there to see who deletes it
New-Item -ItemType Directory -Force (Join-Path $box 'home\.orla\history') | Out-Null
[IO.File]::WriteAllText((Join-Path $box 'home\.orla\config.json'), '{ "lang": "pt", "frost": 0.6 }')
[IO.File]::WriteAllText((Join-Path $box 'home\.orla\spending.json'), '{}')
# Leme: the arrangement stays, the setup writes only "language"
New-Item -ItemType Directory -Force (Join-Path $box 'home\.leme') | Out-Null
[IO.File]::WriteAllText((Join-Path $box 'home\.leme\settings.json'), '{ "language": "pt", "from_corner": false, "layout": [["sound", "full"]] }')
# Soleira: a style of the person stays, the setup writes only "lang"
New-Item -ItemType Directory -Force (Join-Path $box 'home\.soleira') | Out-Null
[IO.File]::WriteAllText((Join-Path $box 'home\.soleira\config.json'), '{ "lang": "pt", "favorites": ["frosted"] }')
# Island Emoji's own test mode keeps its registry under HKCU\Software\IlhaEmojiTest: removed at the end only if this
# run made it
$emojiTestKey = 'HKCU:\Software\IlhaEmojiTest'
$emojiTestKeyBefore = Test-Path $emojiTestKey
$env:DESKTOPGLOW_HOME = $box

$options = Join-Path $root 'build\sandbox-options.json'
$o = [ordered]@{
    ilha = $true; relogio = $true; fundoVivo = $true; cursors = $true; gearHub = $true; acervo = $true; lume = $true
    afinador = $true; ilhaEmoji = $true; ilhaEmojiApply = $true; orla = $true; orlaStartup = $true; leme = $true; lemeStartup = $true
    soleira = $true; soleiraStartup = $true
    ilhaStartup = $true; ilhaDocked = $true
    relogioStartup = $false; relogio24h = $false; relogioWeather = $true; cityLabel = 'Recife'; latitude = -8.05389; longitude = -34.88111
    cursorScheme = 'white'; fundoVivoStartup = $true; gearHubStartup = $true; acervoStartup = $true
    startMenu = $true; desktopShortcuts = $true; launchWhenDone = $true; installMissing = $true; appLanguage = 'en'
}
[IO.File]::WriteAllText($options, ($o | ConvertTo-Json))

$local = Join-Path $box 'local\Programs'
$home2 = Join-Path $box 'home'

# ---- an install from the time the pack was called Pacote Windows Bonito (until 1.2.2): state, Settings entry, task
New-Item -ItemType Directory -Force "$local\PacoteWindowsBonito" | Out-Null
[IO.File]::WriteAllText("$local\PacoteWindowsBonito\installed.json", '{ "pack": "1.2.2", "components": { "ilha": { "version": "4.0.1", "folder": "' + "$local\Ilha".Replace('\', '\\') + '" } } }')
[IO.File]::WriteAllText("$local\PacoteWindowsBonito\Uninstall.exe", 'old')
$oldKey = "$regRoot\Software\Microsoft\Windows\CurrentVersion\Uninstall\PacoteWindowsBonito"
New-Item -Path $oldKey -Force | Out-Null
Set-ItemProperty -Path $oldKey -Name DisplayName -Value 'Pacote Windows Bonito'
$ErrorActionPreference = 'Continue'
schtasks /create /tn 'PWB-Sandbox Ilha' /tr 'cmd.exe /c exit' /sc once /st 23:59 /f 2>&1 | Out-Null
$ErrorActionPreference = 'Stop'

# ---- install
Check 'install exit 0' ((Run $exe @('--install-silent', "`"$options`"", '--lang', 'pt')) -eq 0)
Check 'ilha files' (Test-Path "$local\Ilha\Ilha.exe")
Check 'clock files' ((Test-Path "$local\RelogioMond\iniciar.pyw") -and (Test-Path "$local\RelogioMond\app\RelogioMond.dll") -and (Test-Path "$local\RelogioMond\versao.json"))
Check 'clock without the Anurati' (-not (Get-ChildItem "$local\RelogioMond" -Recurse -Filter 'Anurati*'))
Check 'fundo vivo files' (Test-Path "$local\FundoVivo\FundoVivo.exe")
Check 'cursor files' ((Test-Path "$home2\.ilha-cursors\white\arrow.cur") -and (Test-Path "$home2\.ilha-cursors\black\busy.ani") -and (Test-Path "$home2\.ilha-cursors\manifest.json"))
Check 'cursor backup' (Test-Path "$home2\.ilha-cursors\backup.json")
Check 'gear hub files' ((Test-Path "$local\GearHub\GearHub.exe") -and (Test-Path "$local\GearHub\GearHub.dll") -and (Test-Path "$local\GearHub\icone.ico") -and (Test-Path "$local\GearHub\versao.json"))
$acervoDir = Get-ChildItem "$local\Acervo" -Directory -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
Check 'acervo files in Programs\Acervo\<version> (only the two exes)' ($acervoDir -and (Split-Path $acervoDir -Leaf) -match '^\d+\.\d+\.\d+$' -and (Test-Path "$acervoDir\acervo.exe") -and (Test-Path "$acervoDir\acervo-tray.exe") -and @(Get-ChildItem $acervoDir).Count -eq 2)
Check 'lume files' ((Test-Path "$local\Lume\Lume.exe") -and (Test-Path "$local\Lume\icon.ico") -and (Test-Path "$local\Lume\version.json") -and (Test-Path "$local\Lume\tools\update.ps1") -and (Test-Path "$local\Lume\ui\index.html"))
$afDir = Get-ChildItem "$local\Afinador" -Directory -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
Check 'afinador files in Programs\Afinador\<version> (only the two exes)' ($afDir -and (Split-Path $afDir -Leaf) -match '^\d+\.\d+\.\d+$' -and (Test-Path "$afDir\afinador.exe") -and (Test-Path "$afDir\afinador-bench.exe") -and @(Get-ChildItem $afDir).Count -eq 2)
$orlaDir = Get-ChildItem "$local\Orla" -Directory -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
Check 'orla files in Programs\Orla\<version> (only the exe)' ($orlaDir -and (Split-Path $orlaDir -Leaf) -match '^\d+\.\d+\.\d+$' -and (Test-Path "$orlaDir\Orla.exe") -and @(Get-ChildItem $orlaDir).Count -eq 1)
$lemeDir = Get-ChildItem "$local\Leme" -Directory -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
Check 'leme files in Programs\Leme\<version> (only the exe)' ($lemeDir -and (Split-Path $lemeDir -Leaf) -match '^\d+\.\d+\.\d+$' -and (Test-Path "$lemeDir\Leme.exe") -and @(Get-ChildItem $lemeDir).Count -eq 1)
$soDir = Get-ChildItem "$local\Soleira" -Directory -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
Check 'soleira files in Programs\Soleira\<version> (only the exe and its piece)' ($soDir -and (Split-Path $soDir -Leaf) -match '^\d+\.\d+\.\d+$' -and (Test-Path "$soDir\Soleira.exe") -and (Test-Path "$soDir\soleira_tap.dll") -and @(Get-ChildItem $soDir).Count -eq 2)
$emojiExe = "$local\IlhaEmoji\IlhaEmoji.exe"
Check 'island emoji files (exe, README, licenses, changelog)' ((Test-Path $emojiExe) -and (Test-Path "$local\IlhaEmoji\LICENSE-GRAPHICS.txt") -and (Test-Path "$local\IlhaEmoji\LICENSE") -and (Test-Path "$local\IlhaEmoji\README.md") -and (Test-Path "$local\IlhaEmoji\CHANGELOG.md"))
function EmojiState {
    $env:ILHA_EMOJI_TEST_ROOT = Join-Path $box 'ilha-emoji-test'
    try { $out = (& $emojiExe status --json | Out-String) } finally { Remove-Item Env:ILHA_EMOJI_TEST_ROOT -ErrorAction SilentlyContinue }
    try { return ($out | ConvertFrom-Json).state } catch { return "unreadable: $out" }
}
$emojiState = EmojiState
Check "island emoji applied, in its test mode ($emojiState)" ($emojiState -like 'applied*')
$un = "$local\DesktopGlow\Uninstall.exe"
Check 'Uninstall.exe written' (Test-Path $un)
Check 'Uninstall.exe is the checked bare setup' ((Get-FileHash $un).Hash -eq (Get-FileHash $bare).Hash)
Check 'Uninstall.exe opens (Smart App Control)' ((Run $un @('--ping')) -eq 0)
Check 'Uninstall.exe has no payload' ((Run $un @('--check-payload')) -eq 4)
$state = [IO.File]::ReadAllText("$local\DesktopGlow\installed.json") | ConvertFrom-Json
Check 'installed.json lists 12' (@($state.components.PSObject.Properties).Count -eq 12)
Check 'legacy: old folder removed' (-not (Test-Path "$local\PacoteWindowsBonito"))
Check 'legacy: old Settings > Apps entry removed' (-not (Test-Path $oldKey))

$run = 'Software\Microsoft\Windows\CurrentVersion\Run'
Check 'Run Ilha' ((RegValue $run 'Ilha') -eq "`"$local\Ilha\Ilha.exe`"")
Check 'Run FundoVivo' ((RegValue $run 'FundoVivo') -eq "`"$local\FundoVivo\FundoVivo.exe`" --engine")
Check 'no Run RelogioMond (start with Windows off)' ($null -eq (RegValue $run 'RelogioMond'))
Check 'Run GearHub' ((RegValue $run 'GearHub') -eq "`"$local\GearHub\GearHub.exe`" --tray")
# the same value Acervo's install.ps1 writes: the tray watcher, quoted, no arguments
Check 'Run Acervo (the tray watcher)' ((RegValue $run 'Acervo') -eq "`"$acervoDir\acervo-tray.exe`"")
# the same value Orla's install.ps1 and its own setting write
Check 'Run Orla (hidden, waiting for its shortcut)' ((RegValue $run 'Orla') -eq "`"$orlaDir\Orla.exe`" --startup")
# the same value Leme's install.ps1 and its own setting write
Check 'Run Leme (hidden, waiting for the corner)' ((RegValue $run 'Leme') -eq "`"$lemeDir\Leme.exe`" --startup")
Check 'Run Soleira (the taskbar dressed from sign-in)' ((RegValue $run 'Soleira') -eq "`"$soDir\Soleira.exe`" --startup")
Check 'no Run for Lume, Afinador or Island Emoji' (($null -eq (RegValue $run 'Lume')) -and ($null -eq (RegValue $run 'Afinador')) -and ($null -eq (RegValue $run 'IlhaEmoji')))
function TaskExists([string]$name) {
    # "not found" comes on stderr, which 'Stop' would turn into a fatal error in PowerShell 5.1
    $ErrorActionPreference = 'Continue'
    schtasks /query /tn "Desktop Glow Sandbox - $name" 2>&1 | Out-Null
    return $LASTEXITCODE -eq 0
}
Check 'priority tasks for the apps that start with Windows' ((TaskExists 'Ilha') -and (TaskExists 'Fundo Vivo') -and (TaskExists 'Gear Hub'))
Check 'no priority task for the clock (start with Windows off)' (-not (TaskExists 'Relogio Mond'))
Check 'no priority task for Acervo, Orla, Leme and Soleira (their updates move the exe)' (-not (TaskExists 'Soleira') -and -not (TaskExists 'Acervo') -and -not (TaskExists 'Orla') -and -not (TaskExists 'Leme'))
$ErrorActionPreference = 'Continue'
schtasks /query /tn 'PWB-Sandbox Ilha' 2>&1 | Out-Null
Check 'legacy: old priority task removed' ($LASTEXITCODE -ne 0)
$ErrorActionPreference = 'Stop'
$ErrorActionPreference = 'Continue'
$taskXml = (schtasks /query /tn 'Desktop Glow Sandbox - Ilha' /xml 2>&1) -join "`n"
$ErrorActionPreference = 'Stop'
Check 'priority task: above normal, at logon, the installed exe' ($taskXml -match '<Priority>2</Priority>' -and $taskXml -match '<LogonTrigger>' -and $taskXml -match [regex]::Escape("$local\Ilha\Ilha.exe"))
Check 'white arrow applied' ((RegValue 'Control Panel\Cursors' 'Arrow') -eq "$home2\.ilha-cursors\white\arrow.cur")
Check 'scheme name' ((RegValue 'Control Panel\Cursors' '') -eq 'Ilha branco')
Check 'both schemes listed' (($null -ne (RegValue 'Control Panel\Cursors\Schemes' 'Ilha preto')) -and ($null -ne (RegValue 'Control Panel\Cursors\Schemes' 'Ilha branco')))
$uk = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\DesktopGlow'
Check 'Settings > Apps entry' ((RegValue $uk 'DisplayName') -eq 'Desktop Glow')
Check 'uninstall command' ((RegValue $uk 'UninstallString') -eq "`"$un`" --uninstall")

foreach ($dir in @('startmenu', 'desktop')) {
    $names = (Get-ChildItem (Join-Path $box $dir) -Filter *.lnk).Name
    # Rel*Mond and Central de Perif*ricos: this file stays ASCII (Windows PowerShell reads a file without BOM as ANSI)
    Check "$dir shortcuts (11)" (@($names).Count -eq 11 -and $names -contains 'Soleira.lnk' -and $names -contains 'Leme.lnk' -and $names -contains 'Orla.lnk' -and $names -contains 'Afinador.lnk' -and $names -contains 'Emojis da Ilha.lnk' -and $names -contains 'Acervo.lnk' -and $names -contains 'Lume.lnk' -and $names -contains 'Ilha.lnk' -and $names -contains 'Fundo Vivo.lnk' -and (@($names | Where-Object { $_ -like 'Rel*Mond.lnk' }).Count -eq 1) -and (@($names | Where-Object { $_ -like 'Central de Perif*ricos.lnk' }).Count -eq 1))
}
$shell = New-Object -ComObject WScript.Shell
$clockLnk = Get-ChildItem (Join-Path $box 'startmenu') -Filter 'Rel*Mond.lnk' | Select-Object -First 1
$l = $shell.CreateShortcut($clockLnk.FullName)
Check 'clock shortcut runs pythonw on iniciar.pyw' ($l.TargetPath -like '*pythonw.exe' -and $l.Arguments -eq "`"$local\RelogioMond\iniciar.pyw`"")
$gearLnk = Get-ChildItem (Join-Path $box 'startmenu') -Filter 'Central de Perif*ricos.lnk' | Select-Object -First 1
$l = $shell.CreateShortcut($gearLnk.FullName)
Check 'gear hub shortcut opens GearHub.exe with its icon' ($l.TargetPath -eq "$local\GearHub\GearHub.exe" -and $l.IconLocation -like "$local\GearHub\icone.ico*")
$acervoLnk = $shell.CreateShortcut((Join-Path $box 'startmenu\Acervo.lnk'))
Check 'acervo shortcut opens acervo.exe, no arguments' ($acervoLnk.TargetPath -eq "$acervoDir\acervo.exe" -and $acervoLnk.Arguments -eq '')
$orlaLnk = $shell.CreateShortcut((Join-Path $box 'startmenu\Orla.lnk'))
# the exe of Orla runs from where the setup put it and is still there afterwards (an antivirus that dislikes it removes it
# when it is opened); --quit shows no window, and with ORLA_HOME it leaves the copy the person uses alone
$env:ORLA_HOME = Join-Path $box 'orla-data'
Check 'orla opens from its folder and stays there' ((Run "$orlaDir\Orla.exe" @('--quit')) -eq 0 -and (Test-Path "$orlaDir\Orla.exe"))
Remove-Item Env:ORLA_HOME
Check 'orla shortcut opens Orla.exe of the version folder' ($orlaLnk.TargetPath -eq "$orlaDir\Orla.exe" -and $orlaLnk.Arguments -eq '')
$lemeLnk = $shell.CreateShortcut((Join-Path $box 'startmenu\Leme.lnk'))
# with LEME_HOME it is another Leme, and never speaks to the one the person uses
$env:LEME_HOME = Join-Path $box 'leme-data'
Check 'leme opens from its folder and stays there' ((Run "$lemeDir\Leme.exe" @('--quit')) -eq 0 -and (Test-Path "$lemeDir\Leme.exe"))
Remove-Item Env:LEME_HOME
Check 'leme shortcut opens Leme.exe of the version folder' ($lemeLnk.TargetPath -eq "$lemeDir\Leme.exe" -and $lemeLnk.Arguments -eq '')
$soLnk = $shell.CreateShortcut((Join-Path $box 'startmenu\Soleira.lnk'))
Check 'soleira shortcut opens Soleira.exe of the version folder' ($soLnk.TargetPath -eq "$soDir\Soleira.exe" -and $soLnk.Arguments -eq '')
$lumeLnk = $shell.CreateShortcut((Join-Path $box 'startmenu\Lume.lnk'))
Check 'lume shortcut opens Lume.exe with icon.ico' ($lumeLnk.TargetPath -eq "$local\Lume\Lume.exe" -and $lumeLnk.IconLocation -like "$local\Lume\icon.ico*")
$afLnk = $shell.CreateShortcut((Join-Path $box 'startmenu\Afinador.lnk'))
Check 'afinador shortcut opens afinador.exe of the version folder' ($afLnk.TargetPath -eq "$afDir\afinador.exe" -and $afLnk.Arguments -eq '' -and $afLnk.WorkingDirectory -eq $afDir)
$emojiLnk = $shell.CreateShortcut((Join-Path $box 'startmenu\Emojis da Ilha.lnk'))
Check 'island emoji shortcut opens IlhaEmoji.exe' ($emojiLnk.TargetPath -eq $emojiExe -and $emojiLnk.Arguments -eq '')

# ---- open both from what their shortcuts point to, off screen, with their data in throwaway folders inside the box
# (acervo --shots: its own off-screen photos, no tray; Lume --capture: the real window off screen, demo track)
$env:ACERVO_HOME = Join-Path $box 'acervo-data'; $env:ACERVO_NO_TRAY = '1'; $env:LUME_HOME = Join-Path $box 'lume-data'
try {
    $shots = Join-Path $box 'acervo-shots'
    $p = Start-Process $acervoLnk.TargetPath -ArgumentList "--shots `"$shots`"" -WorkingDirectory (Split-Path $acervoLnk.TargetPath) -PassThru
    if (-not $p.WaitForExit(180000)) { $p.Kill() }
    Check 'acervo opens from its shortcut (off screen, photos taken)' ($p.ExitCode -eq 0 -and @(Get-ChildItem $shots -Filter *.png -ErrorAction SilentlyContinue).Count -ge 5)
    $png = Join-Path $box 'lume-capture.png'
    $p = Start-Process $lumeLnk.TargetPath -ArgumentList "--capture `"$png`" --size 440x720 --demo" -WorkingDirectory (Split-Path $lumeLnk.TargetPath) -PassThru
    if (-not $p.WaitForExit(90000)) { $p.Kill() }
    Check 'lume opens from its shortcut (off screen, window captured)' ($p.ExitCode -eq 0 -and (Test-Path $png) -and (Get-Item $png).Length -gt 10000)
    # afinador --shots: its own off-screen photos, read-only, data in the box
    $env:AFINADOR_HOME = Join-Path $box 'afinador-data'
    $shots = Join-Path $box 'afinador-shots'
    $p = Start-Process $afLnk.TargetPath -ArgumentList "--shots `"$shots`"" -WorkingDirectory $afDir -PassThru
    if (-not $p.WaitForExit(240000)) { $p.Kill() }
    Check 'afinador opens from its shortcut (off screen, photos taken)' ($p.ExitCode -eq 0 -and @(Get-ChildItem $shots -Filter *.png -Recurse -ErrorAction SilentlyContinue).Count -ge 3)
    # island emoji --screenshot: the real window drawn off screen, in its test mode
    $env:ILHA_EMOJI_TEST_ROOT = Join-Path $box 'ilha-emoji-test'; $env:ILHA_EMOJI_HIDDEN = '1'
    $shots = Join-Path $box 'emoji-shots'
    $p = Start-Process $emojiLnk.TargetPath -ArgumentList "--screenshot `"$shots`"" -WorkingDirectory "$local\IlhaEmoji" -PassThru
    if (-not $p.WaitForExit(120000)) { $p.Kill() }
    Check 'island emoji opens from its shortcut (off screen, window drawn)' ($p.ExitCode -eq 0 -and @(Get-ChildItem $shots -Filter *.png -ErrorAction SilentlyContinue).Count -ge 1)
} finally {
    Remove-Item Env:ACERVO_HOME, Env:ACERVO_NO_TRAY, Env:LUME_HOME, Env:AFINADOR_HOME, Env:ILHA_EMOJI_TEST_ROOT, Env:ILHA_EMOJI_HIDDEN -ErrorAction SilentlyContinue
}

$ilha = [IO.File]::ReadAllText("$home2\.ilha\config.json") | ConvertFrom-Json
Check 'ilha config merged' ($ilha.tema -eq 'x' -and $ilha.colada -eq $true -and $ilha.language -eq 'en' -and $ilha.iniciarComWindows -eq $true)
$clock = [IO.File]::ReadAllText("$local\RelogioMond\dados\config.json") | ConvertFrom-Json
Check 'clock config' ($clock.formato24h -eq $false -and $clock.clima -eq $true -and [math]::Abs($clock.latitude + 8.0539) -lt 0.0001 -and $clock.idioma -eq 'en' -and $clock.iniciarComWindows -eq $false)
$gear = [IO.File]::ReadAllText("$home2\.gear-hub\settings.json") | ConvertFrom-Json
Check 'gear hub settings merged' ($gear.ramColor -eq 'fixed:#ff8800' -and $gear.startWithWindows -eq $true -and $gear.language -eq 'en')
$acervoCfg = [IO.File]::ReadAllText("$home2\.acervo\settings.json") | ConvertFrom-Json
Check 'acervo settings merged' ($acervoCfg.theme -eq 'x' -and $acervoCfg.startWithWindows -eq $true -and $acervoCfg.language -eq 'en')
$orlaCfg = [IO.File]::ReadAllText("$home2\.orla\config.json") | ConvertFrom-Json
Check 'orla settings merged' ($orlaCfg.frost -eq 0.6 -and $orlaCfg.lang -eq 'en')
$lemeCfg = [IO.File]::ReadAllText("$home2\.leme\settings.json") | ConvertFrom-Json
Check 'leme settings merged' ($lemeCfg.from_corner -eq $false -and $lemeCfg.layout[0][0] -eq 'sound' -and $lemeCfg.language -eq 'en')
$soCfg = [IO.File]::ReadAllText("$home2\.soleira\config.json") | ConvertFrom-Json
Check 'soleira settings merged' ($soCfg.favorites[0] -eq 'frosted' -and $soCfg.lang -eq 'en')
$lumeCfg = [IO.File]::ReadAllText("$box\roaming\Lume\config.json") | ConvertFrom-Json
Check 'lume config: only Settings.language changed' ($lumeCfg.Width -eq 480 -and $lumeCfg.Settings.alwaysOnTop -eq $true -and $lumeCfg.Settings.language -eq 'en')
$afCfg = [IO.File]::ReadAllText("$home2\.afinador\settings.json") | ConvertFrom-Json
Check 'afinador settings merged' ($afCfg.restore_point -eq $false -and $afCfg.language -eq 'en')
$emojiCfg = [IO.File]::ReadAllText("$home2\.ilha-emoji\settings.json") | ConvertFrom-Json
Check 'island emoji settings merged' ($emojiCfg.imported -eq 'x' -and $emojiCfg.language -eq 'en')

# ---- reinstall over it (an update), in English: the cursor backup from the first install must stay, and the
# shortcuts take the English names in place of the Portuguese ones
$backupBefore = [IO.File]::ReadAllText("$home2\.ilha-cursors\backup.json")
[IO.File]::WriteAllText("$local\RelogioMond\dados\keep.txt", 'x')
# the island's logos and headphone photos come from "Download images", never from the package
New-Item -ItemType Directory -Force "$local\Ilha\imagens\logos" | Out-Null
[IO.File]::WriteAllText("$local\Ilha\imagens\logos\claude-loop.png", 'logo')
# an older Acervo version folder, as Acervo's install.ps1 leaves none behind
New-Item -ItemType Directory -Force "$local\Acervo\0.9.0" | Out-Null
[IO.File]::WriteAllText("$local\Acervo\0.9.0\acervo.exe", 'old')
New-Item -ItemType Directory -Force "$local\Afinador\0.9.0" | Out-Null
[IO.File]::WriteAllText("$local\Afinador\0.9.0\afinador.exe", 'old')
New-Item -ItemType Directory -Force "$local\Orla\0.9.0" | Out-Null
[IO.File]::WriteAllText("$local\Orla\0.9.0\Orla.exe", 'old')
New-Item -ItemType Directory -Force "$local\Leme\0.9.0" | Out-Null
[IO.File]::WriteAllText("$local\Leme\0.9.0\Leme.exe", 'old')
New-Item -ItemType Directory -Force "$local\Soleira\0.1.0" | Out-Null
[IO.File]::WriteAllText("$local\Soleira\0.1.0\Soleira.exe", 'old')
# the item Soleira itself puts in the Start menu, and its piece held as Explorer holds it: mapped as an image, not run
$l = $shell.CreateShortcut((Join-Path $box 'startmenu\Give the Windows taskbar back.lnk')); $l.TargetPath = "$soDir\Soleira.exe"; $l.Arguments = '--restore'; $l.Save()
Add-Type -Namespace Glow -Name Lib -MemberDefinition '[DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr LoadLibraryEx(string f, IntPtr h, uint flags); [DllImport("kernel32.dll")] public static extern bool FreeLibrary(IntPtr h);'
$held = [Glow.Lib]::LoadLibraryEx("$soDir\soleira_tap.dll", [IntPtr]::Zero, 1)
$refused = $false; try { [IO.File]::Delete("$soDir\soleira_tap.dll") } catch { $refused = $true }
Check 'the piece of soleira is held, as Explorer does' ($held -ne [IntPtr]::Zero -and $refused)
Check 'reinstall exit 0' ((Run $exe @('--install-silent', "`"$options`"", '--lang', 'en')) -eq 0)
$names = (Get-ChildItem (Join-Path $box 'startmenu') -Filter *.lnk).Name
Check 'English shortcuts replace the Portuguese ones' (@($names | Where-Object { $_ -ne 'Give the Windows taskbar back.lnk' }).Count -eq 11 -and $names -contains 'Soleira.lnk' -and $names -contains 'Leme.lnk' -and $names -contains 'Orla.lnk' -and $names -contains 'Island Emoji.lnk' -and $names -contains 'Afinador.lnk' -and $names -contains 'Acervo.lnk' -and $names -contains 'Lume.lnk' -and $names -contains 'Island.lnk' -and $names -contains 'Mond Clock.lnk' -and $names -contains 'Living Wallpaper.lnk' -and $names -contains 'Gear Hub.lnk')
Check 'backup kept on reinstall' ([IO.File]::ReadAllText("$home2\.ilha-cursors\backup.json") -eq $backupBefore)
Check 'clock dados kept on reinstall' (Test-Path "$local\RelogioMond\dados\keep.txt")
Check 'island images kept on reinstall' ((Test-Path "$local\Ilha\imagens\logos\claude-loop.png") -and (Test-Path "$local\Ilha\Ilha.exe"))
Check 'older Acervo version folder removed on reinstall' (-not (Test-Path "$local\Acervo\0.9.0") -and (Test-Path "$acervoDir\acervo.exe"))
Check 'older Afinador version folder removed on reinstall' (-not (Test-Path "$local\Afinador\0.9.0") -and (Test-Path "$afDir\afinador.exe"))
Check 'older Orla version folder removed on reinstall' (-not (Test-Path "$local\Orla\0.9.0") -and (Test-Path "$orlaDir\Orla.exe"))
Check 'older Leme version folder removed on reinstall' (-not (Test-Path "$local\Leme\0.9.0") -and (Test-Path "$lemeDir\Leme.exe"))
Check 'soleira reinstalled with its piece in use, older version folder removed' (-not (Test-Path "$local\Soleira\0.1.0") -and (Test-Path "$soDir\Soleira.exe") -and (Test-Path "$soDir\soleira_tap.dll"))
# the old one is let go first, or Windows answers with the copy it already has and the new file is not held
[void][Glow.Lib]::FreeLibrary($held)
$held = [Glow.Lib]::LoadLibraryEx("$soDir\soleira_tap.dll", [IntPtr]::Zero, 1)
$refused = $false; try { [IO.File]::Delete("$soDir\soleira_tap.dll") } catch { $refused = $true }
Check 'the new piece of soleira is held too' $refused
Check 'island emoji still applied after the reinstall' ((EmojiState) -like 'applied*')
Check 'reinstall did not apply the emoji again (already swapped)' (@(Select-String -Path (Join-Path $box 'DesktopGlow\setup.log') -Pattern 'ilha emoji apply:').Count -eq 1)

# ---- uninstall with the copied uninstaller
Check 'uninstall exit 0' ((Run $un @('--uninstall-silent')) -eq 0)
Check 'ilha removed' (-not (Test-Path "$local\Ilha"))
Check 'fundo vivo removed' (-not (Test-Path "$local\FundoVivo"))
Check 'clock removed, dados kept' ((Test-Path "$local\RelogioMond\dados\config.json") -and -not (Test-Path "$local\RelogioMond\app"))
Check 'cursors removed' (-not (Test-Path "$home2\.ilha-cursors"))
Check 'gear hub removed' (-not (Test-Path "$local\GearHub"))
Check 'acervo removed' (-not (Test-Path "$local\Acervo"))
Check 'lume removed' (-not (Test-Path "$local\Lume"))
Check 'afinador removed' (-not (Test-Path "$local\Afinador"))
Check 'orla removed' (-not (Test-Path "$local\Orla"))
Check 'Run Orla removed' ($null -eq (RegValue $run 'Orla'))
Check 'leme removed, with its Run entry' (-not (Test-Path "$local\Leme") -and $null -eq (RegValue $run 'Leme'))
Check 'soleira removed with its piece in use, and its Run entry' (-not (Test-Path "$local\Soleira") -and $null -eq (RegValue $run 'Soleira'))
Check 'island emoji removed' (-not (Test-Path "$local\IlhaEmoji"))
$env:ILHA_EMOJI_TEST_ROOT = Join-Path $box 'ilha-emoji-test'
$reverted = (Get-Content (Join-Path $box 'DesktopGlow\setup.log') -Raw) -match 'ilha emoji revert \(applied[^)]*\): 0'
Remove-Item Env:ILHA_EMOJI_TEST_ROOT -ErrorAction SilentlyContinue
Check 'island emoji gave the original back before leaving (revert exit 0)' $reverted
Check 'Run Acervo removed' ($null -eq (RegValue $run 'Acervo'))
Check 'priority tasks removed' (-not (TaskExists 'Ilha') -and -not (TaskExists 'Fundo Vivo') -and -not (TaskExists 'Gear Hub'))
Check 'Run entries removed' (($null -eq (RegValue $run 'Ilha')) -and ($null -eq (RegValue $run 'FundoVivo')) -and ($null -eq (RegValue $run 'GearHub')))
Check 'pointers restored (default)' ((RegValue 'Control Panel\Cursors' 'Arrow') -eq '')
Check 'schemes unlisted' (($null -eq (RegValue 'Control Panel\Cursors\Schemes' 'Ilha preto')) -and ($null -eq (RegValue 'Control Panel\Cursors\Schemes' 'Ilha branco')))
Check 'Settings > Apps entry removed' ($null -eq (RegValue $uk 'DisplayName'))
Check 'shortcuts removed' (-not (Get-ChildItem (Join-Path $box 'startmenu') -Filter *.lnk) -and -not (Get-ChildItem (Join-Path $box 'desktop') -Filter *.lnk))
Check 'ilha settings kept' (Test-Path "$home2\.ilha\config.json")
Check 'gear hub settings kept' (Test-Path "$home2\.gear-hub\settings.json")
Check 'acervo data kept (~\.acervo)' (Test-Path "$home2\.acervo\settings.json")
Check 'lume data kept (%APPDATA%\Lume, %LOCALAPPDATA%\Lume)' ((Test-Path "$box\roaming\Lume\config.json") -and (Test-Path "$box\roaming\Lume\history.json") -and (Test-Path "$box\local\Lume\keep.txt"))
Check 'afinador data kept (~\.afinador)' ((Test-Path "$home2\.afinador\settings.json") -and (Test-Path "$home2\.afinador\store.json"))
Check 'island emoji settings kept (~\.ilha-emoji)' (Test-Path "$home2\.ilha-emoji\settings.json")
Check 'orla data kept (~\.orla)' ((Test-Path "$home2\.orla\config.json") -and (Test-Path "$home2\.orla\spending.json") -and (Test-Path "$home2\.orla\history"))

Check 'leme settings kept (~\.leme)' (Test-Path "$home2\.leme\settings.json")
Check 'soleira styles kept (~\.soleira)' (Test-Path "$home2\.soleira\config.json")

# ---- only Orla again, and this time the answer to "delete the keys and the history?" is yes (in the sandbox ORLA_HOME
# points at the box, and with it Orla.exe leaves the keys and the Run entry of this PC alone)
$only = [ordered]@{ ilha = $false; relogio = $false; fundoVivo = $false; cursors = $false; gearHub = $false; acervo = $false; lume = $false; afinador = $false; ilhaEmoji = $false; leme = $false; orla = $true;  orlaStartup = $false; launchWhenDone = $false }
[IO.File]::WriteAllText($options, ($only | ConvertTo-Json))
Check 'orla alone: install exit 0' ((Run $exe @('--install-silent', "`"$options`"", '--lang', 'pt')) -eq 0)
Check 'soleira does not come unless it is asked for' (-not (Test-Path "$local\Soleira"))
Check 'orla alone: no Run entry when start with Windows is off' ((Test-Path "$orlaDir\Orla.exe") -and $null -eq (RegValue $run 'Orla'))
Check 'orla alone: uninstall with the wipe exit 0' ((Run $un @('--uninstall-silent', '--wipe-orla')) -eq 0)
Check 'orla alone: gone, with its settings and history' (-not (Test-Path "$local\Orla") -and -not (Test-Path "$home2\.orla"))

$lines.Add($(if ($failed -eq 0) { 'all passed' } else { "$failed failed" }))
$lines.Add('')
$lines.Add('--- setup.log')
Get-Content (Join-Path $box 'DesktopGlow\setup.log') -Encoding UTF8 | ForEach-Object { $lines.Add($_) }
[IO.File]::WriteAllLines($report, $lines)
Remove-Item $regRoot -Recurse -Force -ErrorAction SilentlyContinue
if (-not $emojiTestKeyBefore) { Remove-Item $emojiTestKey -Recurse -Force -ErrorAction SilentlyContinue }
$ErrorActionPreference = 'Continue'  # schtasks says "not found" on stderr
foreach ($n in @('Ilha', 'Relogio Mond', 'Fundo Vivo', 'Gear Hub')) {
    schtasks /delete /tn "Desktop Glow Sandbox - $n" /f 2>$null | Out-Null
    schtasks /delete /tn "PWB-Sandbox $n" /f 2>$null | Out-Null
}
Write-Host "Sandbox test: $(if ($failed -eq 0) { 'all passed' } else { "$failed failed" }) (report in $report)"
