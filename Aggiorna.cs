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
        _ = Task.Delay(20000).ContinueWith(_ => { try { foreach (var d in Directory.GetDirectories(Path.GetDirectoryName(Environment.ProcessPath!)!, ".*")) try { Directory.Delete(d, true); } catch { } } catch { } }); // i file della versione di prima
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) }; _timer.Tick += (_, _) => Check(); _timer.Start();
    }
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
        // Il file è l'installatore: mette i file nuovi, riapre l'app e, se non parte, rimette quelli di prima
        Directory.CreateDirectory(App.DataDir); File.WriteAllText(Tried, v.ToString()); var mio = Path.Combine(App.DataDir, "aggiorna.exe"); File.Copy(file, mio, true);
        Process.Start(new ProcessStartInfo(mio, "--aggiorna") { UseShellExecute = true, WorkingDirectory = App.DataDir }); Environment.Exit(0);
    }
}
