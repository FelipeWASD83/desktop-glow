namespace DesktopGlowSetup.Core;

/// <summary>
/// A dll that another program has loaded cannot be deleted or written over, but it can be moved. Soleira's piece stays
/// loaded in Explorer until Explorer restarts, and restarting it is not ours to do: the file goes to the temporary folder,
/// so an update finds its place free and an uninstall leaves nothing in Programs.
/// </summary>
public static class InUse
{
    public const string SoleiraPiece = "soleira_tap.dll";

    public static void Release(string file)
    {
        if (!File.Exists(file)) return;
        try { File.Delete(file); return; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        string aside = Path.Combine(Paths.Ensure(Paths.Temp), "in-use-" + Guid.NewGuid().ToString("N") + ".old");
        File.Move(file, aside);
        Log.Write($"{Path.GetFileName(file)} is in use: moved to {aside}");
    }
}
