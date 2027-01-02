using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Media; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;
public sealed partial class MainWindow
{
    Linea? _linea;
    void Apri(int id) => Dati.Imposta(Dati.Scelte with { Aperto = id });
    static Fase StatoDi(Obiettivo o) { var f = Dati.Suoi(o.Id).Select(Dati.Fase).ToArray(); return f.Contains(Fase.Ritardo) ? Fase.Ritardo : f.Contains(Fase.Corso) ? Fase.Corso : f.Length > 0 && f.All(x => x == Fase.Fatto) ? Fase.Fatto : f.Contains(Fase.Fatto) ? Fase.Corso : Fase.Fare; } // basta uno step fatto e l'obiettivo è cominciato

    // ───────── Obiettivi ─────────

    /// <summary>Voci di lato: pallino con lo stato, step fatti su tutti e, appena è cominciato, i trattini (Giuseppe, 2/1/2027).</summary>
    FrameworkElement Lato(Obiettivo aperto)
    {
        var s = Col(2, Sides(St("I TUOI OBIETTIVI", "SectionLabelStyle"), Mono(Dati.Ora.Obiettivi.Length.ToString(), 12)).At(t => t.Margin = new(12, 8, 10, 6))); s.Padding = T(12);
        // dalla scadenza più vicina alla più lontana (Giuseppe, 2/1/2027); quelli finiti non scadono più e stanno in fondo
        foreach (var o in Dati.Ora.Obiettivi.OrderBy(o => StatoDi(o) == Fase.Fatto).ThenBy(o => o.Fine))
        {
            var suoi = Dati.Suoi(o.Id); int fatti = suoi.Count(Dati.Chiuso); var nome = new TextBlock { Text = o.Nome, TextWrapping = TextWrapping.Wrap };
            FrameworkElement riga = Mattoni.Colonne([7, -1, 0], 10, Dot(7, Mattoni.Tinta(StatoDi(o), Forma.LineStrong)), nome, Mono(suoi.Any() ? $"{fatti}/{suoi.Count()}" : "", 12)); // a che punto è: fatti su tutti, e i trattini appena è cominciato (Giuseppe, 2/1/2027)
            FrameworkElement dentro = fatti == 0 ? riga : Col(7, riga, Mattoni.TrattiniLarghi(suoi).At(t => t.Margin = new(17, 0, 0, 2)));
            bool on = o.Id == aperto.Id; var b = Web(dentro, on ? Forma.Raised : Forma.Transparent, on ? Forma.Text : Forma.Muted, null, Stile.Mis("voci-lato", "angoli", 6), Stile.Mis("voci-lato", "alto", 32), Stile.Mis("voci-lato", "lati", 10), Stile.Mis("voci-lato", "testo", 13.5), 400); Stile.Voce(b, "voci-lato", on);
            b.MinHeight = b.Height; b.Height = double.NaN; b.Padding = T(b.Padding.Left, 6); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; AutomationProperties.SetName(b, o.Nome); b.Click += (_, _) => { _scroll = null; Apri(o.Id); }; s.Children.Add(b);
        }
        s.Children.Add(Mattoni.Tasto("Nuovo obiettivo", "StudioButtonStyle", () => NuovoObiettivo()).At(b => { b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Margin = new(0, 14, 0, 0); }));
        return new Border { BorderBrush = Forma.Line, BorderThickness = new(0, 0, 1, 0), Child = new ScrollViewer { Content = s, HorizontalScrollMode = ScrollMode.Disabled, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } };
    }

    FrameworkElement PaginaObiettivo(Obiettivo o)
    {
        var step = Dati.Di(o.Id); var tutti = Dati.Suoi(o.Id); int restano = o.Fine.DayNumber - Dati.Oggi.DayNumber; bool mesi = Dati.Scelte.Mesi;
        var testa = Sides(Titolo(o.Nome).At(t => t.TextWrapping = TextWrapping.Wrap),
            Row(12, Mattoni.Uniti([Mattoni.Voce("", "\uE7A7", "Indietro", Dati.Torna, Dati.Indietro), Mattoni.Voce("", "\uE7A6", "Avanti", Dati.Rifai, Dati.Avanti)]), Mattoni.Uniti([Mattoni.ConClaude(o.Nome, () => Dividi(o)), Mattoni.Calendario(o), Mattoni.Matita(o.Nome, () => Testo(o)), Mattoni.Cestino(o.Nome, Conferma(o), () => Dati.Togli(o))]), Mattoni.Tasto("Aggiungi step", "StudioAccentButtonStyle", () => FinestraStep(null))));
        // la scadenza sta in fondo a destra, in grande, con i giorni che restano (Giuseppe, 2/1/2027)
        static StackPanel Destra(StackPanel n) { foreach (var x in n.Children.OfType<FrameworkElement>()) x.HorizontalAlignment = HorizontalAlignment.Right; return n; }
        var scade = Destra(Mattoni.Numero("SCADENZA", $"{Dati.Breve(o.Fine)} {o.Fine.Year}", false, Mu(Dati.ConGiorno(o.Fine).Split(' ')[0].ToLower()))); if (restano < 0 && tutti.Any(s => !s.Fatto)) ((TextBlock)scade.Children[1]).Foreground = Forma.Red;
        var numeri = Sides(Mattoni.Numero("STEP FATTI", $"{tutti.Count(s => s.Fatto)}/{tutti.Length}", true, new Grid { Height = 16, Children = { Mattoni.Trattini(tutti, 360).At(t => t.VerticalAlignment = VerticalAlignment.Center) } }),
            Row(24, Destra(Mattoni.Numero("GIORNI CHE RESTANO", Math.Max(0, restano).ToString(), false, Mu(restano < 0 ? "la data è passata" : step.Any(s => s.Al > o.Fine) ? "uno step finisce dopo la data" : tutti.Length == 0 ? "ancora nessuno step" : "gli step ci stanno tutti"))), new Border { Width = 1, Height = 72, Background = Forma.LineStrong }, scade));
        foreach (var x in numeri.Children.OfType<FrameworkElement>()) x.VerticalAlignment = VerticalAlignment.Top;

        void Scala(bool m) { if (m == mesi) return; Dati.Imposta(Dati.Scelte with { Mesi = m }, false); Inizio(); Ridisegna(); } void Scorri(int n) { _da = mesi ? _da.AddMonths(n) : _da.AddDays(7 * n); Ridisegna(); }
        var comandi = Sides(St("STEP NEL TEMPO", "SectionLabelStyle"), Row(16, Mattoni.Interruttore("Sposta anche gli step dopo", Dati.Scelte.Dopo, v => Dati.Imposta(Dati.Scelte with { Dopo = v }, false)),
            Stile.Striscia(Strip.Of([Strip.Item("Settimane", "", -1, !mesi, () => Scala(false)), Strip.Item("Mesi", "", -1, mesi, () => Scala(true))]), "scelta"), Mattoni.Uniti([Mattoni.Voce("", "\uE76B", "Prima", () => Scorri(-1)), Mattoni.Voce("Oggi", "", "Torna a oggi", () => { Inizio(); Ridisegna(); }), Mattoni.Voce("", "\uE76C", "Dopo", () => Scorri(1))])));
        // le settimane che servono per arrivare all'ultimo step, più una: da quattro a otto. Meno sono, più i blocchi sono grandi.
        int giorni = mesi ? 182 : Math.Clamp((step.Where(s => !s.Fatto).Select(s => s.Al.DayNumber).DefaultIfEmpty(0).Max() - Dati.Lunedi(Dati.Oggi).DayNumber) / 7 + 2, 4, 8) * 7;
        _linea = new Linea(step, _da, giorni, o.Fine, mesi, FinestraStep, id => _fuoco = id);
        var fondo = new Border { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), Padding = new(0, 14, 0, 0), Child = Mu(step.Length == 0 ? "Aggiungi il primo step e scegli i suoi giorni." : "Trascina un blocco per spostarlo, i suoi bordi per allungarlo. Tutto il resto si cambia con la matita.") };
        var scheda = Stile.Riquadro(Box(Col(0, comandi.At(c => c.Margin = new(0, 0, 0, 16)), _linea, fondo), Forma.Surface, 16, T(20)), "scheda");
        var corpo = Col(24, testa, numeri, scheda); var altri = Dati.Ora.Step.Where(s => s.Obiettivo == o.Id && !s.Datato).ToArray(); // nell'ordine scelto trascinandoli
        if (altri.Length > 0) corpo.Children.Add(Elenco("SENZA DATA E CHE SI RIPETONO", altri.Length.ToString(), altri, "")); corpo.Padding = new(32, 28, 32, 48); return Mattoni.Colonne([264, -1], 0, Lato(o), Scorre(corpo));
    }

    /// <summary>Titolo a puntini (scelta di Giuseppe, 31/12/2026).</summary>
    FrameworkElement PaginaVuota()
    {
        var s = Col(16, Tx("Da dove parti?", 40, w: 800, f: Forma.Dot), Tx("Scrivi un obiettivo, poi dividilo in step.", 16, Forma.Muted), Mattoni.Tasto("Nuovo obiettivo", "StudioAccentButtonStyle", () => NuovoObiettivo())); foreach (var x in s.Children.OfType<FrameworkElement>()) x.HorizontalAlignment = HorizontalAlignment.Center; s.VerticalAlignment = VerticalAlignment.Center;
        var b = Stile.Riquadro(Box(s, Forma.Surface, 16, T(48), Forma.Line), "vuoto"); b.MaxWidth = 760; b.Height = 340; b.Margin = T(32); b.VerticalAlignment = VerticalAlignment.Center; return b;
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
            // un gruppo per obiettivo, solo se questa settimana ha uno step o il traguardo: la sua fascia e sotto gli step. In fondo gli step senza obiettivo.
            int fila = 0; g.RowDefinitions.Add(new() { Height = new(38) }); // ogni fila è alta quanto il nome più lungo
            int Nuova() { g.RowDefinitions.Add(new() { Height = GridLength.Auto }); return ++fila; }
            foreach (var o in Dati.Ora.Obiettivi.Append(null))
            {
                var suoi = Dati.Di(o?.Id ?? 0).Where(s => s.Dal <= fine && s.Al >= w).ToArray(); bool meta = o is not null && o.Fine >= w && o.Fine <= fine; if (!meta && suoi.Length == 0) continue; double sopra = fila > 0 ? 8 : 0;
                if (o is not null) { Pezzo(Fascia(o, meta), suoi.Length == 0 ? o.Fine : w, meta ? o.Fine : fine, Nuova(), sopra); sopra = 0; }
                file.Clear(); int prima = fila;
                foreach (var s in suoi)
                {
                    var a = s.Dal > w ? s.Dal : w; var z = s.Al < fine ? s.Al : fine; int riga = file.FindIndex(x => x < a); if (riga < 0) { riga = file.Count; file.Add(z); Nuova(); } else file[riga] = z;
                    var (fondo, bordo, scritta) = Mattoni.Blocco(Dati.Fase(s)); var b = Evento(new TextBlock { Text = s.Nome, FontSize = 12, TextWrapping = TextWrapping.Wrap }, fondo, bordo, scritta, o is null ? s.Nome : $"{s.Nome} · {o.Nome}", () => FinestraStep(s)); Pezzo(b, s.Dal, s.Al, prima + 1 + riga, riga == 0 ? sopra : 0);
                }
            }
            void Pezzo(FrameworkElement x, DateOnly dal, DateOnly al, int inFila, double alto) { var a = dal > w ? dal : w; var z = al < fine ? al : fine; x.Margin = new(5, alto, 4, 4); Grid.SetRow(x, inFila); In(g, x, a.DayNumber - w.DayNumber, z.DayNumber - a.DayNumber + 1); }
            g.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star), MinHeight = 4 }); foreach (var c in g.Children.OfType<Border>()) Grid.SetRowSpan(c, fila + 2); g.MinHeight = 116; foglio.Children.Add(g); if (oggi >= w && oggi <= fine) questa = g;
        }
        var corpo = Col(20, testa, Stile.Riquadro(Box(foglio, Forma.Surface, 16, T(0)), "scheda")); corpo.Padding = new(32, 28, 32, 48); var pagina = Scorre(corpo);
        if (mostra && questa is { } q) pagina.Loaded += (_, _) => { double su = q.TransformToVisual(corpo).TransformPoint(new(0, 0)).Y; if (su + q.ActualHeight > pagina.ViewportHeight) pagina.ChangeView(null, su - 60, null, true); }; // la settimana di oggi sempre in vista
        return pagina;
    }

    static Button Evento(FrameworkElement dentro, Brush fondo, Brush bordo, Brush scritta, string nome, Action go)
    {
        var b = new Button { Style = S("FlatButtonStyle"), Content = dentro, MinHeight = 24, MinWidth = 0, Padding = T(8, 2), CornerRadius = new(9), Background = fondo, BorderBrush = bordo, BorderThickness = T(1), Foreground = scritta, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Top };
        ToolTipService.SetToolTip(b, nome); AutomationProperties.SetName(b, nome); b.Click += (_, _) => go(); return b;
    }
    /// <summary>La fascia di un obiettivo: nera come le strisce, col pallino dello stato. Il giorno del traguardo ha la bandierina.</summary>
    Button Fascia(Obiettivo o, bool traguardo)
    {
        var stato = StatoDi(o); if (stato != Fase.Fatto && o.Fine < Dati.Oggi) stato = Fase.Ritardo;
        var nome = Mattoni.Colonne([7, -1], 8, Dot(7, Mattoni.Tinta(stato, Forma.LineStrong)), new TextBlock { Text = o.Nome, FontSize = 12, FontWeight = W(600), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        return Evento(traguardo ? Sides(nome, Ic("\uE7C1", 12, Forma.Orange), 8) : nome, B("StudioPickBoxBrush"), B("StudioWindowEdgeBrush"), Forma.Text, $"{o.Nome}, da finire entro {Dati.Entro(o.Fine)}", () => { _vista = Vista.Obiettivi; _scroll = null; Apri(o.Id); });
    }

    // ───────── Impostazioni ─────────

    FrameworkElement PaginaImpostazioni()
    {
        FrameworkElement Voce(string nome, string cosa, bool on, Action<bool> go) => Stile.Riquadro(new Border { Style = S("StudioCardStyle"), Child = Sides(Col(2, Tx(nome), Mu(cosa)), new ToggleSwitch { OnContent = "", OffContent = "", IsOn = on, MinWidth = 0 }.At(t => { AutomationProperties.SetName(t, nome); t.Toggled += (_, _) => go(t.IsOn); })) }, "riga-impostazione");
        var corpo = Col(12, Titolo("Impostazioni").At(t => t.Margin = new(0, 0, 0, 12)),
            Voce("Parti con Windows", "Così gli avvisi arrivano anche se non apri l'app.", Dati.Scelte.Avvio, v => { Dati.Imposta(Dati.Scelte with { Avvio = v }, false); Avvisi.Avvio(v); }),
            Voce("Riepilogo del mattino", "Un avviso di Windows con le cose del giorno, dalle 8 in poi.", Dati.Scelte.Mattino, v => Dati.Imposta(Dati.Scelte with { Mattino = v }, false)),
            Voce("Scrittura veloce", $"Premi {Scorciatoia.Nome} da qualunque programma per scrivere una cosa da fare.", Dati.Scelte.Veloce, v => Dati.Imposta(Dati.Scelte with { Veloce = v }, false)),
            Mu($"Versione {Aggiorna.Now}").At(t => t.Margin = new(0, 8, 0, 0))); corpo.Margin = new(32, 28, 32, 48); return Scorre(corpo);
    }
}
