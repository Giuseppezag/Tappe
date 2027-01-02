using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Input; using Microsoft.UI.Xaml.Media; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;

/// <summary>La riga dove si scrive una cosa di getto: a destra dice subito come l'ha capita. È la stessa in Oggi e nella scrittura veloce.</summary>
sealed class RigaVeloce
{
    public readonly TextBox Campo = new() { MaxLength = 1000, TextWrapping = TextWrapping.Wrap, MinHeight = 40, FontSize = 14, Padding = new(11, 9, 11, 9) }; public readonly TextBlock Capito = Mono("", 12, Forma.Orange); public readonly Button Tasto;
    /// <summary>Invio o «Aggiungi», quando c'è un nome.</summary>
    public RigaVeloce(Action<Step, string> aggiungi)
    {
        BoxLook.Apply(Campo.Resources); Stile.Campo(Campo, "campo-testo"); Campo.Height = double.NaN; Campo.MinHeight = 40; AutomationProperties.SetName(Campo, "Nuova cosa da fare");
        void Vai() { if (Capisci.Leggi(Campo.Text) is { } x) { Campo.Text = ""; aggiungi(x.Cosa, x.Etichetta); } Campo.Focus(FocusState.Programmatic); }
        Tasto = Mattoni.Tasto("Aggiungi", "StudioAccentButtonStyle", Vai); Campo.KeyDown += (_, e) => { if (e.Key == Windows.System.VirtualKey.Enter) { e.Handled = true; Vai(); } }; Campo.TextChanged += (_, _) => Dico();
    }
    public void Dico() => Capito.Text = Capisci.Leggi(Campo.Text)?.Etichetta ?? "";
}

public sealed partial class MainWindow
{
    string _bozza = ""; bool _scrivo;
    FrameworkElement Riga()
    {
        var r = new RigaVeloce((s, _) => { _bozza = ""; _scrivo = true; if (_filtro == 2) _filtro = 0; Dati.Metti(s); }); /* se stava guardando le completate non vedrebbe quello che ha scritto */ r.Campo.PlaceholderText = "Scrivi una cosa da fare. Con un giorno, se ce l'ha: «chiamare il tecnico venerdì»"; r.Campo.Text = _bozza; r.Dico(); r.Campo.TextChanged += (_, _) => _bozza = r.Campo.Text;
        if (_scrivo) { _scrivo = false; r.Campo.Loaded += (_, _) => { r.Campo.Focus(FocusState.Programmatic); r.Campo.Select(r.Campo.Text.Length, 0); }; } r.Campo.LostFocus += (_, _) => _scrivo = false; r.Campo.GotFocus += (_, _) => _scrivo = true; // se la pagina si ridisegna mentre scrivi, il cursore resta qui
        r.Capito.HorizontalAlignment = HorizontalAlignment.Right; r.Capito.Margin = new(0, 0, 44, 0); r.Capito.IsHitTestVisible = false; r.Campo.Padding = new(11, 9, 230, 9);
        return Mattoni.Colonne([-1, 0], 12, new Grid { Children = { r.Campo, r.Capito } }, r.Tasto);
    }

    int _filtro, _giorniFatti = 30;
    FrameworkElement PaginaOggi()
    {
        var oggi = Dati.Oggi; var settimana = Dati.Lunedi(oggi); var prime = Dati.Ora.Obiettivi.Where(o => o.Priorita == settimana).Select(o => o.Id).ToHashSet(); var (fatti, tutti) = Dati.ContoOggi; int n = tutti - fatti;
        var aperti = Dati.InOrdine(Dati.Ora.Step.Where(s => s.Datato && !s.Fatto)).ToArray();
        // la domenica, finché la revisione non è chiusa, il suo tasto ha il pallino
        var rivedi = Mattoni.Tasto("Revisione della settimana", "StudioButtonStyle", () => Vai(Vista.Revisione)); if (oggi.DayOfWeek == DayOfWeek.Sunday && Dati.Scelte.Revisione != oggi) rivedi.Content = Row(8, Dot(7, Forma.Orange), new TextBlock { Text = "Revisione della settimana" });
        var testa = Sides(Col(4, Titolo("Da fare"), Tx(Dati.ConGiorno(oggi) + (tutti == 0 ? "" : ". ") + (tutti == 0 ? "" : n == 0 ? "Per oggi hai finito." : n == 1 ? "Ti manca una cosa." : $"Ti mancano {n} cose."), 14, Forma.Muted)), rivedi);

        // cosa guardare (Giuseppe, 1/1/2027): si apre sempre su Tutte
        var filtro = Stile.Striscia(Strip.Of(new[] { "Tutte", "Oggi", "Completate" }.Select((t, i) => Strip.Item(t, "", -1, i == _filtro, () => { if (_filtro == i) return; _filtro = i; _giorniFatti = 30; Pagina(0); }))), "scelta"); filtro.HorizontalAlignment = HorizontalAlignment.Left;
        if (_filtro == 2) { var fatte2 = Col(24, testa, Riga(), filtro, Completate()); fatte2.Margin = new(32, 28, 32, 48); return Scorre(fatte2); }
        var sinistra = Col(24);
        void Gruppo(string nome, IEnumerable<Step> x) { var l = x.OrderBy(s => prime.Contains(s.Obiettivo) ? 0 : 1).ToArray(); if (l.Length > 0) sinistra.Children.Add(Sezione(nome, l.Select(Riga))); } // prima le priorità della settimana
        // un titolo per giorno (Giuseppe, 1/1/2027): oggi c'è sempre, gli altri solo se quel giorno comincia qualcosa
        Gruppo("IN RITARDO", aperti.Where(s => s.Al < oggi)); var diOggi = aperti.Where(s => s.Al >= oggi && s.Dal <= oggi).OrderBy(s => s.Al).ToArray(); var fatte = Dati.InOrdine(Dati.Ora.Step.Where(s => s.Datato && s.Fatto && (s.FattoIl == oggi || Dati.DiOggi(s)))).ToArray(); // le fatte restano fino a mezzanotte, per riaprirle
        if (diOggi.Length > 0) Gruppo("OGGI", diOggi); else if (fatte.Length == 0) sinistra.Children.Add(Sezione("OGGI", [RigaElenco(new Grid { Children = { Mu(NienteOggi(aperti), 14).At(t => t.VerticalAlignment = VerticalAlignment.Center) } })]));
        Gruppo("FATTI OGGI", fatte);
        if (_filtro == 0) foreach (var g in aperti.Where(s => s.Dal > oggi).GroupBy(s => s.Dal)) Gruppo((g.Key == oggi.AddDays(1) ? "DOMANI, " : "") + Dati.ConGiorno(g.Key).ToUpperInvariant() + (g.Key.Year == oggi.Year ? "" : " " + g.Key.Year), g);
        if (_filtro == 0 && Dati.Fermi is { Length: > 0 } fermi)
        {
            var b = new Button { Style = S("FlatButtonStyle"), Content = Sides(ACapo(new TextBlock { Text = fermi.Length == 1 ? "Un obiettivo non ha un prossimo step" : $"{fermi.Length} obiettivi non hanno un prossimo step" }), Ic("\uE76C", 12)), Background = Forma.Transparent, Foreground = Forma.Muted, BorderBrush = Forma.Line, BorderThickness = T(1), CornerRadius = new(12), MinHeight = 52, Padding = T(16, 8), FontSize = 14, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            b.Click += (_, _) => { _scroll = null; Dati.Imposta(Dati.Scelte with { Aperto = fermi[0].Id }, false); Vai(Vista.Obiettivi); }; sinistra.Children.Add(b);
        }

        var ripetute = Dati.Ora.Step.Where(s => s.Giorni != 0).OrderBy(s => Dati.Tocca(s, oggi) ? 0 : 1).ToArray(); var ora = ripetute.Where(s => Dati.Tocca(s, oggi)).ToArray(); var pro = Dati.Ora.Step.Where(s => s.Senza && (!s.Fatto || s.FattoIl == oggi)).ToArray();
        var destra = Col(16, Elenco("OGNI GIORNO", ora.Length == 0 ? "" : $"{ora.Count(Dati.Chiuso)} su {ora.Length}", ripetute, "Scrivi «allenamento ogni giorno»: lo ritrovi qui ogni mattina."), Elenco("PROMEMORIA", pro.Length == 0 ? "" : pro.Count(s => !s.Fatto).ToString(), pro, "Scrivi una cosa senza giorno: resta qui finché non la segni fatta."));
        foreach (var x in new[] { sinistra, destra }) x.VerticalAlignment = VerticalAlignment.Top;
        var corpo = Col(24, testa, Riga(), filtro, Mattoni.Colonne([-1, 440], 32, sinistra, destra)); corpo.Margin = new(32, 28, 32, 48); return Scorre(corpo);
    }
    /// <summary>Tutto quello che è stato fatto, un gruppo per giorno dal più recente: step, promemoria e cose che si ripetono.</summary>
    FrameworkElement Completate()
    {
        var oggi = Dati.Oggi; var tutte = Dati.Ora.Step.SelectMany(s => s.Giorni != 0 ? (s.Volte ?? []).Select(d => (Cosa: s, Il: (DateOnly?)d)) : s.Fatto ? [(Cosa: s, Il: s.FattoIl)] : Array.Empty<(Step Cosa, DateOnly? Il)>()).ToArray();
        if (tutte.Length == 0) return Stile.Riquadro(Box(Mu("Ancora niente di fatto. Le cose che segni fatte restano qui, giorno per giorno.", 14), Forma.Surface, 12, T(16, 22)), "riga-elenco");
        var l = Col(24); var giorni = tutte.GroupBy(x => x.Il).OrderByDescending(g => g.Key ?? DateOnly.MinValue).ToArray();
        foreach (var g in giorni.Take(_giorniFatti))
            l.Children.Add(Sezione(g.Key is not { } d ? "PRIMA" : d == oggi ? "OGGI" : (d == oggi.AddDays(-1) ? "IERI, " : "") + Dati.ConGiorno(d).ToUpperInvariant() + (d.Year == oggi.Year ? "" : " " + d.Year), g.Select(x => Fatta(x.Cosa, x.Il))));
        if (giorni.Length > _giorniFatti) l.Children.Add(Mattoni.Tasto("Mostra i giorni prima", "StudioButtonStyle", () => { _giorniFatti += 30; Ridisegna(); }).At(b => b.HorizontalAlignment = HorizontalAlignment.Left));
        return l;
    }
    FrameworkElement Fatta(Step s, DateOnly? il)
    {
        bool ripete = s.Giorni != 0; var nome = Mattoni.Nome(s.Nome, 15, 600, Forma.Text); var tasti = new List<UIElement> { Mattoni.Voce("Riapri", "", "Riapri " + s.Nome, () => Dati.Metti(ripete ? s with { Volte = [.. s.Volte!.Where(d => d != il)] } : Dati.Segna(s, false))) };
        if (!ripete) tasti.Add(Mattoni.Cestino(s.Nome, "Eliminare questo step?", () => Dati.Togli(s))); // di chi si ripete si riapre solo quel giorno: eliminarlo toglierebbe anche i prossimi
        return DueRighe(Mattoni.Cerchio(Fase.Fatto).At(c => c.HorizontalAlignment = HorizontalAlignment.Left), Mono(ripete ? Dati.Quali(s.Giorni) : s.Senza ? "promemoria" : "previsto " + Dati.Dal_Al(s), 13), Mattoni.Uniti(tasti), Col(2, nome, ACapo(Tx(Dati.DelloStep(s)?.Nome ?? "Senza obiettivo", 12, Forma.Muted))));
    }
    static string NienteOggi(Step[] aperti) => Dati.Ora.Step.Any(s => Dati.Tocca(s, Dati.Oggi)) ? "Oggi hai solo le cose di ogni giorno, qui a destra." : aperti.FirstOrDefault(s => s.Dal > Dati.Oggi) is { } p ? $"Per oggi non c'è niente. La prossima cosa è {(p.Dal == Dati.Oggi.AddDays(1) ? "domani" : Dati.ConGiorno(p.Dal).ToLowerInvariant())}." : "Per oggi non c'è niente.";
    static StackPanel Sezione(string nome, IEnumerable<FrameworkElement> righe) => Col(8, [St(nome, "SectionLabelStyle").At(t => t.Margin = new(0, 0, 0, 4)), .. righe]);
    static Border RigaElenco(Grid g) { var b = Stile.Riquadro(Box(g, Forma.Surface, 12, T(16, 8)), "riga-elenco"); b.MinHeight = 67; return b; }
    static TextBlock ACapo(TextBlock t) { t.TextWrapping = TextWrapping.Wrap; return t; }

    FrameworkElement Riga(Step s)
    {
        var oggi = Dati.Oggi; int tardi = oggi.DayNumber - s.Al.DayNumber; string info = s.Fatto ? "fatto" : tardi > 0 ? $"in ritardo di {tardi} g" : tardi == 0 ? "finisce oggi" : s.Dal == s.Al ? "un giorno solo" : "fino al " + Dati.Breve(s.Al);
        var nome = Mattoni.Nome(s.Nome, 15, 600, s.Fatto ? Forma.Muted : Forma.Text);
        return DueRighe(Mattoni.Spunta(s), Mono(info, 13, tardi > 0 && !s.Fatto ? B("StudioDangerInkBrush") : null),
            Mattoni.Uniti(s.Fatto ? [Mattoni.Voce("Riapri", "", "Riapri " + s.Nome, () => Dati.Metti(Dati.Segna(s, false)))] : [Mattoni.Voce("Rimanda di un giorno", "", "Rimanda di un giorno " + s.Nome, () => Dati.Rimanda(s)), Mattoni.Calendario(s), Mattoni.Matita(s.Nome, () => FinestraStep(s)), Mattoni.Cestino(s.Nome, "Eliminare questo step?", () => Dati.Togli(s))]),
            Col(2, nome, ACapo(Tx(Dati.DelloStep(s)?.Nome ?? "Senza obiettivo", 12, Forma.Muted))));
    }
    /// <summary>La riga degli elenchi (scelta di Giuseppe, 1/1/2027): sopra la data e i tasti, sotto il nome, largo quanto la riga.</summary>
    static Border DueRighe(FrameworkElement? segno, TextBlock data, Strip tasti, FrameworkElement nome)
    {
        var testo = Col(6, Sides(ACapo(data), tasti), nome); testo.VerticalAlignment = VerticalAlignment.Center; var b = RigaElenco(segno is null ? Mattoni.Colonne([-1], 0, testo) : Mattoni.Colonne([34, -1], 12, segno, testo)); b.Padding = new(b.Padding.Left, 10, b.Padding.Right, 14); return b;
    }
    static string Conferma(Obiettivo o) => Dati.Ora.Step.Count(s => s.Obiettivo == o.Id) switch { 0 => "Eliminare questo obiettivo?", 1 => "Eliminare questo obiettivo e il suo step?", var n => $"Eliminare questo obiettivo e i suoi {n} step?" };
    /// <summary>Un obiettivo senza un prossimo step, nella revisione.</summary>
    FrameworkElement Fermo(Obiettivo o)
    {
        bool tardi = o.Fine < Dati.Oggi; return DueRighe(null, Mono((tardi ? "scaduto il " : "entro ") + Dati.Breve(o.Fine) + (o.Fine.Year == Dati.Oggi.Year ? "" : " " + o.Fine.Year), 13, tardi ? B("StudioDangerInkBrush") : null),
            Mattoni.Uniti([Mattoni.Voce("Aggiungi step", "", "Aggiungi step a " + o.Nome, () => FinestraStep(null, o.Id)), Mattoni.ConClaude(o.Nome, () => Dividi(o)), Mattoni.Calendario(o), Mattoni.Matita(o.Nome, () => Testo(o)), Mattoni.Cestino(o.Nome, Conferma(o), () => Dati.Togli(o))]), ACapo(Tx(o.Nome, 15, w: 600)));
    }
    /// <summary>Scheda con le cose che si ripetono o senza data, una riga ciascuna.</summary>
    FrameworkElement Elenco(string titolo, string conto, Step[] cose, string vuoto)
    {
        var l = Col(0, Sides(St(titolo, "SectionLabelStyle"), Mono(conto, 12)).At(g => g.Margin = new(0, 0, 0, 8))); Border Linea(FrameworkElement x) => new() { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), MinHeight = 45, Child = x };
        if (cose.Length == 0) l.Children.Add(Linea(Mu(vuoto, 13).At(t => t.Margin = new(0, 12, 0, 8))));
        foreach (var s in cose)
        {
            bool oggi = s.Giorni == 0 || Dati.Tocca(s, Dati.Oggi), fatto = Dati.Chiuso(s); var nome = Mattoni.Nome(s.Nome, 14, 400, fatto || !oggi ? Forma.Muted : Forma.Text); nome.Padding = T(0, 4); var testo = Col(2, nome);
            if (s.Giorni != 0 && !oggi) testo.Children.Add(Mono(Dati.Quali(s.Giorni), 12).At(t => t.Margin = new(0, 0, 0, 4)));
            else if (s.Giorni != 0) { var p = Row(4); p.Margin = new(0, 0, 0, 6); for (int i = 6; i >= 0; i--) { var d = Dati.Oggi.AddDays(-i); p.Children.Add(Dot(6, Dati.FattaIl(s, d) ? Forma.Green : Dati.Tocca(s, d) ? Forma.LineStrong : Forma.Line)); } ToolTipService.SetToolTip(p, "Gli ultimi sette giorni"); testo.Children.Add(p); }
            testo.VerticalAlignment = VerticalAlignment.Center; var tasti = Mattoni.Uniti([Mattoni.Matita(s.Nome, () => FinestraStep(s)), Mattoni.Cestino(s.Nome, "Eliminare questo step?", () => Dati.Togli(s))]);
            bool mobile = cose.Length > 1; var riga = new RigaMobile(s.Id, l, () => _scroll, Dati.Ordina) { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), MinHeight = 45 }; riga.Children.Add(Mattoni.Colonne([34, -1, 0, 0], 4, oggi ? Mattoni.Spunta(s) : Dot(7, Forma.LineStrong).At(d => { d.HorizontalAlignment = HorizontalAlignment.Left; d.Margin = new(5, 0, 0, 0); }), testo, mobile ? RigaMobile.Presa().At(p => p.Margin = new(0, 0, 8, 0)) : new Grid(), tasti)); riga.Padding = T(0, 8); l.Children.Add(riga);
        }
        return Stile.Riquadro(Box(l, Forma.Surface, 16, T(20, 16)), "scheda");
    }

    // ───────── Revisione della settimana ─────────

    FrameworkElement PaginaRevisione()
    {
        var oggi = Dati.Oggi; bool fine = oggi.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday; var viene = Dati.Lunedi(oggi).AddDays(fine ? 7 : 0); var lunedi = Dati.Lunedi(oggi).AddDays(7); var passata = Dati.Ora.Step.Where(s => s.Datato && s.Al >= viene.AddDays(-7) && s.Al < viene).ToArray(); int chiusi = passata.Count(s => s.Fatto);
        var testa = Sides(Col(4, Titolo("Revisione della settimana"), Tx($"{Dati.ConGiorno(oggi)}. " + (passata.Length == 0 ? "Nella settimana passata non avevi step da chiudere." : chiusi == 0 ? "Nella settimana passata non hai chiuso nessuno step." : chiusi == passata.Length ? "Nella settimana passata hai chiuso tutto." : $"Nella settimana passata hai chiuso {chiusi} step su {passata.Length}."), 14, Forma.Muted)),
            Mattoni.Tasto("Fatto, chiudi la revisione", "StudioAccentButtonStyle", () => { Dati.Imposta(Dati.Scelte with { Revisione = oggi }, false); Vai(Vista.Oggi); }));

        var sinistra = Col(24); var tardi = Dati.InOrdine(Dati.Ora.Step.Where(s => Dati.Fase(s) == Fase.Ritardo)).ToArray();
        if (tardi.Length > 0) sinistra.Children.Add(Sezione("IN RITARDO", tardi.Select(s =>
        {
            int g = oggi.DayNumber - s.Al.DayNumber;
            return (FrameworkElement)DueRighe(null, Mono(g == 1 ? "in ritardo di un giorno" : $"in ritardo di {g} giorni", 13, B("StudioDangerInkBrush")),
                Mattoni.Uniti([Mattoni.Voce("A lunedì", "", "Sposta a lunedì " + s.Nome, () => Dati.Metti(s with { Al = lunedi })), Mattoni.Calendario(s), Mattoni.Matita(s.Nome, () => FinestraStep(s)), Mattoni.Cestino(s.Nome, "Eliminare questo step?", () => Dati.Togli(s))]), ACapo(Tx(s.Nome, 15, w: 600)));
        })));
        if (Dati.Fermi is { Length: > 0 } fermi) sinistra.Children.Add(Sezione("SENZA UN PROSSIMO STEP", fermi.Select(o => Fermo(o))));
        if (sinistra.Children.Count == 0) sinistra.Children.Add(Stile.Riquadro(Box(Mu("Niente in ritardo, e ogni obiettivo ha il suo prossimo step.", 14), Forma.Surface, 12, T(16, 22)), "riga-elenco"));

        // la settimana che viene: quante cose finiscono ogni giorno
        int[] q = [.. Enumerable.Range(0, 7).Select(i => Dati.Ora.Step.Count(s => s.Datato && !s.Fatto && s.Al == viene.AddDays(i)))]; var giallo = B("StudioStopBrush"); var barre = new Grid { ColumnSpacing = 8 };
        for (int i = 0; i < 7; i++)
        {
            bool troppo = q[i] > 5; var g = Col(6, Mono(q[i].ToString(), 12, troppo ? giallo : Forma.Text), new Microsoft.UI.Xaml.Shapes.Rectangle { Height = Math.Clamp(q[i] * 14, 4, 140), RadiusX = 4, RadiusY = 4, Fill = troppo ? giallo : Forma.LineStrong }, Mono(Dati.Giorni[(i + 1) % 7][..3], 12)); foreach (var t in g.Children.OfType<TextBlock>()) t.HorizontalAlignment = HorizontalAlignment.Center;
            g.VerticalAlignment = VerticalAlignment.Bottom; barre.ColumnDefinitions.Add(new()); Grid.SetColumn(g, i); barre.Children.Add(g);
        }
        int pieno = Array.IndexOf(q, q.Max()); string dico = q.Sum() == 0 ? "Ancora niente da finire." : "Nessun giorno è troppo pieno.";
        if (q[pieno] > 5) { int dove = Enumerable.Range(0, 7).Where(i => i != pieno).OrderBy(i => q[i] + (i < pieno ? .5 : 0)).ThenBy(i => Math.Abs(i - pieno)).First(); string Giorno(int i) => Dati.Giorni[(i + 1) % 7]; dico = $"{Dati.Maiuscola(Giorno(pieno))} hai {Dati.Parola(q[pieno])} cose da finire. Puoi spostarne un paio a {Giorno(dove)}."; }
        var settimana = Stile.Riquadro(Box(Col(16, St(fine ? "LA SETTIMANA CHE VIENE" : "QUESTA SETTIMANA", "SectionLabelStyle"), barre, Tx(dico, 13, q[pieno] > 5 ? giallo : Forma.Muted, wrap: true)), Forma.Surface, 16, T(20)), "scheda");

        var attivi = Dati.Ora.Obiettivi.Where(Dati.Attivo).OrderBy(o => o.Fine).ToArray(); int scelte = attivi.Count(o => o.Priorita == viene); var pri = Col(0, Sides(St("LE PRIORITÀ DELLA SETTIMANA", "SectionLabelStyle"), Mono($"{scelte} su 3", 12)).At(g => g.Margin = new(0, 0, 0, 8)));
        foreach (var o in attivi)
        {
            bool on = o.Priorita == viene; var segno = new Microsoft.UI.Xaml.Shapes.Ellipse { Width = 18, Height = 18, StrokeThickness = 1.5, Stroke = on ? Forma.Orange : Forma.LineStrong, Fill = on ? Forma.Orange : Forma.Transparent };
            var b = new Button { Style = S("FlatButtonStyle"), Content = Mattoni.Colonne([18, -1], 14, segno, ACapo(new TextBlock { Text = o.Nome, VerticalAlignment = VerticalAlignment.Center })), Foreground = on ? Forma.Text : Forma.Muted, Background = Forma.Transparent, BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), CornerRadius = new(0), MinHeight = 45, MinWidth = 0, Padding = T(0, 8), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(b, o.Nome + (on ? ", priorità" : "")); b.Click += (_, _) => { if (on || scelte < 3) Dati.Metti(o with { Priorita = on ? null : viene }); }; pri.Children.Add(b);
        }
        pri.Children.Add(new Border { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), Padding = new(0, 12, 0, 0), Child = Mu(attivi.Length == 0 ? "Quando avrai degli obiettivi, qui ne scegli tre." : "Al massimo tre. In Da fare i loro step stanno per primi.") });
        var destra = Col(16, settimana, Stile.Riquadro(Box(pri, Forma.Surface, 16, T(20)), "scheda")); foreach (var x in new[] { sinistra, destra }) x.VerticalAlignment = VerticalAlignment.Top;
        var corpo = Col(24, testa, Mattoni.Colonne([-1, 440], 32, sinistra, destra)); corpo.Margin = new(32, 28, 32, 48); return Scorre(corpo);
    }
}
