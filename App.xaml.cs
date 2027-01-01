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
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
#if FINESTRE
            Resources = Stili.Leggi();
#endif
            if (Program.Veloce) { Stile.Avvia(); new FinestraVeloce(() => Environment.Exit(0)).Mostra(); return; }
            Window = new MainWindow(); Window.Activate(); Log($"Aperta, versione {Aggiorna.Now}"); Pronta();
        }
        catch (Exception e) { Log("Finestra: " + e); throw; }
    }
    /// <summary>L'installatore aspetta questo segno: se non arriva rimette la versione di prima.</summary>
    static async void Pronta() { await Task.Delay(1500); try { Directory.CreateDirectory(DataDir); File.WriteAllText(Path.Combine(DataDir, "pronta.txt"), Aggiorna.Now.ToString()); } catch { } }
    public static void Log(string text)
    {
        try { var d = Directory.Exists(Cartella.Home) ? Path.Combine(Cartella.Home, "PROGRAMMAZIONE") : DataDir; Directory.CreateDirectory(d); File.AppendAllText(Path.Combine(d, "registro.txt"), $"{DateTime.Now:dd/MM HH:mm:ss} {text}\n"); } catch { }
#if !FINESTRE
        Console.WriteLine(text);
#endif
    }
}
