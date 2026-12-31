using System.Diagnostics; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes;
namespace TappeApp;
#if FINESTRE
#pragma warning disable CA1416
/// <summary>
/// Niente installer da scaricare: la prima volta Tappe si copia da sola fra i programmi, si mette nel menu Start e fra le app
/// installate, e si riapre da lì. Aperta di nuovo dalla cartella IPForma, porta sempre alla copia installata.
/// </summary>
static class Installa
{
    static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Tappe");
    static string Exe => Path.Combine(Dir, "Tappe.exe");
    static string Link => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Tappe.lnk");
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Tappe";

    /// <summary>Il nome con cui Windows riconosce gli avvisi.</summary>
    public const string Id = "GiuseppeZagaria.Tappe"; public const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run"; const string Classi = @"Software\Classes\";

    /// <summary>True se si è già aperta la copia installata e questa può chiudersi.</summary>
    public static bool Avvia()
    {
        try
        {
            var me = Environment.ProcessPath!;
            if (string.Equals(Path.GetFullPath(me), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase)) { if (Known() != Aggiorna.Now || !File.Exists(Link)) Register(); return false; }
            if (!File.Exists(Exe) || Known() < Aggiorna.Now)
            {
                Directory.CreateDirectory(Dir); File.Copy(me, Exe + ".new", true);
                if (File.Exists(Exe)) File.Move(Exe, Aggiorna.Vecchio(Exe)); // anche se è aperta: Windows permette di rinominarla
                File.Move(Exe + ".new", Exe); Register(); App.Log("Installata, versione " + Aggiorna.Now);
            }
            Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = true, WorkingDirectory = Dir }); return true;
        }
        catch (Exception e) { App.Log("Installazione: " + e.Message); return false; } // si apre comunque da dov'è
    }

    static Version Known() { try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Key); return Version.TryParse(k?.GetValue("DisplayVersion") as string, out var v) ? v : new(0, 0, 0); } catch { return new(0, 0, 0); } }

    static void Register()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key);
            foreach (var (n, v) in new[] { ("DisplayName", "Tappe"), ("DisplayVersion", Aggiorna.Now.ToString()), ("Publisher", "Giuseppe Zagaria"), ("DisplayIcon", Exe), ("InstallLocation", Dir), ("UninstallString", $"\"{Exe}\" --disinstalla") }) k.SetValue(n, v);
            k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024));
        }
        catch (Exception e) { App.Log("App installate: " + e.Message); }
        try // avvisi: nome, icona e «tappe:», che apre l'app quando si clicca l'avviso
        {
            Directory.CreateDirectory(App.DataDir); var icona = Path.Combine(App.DataDir, "icona.png"); File.Copy(Path.Combine(AppContext.BaseDirectory, "Assets", "tappe.png"), icona, true);
            using (var a = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Classi + @"AppUserModelId\" + Id)) { a.SetValue("DisplayName", "Tappe"); a.SetValue("IconUri", icona); }
            using (var u = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Classi + "tappe")) { u.SetValue("", "URL:Tappe"); u.SetValue("URL Protocol", ""); }
            using (var c = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Classi + @"tappe\shell\open\command")) c.SetValue("", $"\"{Exe}\" \"%1\"");
        }
        catch (Exception e) { App.Log("Avvisi di Windows: " + e.Message); }
        try { var l = (IShellLinkW)new ShellLink(); l.SetPath(Exe); l.SetWorkingDirectory(Dir); l.SetDescription("Obiettivi e step nel tempo"); l.SetIconLocation(Exe, 0); ((IPersistFile)l).Save(Link, true); }
        catch (Exception e) { App.Log("Menu Start: " + e.Message); }
    }

    /// <summary>Da «App installate»: toglie programma, menu Start e registrazione. Obiettivi, step e copie restano.</summary>
    public static void Togli()
    {
        try { File.Delete(Link); } catch { } try { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(Key, false); } catch { }
        foreach (var x in new[] { Classi + @"AppUserModelId\" + Id, Classi + "tappe" }) try { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(x, false); } catch { }
        try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Run, true); k?.DeleteValue("Tappe", false); } catch { }
        foreach (var p in Process.GetProcessesByName("Tappe")) if (p.Id != Environment.ProcessId) try { p.Kill(); } catch { }
        try { Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping -n 4 127.0.0.1 >nul & rmdir /s /q \"{Dir}\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); } catch { }
    }

    /// <summary>È già aperta: porta avanti quella.</summary>
    public static void Davanti() { var h = FindWindow(null, "Tappe"); if (h == 0) return; if (IsIconic(h)) ShowWindow(h, 9); SetForegroundWindow(h); }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowW")] static extern nint FindWindow(string? kind, string title);
    [DllImport("user32.dll")] static extern bool IsIconic(nint h); [DllImport("user32.dll")] static extern bool ShowWindow(nint h, int how); [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint h);

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink;
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW // l'ordine è quello di Windows: non spostare le righe
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder file, int max, IntPtr data, uint flags);
        void GetIDList(out IntPtr id); void SetIDList(IntPtr id);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder name, int max); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder dir, int max); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder args, int max); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short key); void SetHotkey(short key); void GetShowCmd(out int cmd); void SetShowCmd(int cmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder path, int max, out int index); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved); void Resolve(IntPtr window, uint flags); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }
}
#endif
