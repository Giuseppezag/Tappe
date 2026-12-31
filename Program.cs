#if FINESTRE
using System.Runtime.InteropServices; using Microsoft.UI.Dispatching; using Microsoft.UI.Xaml;
#else
using Uno.UI.Hosting;
#endif
namespace TappeApp;
public static class Program
{
#if FINESTRE
    [DllImport("Microsoft.ui.xaml.dll")] static extern void XamlCheckProcessRequirements();
#endif
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => App.Log("Errore: " + e.ExceptionObject);
#if FINESTRE
        if (args.Contains("--disinstalla")) { Installa.Togli(); return; }
        if (args.Contains("--avvisi")) { Avvisi.Resta(args.Contains("--riaperta")); return; }
        if (args.Contains("--prova-avviso")) { Avvisi.Manda("Prova di Tappe", ["Se leggi questo, gli avvisi funzionano."]); return; }
        Installa.Avvia();
        // Una finestra sola: due insieme si coprirebbero i salvataggi. Dopo un aggiornamento si aspetta che la vecchia si chiuda.
        using var sola = new Mutex(false, @"Local\Tappe.Finestra"); try { if (!sola.WaitOne(args.Contains("--riaperta") ? 10000 : 0)) { Installa.Davanti(); return; } } catch (AbandonedMutexException) { }
#endif
        try
        {
#if FINESTRE
            XamlCheckProcessRequirements(); WinRT.ComWrappersSupport.InitializeComWrappers();
            Application.Start(p => { SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread())); _ = new App(); });
#else
            UnoPlatformHostBuilder.Create().App(() => new App()).UseX11().Build().Run(); // solo per le prove su Linux: stesso codice, stesso aspetto
#endif
        }
        catch (Exception e) { App.Log("Avvio: " + e); throw; }
    }
}
