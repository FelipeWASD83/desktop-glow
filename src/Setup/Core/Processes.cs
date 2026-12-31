using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DesktopGlowSetup.Core;

/// <summary>Finding, closing and starting the apps. Nothing here runs in sandbox mode.</summary>
public static class Processes
{
    /// <summary>Asks the ilha to quit (Ilha.exe --sair: 4.0.2 also takes --quit, but an older ilha being updated only knows --sair), then forces whatever is left.</summary>
    public static void CloseIlha()
    {
        if (Paths.Sandbox) return;
        var open = Process.GetProcessesByName("Ilha");
        if (open.Length == 0) return;
        string? exe = ImagePath(open[0].Id);
        if (exe != null) RunAndWait(exe, "--sair", 10000);
        WaitOrKill(open, 10000);
    }

    /// <summary>FundoVivo.exe --quit gives the Windows wallpaper back before the engine exits.</summary>
    public static void CloseFundoVivo()
    {
        if (Paths.Sandbox) return;
        var open = Process.GetProcessesByName("FundoVivo");
        if (open.Length == 0) return;
        string? exe = ImagePath(open[0].Id);
        if (exe != null) RunAndWait(exe, "--quit", 8000);
        foreach (var p in open) { try { p.CloseMainWindow(); } catch { } }
        WaitOrKill(open, 3000);
    }

    /// <summary>GearHub.exe --quit signals the running copy (one per PC, mutex GearHub.Instance) and waits up to 5 s for it.</summary>
    public static void CloseGearHub()
    {
        if (Paths.Sandbox) return;
        var open = Process.GetProcessesByName("GearHub");
        if (open.Length == 0) return;
        string? exe = ImagePath(open[0].Id);
        if (exe != null) RunAndWait(exe, "--quit", 8000);
        WaitOrKill(open, 3000);
    }

    /// <summary>
    /// Acervo the way its install.ps1 closes it: acervo-tray.exe --quit closes the watcher running from that exe's own
    /// folder (one per user, mutex Local\AcervoTray), then the window and whatever is left from inside Programs\Acervo.
    /// </summary>
    public static void CloseAcervo()
    {
        if (Paths.Sandbox || !Directory.Exists(Paths.Acervo)) return;
        foreach (string tray in Directory.EnumerateFiles(Paths.Acervo, "acervo-tray.exe", SearchOption.AllDirectories))
            RunAndWait(tray, "--quit", 6000);
        var open = Process.GetProcessesByName("acervo").Concat(Process.GetProcessesByName("acervo-tray"))
            .Where(p => Paths.IsInside(ImagePath(p.Id), Paths.Acervo)).ToArray();
        foreach (var p in open) { try { p.CloseMainWindow(); } catch { } }
        WaitOrKill(open, 4000);
    }

    /// <summary>Lume has no quit switch (one copy per user, mutex Local\Lume.Single): its window is asked to close,
    /// like its install.ps1 does, and killed after 5 s. Only a Lume running from Programs\Lume.</summary>
    public static void CloseLume()
    {
        if (Paths.Sandbox) return;
        var open = Process.GetProcessesByName("Lume").Where(p => Paths.IsInside(ImagePath(p.Id), Paths.Lume)).ToArray();
        foreach (var p in open) { try { p.CloseMainWindow(); } catch { } }
        WaitOrKill(open, 5000);
    }

    /// <summary>Afinador closes the way its install.ps1 closes it: whatever runs from inside Programs\Afinador (the
    /// window and the benchmark) is ended. A worker running elevated cannot be ended from here and is left alone.</summary>
    public static void CloseAfinador()
    {
        if (Paths.Sandbox) return;
        var open = Process.GetProcessesByName("afinador").Concat(Process.GetProcessesByName("afinador-bench"))
            .Where(p => Paths.IsInside(ImagePath(p.Id), Paths.Afinador)).ToArray();
        foreach (var p in open) { try { p.CloseMainWindow(); } catch { } }
        WaitOrKill(open, 2000);
    }

    /// <summary>Afinador's one-time "measure RAM at the next sign-in" task points at the exe of one version folder:
    /// its install.ps1 deletes it on every install and on removal, and so does this (both names it uses).</summary>
    public static void RemoveAfinadorBootTask()
    {
        if (Paths.Sandbox) return;
        foreach (string task in new[] { @"\Afinador\Measure boot RAM", @"\Afinador - Measure boot RAM" })
            RunAndWait("schtasks.exe", $"/delete /tn \"{task}\" /f", 8000);
    }

    /// <summary>IlhaEmoji.exe --quit closes its window (the way its install.ps1 does), then whatever is left from
    /// inside Programs\IlhaEmoji is ended.</summary>
    public static void CloseIlhaEmoji()
    {
        if (Paths.Sandbox) return;
        string exe = Path.Combine(Paths.IlhaEmoji, "IlhaEmoji.exe");
        if (File.Exists(exe)) RunAndWait(exe, "--quit", 6000);
        var open = Process.GetProcessesByName("IlhaEmoji").Where(p => Paths.IsInside(ImagePath(p.Id), Paths.IlhaEmoji)).ToArray();
        WaitOrKill(open, 2000);
    }

    /// <summary>Orla.exe --quit asks the running copy to save and leave (one per person); what is still running from inside
    /// Programs\Orla after that is ended.</summary>
    public static void CloseOrla()
    {
        if (Paths.Sandbox || !Directory.Exists(Paths.Orla)) return;
        foreach (string exe in Directory.EnumerateFiles(Paths.Orla, "Orla.exe", SearchOption.AllDirectories).Take(1))
            RunAndWait(exe, "--quit", 8000);
        var open = Process.GetProcessesByName("Orla").Where(p => Paths.IsInside(ImagePath(p.Id), Paths.Orla)).ToArray();
        WaitOrKill(open, 2000);
    }

    /// <summary>Leme.exe --quit asks the running copy to save and leave (one per person); what is still running from inside
    /// Programs\Leme after that is ended.</summary>
    public static void CloseLeme()
    {
        if (Paths.Sandbox || !Directory.Exists(Paths.Leme)) return;
        foreach (string exe in Directory.EnumerateFiles(Paths.Leme, "Leme.exe", SearchOption.AllDirectories).Take(1))
            RunAndWait(exe, "--quit", 8000);
        var open = Process.GetProcessesByName("Leme").Where(p => Paths.IsInside(ImagePath(p.Id), Paths.Leme)).ToArray();
        WaitOrKill(open, 2000);
    }

    /// <summary>Soleira.exe --quit gives the taskbar back and closes the program and its window. If something had to be
    /// ended, its piece inside Explorer notices and gives the taskbar back by itself.</summary>
    public static void CloseSoleira()
    {
        if (Paths.Sandbox || !Directory.Exists(Paths.Soleira)) return;
        foreach (string exe in Directory.EnumerateFiles(Paths.Soleira, "Soleira.exe", SearchOption.AllDirectories).Take(1))
            RunAndWait(exe, "--quit", 8000);
        var open = Process.GetProcessesByName("Soleira").Where(p => Paths.IsInside(ImagePath(p.Id), Paths.Soleira)).ToArray();
        WaitOrKill(open, 2000);
    }

    /// <summary>Runs a command-line tool, waits for it and returns its exit code and what it printed. Unlike
    /// <see cref="Start"/> this also runs in sandbox mode: the caller passes the app's own test switches.</summary>
    public static (int Code, string Output) RunTool(string exe, string arguments, IDictionary<string, string>? env, int ms)
    {
        var info = new ProcessStartInfo(exe, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(exe)!,
        };
        if (env != null) foreach (var (k, v) in env) info.Environment[k] = v;
        using var p = Process.Start(info) ?? throw new InvalidOperationException(exe + " did not start");
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(ms))
        {
            try { p.Kill(); } catch { }
            return (-1, "timed out");
        }
        p.WaitForExit();
        return (p.ExitCode, (stdout.Result + stderr.Result).Trim());
    }

    /// <summary>The clock is dotnet.exe running RelogioMond.dll, started by pythonw running iniciar.pyw.
    /// RelogioMond.dll --quit (1.5.0, same name as the Fundo Vivo's) closes it like the tray's Quit; older
    /// versions do not know it, so whatever is still running after a few seconds is killed.</summary>
    public static void CloseRelogio()
    {
        if (Paths.Sandbox) return;
        var clocks = Process.GetProcessesByName("dotnet").Where(p => CommandLine(p.Id)?.Contains("RelogioMond.dll", StringComparison.OrdinalIgnoreCase) == true).ToArray();
        var launchers = Process.GetProcessesByName("pythonw").Where(p => CommandLine(p.Id)?.Contains("iniciar.pyw", StringComparison.OrdinalIgnoreCase) == true
            && CommandLine(p.Id)?.Contains("relogio", StringComparison.OrdinalIgnoreCase) == true).ToArray();
        if (clocks.Length > 0)
        {
            string? exe = ImagePath(clocks[0].Id);
            var dll = System.Text.RegularExpressions.Regex.Match(CommandLine(clocks[0].Id) ?? "", "\"?([^\"]*RelogioMond\\.dll)\"?", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (exe != null && dll.Success) RunAndWait(exe, $"\"{dll.Groups[1].Value}\" --quit", 6000);
        }
        WaitOrKill(clocks, 4000);
        WaitOrKill(launchers, 3000);
    }

    public static void Start(string exe, string arguments, string workingDir, IDictionary<string, string>? env = null)
    {
        if (Paths.Sandbox) { Log.Write($"sandbox: would start {exe} {arguments}"); return; }
        var info = new ProcessStartInfo(exe, arguments) { UseShellExecute = false, WorkingDirectory = workingDir };
        if (env != null) foreach (var (k, v) in env) info.Environment[k] = v;
        Process.Start(info)?.Dispose();
    }

    static void RunAndWait(string exe, string arguments, int ms)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(exe, arguments) { UseShellExecute = false, CreateNoWindow = true });
            p?.WaitForExit(ms);
        }
        catch (Exception e) { Log.Write($"{exe} {arguments}: {e.Message}"); }
    }

    static void WaitOrKill(Process[] processes, int ms)
    {
        var until = DateTime.UtcNow.AddMilliseconds(ms);
        foreach (var p in processes)
        {
            try
            {
                int left = (int)Math.Max(0, (until - DateTime.UtcNow).TotalMilliseconds);
                if (!p.WaitForExit(left)) { p.Kill(entireProcessTree: false); p.WaitForExit(5000); }
            }
            catch { }
            finally { p.Dispose(); }
        }
    }

    const int PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, int flags, char[] name, ref int size);
    [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr h, int infoClass, IntPtr info, int length, out int returned);

    [StructLayout(LayoutKind.Sequential)]
    struct UnicodeString { public ushort Length, MaximumLength; public IntPtr Buffer; }

    public static string? ImagePath(int pid)
    {
        IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            var buffer = new char[1024];
            int size = buffer.Length;
            return QueryFullProcessImageNameW(h, 0, buffer, ref size) ? new string(buffer, 0, size) : null;
        }
        finally { CloseHandle(h); }
    }

    /// <summary>Another process's command line (ProcessCommandLineInformation, Windows 8.1 and later).</summary>
    public static string? CommandLine(int pid)
    {
        IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            NtQueryInformationProcess(h, 60, IntPtr.Zero, 0, out int needed);
            if (needed <= 0) return null;
            IntPtr buf = Marshal.AllocHGlobal(needed);
            try
            {
                if (NtQueryInformationProcess(h, 60, buf, needed, out _) != 0) return null;
                var us = Marshal.PtrToStructure<UnicodeString>(buf);
                return us.Buffer == IntPtr.Zero ? null : Marshal.PtrToStringUni(us.Buffer, us.Length / 2);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
        finally { CloseHandle(h); }
    }
}
