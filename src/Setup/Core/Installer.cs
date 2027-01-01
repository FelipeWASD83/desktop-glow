using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json.Nodes;
using Microsoft.Win32;

namespace DesktopGlowSetup.Core;

public enum StepState { Waiting, Running, Done, Failed, Skipped }

/// <summary>What the screens listen to while the install or the uninstall runs (raised on a worker thread).</summary>
public interface IProgressSink
{
    void Component(ComponentId c, StepState state, string? detail);
    void Overall(double fraction, string text);
}

/// <summary>Names that appear on the PC: shortcuts and Run entries (the same names the apps' own tools use).</summary>
public static class Names
{
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DesktopGlow";
    public const string DisplayName = "Desktop Glow";

    public static string? RunValue(ComponentId c) => c switch
    {
        ComponentId.Ilha => "Ilha",
        ComponentId.Relogio => "RelogioMond",
        ComponentId.FundoVivo => "FundoVivo",
        ComponentId.GearHub => "GearHub",
        // the same value Acervo's install.ps1 and its own setting write, pointing at acervo-tray.exe
        ComponentId.Acervo => "Acervo",
        // the same value Orla's install.ps1 and its own setting write
        ComponentId.Orla => "Orla",
        // the same value Leme's install.ps1 and its own setting write
        ComponentId.Leme => "Leme",
        // the same value Soleira's install.ps1 and its own setting write
        ComponentId.Soleira => "Soleira",
        _ => null,
    };

    /// <summary>The shortcut in the language of the setup's screens (the apps' names are translated in English).</summary>
    public static string? ShortcutName(ComponentId c) => ShortcutName(c, Text.English);

    public static string? ShortcutName(ComponentId c, bool english) => c switch
    {
        ComponentId.Ilha => english ? "Island.lnk" : "Ilha.lnk",
        ComponentId.Relogio => english ? "Mond Clock.lnk" : "Relógio Mond.lnk",
        ComponentId.FundoVivo => english ? "Living Wallpaper.lnk" : "Fundo Vivo.lnk",
        ComponentId.GearHub => english ? "Gear Hub.lnk" : "Central de Periféricos.lnk",
        // the names their own install.ps1 use; the apps have the same name in both languages
        ComponentId.Acervo => "Acervo.lnk",
        ComponentId.Lume => "Lume.lnk",
        ComponentId.Afinador => "Afinador.lnk",
        ComponentId.Orla => "Orla.lnk",
        ComponentId.Leme => "Leme.lnk",
        ComponentId.Soleira => "Soleira.lnk",
        // the name its install.ps1 gives it: "Emojis da Ilha" on a Portuguese Windows, "Island Emoji" on the others
        ComponentId.IlhaEmoji => english ? "Island Emoji.lnk" : "Emojis da Ilha.lnk",
        _ => null,
    };

    /// <summary>Both languages: a reinstall in the other one, or the uninstaller, must find the shortcut either way.</summary>
    public static IEnumerable<string> ShortcutNames(ComponentId c) =>
        new[] { ShortcutName(c, false), ShortcutName(c, true) }.OfType<string>().Distinct();
}

public sealed class Installer
{
    readonly Payload _payload;
    readonly InstallOptions _o;
    readonly IUserRegistry _reg;
    readonly IProgressSink _sink;
    long _totalBytes, _doneBytes;
    double _prereqWeight;

    public Dictionary<ComponentId, string> Errors { get; } = new();
    public List<ComponentId> Installed { get; } = new();
    /// <summary>A line shown under an app that did install, for something the person should know (the emoji swap).</summary>
    readonly Dictionary<ComponentId, string> _notes = new();

    public Installer(Payload payload, InstallOptions options, IUserRegistry reg, IProgressSink sink)
    {
        _payload = payload;
        _o = options;
        _reg = reg;
        _sink = sink;
    }

    public void Run()
    {
        var selected = _o.Selected.ToList();
        Log.Write($"install {string.Join(", ", selected)} (pack {_payload.Manifest.Pack}, sandbox {Paths.Sandbox})");
        foreach (var c in Components.All) _sink.Component(c, selected.Contains(c) ? StepState.Waiting : StepState.Skipped, null);

        _totalBytes = selected.Sum(c => _payload.Manifest.Components.TryGetValue(Components.Key(c), out var p) ? p.Bytes : 0);
        var missing = MissingPrerequisites(selected);
        // a winget install takes a while; give each one the weight of ~40 MB so the bar does not stall at 0
        _prereqWeight = 40L << 20;
        _totalBytes += (long)(_prereqWeight * missing.Count);

        var stillMissing = new HashSet<Prerequisite>();
        foreach (var p in missing)
        {
            _sink.Overall(Fraction(), Text.T("progress.prereq", Text.T("prereq." + p)));
            bool ok = false;
            if (_o.InstallMissing && !Paths.Sandbox) ok = Prerequisites.Install(p).Ok;
            if (!ok) stillMissing.Add(p);
            _doneBytes += (long)_prereqWeight;
        }

        using var zip = _payload.OpenZip();
        foreach (var c in selected)
        {
            var lacking = Components.Needs(c).Where(stillMissing.Contains).ToList();
            if (lacking.Count > 0 && !Paths.Sandbox)
            {
                Fail(c, Text.T("error.missing", string.Join(", ", lacking.Select(p => Text.T("prereq." + p)))));
                _doneBytes += _payload.Manifest.Components[Components.Key(c)].Bytes;
                continue;
            }
            _sink.Component(c, StepState.Running, null);
            _sink.Overall(Fraction(), Text.T("progress.installing", Text.T("app." + Components.Key(c))));
            try
            {
                switch (c)
                {
                    case ComponentId.Ilha: InstallIlha(zip); break;
                    case ComponentId.Relogio: InstallRelogio(zip); break;
                    case ComponentId.FundoVivo: InstallFundoVivo(zip); break;
                    case ComponentId.GearHub: InstallGearHub(zip); break;
                    case ComponentId.Acervo: InstallAcervo(zip); break;
                    case ComponentId.Lume: InstallLume(zip); break;
                    case ComponentId.Afinador: InstallAfinador(zip); break;
                    case ComponentId.IlhaEmoji: InstallIlhaEmoji(zip); break;
                    case ComponentId.Orla: InstallOrla(zip); break;
                    case ComponentId.Leme: InstallLeme(zip); break;
                    case ComponentId.Soleira: InstallSoleira(zip); break;
                    default: InstallCursors(zip); break;
                }
                Installed.Add(c);
                _sink.Component(c, StepState.Done, _notes.GetValueOrDefault(c));
                Log.Write($"{c}: ok");
            }
            catch (Exception e)
            {
                Fail(c, e.Message);
                Log.Write($"{c}: {e}");
            }
        }

        if (Installed.Count > 0)
        {
            _sink.Overall(Fraction(), Text.T("progress.finishing"));
            try { WriteUninstaller(); }
            catch (Exception e) { Log.Write("uninstaller: " + e); }
        }
        if (_o.LaunchWhenDone) Launch();
        _sink.Overall(1, Errors.Count == 0 ? Text.T("progress.done") : Text.T("progress.doneWithErrors"));
        Log.Write($"install finished, {Installed.Count} ok, {Errors.Count} failed");
    }

    public static List<Prerequisite> MissingPrerequisites(IEnumerable<ComponentId> selected) =>
        selected.SelectMany(Components.Needs).Distinct().Where(p => !Prerequisites.IsInstalled(p)).ToList();

    void Fail(ComponentId c, string message)
    {
        Errors[c] = message;
        _sink.Component(c, StepState.Failed, message);
    }

    double Fraction() => _totalBytes <= 0 ? 0 : Math.Clamp((double)_doneBytes / _totalBytes, 0, 1);

    // ---- the ten components

    void InstallIlha(ZipArchive zip)
    {
        Processes.CloseIlha();
        // imagens\ holds the Claude and GPT logo animations and the headphone photos: third party brands, so the
        // public package never carries them, and the island's "Download images" or its own instalar.ps1 put them
        // there. Emptying it wiped the Claude animations on his PC (30/12/2026); the island's updater keeps it too.
        Extract(zip, "ilha/", Paths.Ilha, keep: new[] { "imagens" });
        Json.Merge(Paths.IlhaConfig, new Dictionary<string, JsonNode?>
        {
            ["iniciarComWindows"] = _o.IlhaStartup,
            ["colada"] = _o.IlhaDocked,
            ["language"] = _o.AppLanguage,
        });
        string exe = Path.Combine(Paths.Ilha, "Ilha.exe");
        // The installed ilha writes its Run entry itself when it opens; written here too so it is right even if
        // the person does not open it now.
        Startup(ComponentId.Ilha, _o.IlhaStartup, $"\"{exe}\"");
        string icon = Path.Combine(Paths.Ilha, "icone.ico");
        Shortcuts(ComponentId.Ilha, exe, "", Paths.Ilha, File.Exists(icon) ? icon : exe, Text.T("desc.ilha"));
    }

    void InstallRelogio(ZipArchive zip)
    {
        string pythonw = Prerequisites.FindPythonw() ?? (Paths.Sandbox ? @"C:\Python\pythonw.exe" : throw new InvalidOperationException(Text.T("error.missing", Text.T("prereq.Python"))));
        Processes.CloseRelogio();
        // dados\ has the clock's config and update state, fontes\ the Anurati it downloads on the first start
        Extract(zip, "relogio/", Paths.Relogio, keep: new[] { "dados", "fontes" });
        var config = new Dictionary<string, JsonNode?>
        {
            ["iniciarComWindows"] = _o.RelogioStartup,
            ["idioma"] = _o.AppLanguage,
            ["formato24h"] = _o.Relogio24h,
            ["clima"] = _o.RelogioWeather,
        };
        if (_o.Latitude is double lat && _o.Longitude is double lon)
        {
            config["latitude"] = Math.Round(lat, 4);
            config["longitude"] = Math.Round(lon, 4);
        }
        Json.Merge(Path.Combine(Paths.Relogio, "dados", "config.json"), config);
        string script = Path.Combine(Paths.Relogio, "iniciar.pyw");
        Startup(ComponentId.Relogio, _o.RelogioStartup, $"\"{pythonw}\" \"{script}\"");
        Shortcuts(ComponentId.Relogio, pythonw, $"\"{script}\"", Paths.Relogio, Path.Combine(Paths.Relogio, "icone", "icone.ico"), Text.T("desc.relogio"));
    }

    void InstallFundoVivo(ZipArchive zip)
    {
        Processes.CloseFundoVivo();
        Extract(zip, "fundovivo/", Paths.FundoVivo, keep: Array.Empty<string>());
        string exe = Path.Combine(Paths.FundoVivo, "FundoVivo.exe");
        Startup(ComponentId.FundoVivo, _o.FundoVivoStartup, $"\"{exe}\" --engine");
        Shortcuts(ComponentId.FundoVivo, exe, "", Paths.FundoVivo, exe, Text.T("desc.fundovivo"));
    }

    void InstallGearHub(ZipArchive zip)
    {
        Processes.CloseGearHub();
        // its settings, profiles, log and update state live in ~\.gear-hub, outside the folder
        Extract(zip, "gearhub/", Paths.GearHub, keep: Array.Empty<string>());
        Json.Merge(Paths.GearHubConfig, new Dictionary<string, JsonNode?>
        {
            ["startWithWindows"] = _o.GearHubStartup,
            ["language"] = _o.AppLanguage,
        });
        string exe = Path.Combine(Paths.GearHub, "GearHub.exe");
        // the same command the installed Gear Hub writes for itself when it opens
        Startup(ComponentId.GearHub, _o.GearHubStartup, $"\"{exe}\" --tray");
        string icon = Path.Combine(Paths.GearHub, "icone.ico");
        Shortcuts(ComponentId.GearHub, exe, "", Paths.GearHub, File.Exists(icon) ? icon : exe, Text.T("desc.gearhub"));
    }

    /// <summary>
    /// Acervo in the layout its own install.ps1 makes, so its assisted updater keeps working: Programs\Acervo\&lt;version&gt;
    /// with only acervo.exe and acervo-tray.exe, older version folders removed, the Start menu shortcut "Acervo.lnk" and
    /// the Run value "Acervo" (the tray watcher, quoted, no arguments) pointing into it. An antivirus behaviour detector
    /// flagged Acervo's exe when Acervo's own updater unpacked and opened it (acervo/CLAUDE.md); this setup doing the
    /// same was tested on 10/12/2026 and was not flagged (desktop-glow/CLAUDE.md, ferramentas\test-antivirus.ps1).
    /// </summary>
    void InstallAcervo(ZipArchive zip)
    {
        Processes.CloseAcervo();
        // the app keeps the Run entry in step with startWithWindows each time it opens
        Json.Merge(Paths.AcervoConfig, new Dictionary<string, JsonNode?>
        {
            ["startWithWindows"] = _o.AcervoStartup,
            ["language"] = _o.AppLanguage,
        });
        string version = _payload.Manifest.Components[Components.Key(ComponentId.Acervo)].Version;
        string dest = Path.Combine(Paths.Acervo, version);
        // the package also carries LICENSE and install.ps1; install.ps1 copies only the two exes, and so does this
        string stage = Path.Combine(Paths.Temp, "acervo");
        Extract(zip, "acervo/", stage, keep: Array.Empty<string>());
        Directory.CreateDirectory(dest);
        foreach (string f in new[] { "acervo.exe", "acervo-tray.exe" })
        {
            string from = Path.Combine(stage, f);
            if (!File.Exists(from)) throw new InvalidDataException("acervo/" + f);
            Retry(() => File.Copy(from, Path.Combine(dest, f), overwrite: true));
        }
        try { Directory.Delete(stage, recursive: true); } catch (Exception e) { Log.Write("acervo stage: " + e.Message); }
        foreach (string old in Directory.EnumerateDirectories(Paths.Acervo))
        {
            string name = Path.GetFileName(old);
            if (name != version && System.Text.RegularExpressions.Regex.IsMatch(name, @"^\d+\.\d+\.\d+"))
                try { Directory.Delete(old, recursive: true); } catch (Exception e) { Log.Write($"acervo {name}: {e.Message}"); }
        }

        string exe = Path.Combine(dest, "acervo.exe");
        // no priority task: an Acervo update moves the exe to a new version folder and a task would keep the old path
        Startup(ComponentId.Acervo, _o.AcervoStartup, $"\"{Path.Combine(dest, "acervo-tray.exe")}\"", priority: false);
        Shortcuts(ComponentId.Acervo, exe, "", dest, exe, Text.T("desc.acervo"));
        AntivirusProbe(dest);
    }

    /// <summary>
    /// ferramentas\test-antivirus.ps1 only (sandbox, DESKTOPGLOW_ACERVO_PROBE set to a folder): this setup itself opens
    /// the Acervo it just installed, off screen (acervo.exe --shots), the "unpack and open" chain an antivirus behaviour
    /// detector flagged in Acervo's own updater. The test passes ACERVO_HOME and ACERVO_NO_TRAY in the environment.
    /// </summary>
    static void AntivirusProbe(string dest)
    {
        string? shots = Environment.GetEnvironmentVariable("DESKTOPGLOW_ACERVO_PROBE");
        if (!Paths.Sandbox || string.IsNullOrEmpty(shots)) return;
        var info = new ProcessStartInfo(Path.Combine(dest, "acervo.exe")) { UseShellExecute = false, WorkingDirectory = dest };
        info.ArgumentList.Add("--shots");
        info.ArgumentList.Add(shots);
        try
        {
            using var p = Process.Start(info);
            if (p == null) { Log.Write("probe: acervo did not start"); return; }
            if (!p.WaitForExit(180_000)) { p.Kill(); Log.Write("probe: acervo still running after 180 s"); return; }
            Log.Write($"probe: acervo exit {p.ExitCode}");
        }
        catch (Exception e) { Log.Write("probe: " + e.Message); }
    }

    void InstallLume(ZipArchive zip)
    {
        Processes.CloseLume();
        // like its install.ps1: the folder is emptied and refilled; history and settings live in %APPDATA%\Lume
        Extract(zip, "lume/", Paths.Lume, keep: Array.Empty<string>());
        Json.MergeChild(Paths.LumeConfig, "Settings", new Dictionary<string, JsonNode?> { ["language"] = _o.AppLanguage });
        string exe = Path.Combine(Paths.Lume, "Lume.exe");
        string icon = Path.Combine(Paths.Lume, "icon.ico");
        Shortcuts(ComponentId.Lume, exe, "", Paths.Lume, File.Exists(icon) ? icon : exe, Text.T("desc.lume"));
    }

    /// <summary>
    /// Afinador in the layout its own install.ps1 makes, so its assisted updater keeps working:
    /// Programs\Afinador\&lt;version&gt; with only afinador.exe and afinador-bench.exe, older version folders removed, the
    /// shortcut "Afinador.lnk" (its name in both languages). Like its install.ps1, the pending "measure RAM at the next
    /// sign-in" task is cancelled (it pointed at a version folder). Nothing in Windows changes until the person picks
    /// items in the app.
    /// </summary>
    void InstallAfinador(ZipArchive zip)
    {
        Processes.CloseAfinador();
        Json.Merge(Paths.AfinadorConfig, new Dictionary<string, JsonNode?> { ["language"] = _o.AppLanguage });
        string version = _payload.Manifest.Components[Components.Key(ComponentId.Afinador)].Version;
        string dest = Path.Combine(Paths.Afinador, version);
        CopyFromPackage(zip, "afinador", dest, new[] { "afinador.exe", "afinador-bench.exe" }, Array.Empty<string>());
        RemoveOtherVersions(Paths.Afinador, version);
        Processes.RemoveAfinadorBootTask();
        string exe = Path.Combine(dest, "afinador.exe");
        Shortcuts(ComponentId.Afinador, exe, "", dest, exe, Text.T("desc.afinador"));
    }

    /// <summary>
    /// Orla in the layout its own install.ps1 makes, so its assisted updater keeps working: Programs\Orla\&lt;version&gt;
    /// with only Orla.exe, older version folders removed, the shortcut "Orla.lnk" (its name in both languages) and the Run
    /// value "Orla" (--startup: it waits in the background). Settings, history and keys are never touched by an install.
    /// </summary>
    void InstallOrla(ZipArchive zip)
    {
        Processes.CloseOrla();
        Json.Merge(Paths.OrlaConfig, new Dictionary<string, JsonNode?> { ["lang"] = _o.AppLanguage });
        string version = _payload.Manifest.Components[Components.Key(ComponentId.Orla)].Version;
        string dest = Path.Combine(Paths.Orla, version);
        CopyFromPackage(zip, "orla", dest, new[] { "Orla.exe" }, Array.Empty<string>());
        RemoveOtherVersions(Paths.Orla, version);
        string exe = Path.Combine(dest, "Orla.exe");
        // no priority task: an update moves the exe to a new version folder and a task would keep the old path
        Startup(ComponentId.Orla, _o.OrlaStartup, $"\"{exe}\" --startup", priority: false);
        Shortcuts(ComponentId.Orla, exe, "", dest, exe, Text.T("desc.orla"));
    }

    /// <summary>
    /// Leme in the layout its own install.ps1 makes, so its assisted updater keeps working: Programs\Leme\&lt;version&gt;
    /// with only Leme.exe, older version folders removed, the shortcut "Leme.lnk" (its name in both languages) and the Run
    /// value "Leme" (--startup: it waits in the background). The arrangement of the blocks and the other settings stay.
    /// </summary>
    void InstallLeme(ZipArchive zip)
    {
        Processes.CloseLeme();
        // absent = follows Windows (the app does not know "auto")
        Json.Merge(Paths.LemeConfig, new Dictionary<string, JsonNode?> { ["language"] = _o.AppLanguage == "auto" ? null : _o.AppLanguage });
        string version = _payload.Manifest.Components[Components.Key(ComponentId.Leme)].Version;
        string dest = Path.Combine(Paths.Leme, version);
        CopyFromPackage(zip, "leme", dest, new[] { "Leme.exe" }, Array.Empty<string>());
        RemoveOtherVersions(Paths.Leme, version);
        string exe = Path.Combine(dest, "Leme.exe");
        // no priority task, for the same reason as Orla
        Startup(ComponentId.Leme, _o.LemeStartup, $"\"{exe}\" --startup", priority: false);
        Shortcuts(ComponentId.Leme, exe, "", dest, exe, Text.T("desc.leme"));
    }

    /// <summary>
    /// Soleira in the layout its own install.ps1 makes, so its assisted updater keeps working: Programs\Soleira\&lt;version&gt;
    /// with Soleira.exe and soleira_tap.dll, older version folders removed, the shortcut "Soleira.lnk" and the Run value
    /// "Soleira" (--startup). Explorer keeps the dll loaded until it restarts: a copy in use is moved out of the way first.
    /// </summary>
    void InstallSoleira(ZipArchive zip)
    {
        Processes.CloseSoleira();
        Json.Merge(Paths.SoleiraConfig, new Dictionary<string, JsonNode?> { ["lang"] = _o.AppLanguage });
        string version = _payload.Manifest.Components[Components.Key(ComponentId.Soleira)].Version;
        string dest = Path.Combine(Paths.Soleira, version);
        InUse.Release(Path.Combine(dest, InUse.SoleiraPiece));
        CopyFromPackage(zip, "soleira", dest, new[] { "Soleira.exe", InUse.SoleiraPiece }, Array.Empty<string>());
        foreach (string piece in Directory.EnumerateFiles(Paths.Soleira, InUse.SoleiraPiece, SearchOption.AllDirectories).ToList())
            if (!Paths.IsInside(piece, dest)) InUse.Release(piece);
        RemoveOtherVersions(Paths.Soleira, version);
        string exe = Path.Combine(dest, "Soleira.exe");
        // no priority task, for the same reason as Orla
        Startup(ComponentId.Soleira, _o.SoleiraStartup, $"\"{exe}\" --startup", priority: false);
        Shortcuts(ComponentId.Soleira, exe, "", dest, exe, Text.T("desc.soleira"));
        _notes[ComponentId.Soleira] = Text.T("note.soleiraBack");
    }

    /// <summary>
    /// Island Emoji where its install.ps1 puts it (Programs\IlhaEmoji: the exe, README, the licenses with the Twemoji
    /// credit, the changelog) and its shortcut. With "swap the emoji" on, IlhaEmoji.exe apply runs at the end: the
    /// app asks Windows for permission itself (one prompt) and keeps the original value to give back. Cancelling the
    /// prompt is not an error: the app is installed and can swap later.
    /// </summary>
    void InstallIlhaEmoji(ZipArchive zip)
    {
        Processes.CloseIlhaEmoji();
        // absent = follows Windows (the app does not know "auto")
        Json.Merge(Paths.IlhaEmojiConfig, new Dictionary<string, JsonNode?> { ["language"] = _o.AppLanguage == "auto" ? null : _o.AppLanguage });
        CopyFromPackage(zip, "ilhaemoji", Paths.IlhaEmoji, new[] { "IlhaEmoji.exe", "LICENSE-GRAPHICS.txt" }, new[] { "README.md", "LICENSE", "CHANGELOG.md" });
        string exe = Path.Combine(Paths.IlhaEmoji, "IlhaEmoji.exe");
        Shortcuts(ComponentId.IlhaEmoji, exe, "", Paths.IlhaEmoji, exe, Text.T("desc.ilhaemoji"));
        if (!_o.IlhaEmojiApply) return;

        string state = IlhaEmojiState(exe);
        if (state is "applied" or "applied-pending-logon") { _notes[ComponentId.IlhaEmoji] = Text.T("note.emojiAlready"); return; }
        _sink.Overall(Fraction(), Text.T("progress.emoji"));
        var (code, output) = Processes.RunTool(exe, "apply", IlhaEmojiEnv(), 600_000);
        Log.Write($"ilha emoji apply: {code} {output}");
        _notes[ComponentId.IlhaEmoji] = Text.T(code switch { 0 => "note.emojiApplied", 3 => "note.emojiCancelled", _ => "note.emojiFailed" });
    }

    /// <summary>The app's own test mode in the sandbox (a test registry key and folder, no admin prompt); nothing outside it.</summary>
    internal static Dictionary<string, string>? IlhaEmojiEnv() =>
        Paths.Sandbox ? new Dictionary<string, string> { ["ILHA_EMOJI_TEST_ROOT"] = Paths.Ensure(Paths.IlhaEmojiTestRoot) } : null;

    /// <summary>IlhaEmoji.exe status --json: "original", "applied", "applied-pending-logon", "reverted-pending-logon",
    /// "undone-by-windows" or "broken"; "" when it could not tell.</summary>
    internal static string IlhaEmojiState(string exe)
    {
        if (!File.Exists(exe)) return "";
        var (code, output) = Processes.RunTool(exe, "status --json", IlhaEmojiEnv(), 30_000);
        if (code != 0) { Log.Write($"ilha emoji status: {code} {output}"); return ""; }
        try { return (JsonNode.Parse(output)?["state"]?.GetValue<string>()) ?? ""; }
        catch (Exception e) { Log.Write("ilha emoji status: " + e.Message + " " + output); return ""; }
    }

    /// <summary>Unpacks one app's package into the scratch folder and copies only the files its own install.ps1
    /// copies into <paramref name="dest"/> (the rest of the folder is left as it is, as install.ps1 does).</summary>
    void CopyFromPackage(ZipArchive zip, string key, string dest, string[] required, string[] optional)
    {
        string stage = Path.Combine(Paths.Temp, key);
        Extract(zip, key + "/", stage, keep: Array.Empty<string>());
        Directory.CreateDirectory(dest);
        foreach (string f in required.Concat(optional))
        {
            string from = Path.Combine(stage, f);
            if (!File.Exists(from))
            {
                if (required.Contains(f)) throw new InvalidDataException(key + "/" + f);
                continue;
            }
            Retry(() => File.Copy(from, Path.Combine(dest, f), overwrite: true));
        }
        try { Directory.Delete(stage, recursive: true); } catch (Exception e) { Log.Write($"{key} stage: {e.Message}"); }
    }

    static void RemoveOtherVersions(string root, string version)
    {
        foreach (string old in Directory.EnumerateDirectories(root))
        {
            string name = Path.GetFileName(old);
            if (name != version && System.Text.RegularExpressions.Regex.IsMatch(name, @"^\d+\.\d+\.\d+"))
                try { Directory.Delete(old, recursive: true); } catch (Exception e) { Log.Write($"{Path.GetFileName(root)} {name}: {e.Message}"); }
        }
    }

    void InstallCursors(ZipArchive zip)
    {
        Extract(zip, "cursors/", Paths.Cursors, keep: new[] { "backup.json" });
        var manifest = Json.Read<CursorManifest>(Path.Combine(Paths.Cursors, Cursors.ManifestName))
            ?? throw new InvalidOperationException("cursors/manifest.json");
        Cursors.SaveBackup(_reg, manifest, Cursors.BackupFile(Paths.Cursors));
        Cursors.Register(_reg, manifest, Paths.Cursors);
        if (_o.CursorScheme is "black" or "white")
        {
            string arrow = Path.Combine(Paths.Cursors, _o.CursorScheme, manifest.Schemes[_o.CursorScheme].Files["Arrow"]);
            Cursors.Apply(_reg, manifest, _o.CursorScheme, Paths.Cursors, () => Cursors.ReloadSystemCursors(arrow));
        }
    }

    void Startup(ComponentId c, bool on, string command, bool priority = true)
    {
        string name = Names.RunValue(c)!;
        if (on) RunEntry.Set(_reg, name, command);
        else RunEntry.RemoveIfOurs(_reg, name, Components.Folder(c));
        // the priority task rides on "start with Windows": no task for an app that does not start with it
        if (on && _o.Priority && priority)
        {
            if (Priority.Set(name, command) is string erro) Log.Write($"{c}: priority task not made ({erro}); it still starts from Run");
        }
        else Priority.Remove(name);
    }

    void Shortcuts(ComponentId c, string target, string args, string workingDir, string icon, string description)
    {
        string name = Names.ShortcutName(c)!;
        foreach (var (folder, wanted) in new[] { (Paths.StartMenu, _o.StartMenu), (Paths.Desktop, _o.DesktopShortcuts) })
        {
            foreach (string other in Names.ShortcutNames(c).Where(n => n != name))
                Shortcut.RemoveIfOurs(Path.Combine(folder, other), Components.Folder(c));
            string lnk = Path.Combine(folder, name);
            if (wanted) Shortcut.Create(lnk, target, args, workingDir, icon, description);
            else Shortcut.RemoveIfOurs(lnk, Components.Folder(c));
        }
    }

    void Launch()
    {
        foreach (var c in Installed)
        {
            try
            {
                switch (c)
                {
                    case ComponentId.Ilha:
                        Processes.Start(Path.Combine(Paths.Ilha, "Ilha.exe"), "", Paths.Ilha);
                        break;
                    case ComponentId.FundoVivo:
                        // with no argument it starts the engine and opens the library to pick a wallpaper per monitor
                        Processes.Start(Path.Combine(Paths.FundoVivo, "FundoVivo.exe"), "", Paths.FundoVivo);
                        break;
                    case ComponentId.GearHub:
                        // with no argument it opens its window (with --tray it would start hidden in the tray)
                        Processes.Start(Path.Combine(Paths.GearHub, "GearHub.exe"), "", Paths.GearHub);
                        break;
                    case ComponentId.Lume:
                        Processes.Start(Path.Combine(Paths.Lume, "Lume.exe"), "", Paths.Lume);
                        break;
                    case ComponentId.Afinador:
                        Processes.Start(Path.Combine(Paths.Afinador, _payload.Manifest.Components["afinador"].Version, "afinador.exe"), "", Paths.Afinador);
                        break;
                    case ComponentId.Orla:
                        // with no argument it opens in front, on the first time with the page that explains it
                        Processes.Start(Path.Combine(Paths.Orla, _payload.Manifest.Components["orla"].Version, "Orla.exe"), "", Paths.Orla);
                        break;
                    case ComponentId.Leme:
                        // in the background: its panel closes when another window comes to the front, and here they all open
                        Processes.Start(Path.Combine(Paths.Leme, _payload.Manifest.Components["leme"].Version, "Leme.exe"), "--startup", Paths.Leme);
                        break;
                    case ComponentId.Soleira:
                        // with no argument it dresses the taskbar and opens its window, where the style is picked
                        Processes.Start(Path.Combine(Paths.Soleira, _payload.Manifest.Components["soleira"].Version, "Soleira.exe"), "", Paths.Soleira);
                        break;
                    case ComponentId.IlhaEmoji:
                        Processes.Start(Path.Combine(Paths.IlhaEmoji, "IlhaEmoji.exe"), "", Paths.IlhaEmoji);
                        break;
                    case ComponentId.Acervo:
                        // the window; it starts the tray watcher next to it when that is not running
                        Processes.Start(Path.Combine(Paths.Acervo, _payload.Manifest.Components["acervo"].Version, "acervo.exe"), "", Paths.Acervo);
                        break;
                    case ComponentId.Relogio:
                        if (Prerequisites.FindPythonw() is string pythonw)
                            Processes.Start(pythonw, $"\"{Path.Combine(Paths.Relogio, "iniciar.pyw")}\"", Paths.Relogio,
                                new Dictionary<string, string> { ["RELOGIO_PYTHONW"] = pythonw });
                        break;
                }
            }
            catch (Exception e) { Log.Write($"launch {c}: {e.Message}"); }
        }
    }

    /// <summary>
    /// Empties <paramref name="dest"/> (but the names in <paramref name="keep"/>) and writes every entry under
    /// <paramref name="prefix"/> into it. A file still locked by an app that is closing gets a few tries.
    /// </summary>
    void Extract(ZipArchive zip, string prefix, string dest, string[] keep)
    {
        Directory.CreateDirectory(dest);
        foreach (string entry in Directory.EnumerateFileSystemEntries(dest))
        {
            if (keep.Contains(Path.GetFileName(entry), StringComparer.OrdinalIgnoreCase)) continue;
            Retry(() =>
            {
                if (Directory.Exists(entry)) Directory.Delete(entry, recursive: true);
                else File.Delete(entry);
            });
        }
        string root = Path.GetFullPath(dest).TrimEnd('\\') + "\\";
        // a zip written by Windows PowerShell 5.1 has backslashes in its names; both kinds are accepted
        foreach (var e in zip.Entries.Where(e => e.FullName.Replace('\\', '/').StartsWith(prefix, StringComparison.Ordinal)))
        {
            string name = e.FullName.Replace('\\', '/');
            string rel = name[prefix.Length..];
            if (rel.Length == 0) continue;
            string target = Path.GetFullPath(Path.Combine(dest, rel.Replace('/', '\\')));
            if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("zip entry outside the folder: " + e.FullName);
            if (name.EndsWith('/')) { Directory.CreateDirectory(target); continue; }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            Retry(() => e.ExtractToFile(target, overwrite: true));
            _doneBytes += e.Length;
            _sink.Overall(Fraction(), Text.T("progress.installing", Text.T("app." + prefix.TrimEnd('/'))));
        }
    }

    static void Retry(Action action)
    {
        for (int i = 0; ; i++)
        {
            try { action(); return; }
            catch (Exception e) when ((e is IOException or UnauthorizedAccessException) && i < 8) { Thread.Sleep(400); }
        }
    }

    /// <summary>Uninstall.exe (the setup without the apps glued to it), installed.json and the entry in Settings &gt; Apps.</summary>
    void WriteUninstaller()
    {
        Directory.CreateDirectory(Paths.Pack);
        _payload.WriteExecutable(Paths.Uninstaller);

        var state = InstalledState.Load();
        state.Pack = _payload.Manifest.Pack;
        foreach (var c in Installed)
            state.Components[Components.Key(c)] = new InstalledComponent
            {
                Version = _payload.Manifest.Components[Components.Key(c)].Version,
                Folder = Components.Folder(c),
                Installed = DateTime.Now,
            };
        state.Save();
        RegisterUninstall(_reg, state);
    }

    public static void RegisterUninstall(IUserRegistry reg, InstalledState state)
    {
        long kb = state.Components.Values.Sum(c => FolderSize(c.Folder)) / 1024 + new FileInfo(Paths.Uninstaller).Length / 1024;
        string k = Names.UninstallKey;
        reg.Set(k, "DisplayName", Names.DisplayName, RegistryValueKind.String);
        reg.Set(k, "DisplayVersion", state.Pack, RegistryValueKind.String);
        reg.Set(k, "Publisher", "Felipe", RegistryValueKind.String);
        reg.Set(k, "DisplayIcon", $"{Paths.Uninstaller},0", RegistryValueKind.String);
        reg.Set(k, "UninstallString", $"\"{Paths.Uninstaller}\" --uninstall", RegistryValueKind.String);
        reg.Set(k, "InstallLocation", Paths.Pack, RegistryValueKind.String);
        reg.Set(k, "InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);
        reg.Set(k, "EstimatedSize", (int)Math.Min(int.MaxValue, kb), RegistryValueKind.DWord);
        reg.Set(k, "NoModify", 1, RegistryValueKind.DWord);
        reg.Set(k, "NoRepair", 1, RegistryValueKind.DWord);
    }

    static long FolderSize(string folder)
    {
        try { return Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) : 0; }
        catch { return 0; }
    }
}
