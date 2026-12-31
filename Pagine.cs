using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Media; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;
public sealed partial class MainWindow
{
    Linea? _linea;
    void Apri(int id) => Dati.Imposta(Dati.Scelte with { Aperto = id });
    static Fase StatoDi(Obiettivo o) { var f = Dati.Di(o.Id).Select(Dati.Fase).ToArray(); return f.Contains(Fase.Ritardo) ? Fase.Ritardo : f.Contains(Fase.Corso) ? Fase.Corso : f.Length > 0 && f.All(x => x == Fase.Fatto) ? Fase.Fatto : Fase.Fare; }

    // ───────── Obiettivi ─────────

    /// <summary>Voci di lato: pallino con lo stato e numero degli step che mancano (scelta di Giuseppe, 31/12/2026).</summary>
    FrameworkElement Lato(Obiettivo aperto)
    {
        var s = Col(2, Sides(St("I TUOI OBIETTIVI", "SectionLabelStyle"), Mono(Dati.Ora.Obiettivi.Length.ToString(), 12)).At(t => t.Margin = new(12, 8, 10, 6))); s.Padding = T(12);
        foreach (var o in Dati.Ora.Obiettivi)
        {
            bool on = o.Id == aperto.Id; var b = Web(Sides(Mattoni.Colonne([7, -1], 10, Dot(7, Mattoni.Tinta(StatoDi(o), Forma.LineStrong)), new TextBlock { Text = o.Nome, TextTrimming = TextTrimming.CharacterEllipsis }), Tx(Dati.Di(o.Id).Count(x => !x.Fatto).ToString(), 12, Forma.Muted)), on ? Forma.Raised : Forma.Transparent, on ? Forma.Text : Forma.Muted, null, Stile.Mis("voci-lato", "angoli", 6), Stile.Mis("voci-lato", "alto", 32), Stile.Mis("voci-lato", "lati", 10), Stile.Mis("voci-lato", "testo", 13.5), 400);
            b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; AutomationProperties.SetName(b, o.Nome); b.Click += (_, _) => { _scroll = null; Apri(o.Id); }; s.Children.Add(b);
        }
        s.Children.Add(Mattoni.Tasto("Nuovo obiettivo", "StudioButtonStyle", () => FinestraObiettivo(null)).At(b => { b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Margin = new(0, 14, 0, 0); }));
        return new Border { BorderBrush = Forma.Line, BorderThickness = new(0, 0, 1, 0), Child = new ScrollViewer { Content = s, HorizontalScrollMode = ScrollMode.Disabled, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } };
    }

    FrameworkElement PaginaObiettivo(Obiettivo o)
    {
        var step = Dati.Di(o.Id); int restano = o.Fine.DayNumber - Dati.Oggi.DayNumber; bool mesi = Dati.Scelte.Mesi;
        var testa = Sides(Col(4, Titolo(o.Nome).At(t => t.TextTrimming = TextTrimming.CharacterEllipsis), Tx("Da finire entro " + Dati.Entro(o.Fine), 14, Forma.Muted)),
            Row(12, Mattoni.Uniti([Mattoni.Voce("", "\uE7A7", "Indietro", Dati.Torna, Dati.Indietro), Mattoni.Voce("", "\uE7A6", "Avanti", Dati.Rifai, Dati.Avanti)]), Mattoni.Tasto("Modifica", "StudioButtonStyle", () => FinestraObiettivo(o)), Mattoni.Tasto("Aggiungi step", "StudioAccentButtonStyle", () => FinestraStep(null))));
        var numeri = Row(40, Mattoni.Numero("STEP FATTI", $"{step.Count(s => s.Fatto)}/{step.Length}", true, new Grid { Height = 16, Children = { Mattoni.Trattini(step, 480).At(t => t.VerticalAlignment = VerticalAlignment.Center) } }),
            Mattoni.Numero("GIORNI CHE RESTANO", Math.Max(0, restano).ToString(), false, Mu(restano < 0 ? "la data è passata" : step.Any(s => s.Al > o.Fine) ? "uno step finisce dopo la data" : step.Length == 0 ? "ancora nessuno step" : "gli step ci stanno tutti")));
        foreach (var x in numeri.Children.OfType<FrameworkElement>()) x.VerticalAlignment = VerticalAlignment.Top;

        void Scala(bool m) { if (m == mesi) return; Dati.Imposta(Dati.Scelte with { Mesi = m }, false); Inizio(); Ridisegna(); } void Scorri(int n) { _da = mesi ? _da.AddMonths(n) : _da.AddDays(14 * n); Ridisegna(); }
        var comandi = Sides(St("STEP NEL TEMPO", "SectionLabelStyle"), Row(16, Mattoni.Interruttore("Sposta anche gli step dopo", Dati.Scelte.Dopo, v => Dati.Imposta(Dati.Scelte with { Dopo = v }, false)),
            Stile.Striscia(Strip.Of([Strip.Item("Settimane", "", -1, !mesi, () => Scala(false)), Strip.Item("Mesi", "", -1, mesi, () => Scala(true))]), "scelta"), Mattoni.Uniti([Mattoni.Voce("", "\uE76B", "Prima", () => Scorri(-1)), Mattoni.Voce("Oggi", "", "Torna a oggi", () => { Inizio(); Ridisegna(); }), Mattoni.Voce("", "\uE76C", "Dopo", () => Scorri(1))])));
        _linea = new Linea(step, _da, mesi, FinestraStep, id => _fuoco = id);
        var fondo = new Border { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), Padding = new(0, 14, 0, 0), Child = Mu(step.Length == 0 ? "Aggiungi il primo step e scegli i suoi giorni." : "Trascina un blocco per spostarlo, i suoi bordi per allungarlo. Clicca il nome per cambiarlo, il cerchio quando è fatto.") };
        var scheda = Stile.Riquadro(Box(Col(0, comandi.At(c => c.Margin = new(0, 0, 0, 16)), _linea, fondo), Forma.Surface, 16, T(20)), "scheda");
        var corpo = Col(24, testa, numeri, scheda); corpo.Padding = new(32, 28, 32, 48); return Mattoni.Colonne([264, -1], 0, Lato(o), Scorre(corpo));
    }

    /// <summary>Titolo a puntini (scelta di Giuseppe, 31/12/2026).</summary>
    FrameworkElement PaginaVuota()
    {
        var s = Col(16, Tx("Da dove parti?", 40, w: 800, f: Forma.Dot), Tx("Scrivi un obiettivo, poi dividilo in step.", 16, Forma.Muted), Mattoni.Tasto("Nuovo obiettivo", "StudioAccentButtonStyle", () => FinestraObiettivo(null))); foreach (var x in s.Children.OfType<FrameworkElement>()) x.HorizontalAlignment = HorizontalAlignment.Center; s.VerticalAlignment = VerticalAlignment.Center;
        var b = Stile.Riquadro(Box(s, Forma.Surface, 16, T(48), Forma.Line), "vuoto"); b.MaxWidth = 760; b.Height = 340; b.Margin = T(32); b.VerticalAlignment = VerticalAlignment.Center; return b;
    }

    // ───────── Oggi ─────────

    FrameworkElement PaginaOggi()
    {
        var oggi = Dati.Oggi; var aperti = Dati.InOrdine(Dati.Ora.Step.Where(s => !s.Fatto)).ToArray(); int n = aperti.Count(s => s.Al <= oggi);
        var corpo = Col(28, Col(4, Titolo("Oggi"), Tx(Dati.ConGiorno(oggi) + ". " + (n == 0 ? Dati.ContoOggi.Tutti > 0 ? "Per oggi hai finito." : "Per oggi non devi chiudere niente." : n == 1 ? "C'è uno step da chiudere." : $"Ci sono {n} step da chiudere."), 14, Forma.Muted))); corpo.MaxWidth = 1120; corpo.Margin = new(32, 28, 32, 48);
        void Gruppo(string nome, IEnumerable<Step> x) { var l = x.ToArray(); if (l.Length > 0) corpo.Children.Add(Col(8, [St(nome, "SectionLabelStyle").At(t => t.Margin = new(0, 0, 0, 4)), .. l.Select(Riga)])); }
        Gruppo("IN RITARDO", aperti.Where(s => s.Al < oggi)); Gruppo("DA FINIRE OGGI", aperti.Where(s => s.Al == oggi)); Gruppo("IN CORSO", aperti.Where(s => s.Dal <= oggi && s.Al > oggi)); Gruppo("INIZIANO NEI PROSSIMI 14 GIORNI", aperti.Where(s => s.Dal > oggi && s.Dal <= oggi.AddDays(14)));
        Gruppo("FATTI OGGI", Dati.InOrdine(Dati.Ora.Step.Where(s => s.Fatto && Dati.DiOggi(s)))); // restano qui fino a mezzanotte, per riaprirli
        return Scorre(corpo);
    }
    FrameworkElement Riga(Step s)
    {
        var oggi = Dati.Oggi; int tardi = oggi.DayNumber - s.Al.DayNumber; string info = s.Fatto ? "fatto" : tardi > 0 ? $"in ritardo di {tardi} g" : tardi == 0 ? "finisce oggi" : s.Dal > oggi ? "inizia " + Dati.Breve(s.Dal) : "fino al " + Dati.Breve(s.Al);
        var di = Dati.Ora.Obiettivi.First(o => o.Id == s.Obiettivo);
        var g = Mattoni.Colonne([34, -1, 220, 160, 241], 16, Mattoni.Spunta(s), Mattoni.Nome(s.Nome, 15, 600, s.Fatto ? Forma.Muted : Forma.Text, () => FinestraStep(s)), Col(6, Tx(di.Nome, 12, Forma.Muted).At(t => t.TextTrimming = TextTrimming.CharacterEllipsis), Mattoni.Trattini(Dati.Di(di.Id), 220)).At(c => c.VerticalAlignment = VerticalAlignment.Center), Mono(info, 13, tardi > 0 && !s.Fatto ? B("StudioDangerInkBrush") : null),
            Mattoni.Uniti(s.Fatto ? [Mattoni.Voce("Riapri", "", "Riapri " + s.Nome, () => Dati.Metti(Dati.Segna(s, false)))] : [Mattoni.Voce("Rimanda di un giorno", "", "Rimanda di un giorno " + s.Nome, () => Dati.Rimanda(s)), Mattoni.Voce("Modifica", "", "Modifica " + s.Nome, () => FinestraStep(s))]).At(t => t.HorizontalAlignment = HorizontalAlignment.Right));
        var b = Stile.Riquadro(Box(g, Forma.Surface, 12, T(16, 8)), "riga-elenco"); b.MinHeight = 67; return b;
    }

    // ───────── Calendario ─────────

    bool _mostraOggi;
    FrameworkElement PaginaCalendario()
    {
        Grid? questa = null; bool mostra = _mostraOggi; _mostraOggi = false;
        var oggi = Dati.Oggi; var ultimo = _mese.AddMonths(1).AddDays(-1); void Mese(DateOnly m) { _mese = m; Ridisegna(); }
        var testa = Sides(Titolo(Dati.Maiuscola($"{Dati.Mesi[_mese.Month - 1]} {_mese.Year}")), Mattoni.Uniti([Mattoni.Voce("", "\uE76B", "Mese prima", () => Mese(_mese.AddMonths(-1))), Mattoni.Voce("Oggi", "", "Torna a oggi", () => { _mostraOggi = true; Mese(new(oggi.Year, oggi.Month, 1)); }), Mattoni.Voce("", "\uE76C", "Mese dopo", () => Mese(_mese.AddMonths(1)))]));
        Grid Sette() { var g = new Grid(); for (int i = 0; i < 7; i++) g.ColumnDefinitions.Add(new()); return g; }
        void In(Grid g, FrameworkElement x, int col, int span = 1) { Grid.SetColumn(x, col); Grid.SetColumnSpan(x, span); g.Children.Add(x); }
        var nomi = Sette(); nomi.Padding = T(0, 14); for (int i = 0; i < 7; i++) In(nomi, St(new[] { "LUN", "MAR", "MER", "GIO", "VEN", "SAB", "DOM" }[i], "SectionLabelStyle").At(t => t.Margin = new(12, 0, 0, 0)), i); var foglio = Col(0, nomi);
        for (var w = Dati.Lunedi(_mese); w <= ultimo; w = w.AddDays(7))
        {
            var g = Sette(); g.BorderBrush = Forma.Line; g.BorderThickness = new(0, 1, 0, 0); var fine = w.AddDays(6); var file = new List<DateOnly>();
            for (int i = 0; i < 7; i++)
            {
                var d = w.AddDays(i); bool ora = d == oggi; var n = new Border { MinWidth = 24, Height = 24, CornerRadius = new(12), Background = ora ? Forma.Orange : Forma.Transparent, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new(5, 8, 0, 0), Child = Mono(d.Day.ToString(), 12, ora ? B("StudioOnAccentBrush") : d.Month == _mese.Month ? Forma.Text : B("StudioGrayBrush")).At(t => t.HorizontalAlignment = HorizontalAlignment.Center) };
                In(g, new Border { BorderBrush = Forma.Line, BorderThickness = new(i == 0 ? 0 : 1, 0, 0, 0), Child = n }, i);
            }
            // un gruppo per obiettivo: la sua fascia fino al traguardo e sotto i suoi step
            double y = 38;
            foreach (var o in Dati.Ora.Obiettivi)
            {
                var arco = Dati.Arco(o); bool fascia = arco.Dal <= fine && arco.Al >= w; var suoi = Dati.Di(o.Id).Where(s => s.Dal <= fine && s.Al >= w).ToArray(); if (!fascia && suoi.Length == 0) continue; if (y > 38) y += 8;
                if (fascia) { Pezzo(Fascia(o, arco.Al <= fine), arco.Dal, arco.Al, y); y += 28; }
                file.Clear();
                foreach (var s in suoi)
                {
                    var a = s.Dal > w ? s.Dal : w; var z = s.Al < fine ? s.Al : fine; int riga = file.FindIndex(x => x < a); if (riga < 0) { riga = file.Count; file.Add(z); } else file[riga] = z;
                    var (fondo, bordo, scritta) = Mattoni.Blocco(Dati.Fase(s)); var b = Evento(new TextBlock { Text = s.Nome, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis }, fondo, bordo, scritta, $"{s.Nome} · {o.Nome}", () => FinestraStep(s)); Pezzo(b, s.Dal, s.Al, y + riga * 28);
                }
                y += file.Count * 28;
            }
            void Pezzo(FrameworkElement x, DateOnly dal, DateOnly al, double alto) { var a = dal > w ? dal : w; var z = al < fine ? al : fine; x.Margin = new(5, alto, 4, 0); In(g, x, a.DayNumber - w.DayNumber, z.DayNumber - a.DayNumber + 1); }
            g.Height = Math.Max(116, y + 8); foglio.Children.Add(g); if (oggi >= w && oggi <= fine) questa = g;
        }
        var corpo = Col(20, testa, Stile.Riquadro(Box(foglio, Forma.Surface, 16, T(0)), "scheda")); corpo.Padding = new(32, 28, 32, 48); var pagina = Scorre(corpo);
        if (mostra && questa is { } q) pagina.Loaded += (_, _) => { double su = q.TransformToVisual(corpo).TransformPoint(new(0, 0)).Y; if (su + q.ActualHeight > pagina.ViewportHeight) pagina.ChangeView(null, su - 60, null, true); }; // la settimana di oggi sempre in vista
        return pagina;
    }

    static Button Evento(FrameworkElement dentro, Brush fondo, Brush bordo, Brush scritta, string nome, Action go)
    {
        var b = new Button { Style = S("FlatButtonStyle"), Content = dentro, Height = 24, MinHeight = 0, MinWidth = 0, Padding = T(8, 0), CornerRadius = new(9), Background = fondo, BorderBrush = bordo, BorderThickness = T(1), Foreground = scritta, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Top };
        ToolTipService.SetToolTip(b, nome); AutomationProperties.SetName(b, nome); b.Click += (_, _) => go(); return b;
    }
    /// <summary>La fascia di un obiettivo: nera come le strisce, col pallino dello stato. Il giorno del traguardo ha la bandierina.</summary>
    Button Fascia(Obiettivo o, bool traguardo)
    {
        var stato = StatoDi(o); if (stato != Fase.Fatto && o.Fine < Dati.Oggi) stato = Fase.Ritardo;
        var nome = Mattoni.Colonne([7, -1], 8, Dot(7, Mattoni.Tinta(stato, Forma.LineStrong)), new TextBlock { Text = o.Nome, FontSize = 12, FontWeight = W(600), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center });
        return Evento(traguardo ? Sides(nome, Ic("\uE7C1", 12, Forma.Orange), 8) : nome, B("StudioPickBoxBrush"), B("StudioWindowEdgeBrush"), Forma.Text, $"{o.Nome}, da finire entro {Dati.Entro(o.Fine)}", () => { _vista = Vista.Obiettivi; _scroll = null; Apri(o.Id); });
    }

    // ───────── Impostazioni ─────────

    FrameworkElement PaginaImpostazioni()
    {
        FrameworkElement Voce(string nome, string cosa, bool on, Action<bool> go) => Stile.Riquadro(new Border { Style = S("StudioCardStyle"), Child = Sides(Col(2, Tx(nome), Mu(cosa)), new ToggleSwitch { OnContent = "", OffContent = "", IsOn = on, MinWidth = 0 }.At(t => { AutomationProperties.SetName(t, nome); t.Toggled += (_, _) => go(t.IsOn); })) }, "riga-impostazione");
        var corpo = Col(12, Titolo("Impostazioni").At(t => t.Margin = new(0, 0, 0, 12)),
            Voce("Parti con Windows", "Così gli avvisi arrivano anche se non apri l'app.", Dati.Scelte.Avvio, v => { Dati.Imposta(Dati.Scelte with { Avvio = v }, false); Avvisi.Avvio(v); }),
            Voce("Riepilogo del mattino", "Un avviso di Windows con gli step del giorno, dalle 8 in poi.", Dati.Scelte.Mattino, v => Dati.Imposta(Dati.Scelte with { Mattino = v }, false)),
            Mu($"Versione {Aggiorna.Now}").At(t => t.Margin = new(0, 8, 0, 0))); corpo.MaxWidth = 720; corpo.Margin = new(32, 28, 32, 48); return Scorre(corpo);
    }
}
