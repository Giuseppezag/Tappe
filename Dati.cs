using System.Text.Json;
namespace TappeApp;

/// <param name="Inizio">Il giorno in cui è stato scritto: da lì parte la sua fascia nel calendario.</param>
sealed record Obiettivo(int Id, string Nome, DateOnly Fine, DateOnly? Inizio = null);
/// <param name="FattoIl">Il giorno in cui è stato segnato fatto: serve a contare i ritardi chiusi oggi.</param>
sealed record Step(int Id, int Obiettivo, string Nome, DateOnly Dal, DateOnly Al, bool Fatto, bool Avviso, DateOnly? FattoIl = null);
sealed record Tutto(Obiettivo[] Obiettivi, Step[] Step) { public static readonly Tutto Vuoto = new([], []); }
sealed record Impostazioni(bool Avvio = true, bool Mattino = true, bool Dopo = false, bool Mesi = false, int Aperto = 0);
enum Fase { Fare, Corso, Fatto, Ritardo }
enum Presa { Sposta, Inizio, Fine }

/// <summary>
/// Obiettivi, step e impostazioni. Stanno in %LOCALAPPDATA%\Tappe; una copia al giorno va in IPForma\TAPPE\Copie.
/// Ogni cambio passa da <see cref="Cambia"/>, che salva e permette di tornare indietro.
/// </summary>
static class Dati
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static readonly Stack<Tutto> _prima = new(), _poi = new();
    static string File => Path.Combine(App.DataDir, "dati.json");
    static string FileScelte => Path.Combine(App.DataDir, "impostazioni.json");

    public static Tutto Ora { get; private set; } = Tutto.Vuoto;
    public static Impostazioni Scelte { get; private set; } = new();
    /// <summary>Qualcosa è cambiato: la finestra si ridisegna.</summary>
    public static event Action? Cambiato;
    /// <summary>Un problema da dire a Giuseppe.</summary>
    public static event Action<string>? Problema;

    public static DateOnly Oggi
    {
        get
        {
#if !FINESTRE
            if (Environment.GetEnvironmentVariable("TAPPE_OGGI") is { Length: > 0 } d) return DateOnly.Parse(d[0] == '/' ? System.IO.File.ReadAllText(d).Trim() : d, System.Globalization.CultureInfo.InvariantCulture);
#endif
            return DateOnly.FromDateTime(DateTime.Now);
        }
    }

    // ───────── Leggere e salvare ─────────

    /// <summary>Null se è andata bene, altrimenti cosa dire a Giuseppe.</summary>
    public static string? Leggi()
    {
        LeggiScelte(); if (Prova(File) is { } t) { Ora = t; if (t.Obiettivi.Any(o => o.Inizio is null)) { Ora = t with { Obiettivi = [.. t.Obiettivi.Select(o => o.Inizio is null ? o with { Inizio = Oggi } : o)] }; Salva(); } return null; } // la 1.0.1 non salvava l'inizio
        bool cera = System.IO.File.Exists(File); if (!cera && !System.IO.File.Exists(File + ".bak")) return null; // prima volta
        if (cera) try { System.IO.File.Move(File, Path.Combine(App.DataDir, $"dati rovinati {DateTime.Now:yyyy-MM-dd HH.mm.ss}.json")); } catch (Exception e) { App.Log("Dati rovinati: " + e.Message); }
        if (Prova(File + ".bak") is { } b) { Ora = b; Salva(); return "Il file con i tuoi obiettivi era rovinato. Ho rimesso la versione salvata subito prima: controlla l'ultima modifica."; }
        return "Il file con i tuoi obiettivi era rovinato e non sono riuscito a leggerlo. L'ho messo da parte: scrivi a Claude, che può provare a recuperarlo dalle copie in IPForma\\TAPPE\\Copie.";
    }
    static Tutto? Prova(string file)
    {
        try { return System.IO.File.Exists(file) && JsonSerializer.Deserialize<Tutto>(System.IO.File.ReadAllText(file)) is { Obiettivi: not null, Step: not null } t ? t : null; }
        catch (Exception e) { App.Log($"Lettura di {Path.GetFileName(file)}: {e.Message}"); return null; }
    }
    /// <summary>Solo uno sguardo al file, senza toccare niente: serve agli avvisi, che girano a parte.</summary>
    public static Tutto? Guarda() => System.IO.File.Exists(File) ? Prova(File) : Tutto.Vuoto;
    public static void LeggiScelte() { try { if (System.IO.File.Exists(FileScelte)) Scelte = JsonSerializer.Deserialize<Impostazioni>(System.IO.File.ReadAllText(FileScelte)) ?? new(); } catch (Exception e) { App.Log("Impostazioni: " + e.Message); } }

    static void Scrivi(string file, string testo) { Directory.CreateDirectory(App.DataDir); System.IO.File.WriteAllText(file + ".new", testo); if (System.IO.File.Exists(file)) System.IO.File.Replace(file + ".new", file, file + ".bak"); else System.IO.File.Move(file + ".new", file); }
    static void Salva()
    {
        try { Scrivi(File, JsonSerializer.Serialize(Ora, Json)); }
        catch (Exception e) { App.Log("Salvataggio: " + e.Message); Problema?.Invoke("Non riesco a salvare l'ultima modifica: " + e.Message); return; }
        try
        {
            if (!Directory.Exists(Cartella.Home)) return; var d = Path.Combine(Cartella.Home, "Copie"); Directory.CreateDirectory(d);
            System.IO.File.Copy(File, Path.Combine(d, $"dati {DateTime.Now:yyyy-MM-dd}.json"), true);
            foreach (var f in Directory.GetFiles(d, "dati ????-??-??.json").OrderDescending().Skip(14)) System.IO.File.Delete(f);
        }
        catch (Exception e) { App.Log("Copia: " + e.Message); }
    }
    public static void Imposta(Impostazioni s, bool ridisegna = true) { Scelte = s; try { Scrivi(FileScelte, JsonSerializer.Serialize(s, Json)); } catch (Exception e) { App.Log("Impostazioni: " + e.Message); } if (ridisegna) Cambiato?.Invoke(); }

    // ───────── Cambiare ─────────

    public static bool Indietro => _prima.Count > 0; public static bool Avanti => _poi.Count > 0;
    public static void Cambia(Tutto t) { _prima.Push(Ora); _poi.Clear(); Ora = t; Salva(); Cambiato?.Invoke(); }
    public static void Torna() { if (_prima.TryPop(out var t)) { _poi.Push(Ora); Ora = t; Salva(); Cambiato?.Invoke(); } }
    public static void Rifai() { if (_poi.TryPop(out var t)) { _prima.Push(Ora); Ora = t; Salva(); Cambiato?.Invoke(); } }

    static int Nuovo(IEnumerable<int> usati) => usati.DefaultIfEmpty(0).Max() + 1;
    /// <summary>Aggiunge (Id 0) o sostituisce. Restituisce l'Id.</summary>
    public static int Metti(Obiettivo o) { bool nuovo = o.Id == 0; if (nuovo) o = o with { Id = Nuovo(Ora.Obiettivi.Select(x => x.Id)), Inizio = Oggi }; Cambia(Ora with { Obiettivi = nuovo ? [.. Ora.Obiettivi, o] : [.. Ora.Obiettivi.Select(x => x.Id == o.Id ? o : x)] }); return o.Id; }
    public static void Metti(Step s) { bool nuovo = s.Id == 0; if (nuovo) s = s with { Id = Nuovo(Ora.Step.Select(x => x.Id)) }; Cambia(Ora with { Step = nuovo ? [.. Ora.Step, s] : [.. Ora.Step.Select(x => x.Id == s.Id ? s : x)] }); }
    public static void Togli(Step s) => Cambia(Ora with { Step = [.. Ora.Step.Where(x => x.Id != s.Id)] });
    public static void Togli(Obiettivo o) => Cambia(new([.. Ora.Obiettivi.Where(x => x.Id != o.Id)], [.. Ora.Step.Where(x => x.Obiettivo != o.Id)]));
    /// <summary>Un giorno in più: chi è già iniziato (o in ritardo) si allunga almeno fino a domani, chi deve iniziare si sposta intero.</summary>
    public static void Rimanda(Step s) { var oggi = Oggi; Metti(s.Dal > oggi ? s with { Dal = s.Dal.AddDays(1), Al = s.Al.AddDays(1) } : s with { Al = (s.Al > oggi ? s.Al : oggi).AddDays(1) }); }

    /// <summary>Trascinare un blocco o un suo bordo di tanti giorni. Con «dopo» slittano anche gli step successivi dello stesso obiettivo.</summary>
    public static Step[] Muovi(Step[] tutti, int id, Presa presa, int giorni, bool dopo)
    {
        var me = tutti.First(s => s.Id == id); int n = presa == Presa.Fine ? Math.Max(giorni, me.Dal.DayNumber - me.Al.DayNumber) : giorni;
        return [.. tutti.Select(s =>
            s.Id == id ? presa switch
            {
                Presa.Sposta => s with { Dal = s.Dal.AddDays(n), Al = s.Al.AddDays(n) },
                Presa.Inizio => s with { Dal = s.Dal.AddDays(n) > s.Al ? s.Al : s.Dal.AddDays(n) },
                _ => s with { Al = s.Al.AddDays(n) },
            }
            : dopo && presa != Presa.Inizio && s.Obiettivo == me.Obiettivo && !s.Fatto && s.Dal > me.Al ? s with { Dal = s.Dal.AddDays(n), Al = s.Al.AddDays(n) } : s)];
    }

    // ───────── Leggere il tempo ─────────

    public static Fase Fase(Step s) => s.Fatto ? TappeApp.Fase.Fatto : s.Al < Oggi ? TappeApp.Fase.Ritardo : s.Dal <= Oggi ? TappeApp.Fase.Corso : TappeApp.Fase.Fare;
    public static Step Segna(Step s, bool fatto) => s with { Fatto = fatto, FattoIl = fatto ? Oggi : null };

    // ───────── Quanto manca: i conti delle schede in alto (regole di Giuseppe, 31/12/2026) ─────────

    /// <summary>Le attività di oggi: gli step da finire oggi e quelli in ritardo. Un ritardo chiuso oggi resta contato fino a mezzanotte.</summary>
    public static bool DiOggi(Step s) => s.Al == Oggi || s.Al < Oggi && (!s.Fatto || s.FattoIl == Oggi);
    /// <summary>Attivo finché la sua data non è passata o ha ancora step aperti.</summary>
    static bool Attivo(Obiettivo o) => o.Fine >= Oggi || Ora.Step.Any(s => s.Obiettivo == o.Id && !s.Fatto);
    static bool DelMese(Step s) { var primo = new DateOnly(Oggi.Year, Oggi.Month, 1); return s.Dal < primo.AddMonths(1) && s.Al >= primo; }
    static (int Fatti, int Tutti) Conta(IEnumerable<Step> x) { var l = x.ToArray(); return (l.Count(s => s.Fatto), l.Length); }
    public static (int Fatti, int Tutti) ContoOggi => Conta(Ora.Step.Where(DiOggi));
    public static (int Fatti, int Tutti) ContoObiettivi { get { var attivi = Ora.Obiettivi.Where(Attivo).Select(o => o.Id).ToHashSet(); return Conta(Ora.Step.Where(s => attivi.Contains(s.Obiettivo))); } }
    public static (int Fatti, int Tutti) ContoMese => Conta(Ora.Step.Where(DelMese));

    public static IEnumerable<Step> InOrdine(IEnumerable<Step> s) => s.OrderBy(x => x.Dal).ThenBy(x => x.Al).ThenBy(x => x.Id);
    /// <summary>Da quando a quando va un obiettivo: dal giorno in cui è nato (o dal primo step, se viene prima) alla sua data.</summary>
    public static (DateOnly Dal, DateOnly Al) Arco(Obiettivo o) { var da = Di(o.Id).Select(s => s.Dal).Append(o.Inizio ?? Oggi).Min(); return (da > o.Fine ? o.Fine : da, o.Fine); }
    public static Step[] Di(int obiettivo) => [.. InOrdine(Ora.Step.Where(s => s.Obiettivo == obiettivo))];

    public static readonly string[] Mesi = ["gennaio", "febbraio", "marzo", "aprile", "maggio", "giugno", "luglio", "agosto", "settembre", "ottobre", "novembre", "dicembre"];
    static readonly string[] Giorni = ["domenica", "lunedì", "martedì", "mercoledì", "giovedì", "venerdì", "sabato"];
    public static string Breve(DateOnly d) => $"{d.Day} {Mesi[d.Month - 1][..3]}";
    public static string Lunga(DateOnly d) => $"{d.Day} {Mesi[d.Month - 1]} {d.Year}";
    public static string Entro(DateOnly d) => (d.Day is 8 or 11 ? "l'" : "il ") + Lunga(d);
    public static string ConGiorno(DateOnly d) => Maiuscola($"{Giorni[(int)d.DayOfWeek]} {d.Day} {Mesi[d.Month - 1]}");
    public static string Dal_Al(Step s) => s.Dal == s.Al ? Breve(s.Dal) : s.Dal.Month == s.Al.Month && s.Dal.Year == s.Al.Year ? $"{s.Dal.Day}–{Breve(s.Al)}" : $"{Breve(s.Dal)} – {Breve(s.Al)}";
    public static string Maiuscola(string t) => char.ToUpper(t[0]) + t[1..];
    /// <summary>Il lunedì di quella settimana.</summary>
    public static DateOnly Lunedi(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
}
