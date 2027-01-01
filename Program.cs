#if FINESTRE
using System.Runtime.InteropServices; using Microsoft.UI.Dispatching; using Microsoft.UI.Xaml;
#else
using Uno.UI.Hosting;
#endif
namespace TappeApp;
public static class Program
{
    /// <summary>Questa copia apre solo la scrittura veloce.</summary>
    public static bool Veloce { get; private set; }
#if FINESTRE
    [DllImport("Microsoft.ui.xaml.dll")] static extern void XamlCheckProcessRequirements();
#endif
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => App.Log("Errore: " + e.ExceptionObject);
        Veloce = args.Contains("--veloce");
#if FINESTRE
        if (args.Contains("--disinstalla")) { Installa.Togli(); return; }
        if (args.Contains("--avvisi")) { Avvisi.Resta(args.Contains("--riaperta")); return; }
        if (args.Contains("--prova-avviso")) { Avvisi.Manda("Prova di Tappe", ["Se leggi questo, gli avvisi funzionano."]); return; }
        if (!Veloce) Installa.Avvia();
        // Una finestra sola: due insieme si coprirebbero i salvataggi. Dopo un aggiornamento si aspetta che la vecchia si chiuda.
        using var sola = new Mutex(false, Veloce ? @"Local\Tappe.ScritturaVeloce" : @"Local\Tappe.Finestra"); try { if (!sola.WaitOne(args.Contains("--riaperta") ? 10000 : 0)) { if (!Veloce) Installa.Davanti(); return; } } catch (AbandonedMutexException) { }
#endif
#if !FINESTRE // prove su Linux, senza finestra
        if (args.Contains("--prova-testi")) { while (Console.ReadLine() is { } r) Console.WriteLine(r + "  =>  " + (Capisci.Leggi(r) is { } x ? $"{x.Cosa.Nome} | {x.Etichetta}" : "niente")); Dati.Leggi(); Console.WriteLine("AVVISO " + (Avvisi.Testo(Dati.Guarda()!, true) is { } m ? m.Titolo + ": " + string.Join(" / ", m.Righe) : "nessuno")); return; }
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
