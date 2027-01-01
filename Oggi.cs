using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Input; using Microsoft.UI.Xaml.Media; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;

/// <summary>La riga dove si scrive una cosa di getto: a destra dice subito come l'ha capita. È la stessa in Oggi e nella scrittura veloce.</summary>
sealed class RigaVeloce
{
    public readonly TextBox Campo = new() { MaxLength = 300, Height = 40, MinHeight = 0, FontSize = 14, Padding = new(11, 9, 11, 0) }; public readonly TextBlock Capito = Mono("", 12, Forma.Orange); public readonly Button Tasto;
    /// <summary>Invio o «Aggiungi», quando c'è un nome.</summary>
    public RigaVeloce(Action<Step, string> aggiungi)
    {
        BoxLook.Apply(Campo.Resources); Stile.Campo(Campo, "campo-testo"); Campo.Height = 40; AutomationProperties.SetName(Campo, "Nuova cosa da fare");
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
        var r = new RigaVeloce((s, _) => { _bozza = ""; _scrivo = true; Dati.Metti(s); }); r.Campo.PlaceholderText = "Scrivi una cosa da fare. Con un giorno, se ce l'ha: «chiamare il tecnico venerdì»"; r.Campo.Text = _bozza; r.Dico(); r.Campo.TextChanged += (_, _) => _bozza = r.Campo.Text;
        if (_scrivo) { _scrivo = false; r.Campo.Loaded += (_, _) => { r.Campo.Focus(FocusState.Programmatic); r.Campo.Select(r.Campo.Text.Length, 0); }; } r.Campo.LostFocus += (_, _) => _scrivo = false; r.Campo.GotFocus += (_, _) => _scrivo = true; // se la pagina si ridisegna mentre scrivi, il cursore resta qui
        r.Capito.HorizontalAlignment = HorizontalAlignment.Right; r.Capito.Margin = new(0, 0, 44, 0); r.Capito.IsHitTestVisible = false; r.Campo.Padding = new(11, 9, 230, 0);
        return Mattoni.Colonne([-1, 0], 12, new Grid { Children = { r.Campo, r.Capito } }, r.Tasto);
    }

    FrameworkElement PaginaOggi()
    {
        var oggi = Dati.Oggi; var settimana = Dati.Lunedi(oggi); var prime = Dati.Ora.Obiettivi.Where(o => o.Priorita == settimana).Select(o => o.Id).ToHashSet(); var (fatti, tutti) = Dati.ContoOggi; int n = tutti - fatti;
        var aperti = Dati.InOrdine(Dati.Ora.Step.Where(s => s.Datato && !s.Fatto)).ToArray();
        // la domenica, finché la revisione non è chiusa, il suo tasto ha il pallino
        var rivedi = Mattoni.Tasto("Revisione della settimana", "StudioButtonStyle", () => Vai(Vista.Revisione)); if (oggi.DayOfWeek == DayOfWeek.Sunday && Dati.Scelte.Revisione != oggi) rivedi.Content = Row(8, Dot(7, Forma.Orange), new TextBlock { Text = "Revisione della settimana" });
        var testa = Sides(Col(4, Titolo("Oggi"), Tx(Dati.ConGiorno(oggi) + ". " + (tutti == 0 ? "Per oggi non devi chiudere niente." : n == 0 ? "Per oggi hai finito." : n == 1 ? "Ti manca una cosa." : $"Ti mancano {n} cose."), 14, Forma.Muted)), rivedi);

        var sinistra = Col(24);
        void Gruppo(string nome, IEnumerable<Step> x) { var l = x.OrderBy(s => prime.Contains(s.Obiettivo) ? 0 : 1).ToArray(); if (l.Length > 0) sinistra.Children.Add(Sezione(nome, l.Select(Riga))); } // prima le priorità della settimana
        Gruppo("IN RITARDO", aperti.Where(s => s.Al < oggi)); Gruppo("DA FINIRE OGGI", aperti.Where(s => s.Al == oggi)); Gruppo("IN CORSO", aperti.Where(s => s.Dal <= oggi && s.Al > oggi));
        Gruppo("NEI PROSSIMI GIORNI", aperti.Where(s => s.Dal > oggi && s.Dal <= oggi.AddDays(14))); Gruppo("PIÙ AVANTI, SENZA OBIETTIVO", aperti.Where(s => s.Dal > oggi.AddDays(14) && s.Obiettivo == 0)); // gli altri si vedono nel loro obiettivo
        Gruppo("FATTI OGGI", Dati.InOrdine(Dati.Ora.Step.Where(s => s.Datato && s.Fatto && (s.FattoIl == oggi || Dati.DiOggi(s))))); // restano qui fino a mezzanotte, per riaprirli
        var fermi = Dati.Fermi; if (fermi.Length > 0)
        {
            var sez = Sezione("OBIETTIVI SENZA UN PROSSIMO STEP", fermi.Take(3).Select(o => Fermo(o, true))); if (fermi.Length > 3) sez.Children.Add(Mattoni.Tasto(fermi.Length == 4 ? "Vedi anche l'altro" : $"Vedi gli altri {fermi.Length - 3}", "StudioButtonStyle", () => Vai(Vista.Revisione)).At(b => { b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new(0, 4, 0, 0); })); sinistra.Children.Add(sez);
        }
        if (sinistra.Children.Count == 0) sinistra.Children.Add(Stile.Riquadro(Box(Mu("Niente in programma. Scrivi qui sopra la prima cosa da fare.", 14), Forma.Surface, 12, T(16, 22)), "riga-elenco"));

        var ripetute = Dati.Ora.Step.Where(s => s.Giorni != 0).OrderBy(s => Dati.Tocca(s, oggi) ? 0 : 1).ThenBy(s => s.Id).ToArray(); var ora = ripetute.Where(s => Dati.Tocca(s, oggi)).ToArray(); var pro = Dati.Ora.Step.Where(s => s.Senza && (!s.Fatto || s.FattoIl == oggi)).OrderBy(s => s.Id).ToArray();
        var destra = Col(16, Elenco("OGNI GIORNO", ora.Length == 0 ? "" : $"{ora.Count(Dati.Chiuso)} su {ora.Length}", ripetute, "Scrivi «allenamento ogni giorno»: lo ritrovi qui ogni mattina."), Elenco("PROMEMORIA", pro.Length == 0 ? "" : pro.Count(s => !s.Fatto).ToString(), pro, "Scrivi una cosa senza giorno: resta qui finché non la segni fatta."));
        foreach (var x in new[] { sinistra, destra }) x.VerticalAlignment = VerticalAlignment.Top;
        var corpo = Col(24, testa, Riga(), Mattoni.Colonne([-1, 344], 32, sinistra, destra)); corpo.MaxWidth = 1120; corpo.Margin = new(32, 28, 32, 48); return Scorre(corpo);
    }
    static StackPanel Sezione(string nome, IEnumerable<FrameworkElement> righe) => Col(8, [St(nome, "SectionLabelStyle").At(t => t.Margin = new(0, 0, 0, 4)), .. righe]);
    static Border RigaElenco(Grid g) { var b = Stile.Riquadro(Box(g, Forma.Surface, 12, T(16, 8)), "riga-elenco"); b.MinHeight = 67; return b; }
    static TextBlock Corto(TextBlock t) { t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }
    static Strip ADestra(Strip s) { s.HorizontalAlignment = HorizontalAlignment.Right; return s; }

    FrameworkElement Riga(Step s)
    {
        var oggi = Dati.Oggi; int tardi = oggi.DayNumber - s.Al.DayNumber; string info = s.Fatto ? "fatto" : tardi > 0 ? $"in ritardo di {tardi} g" : tardi == 0 ? "finisce oggi" : s.Dal > oggi ? (s.Dal == s.Al ? "" : "inizia ") + Dati.ColGiorno(s.Dal) : "fino al " + Dati.Breve(s.Al);
        var nome = Mattoni.Nome(s.Nome, 15, 600, s.Fatto ? Forma.Muted : Forma.Text, () => FinestraStep(s)); nome.Height = 24;
        return RigaElenco(Mattoni.Colonne([34, -1, 150, 241], 12, Mattoni.Spunta(s), Col(2, nome, Corto(Tx(Dati.DelloStep(s)?.Nome ?? "Senza obiettivo", 12, Forma.Muted))).At(c => c.VerticalAlignment = VerticalAlignment.Center), Mono(info, 13, tardi > 0 && !s.Fatto ? B("StudioDangerInkBrush") : null),
            ADestra(Mattoni.Uniti(s.Fatto ? [Mattoni.Voce("Riapri", "", "Riapri " + s.Nome, () => Dati.Metti(Dati.Segna(s, false)))] : [Mattoni.Voce("Rimanda di un giorno", "", "Rimanda di un giorno " + s.Nome, () => Dati.Rimanda(s)), Mattoni.Voce("Modifica", "", "Modifica " + s.Nome, () => FinestraStep(s))]))));
    }
    /// <summary>Un obiettivo senza un prossimo step: in Oggi col pallino e la data a destra, nella revisione con la data sotto.</summary>
    FrameworkElement Fermo(Obiettivo o, bool pallino)
    {
        var tasti = ADestra(Mattoni.Uniti([Mattoni.Voce("Aggiungi step", "", "Aggiungi step a " + o.Nome, () => FinestraStep(null, o.Id)), Mattoni.Voce("Dividi con Claude", "", "Dividi con Claude " + o.Nome, () => Dividi(o))]));
        var nome = Corto(Tx(o.Nome, 15, w: 600)); bool tardi = o.Fine < Dati.Oggi;
        return RigaElenco(pallino ? Mattoni.Colonne([34, -1, 150, 0], 12, Dot(7, Forma.LineStrong).At(d => { d.HorizontalAlignment = HorizontalAlignment.Left; d.Margin = new(5, 0, 0, 0); }), nome, Mono((tardi ? "scaduto il " : "entro ") + Dati.Breve(o.Fine), 13, tardi ? B("StudioDangerInkBrush") : null), tasti)
            : Mattoni.Colonne([-1, 0], 16, Col(3, nome, Tx((tardi ? "doveva finire entro " : "da finire entro ") + Dati.Entro(o.Fine), 12, Forma.Muted)).At(c => c.VerticalAlignment = VerticalAlignment.Center), tasti));
    }
    /// <summary>Scheda con le cose che si ripetono o senza data, una riga ciascuna.</summary>
    FrameworkElement Elenco(string titolo, string conto, Step[] cose, string vuoto)
    {
        var l = Col(0, Sides(St(titolo, "SectionLabelStyle"), Mono(conto, 12)).At(g => g.Margin = new(0, 0, 0, 8))); Border Linea(FrameworkElement x) => new() { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), MinHeight = 45, Child = x };
        if (cose.Length == 0) l.Children.Add(Linea(Mu(vuoto, 13).At(t => t.Margin = new(0, 12, 0, 8))));
        foreach (var s in cose)
        {
            bool oggi = s.Giorni == 0 || Dati.Tocca(s, Dati.Oggi), fatto = Dati.Chiuso(s); var nome = Mattoni.Nome(s.Nome, 14, 400, fatto || !oggi ? Forma.Muted : Forma.Text, () => FinestraStep(s)); FrameworkElement dopo = new Grid();
            if (s.Giorni != 0 && !oggi) dopo = Mono(Dati.Quali(s.Giorni), 12);
            else if (s.Giorni != 0) { var p = Row(4); for (int i = 6; i >= 0; i--) { var d = Dati.Oggi.AddDays(-i); p.Children.Add(Dot(6, Dati.FattaIl(s, d) ? Forma.Green : Dati.Tocca(s, d) ? Forma.LineStrong : Forma.Line)); } ToolTipService.SetToolTip(p, "Gli ultimi sette giorni"); dopo = p; }
            l.Children.Add(Linea(Mattoni.Colonne([34, -1, 0], 4, oggi ? Mattoni.Spunta(s) : Dot(7, Forma.LineStrong).At(d => { d.HorizontalAlignment = HorizontalAlignment.Left; d.Margin = new(5, 0, 0, 0); }), nome, dopo)));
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
            int g = oggi.DayNumber - s.Al.DayNumber; bool sicuro = false; Button via = null!; via = Mattoni.Voce("Elimina", "", "Elimina " + s.Nome, () => { if (sicuro) { Dati.Togli(s); return; } sicuro = true; ((TextBlock)((StackPanel)via.Content).Children[0]).Text = "Elimina davvero"; }); via.Foreground = B("StudioDangerInkBrush");
            return (FrameworkElement)RigaElenco(Mattoni.Colonne([-1, 0], 16, Col(3, Corto(Tx(s.Nome, 15, w: 600)), Tx(g == 1 ? "in ritardo di un giorno" : $"in ritardo di {g} giorni", 12, B("StudioDangerInkBrush"))).At(c => c.VerticalAlignment = VerticalAlignment.Center),
                ADestra(Mattoni.Uniti([Mattoni.Voce("A lunedì", "", "Sposta a lunedì " + s.Nome, () => Dati.Metti(s with { Al = lunedi })), Mattoni.Voce("Modifica", "", "Modifica " + s.Nome, () => FinestraStep(s)), via]))));
        })));
        if (Dati.Fermi is { Length: > 0 } fermi) sinistra.Children.Add(Sezione("SENZA UN PROSSIMO STEP", fermi.Select(o => Fermo(o, false))));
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
            var b = new Button { Style = S("FlatButtonStyle"), Content = Mattoni.Colonne([18, -1], 14, segno, Corto(new TextBlock { Text = o.Nome, VerticalAlignment = VerticalAlignment.Center })), Foreground = on ? Forma.Text : Forma.Muted, Background = Forma.Transparent, BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), CornerRadius = new(0), Height = 45, MinHeight = 0, MinWidth = 0, Padding = T(0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(b, o.Nome + (on ? ", priorità" : "")); b.Click += (_, _) => { if (on || scelte < 3) Dati.Metti(o with { Priorita = on ? null : viene }); }; pri.Children.Add(b);
        }
        pri.Children.Add(new Border { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), Padding = new(0, 12, 0, 0), Child = Mu(attivi.Length == 0 ? "Quando avrai degli obiettivi, qui ne scegli tre." : "Al massimo tre. In Oggi i loro step stanno per primi.") });
        var destra = Col(16, settimana, Stile.Riquadro(Box(pri, Forma.Surface, 16, T(20)), "scheda")); foreach (var x in new[] { sinistra, destra }) x.VerticalAlignment = VerticalAlignment.Top;
        var corpo = Col(24, testa, Mattoni.Colonne([-1, 440], 32, sinistra, destra)); corpo.MaxWidth = 1120; corpo.Margin = new(32, 28, 32, 48); return Scorre(corpo);
    }
}
