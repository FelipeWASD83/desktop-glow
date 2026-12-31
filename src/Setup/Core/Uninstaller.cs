using System.Diagnostics;

namespace DesktopGlowSetup.Core;

/// <summary>
/// Takes away what this pack installed, and only that: Run entries and shortcuts are removed only when they point
/// into our folders. The apps' settings stay (~\.ilha, the clock's dados\, %APPDATA%\FundoVivo, ~\.gear-hub, Acervo's
/// hours, collections and settings in ~\.acervo, Lume's history and settings in %APPDATA%\Lume and its sign-ins in
/// %LOCALAPPDATA%\Lume, Afinador's original values and measurements in ~\.afinador, Leme's
/// arrangement in ~\.leme, Soleira's styles in ~\.soleira) for a reinstall. Island Emoji is the
/// one app whose change to Windows is undone here: the emoji go back to the original before it is removed (its
/// install.ps1 -Remove does the same), and if that is cancelled nothing of it is removed. Orla keeps API keys and
/// conversations: the uninstaller asks about them, and only a yes (<see cref="WipeOrla"/>) deletes them.
/// </summary>
public sealed class Uninstaller
{
    readonly IUserRegistry _reg;
    readonly IProgressSink _sink;

    public Dictionary<ComponentId, string> Errors { get; } = new();
    public List<ComponentId> Removed { get; } = new();
    readonly Dictionary<ComponentId, string> _notes = new();
    /// <summary>The person answered yes to "delete Orla's keys and history too".</summary>
    public bool WipeOrla { get; init; }

    public Uninstaller(IUserRegistry reg, IProgressSink sink)
    {
        _reg = reg;
        _sink = sink;
    }

    public void Run(IReadOnlyCollection<ComponentId> which)
    {
        var state = InstalledState.Load();
        Log.Write($"uninstall {string.Join(", ", which)}");
        foreach (var c in Components.All) _sink.Component(c, which.Contains(c) ? StepState.Waiting : StepState.Skipped, null);
        int i = 0;
        foreach (var c in which)
        {
            _sink.Component(c, StepState.Running, null);
            _sink.Overall((double)i / which.Count, Text.T("progress.removing", Text.T("app." + Components.Key(c))));
            try
            {
                Remove(c);
                state.Components.Remove(Components.Key(c));
                Removed.Add(c);
                _sink.Component(c, StepState.Done, _notes.GetValueOrDefault(c));
            }
            catch (Exception e)
            {
                Errors[c] = e.Message;
                _sink.Component(c, StepState.Failed, e.Message);
                Log.Write($"uninstall {c}: {e}");
            }
            i++;
        }

        if (state.Components.Count == 0)
        {
            _reg.DeleteKey(Names.UninstallKey);
            try { File.Delete(Paths.StateFile); } catch { }
            DeleteSelfLater();
        }
        else
        {
            state.Save();
            Installer.RegisterUninstall(_reg, state);
        }
        _sink.Overall(1, Errors.Count == 0 ? Text.T("progress.removed") : Text.T("progress.doneWithErrors"));
    }

    void Remove(ComponentId c)
    {
        string folder = Components.Folder(c);
        switch (c)
        {
            case ComponentId.Ilha: Processes.CloseIlha(); break;
            case ComponentId.Relogio: Processes.CloseRelogio(); break;
            case ComponentId.FundoVivo: Processes.CloseFundoVivo(); break;
            case ComponentId.GearHub: Processes.CloseGearHub(); break;
            case ComponentId.Acervo: Processes.CloseAcervo(); break;
            case ComponentId.Lume: Processes.CloseLume(); break;
            case ComponentId.Afinador:
                Processes.CloseAfinador();
                Processes.RemoveAfinadorBootTask();
                // like its install.ps1 -Remove: what it applied stays applied, and the original values stay in ~\.afinador
                _notes[c] = Text.T("note.afinadorKept");
                break;
            case ComponentId.Orla:
                Processes.CloseOrla();
                if (WipeOrla) WipeOrlaData(folder);
                _notes[c] = Text.T(WipeOrla ? "note.orlaWiped" : "note.orlaKept");
                break;
            case ComponentId.Leme: Processes.CloseLeme(); break;
            case ComponentId.Soleira:
                // --quit gives the taskbar back before anything is removed
                Processes.CloseSoleira();
                if (Directory.Exists(folder))
                    foreach (string piece in Directory.EnumerateFiles(folder, InUse.SoleiraPiece, SearchOption.AllDirectories).ToList()) InUse.Release(piece);
                // the item the app itself puts in the Start menu when it opens, in the language it had
                foreach (string back in new[] { "Devolver a barra do Windows.lnk", "Give the Windows taskbar back.lnk" })
                    Shortcut.RemoveIfOurs(Path.Combine(Paths.StartMenu, back), folder);
                _notes[c] = Text.T("note.soleiraGone");
                break;
            case ComponentId.IlhaEmoji:
                RevertEmoji(Path.Combine(folder, "IlhaEmoji.exe"));
                Processes.CloseIlhaEmoji();
                break;
            default:
                var manifest = Json.Read<CursorManifest>(Path.Combine(folder, Cursors.ManifestName));
                if (manifest != null)
                {
                    // Pointers someone picked after installing ours are left alone; only ours are given back.
                    if (Cursors.InUse(_reg, folder)) Cursors.Uninstall(_reg, manifest, Cursors.BackupFile(folder), () => Cursors.ReloadSystemCursors(null));
                    else foreach (var s in manifest.Schemes.Values) _reg.Delete(Cursors.SchemesKey, s.Name);
                }
                DeleteFolder(folder);
                return;
        }
        if (Names.RunValue(c) is string run)
        {
            RunEntry.RemoveIfOurs(_reg, run, folder);
            Priority.Remove(run);
        }
        foreach (string lnk in Names.ShortcutNames(c))
            foreach (string dir in new[] { Paths.StartMenu, Paths.Desktop })
                Shortcut.RemoveIfOurs(Path.Combine(dir, lnk), folder);

        if (c == ComponentId.Relogio && Directory.Exists(Path.Combine(folder, "dados")))
        {
            foreach (string entry in Directory.EnumerateFileSystemEntries(folder))
            {
                if (Path.GetFileName(entry).Equals("dados", StringComparison.OrdinalIgnoreCase)) continue;
                if (Directory.Exists(entry)) Directory.Delete(entry, true); else File.Delete(entry);
            }
        }
        else DeleteFolder(folder);
    }

    /// <summary>Orla.exe --uninstall-data deletes its own keys (Credential Manager, only Orla/...: the ones of the ilha stay),
    /// history and settings. It runs before the folder goes. In the sandbox ORLA_HOME sends it to the test folder, and
    /// with that set it leaves the keys and the Run entry of the PC alone. Failing keeps Orla, so it can be tried again.</summary>
    static void WipeOrlaData(string folder)
    {
        string? exe = Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "Orla.exe", SearchOption.AllDirectories).FirstOrDefault() : null;
        if (exe == null) throw new InvalidOperationException(Text.T("error.orlaWipe"));
        var env = Paths.Sandbox ? new Dictionary<string, string> { ["ORLA_HOME"] = Paths.OrlaData } : null;
        var (code, output) = Processes.RunTool(exe, "--uninstall-data keys history settings", env, 30_000);
        Log.Write($"orla wipe: {code} {output}");
        if (code != 0) throw new InvalidOperationException(Text.T("error.orlaWipe"));
    }

    /// <summary>The emoji go back to the Windows ones before Island Emoji leaves (one admin prompt). Cancelled or
    /// failed: throws, so nothing of it is removed and the app is still there to try again.</summary>
    void RevertEmoji(string exe)
    {
        string state = Installer.IlhaEmojiState(exe);
        if (state is "" or "original") return;
        var (code, output) = Processes.RunTool(exe, "revert", Installer.IlhaEmojiEnv(), 600_000);
        Log.Write($"ilha emoji revert ({state}): {code} {output}");
        if (code == 3) throw new OperationCanceledException(Text.T("error.emojiRevertCancelled"));
        if (code != 0) throw new InvalidOperationException(Text.T("error.emojiRevertFailed"));
        _notes[ComponentId.IlhaEmoji] = Text.T("note.emojiReverted");
    }

    static void DeleteFolder(string folder)
    {
        for (int i = 0; ; i++)
        {
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
                return;
            }
            catch (Exception e) when ((e is IOException or UnauthorizedAccessException) && i < 8) { Thread.Sleep(400); }
        }
    }

    /// <summary>Uninstall.exe cannot delete the folder it runs from: a hidden cmd does it a few seconds after we exit.</summary>
    static void DeleteSelfLater()
    {
        if (Paths.Sandbox)
        {
            Log.Write("sandbox: would delete " + Paths.Pack + " after exiting");
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping 127.0.0.1 -n 4 >nul & rmdir /s /q \"{Paths.Pack}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetTempPath(),
            })?.Dispose();
        }
        catch (Exception e) { Log.Write("delete self: " + e.Message); }
    }
}
