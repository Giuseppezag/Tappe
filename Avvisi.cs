using System.Diagnostics; using System.Security;
namespace TappeApp;
/// <summary>
/// Un solo avviso al giorno, dalle 8 in poi: il riepilogo del mattino, oppure (se è spento) solo gli step che iniziano oggi e
/// hanno «Avvisami». Con «Parti con Windows» lo manda una copia senza finestra (--avvisi), se no la finestra quando è aperta.
/// </summary>
static class Avvisi
{
    const int Ora = 8;
    static string Segno => Path.Combine(App.DataDir, "ultimo-avviso.txt");

    /// <summary>Cosa dire oggi: null se niente.</summary>
    public static (string Titolo, string[] Righe)? Testo(Tutto t, bool mattino)
    {
        var oggi = Dati.Oggi; var aperti = Dati.InOrdine(t.Step.Where(s => s.Datato && !s.Fatto && s.Dal <= oggi)).ToArray();
        if (!mattino) aperti = [.. aperti.Where(s => s.Dal == oggi && s.Avviso)];
        var ripetute = mattino ? t.Step.Where(s => Dati.Tocca(s, oggi) && !Dati.FattaIl(s, oggi)).ToArray() : []; bool rivedi = mattino && oggi.DayOfWeek == DayOfWeek.Sunday && t.Obiettivi.Length > 0; int quante = aperti.Length + ripetute.Length;
        if (quante == 0) return rivedi ? ("Oggi c'è la revisione", ["Guarda la settimana che viene e scegli le priorità."]) : null;
        string Nome(Step s) => s.Nome + (s.Al < oggi ? ", in ritardo" : s.Al == oggi ? ", da finire oggi" : s.Dal == oggi ? ", inizia oggi" : "");
        var righe = aperti.OrderBy(s => s.Al).Select(Nome).Concat(ripetute.Select(s => s.Nome)).ToArray(); // Windows mostra poche righe
        return (mattino ? (quante == 1 ? "Oggi hai una cosa" : $"Oggi hai {quante} cose") + (rivedi ? " e la revisione" : "") : aperti.Length == 1 ? "Oggi inizia uno step" : $"Oggi iniziano {aperti.Length} step",
            righe.Length <= 3 ? righe : [righe[0], righe[1], $"e altri {righe.Length - 2}"]);
    }

    /// <summary>Da chiamare spesso: agisce una volta al giorno.</summary>
    public static void Controlla()
    {
        try
        {
            if (DateTime.Now.Hour < Ora) return; var oggi = Dati.Oggi.ToString("yyyy-MM-dd");
            if (File.Exists(Segno) && File.ReadAllText(Segno).Trim() == oggi) return;
            bool prima = !File.Exists(Segno); var t = Dati.Guarda(); if (t is null && !prima) return; // file occupato: si riprova fra poco
            Directory.CreateDirectory(App.DataDir); File.WriteAllText(Segno, oggi); if (prima) return; // appena installata: si parte da domani
            Dati.LeggiScelte(); if (Testo(t!, Dati.Scelte.Mattino) is { } x) Manda(x.Titolo, x.Righe);
        }
        catch (Exception e) { App.Log("Avvisi: " + e.Message); }
    }

    /// <summary>Avviso di Windows, passando da PowerShell che c'è già: il testo viaggia in una variabile, mai dentro il comando.</summary>
    public static void Manda(string titolo, string[] righe)
    {
#if FINESTRE
        string xml = $"<toast activationType=\"protocol\" launch=\"tappe:oggi\"><visual><binding template=\"ToastGeneric\"><text>{SecurityElement.Escape(titolo)}</text><text>{SecurityElement.Escape(string.Join("\n", righe))}</text></binding></visual></toast>";
        const string cmd = "$null=[Windows.UI.Notifications.ToastNotificationManager,Windows.UI.Notifications,ContentType=WindowsRuntime];$null=[Windows.Data.Xml.Dom.XmlDocument,Windows.Data.Xml.Dom.XmlDocument,ContentType=WindowsRuntime];$x=New-Object Windows.Data.Xml.Dom.XmlDocument;$x.LoadXml($env:TAPPE_AVVISO);[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier('" + Installa.Id + "').Show((New-Object Windows.UI.Notifications.ToastNotification $x))";
        var p = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe")) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardError = true };
        foreach (var a in new[] { "-NoProfile", "-NonInteractive", "-Command", cmd }) p.ArgumentList.Add(a); p.Environment["TAPPE_AVVISO"] = xml;
        using var run = Process.Start(p)!; var err = run.StandardError.ReadToEndAsync(); if (!run.WaitForExit(30000)) { run.Kill(); App.Log("Avviso: Windows non ha risposto"); } else App.Log(run.ExitCode == 0 && err.Result.Length == 0 ? "Avviso mandato" : "Avviso: " + err.Result.Trim());
#else
        App.Log($"AVVISO {titolo}: {string.Join(" | ", righe)}");
#endif
    }

#if FINESTRE
    /// <summary>La copia senza finestra: resta accesa finché «Parti con Windows» è acceso e lascia il posto alla versione nuova dopo un aggiornamento.</summary>
    public static void Resta(bool aspetta)
    {
        using var solo = new Mutex(false, @"Local\Tappe.Avvisi"); try { if (!solo.WaitOne(aspetta ? 10000 : 0)) return; } catch (AbandonedMutexException) { }
        var me = Environment.ProcessPath!; var mia = File.GetLastWriteTimeUtc(me); Task avviso = Task.CompletedTask;
        Scorciatoia.Ascolta(() => { Dati.LeggiScelte(); if (Dati.Scelte.Veloce) Scorciatoia.Apri(me); }, () =>
        {
            Dati.LeggiScelte(); if (!Dati.Scelte.Avvio) return false; if (avviso.IsCompleted) avviso = Task.Run(Controlla);
            try { if (File.Exists(me) && File.GetLastWriteTimeUtc(me) != mia) { Process.Start(new ProcessStartInfo(me, "--avvisi --riaperta") { UseShellExecute = false }); return false; } } catch (Exception e) { App.Log("Avvisi: " + e.Message); }
            return true;
        });
    }
    /// <summary>Mette o toglie l'avvio con Windows e accende subito la copia senza finestra.</summary>
    public static void Avvio(bool acceso)
    {
        try
        {
            var me = Environment.ProcessPath!; using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Installa.Run);
            if (!acceso) { k.DeleteValue("Tappe", false); return; }
            k.SetValue("Tappe", $"\"{me}\" --avvisi"); Process.Start(new ProcessStartInfo(me, "--avvisi") { UseShellExecute = false });
        }
        catch (Exception e) { App.Log("Avvio con Windows: " + e.Message); }
    }
#else
    public static void Avvio(bool acceso) { }
#endif
}
