using System.Diagnostics; using System.Text.RegularExpressions; using Microsoft.UI.Xaml;
namespace TappeApp;
/// <summary>Come le altre app: se in IPForma\TAPPE\PROGRAMMAZIONE\Aggiornamento compare un «Tappe-update-1.0.N.exe» più nuovo, l'app si sostituisce e si riapre.</summary>
static class Aggiorna
{
    static string Folder => Path.Combine(Cartella.Home, "PROGRAMMAZIONE", "Aggiornamento");
    static string Tried => Path.Combine(App.DataDir, "aggiornamento-tentato.txt");
    static long _size = -1; static DispatcherTimer? _timer;
    public static Version Now { get; } = typeof(App).Assembly.GetName().Version is { } v ? new(v.Major, v.Minor, v.Build) : new(0, 0, 0);
    public static void Start()
    {
        if (Environment.ProcessPath is { } me) foreach (var f in Directory.GetFiles(Path.GetDirectoryName(me)!, Path.GetFileName(me) + ".*.old")) try { File.Delete(f); } catch { } // quella ancora aperta per gli avvisi si toglie la volta dopo
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) }; _timer.Tick += (_, _) => Check(); _timer.Start();
    }
    /// <summary>Un nome sempre nuovo: la copia degli avvisi può tenere aperta quella di prima.</summary>
    public static string Vecchio(string exe) => $"{exe}.{DateTime.Now.Ticks}.old";
    static (string File, Version V)? Newest() => !Directory.Exists(Folder) ? null : Directory.GetFiles(Folder, "Tappe-update-*.exe").Select(f => (f, Regex.Match(f, @"Tappe-update-(\d+\.\d+\.\d+)\.exe$", RegexOptions.IgnoreCase))).Where(x => x.Item2.Success).Select(x => ((string, Version)?)(x.f, Version.Parse(x.Item2.Groups[1].Value))).OrderByDescending(x => x!.Value.Item2).FirstOrDefault();
    static void Check()
    {
        try
        {
            if (Newest() is not { } n || n.V <= Now || File.Exists(Tried) && File.ReadAllText(Tried).Trim() == n.V.ToString()) return;
            long s = new FileInfo(n.File).Length; if (s != _size) { _size = s; return; } // OneDrive lo scrive a pezzi
            Apply(n.File, n.V);
        }
        catch (Exception e) { App.Log("Aggiornamento: " + e.Message); }
    }
    /// <summary>Null se è partito, altrimenti il motivo.</summary>
    public static string? Force()
    {
        try { if (Newest() is not { } n || n.V <= Now) return $"Sei già aggiornato: versione {Now}."; Apply(n.File, n.V); return null; }
        catch (Exception e) { App.Log("Aggiornamento: " + e.Message); return "Aggiornamento non riuscito: " + e.Message; }
    }
    static void Apply(string file, Version v)
    {
        var me = Environment.ProcessPath!; Directory.CreateDirectory(App.DataDir); File.WriteAllText(Tried, v.ToString());
        var old = Vecchio(me); File.Copy(file, me + ".new", true); File.SetLastWriteTimeUtc(me + ".new", DateTime.UtcNow); File.Move(me, old);
        try { File.Move(me + ".new", me); } catch { File.Move(old, me, true); throw; }
        Process.Start(new ProcessStartInfo(me, "--riaperta") { UseShellExecute = true }); Environment.Exit(0);
    }
}
