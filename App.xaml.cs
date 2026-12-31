using Microsoft.UI.Xaml;
namespace TappeApp;
/// <summary>La cartella dell'app in IPForma: ci stanno gli aggiornamenti e le copie dei dati.</summary>
static class Cartella { public static string Home { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "IPForma", "TAPPE"); }
public partial class App : Application
{
    public static string DataDir { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tappe");
    public static MainWindow? Window { get; private set; }
    public App()
    {
        RequestedTheme = ApplicationTheme.Dark; InitializeComponent();
        UnhandledException += (_, e) => { Log("Errore: " + e.Exception); e.Handled = true; };
    }
    protected override void OnLaunched(LaunchActivatedEventArgs args) { try { Window = new MainWindow(); Window.Activate(); Log($"Aperta, versione {Aggiorna.Now}"); } catch (Exception e) { Log("Finestra: " + e); throw; } }
    public static void Log(string text)
    {
        try { var d = Directory.Exists(Cartella.Home) ? Path.Combine(Cartella.Home, "PROGRAMMAZIONE") : DataDir; Directory.CreateDirectory(d); File.AppendAllText(Path.Combine(d, "registro.txt"), $"{DateTime.Now:dd/MM HH:mm:ss} {text}\n"); } catch { }
#if !FINESTRE
        Console.WriteLine(text);
#endif
    }
}
