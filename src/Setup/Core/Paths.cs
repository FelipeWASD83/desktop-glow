namespace DesktopGlowSetup.Core;

/// <summary>
/// Every place the setup writes to. DESKTOPGLOW_HOME moves all of them (and the registry, see <see cref="UserRegistry"/>)
/// into one folder, and in that mode nothing is closed, launched or reloaded: it is how the install is tested
/// without touching the PC.
/// </summary>
public static class Paths
{
    static readonly string? Home = Environment.GetEnvironmentVariable("DESKTOPGLOW_HOME");
    public static bool Sandbox => !string.IsNullOrEmpty(Home);

    static string Pick(string sandboxName, Environment.SpecialFolder real) =>
        Sandbox ? Ensure(Path.Combine(Home!, sandboxName)) : Environment.GetFolderPath(real);

    public static string LocalAppData => Pick("local", Environment.SpecialFolder.LocalApplicationData);
    public static string RoamingAppData => Pick("roaming", Environment.SpecialFolder.ApplicationData);
    public static string UserProfile => Pick("home", Environment.SpecialFolder.UserProfile);
    public static string StartMenu => Pick("startmenu", Environment.SpecialFolder.Programs);
    public static string Desktop => Pick("desktop", Environment.SpecialFolder.DesktopDirectory);

    public static string Programs => Path.Combine(LocalAppData, "Programs");
    /// <summary>The ilha only writes its Run entry from exactly this folder (Inicio.cs in the ilha project).</summary>
    public static string Ilha => Path.Combine(Programs, "Ilha");
    public static string Relogio => Path.Combine(Programs, "RelogioMond");
    public static string FundoVivo => Path.Combine(Programs, "FundoVivo");
    /// <summary>Same folder as ilha-cursors' install.py, so its --uninstall keeps working.</summary>
    public static string Cursors => Path.Combine(UserProfile, ".ilha-cursors");
    public static string IlhaConfig => Path.Combine(UserProfile, ".ilha", "config.json");
    /// <summary>Gear Hub only writes its Run entry when it runs from exactly this folder (Paths.InstallDir in gear-hub).</summary>
    public static string GearHub => Path.Combine(Programs, "GearHub");
    public static string GearHubConfig => Path.Combine(UserProfile, ".gear-hub", "settings.json");
    /// <summary>Acervo's install.ps1 folder: one subfolder per version (Programs\Acervo\1.2.1), the Run entry and the
    /// shortcut point into the current one. Hours, collections and settings live in ~\.acervo, never here.</summary>
    public static string Acervo => Path.Combine(Programs, "Acervo");
    public static string AcervoConfig => Path.Combine(UserProfile, ".acervo", "settings.json");
    /// <summary>Lume's install.ps1 folder (its updater swaps the files in place). History and settings live in
    /// %APPDATA%\Lume, the WebView2 profile (Spotify and Apple Music sign-ins) in %LOCALAPPDATA%\Lume.</summary>
    public static string Lume => Path.Combine(Programs, "Lume");
    public static string LumeConfig => Path.Combine(RoamingAppData, "Lume", "config.json");
    /// <summary>Afinador's install.ps1 folder: one subfolder per version (Programs\Afinador\1.0.1), like Acervo. The
    /// original value of everything it changed, its measurements and settings live in ~\.afinador, never here.</summary>
    public static string Afinador => Path.Combine(Programs, "Afinador");
    public static string AfinadorConfig => Path.Combine(UserProfile, ".afinador", "settings.json");
    /// <summary>Island Emoji's install.ps1 folder. What Apply changed lives in %ProgramData%\IlhaEmoji (the app's own).</summary>
    public static string IlhaEmoji => Path.Combine(Programs, "IlhaEmoji");
    public static string IlhaEmojiConfig => Path.Combine(UserProfile, ".ilha-emoji", "settings.json");
    /// <summary>Orla's install.ps1 folder: one subfolder per version (Programs\Orla\1.0.0), like Acervo. Settings, spending
    /// and the encrypted history live in ~\.orla and the keys in Credential Manager (Orla/...), never here.</summary>
    public static string Orla => Path.Combine(Programs, "Orla");
    public static string OrlaData => Path.Combine(UserProfile, ".orla");
    public static string OrlaConfig => Path.Combine(OrlaData, "config.json");
    /// <summary>Leme's install.ps1 folder: one subfolder per version (Programs\Leme\3.2.0), like Acervo. Settings and the
    /// arrangement of the blocks live in ~\.leme, never here.</summary>
    public static string Leme => Path.Combine(Programs, "Leme");
    public static string LemeConfig => Path.Combine(UserProfile, ".leme", "settings.json");
    /// <summary>Soleira's install.ps1 folder: one subfolder per version (Programs\Soleira\0.6.0), with Soleira.exe and the
    /// piece Explorer loads. Settings and the person's styles live in ~\.soleira, never here.</summary>
    public static string Soleira => Path.Combine(Programs, "Soleira");
    public static string SoleiraConfig => Path.Combine(UserProfile, ".soleira", "config.json");
    /// <summary>Sandbox only: Island Emoji's own test mode (ILHA_EMOJI_TEST_ROOT), so apply and revert touch a test
    /// registry key and folder instead of the system font.</summary>
    public static string IlhaEmojiTestRoot => Path.Combine(Home ?? "", "ilha-emoji-test");

    public static string Pack => Path.Combine(Programs, "DesktopGlow");
    public static string Uninstaller => Path.Combine(Pack, "Uninstall.exe");
    public static string StateFile => Path.Combine(Pack, "installed.json");

    public static string LogFile => Path.Combine(Sandbox ? Home! : Path.GetTempPath(), "DesktopGlow", "setup.log");
    /// <summary>Scratch space of one run (Acervo, Afinador, Island Emoji, Orla, Leme and Soleira are unpacked here before their files
    /// are copied in place).</summary>
    public static string Temp => Path.Combine(Sandbox ? Home! : Path.GetTempPath(), "DesktopGlow");

    public static string Ensure(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>True when <paramref name="path"/> is inside <paramref name="folder"/> (case-insensitive, either slash).</summary>
    public static bool IsInside(string? path, string folder)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        string p = path.Trim().Trim('"').Replace('/', '\\');
        string f = folder.TrimEnd('\\') + "\\";
        return p.StartsWith(f, StringComparison.OrdinalIgnoreCase);
    }
}
