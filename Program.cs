using Uno.UI.Hosting;
namespace TappeApp;
public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => App.Log("Errore: " + e.ExceptionObject);
#if FINESTRE
        if (args.Contains("--disinstalla")) { Installa.Togli(); return; }
        if (args.Contains("--avvisi")) { Avvisi.Resta(args.Contains("--riaperta")); return; }
        if (args.Contains("--prova-avviso")) { Avvisi.Manda("Prova di Tappe", ["Se leggi questo, gli avvisi funzionano."]); return; }
        if (Installa.Avvia()) return;
        // Una finestra sola: due insieme si coprirebbero i salvataggi. Dopo un aggiornamento si aspetta che la vecchia si chiuda.
        using var sola = new Mutex(false, @"Local\Tappe.Finestra"); try { if (!sola.WaitOne(args.Contains("--riaperta") ? 10000 : 0)) { Installa.Davanti(); return; } } catch (AbandonedMutexException) { }
#endif
        try
        {
            var b = UnoPlatformHostBuilder.Create().App(() => new App());
#if FINESTRE
            b = b.UseWin32();
#else
            b = b.UseX11();
#endif
            b.Build().Run();
        }
        catch (Exception e) { App.Log("Avvio: " + e); throw; }
    }
}
