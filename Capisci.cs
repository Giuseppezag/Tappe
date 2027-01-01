using System.Text.RegularExpressions;
namespace TappeApp;

/// <summary>Legge una cosa scritta di getto: «chiamare il tecnico venerdì», «allenamento ogni giorno», «bolletta il 15 gennaio».</summary>
static class Capisci
{
    const string G = "luned[iì]|marted[iì]|mercoled[iì]|gioved[iì]|venerd[iì]|sabato|domenica", Entro = "(?:(?:entro|per) )?";
    static Regex R(string r) => new(@"(?<![\p{L}\d])(?:" + r + @")(?![\p{L}\d])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex Sempre = R("ogni giorno|tutti i giorni"), Alcuni = R($"(?:ogni|tutti i) ((?:{G})(?:(?:, ?| e )(?:{G}))*)"), Dopodomani = R(Entro + "dopodomani"), Domani = R(Entro + "domani"), Oggi = R(Entro + "oggi"), Nome = R(Entro + $"({G})"),
        Data = R($@"{Entro}(?:il |l['’])?(primo|\d{{1,2}})°? (" + string.Join("|", Dati.Mesi) + @")(?: (\d{4}))?");
    /// <summary>Da lunedì = 0.</summary>
    static int Quale(string g) { var p = g.ToLowerInvariant().Replace('ì', 'i'); return (Array.FindIndex(Dati.Giorni, x => x.Replace('ì', 'i') == p) + 6) % 7; }

    /// <summary>La cosa da fare e, in parole, come è stata capita. Null se non c'è un nome.</summary>
    public static (Step Cosa, string Etichetta)? Leggi(string testo)
    {
        var oggi = Dati.Oggi; testo = " " + testo.Trim() + " "; DateOnly? giorno = null; int ripete = 0;
        bool Via(Regex r, Func<Match, bool> cosa) { if (r.Match(testo) is not { Success: true } m || !cosa(m)) return false; testo = testo.Remove(m.Index, m.Length); return true; }
        bool Il(DateOnly d) { giorno = d; return true; }
        _ = Via(Sempre, _ => { ripete = 127; return true; })
            || Via(Alcuni, m => { foreach (Match g in Regex.Matches(m.Groups[1].Value, G, RegexOptions.IgnoreCase)) ripete |= 1 << Quale(g.Value); return true; })
            || Via(Data, m =>
            {
                int n = m.Groups[1].Value is var x && char.IsDigit(x[0]) ? int.Parse(x) : 1, mese = Array.IndexOf(Dati.Mesi, m.Groups[2].Value.ToLowerInvariant()) + 1, anno = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : oggi.Year;
                if (anno is < 2000 or > 2999 || n < 1) return false; if (!m.Groups[3].Success && (mese, n).CompareTo((oggi.Month, oggi.Day)) < 0) anno++; // già passato: è dell'anno prossimo
                return n <= DateTime.DaysInMonth(anno, mese) && Il(new(anno, mese, n));
            })
            || Via(Dopodomani, _ => Il(oggi.AddDays(2))) || Via(Domani, _ => Il(oggi.AddDays(1))) || Via(Oggi, _ => Il(oggi))
            || Via(Nome, m => { int fra = (Quale(m.Groups[1].Value) - Quale(Dati.Giorni[(int)oggi.DayOfWeek]) + 7) % 7; return Il(oggi.AddDays(fra == 0 ? 7 : fra)); });
        var nome = Regex.Replace(Regex.Replace(testo, @"\s+", " "), @" (?=[,.;])", "").Trim(' ', ',', ';'); if (nome.Length == 0) return null; if (nome.Length > 1000) nome = nome[..1000];
        var d = giorno ?? oggi; return (new Step(0, 0, Dati.Maiuscola(nome), d, d, false, false, null, giorno is null && ripete == 0, ripete), ripete == 127 ? "Ogni giorno" : ripete != 0 ? "Ogni " + (int.PopCount(ripete) == 1 ? Dati.Giorni[(int.Log2(ripete) + 1) % 7] : Dati.Quali(ripete)) : giorno is { } g2 ? "Da finire " + Dati.ColGiorno(g2) : "Promemoria, senza data");
    }
}
