using System.Diagnostics; using System.Runtime.InteropServices; using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Input; using VideoCreatorStudio;
using static TappeApp.P;
namespace TappeApp;

/// <summary>Scrittura veloce: una finestrella che si apre sopra qualunque programma. Invio aggiunge, Esc o un clic fuori chiude.</summary>
sealed class FinestraVeloce : Window
{
    const int Largo = 680, Alto = 112; readonly RigaVeloce _riga; readonly Action? _chiusa; bool _via;
    public FinestraVeloce(Action? chiusa = null)
    {
        _chiusa = chiusa; Title = "Scrittura veloce"; const string invito = "Scrivi cosa devi fare"; var sotto = Mono(invito, 12, Forma.Orange); sotto.TextWrapping = TextWrapping.Wrap;
        _riga = new RigaVeloce((s, come) => { try { Dati.Accoda(s); sotto.Text = $"Aggiunto: {s.Nome}. {come}"; } catch (Exception e) { App.Log("Scrittura veloce: " + e.Message); sotto.Text = "Non riesco a salvare: " + e.Message; } });
        _riga.Campo.FontSize = 15; _riga.Campo.TextChanged += (_, _) => { if (_riga.Campo.Text.Length > 0) sotto.Text = _riga.Capito.Text.Length > 0 ? _riga.Capito.Text : invito; };
        var dentro = Col(14, Mattoni.Colonne([-1, 0], 12, _riga.Campo, _riga.Tasto), Sides(sotto, Mu("Invio aggiunge, Esc chiude"))); dentro.VerticalAlignment = VerticalAlignment.Top; dentro.SizeChanged += (_, e) => Alta(e.NewSize.Height + 40);
        var radice = new Grid { Background = B("StudioWindowBrush"), RequestedTheme = ElementTheme.Dark, Padding = T(20), Children = { dentro } };
        radice.KeyDown += (_, e) => { if (e.Key == Windows.System.VirtualKey.Escape) { e.Handled = true; Via(); } }; radice.Loaded += (_, _) => _riga.Campo.Focus(FocusState.Programmatic); Content = radice;
        Activated += (_, e) => { if (e.WindowActivationState.ToString() == "Deactivated") { if (_aperta) Via(); } else _riga.Campo.Focus(FocusState.Programmatic); }; Closed += (_, _) => { _via = true; _chiusa?.Invoke(); };
    }
    /// <summary>Se quello che scrivi va a capo, la finestrella cresce.</summary>
    void Alta(double h) { try { h = Math.Max(h, Alto); double s = Content?.XamlRoot?.RasterizationScale ?? 1; int a = (int)Math.Ceiling(h * s); if (_mostrata && Math.Abs(AppWindow.Size.Height - a) > 1) AppWindow.Resize(new() { Width = AppWindow.Size.Width, Height = a }); } catch (Exception e) { App.Log("Scrittura veloce: " + e.Message); } }
    bool _mostrata, _aperta; void Via() { if (_via) return; _via = true; DispatcherQueue.TryEnqueue(Close); }

    public void Mostra()
    {
        try
        {
            if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter p) { p.IsResizable = false; p.IsMaximizable = false; p.IsMinimizable = false; p.IsAlwaysOnTop = true; p.SetBorderAndTitleBar(true, false); }
#if FINESTRE
            AppWindow.IsShownInSwitchers = false; var h = WinRT.Interop.WindowNative.GetWindowHandle(this); GetCursorPos(out var c); var area = Microsoft.UI.Windowing.DisplayArea.GetFromPoint(new(c.X, c.Y), Microsoft.UI.Windowing.DisplayAreaFallback.Nearest).WorkArea; // sullo schermo dove sta il mouse
            AppWindow.Move(new(area.X + area.Width / 2, area.Y + area.Height / 4)); double s = GetDpiForWindow(h) / 96.0; int w = (int)(Largo * s), a = (int)(Alto * s);
            int tondo = 2, filo = 0x4C4545; DwmSetWindowAttribute(h, 33, ref tondo, 4); DwmSetWindowAttribute(h, 34, ref filo, 4); AppWindow.MoveAndResize(new(area.X + (area.Width - w) / 2, area.Y + area.Height / 4, w, a));
#else
            AppWindow.Resize(new() { Width = Largo, Height = Alto });
#endif
        }
        catch (Exception e) { App.Log("Scrittura veloce: " + e.Message); }
        _mostrata = true; Activate();
#if FINESTRE
        SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
#endif
        _ = Task.Delay(400).ContinueWith(_ => _aperta = true); // mentre si apre Windows può toglierle il posto un attimo
    }
#if FINESTRE
    [StructLayout(LayoutKind.Sequential)] struct Punto { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Punto p); [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint h); [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint h); [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint h, int cosa, ref int valore, int peso);
#endif
}

/// <summary>
/// La combinazione di tasti che apre la scrittura veloce da qualunque programma. La tiene la copia senza finestra (--avvisi) o, se non c'è,
/// la finestra aperta: Windows la dà a uno solo, e l'altro riprova ogni mezzo minuto.
/// </summary>
static class Scorciatoia
{
    public const string Nome = "Ctrl + Alt + T";
#if FINESTRE
    const string Campanello = @"Local\Tappe.ApriVeloce";
    /// <summary>Resta in ascolto su questo filo. <paramref name="ogni"/> gira subito e poi ogni 30 secondi; false = basta.</summary>
    public static void Ascolta(Action premuto, Func<bool> ogni)
    {
        bool mia = false; void Prendi() { if (Dati.Scelte.Veloce == mia) return; if (mia) { UnregisterHotKey(0, 1); mia = false; } else mia = RegisterHotKey(0, 1, 0x4003, 0x54); } // Ctrl + Alt, senza ripetizione, T
        if (!ogni()) return; Prendi(); SetTimer(0, 0, 30000, 0);
        while (GetMessage(out var m, 0, 0, 0) > 0)
            if (m.Cosa == 0x0312) { try { if (Dati.Scelte.Veloce) premuto(); } catch (Exception e) { App.Log("Scrittura veloce: " + e.Message); } } else if (m.Cosa == 0x0113) { if (!ogni()) break; Prendi(); }
        if (mia) UnregisterHotKey(0, 1);
    }
    /// <summary>Dalla copia senza finestra: se Tappe è aperta la apre lei, subito; altrimenti parte una copia solo per questo.</summary>
    public static void Apri(string exe)
    {
        AllowSetForegroundWindow(-1); if (EventWaitHandle.TryOpenExisting(Campanello, out var c)) { using (c) c.Set(); return; }
        Process.Start(new ProcessStartInfo(exe, "--veloce") { UseShellExecute = false })?.Dispose();
    }
    public static void DaFinestra(Window w)
    {
        var coda = w.DispatcherQueue; FinestraVeloce? ora = null; void Mostra() => coda.TryEnqueue(() => { try { if (ora is not null) { ora.Activate(); return; } ora = new(() => ora = null); ora.Mostra(); } catch (Exception e) { App.Log("Scrittura veloce: " + e); ora = null; } });
        new Thread(() => { using var c = new EventWaitHandle(false, EventResetMode.AutoReset, Campanello); while (c.WaitOne()) Mostra(); }) { IsBackground = true }.Start();
        new Thread(() => Ascolta(Mostra, () => true)) { IsBackground = true }.Start(); w.Closed += (_, _) => { try { ora?.Close(); } catch { } };
    }
    [StructLayout(LayoutKind.Sequential)] struct Messaggio { public nint Finestra; public uint Cosa; public nint W, L; public uint Ora; public int X, Y; }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(nint h, int id, uint con, uint tasto); [DllImport("user32.dll")] static extern bool UnregisterHotKey(nint h, int id); [DllImport("user32.dll")] static extern nuint SetTimer(nint h, nuint id, uint ms, nint f); [DllImport("user32.dll", EntryPoint = "GetMessageW")] static extern int GetMessage(out Messaggio m, nint h, uint da, uint a); [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int chi);
#else
    public static void DaFinestra(Window w) { }
#endif
}
