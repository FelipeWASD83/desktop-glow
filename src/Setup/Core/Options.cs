namespace DesktopGlowSetup.Core;

public enum ComponentId { Ilha, Relogio, FundoVivo, Cursors, GearHub, Acervo, Lume, Afinador, IlhaEmoji, Orla, Leme, Soleira }

public static class Components
{
    public static readonly ComponentId[] All = { ComponentId.Ilha, ComponentId.Orla, ComponentId.Leme, ComponentId.Soleira, ComponentId.Relogio, ComponentId.FundoVivo, ComponentId.Cursors, ComponentId.GearHub, ComponentId.Acervo, ComponentId.Lume, ComponentId.Afinador, ComponentId.IlhaEmoji };

    /// <summary>The folder name inside the payload zip and the key in its manifest and in installed.json.</summary>
    public static string Key(ComponentId c) => c switch
    {
        ComponentId.Ilha => "ilha",
        ComponentId.Relogio => "relogio",
        ComponentId.FundoVivo => "fundovivo",
        ComponentId.GearHub => "gearhub",
        ComponentId.Acervo => "acervo",
        ComponentId.Lume => "lume",
        ComponentId.Afinador => "afinador",
        ComponentId.IlhaEmoji => "ilhaemoji",
        ComponentId.Orla => "orla",
        ComponentId.Leme => "leme",
        ComponentId.Soleira => "soleira",
        _ => "cursors",
    };

    public static string Folder(ComponentId c) => c switch
    {
        ComponentId.Ilha => Paths.Ilha,
        ComponentId.Relogio => Paths.Relogio,
        ComponentId.FundoVivo => Paths.FundoVivo,
        ComponentId.GearHub => Paths.GearHub,
        ComponentId.Acervo => Paths.Acervo,
        ComponentId.Lume => Paths.Lume,
        ComponentId.Afinador => Paths.Afinador,
        ComponentId.IlhaEmoji => Paths.IlhaEmoji,
        ComponentId.Orla => Paths.Orla,
        ComponentId.Leme => Paths.Leme,
        ComponentId.Soleira => Paths.Soleira,
        _ => Paths.Cursors,
    };

    public static string Icon(ComponentId c) => c switch
    {
        ComponentId.Ilha => "ilha",
        ComponentId.Relogio => "relogio",
        ComponentId.FundoVivo => "fundovivo",
        ComponentId.GearHub => "gearhub",
        ComponentId.Acervo => "acervo",
        ComponentId.Lume => "lume",
        ComponentId.Afinador => "afinador",
        ComponentId.IlhaEmoji => "ilhaemoji",
        ComponentId.Orla => "orla",
        ComponentId.Leme => "leme",
        ComponentId.Soleira => "soleira",
        _ => "cursores",
    };

    public static IEnumerable<Prerequisite> Needs(ComponentId c) => c switch
    {
        ComponentId.Ilha => new[] { Prerequisite.DesktopRuntime },
        ComponentId.Relogio => new[] { Prerequisite.DesktopRuntime, Prerequisite.Python },
        ComponentId.FundoVivo => new[] { Prerequisite.DesktopRuntime, Prerequisite.WebView2 },
        ComponentId.GearHub => new[] { Prerequisite.DesktopRuntime },
        // Rust + Tauri: the window is WebView2; acervo-tray.exe imports vcruntime140.dll (acervo.exe carries its own)
        // the 2.0 window is native (no WebView2 since Acervo 2.0.0); both exes are Rust on the MSVC runtime
        ComponentId.Acervo => new[] { Prerequisite.VCRuntime },
        // framework-dependent .NET 10 WPF, the page and the Spotify / Apple Music tabs are WebView2
        ComponentId.Lume => new[] { Prerequisite.DesktopRuntime, Prerequisite.WebView2 },
        // Rust exes built against the MSVC runtime (they import vcruntime140.dll), no WebView
        ComponentId.Afinador => new[] { Prerequisite.VCRuntime },
        ComponentId.IlhaEmoji => new[] { Prerequisite.VCRuntime },
        // Orla, Leme and Soleira (Rust, Direct3D) carry the C runtime inside their exe: nothing to install before them
        _ => Array.Empty<Prerequisite>(),
    };
}

/// <summary>Everything the person picks in the setup. Also the JSON of --install-silent.</summary>
public sealed class InstallOptions
{
    public bool Ilha { get; set; } = true;
    public bool Relogio { get; set; } = true;
    public bool FundoVivo { get; set; } = true;
    public bool Cursors { get; set; } = true;
    public bool GearHub { get; set; } = true;
    public bool Acervo { get; set; } = true;
    public bool Lume { get; set; } = true;
    public bool Afinador { get; set; } = true;
    public bool IlhaEmoji { get; set; } = true;
    public bool Orla { get; set; } = true;
    public bool Leme { get; set; } = true;
    /// <summary>The only one that comes off: it dresses the taskbar, so a small piece of it runs inside Explorer. The person
    /// turns it on after reading what it touches and how to go back.</summary>
    public bool Soleira { get; set; }

    public bool IlhaStartup { get; set; } = true;
    /// <summary>false = floating a little below the top edge (the ilha's default); true = glued to the edge, like a notch.</summary>
    public bool IlhaDocked { get; set; }

    public bool RelogioStartup { get; set; } = true;
    public bool Relogio24h { get; set; } = true;
    public bool RelogioWeather { get; set; } = true;
    public string? CityLabel { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    /// <summary>"black", "white" or "none" (only listed in Mouse settings, nothing changes).</summary>
    public string CursorScheme { get; set; } = "black";

    public bool FundoVivoStartup { get; set; } = true;

    public bool GearHubStartup { get; set; } = true;

    /// <summary>Acervo's tray watcher (it counts the hours played) starts at sign-in.</summary>
    public bool AcervoStartup { get; set; } = true;

    /// <summary>Orla waits in the background from sign-in, so its shortcut always answers.</summary>
    public bool OrlaStartup { get; set; } = true;

    /// <summary>Leme waits in the background from sign-in, so the corner and its shortcut always answer.</summary>
    public bool LemeStartup { get; set; } = true;

    /// <summary>Soleira dresses the taskbar from sign-in.</summary>
    public bool SoleiraStartup { get; set; } = true;

    /// <summary>Island Emoji swaps the Windows emoji right after installing (IlhaEmoji.exe apply: one admin prompt).</summary>
    public bool IlhaEmojiApply { get; set; } = true;

    public bool StartMenu { get; set; } = true;
    public bool DesktopShortcuts { get; set; }
    public bool LaunchWhenDone { get; set; } = true;
    public bool InstallMissing { get; set; } = true;
    /// <summary>The apps that start with Windows also get a logon task that opens them first, above normal priority.</summary>
    public bool Priority { get; set; } = true;
    /// <summary>The language of every app that has one: "auto" follows Windows, "pt" or "en" fix it.</summary>
    public string AppLanguage { get; set; } = "auto";

    public bool Wants(ComponentId c) => c switch
    {
        ComponentId.Ilha => Ilha,
        ComponentId.Relogio => Relogio,
        ComponentId.FundoVivo => FundoVivo,
        ComponentId.GearHub => GearHub,
        ComponentId.Acervo => Acervo,
        ComponentId.Lume => Lume,
        ComponentId.Afinador => Afinador,
        ComponentId.IlhaEmoji => IlhaEmoji,
        ComponentId.Orla => Orla,
        ComponentId.Leme => Leme,
        ComponentId.Soleira => Soleira,
        _ => Cursors,
    };

    public void Set(ComponentId c, bool on)
    {
        switch (c)
        {
            case ComponentId.Ilha: Ilha = on; break;
            case ComponentId.Relogio: Relogio = on; break;
            case ComponentId.FundoVivo: FundoVivo = on; break;
            case ComponentId.GearHub: GearHub = on; break;
            case ComponentId.Acervo: Acervo = on; break;
            case ComponentId.Lume: Lume = on; break;
            case ComponentId.Afinador: Afinador = on; break;
            case ComponentId.IlhaEmoji: IlhaEmoji = on; break;
            case ComponentId.Orla: Orla = on; break;
            case ComponentId.Leme: Leme = on; break;
            case ComponentId.Soleira: Soleira = on; break;
            default: Cursors = on; break;
        }
    }

    public IEnumerable<ComponentId> Selected => Components.All.Where(Wants);
}

public sealed class InstalledComponent
{
    public string Version { get; set; } = "";
    public string Folder { get; set; } = "";
    public DateTime Installed { get; set; }
}

/// <summary>installed.json next to Uninstall.exe: what this pack put on the PC, so the uninstaller takes only that.</summary>
public sealed class InstalledState
{
    public string Pack { get; set; } = "";
    public Dictionary<string, InstalledComponent> Components { get; set; } = new();

    public static InstalledState Load() => Json.Read<InstalledState>(Paths.StateFile) ?? new InstalledState();
    public void Save() => Json.Write(Paths.StateFile, this);
    public bool Has(ComponentId c) => Components.ContainsKey(DesktopGlowSetup.Core.Components.Key(c));
}
