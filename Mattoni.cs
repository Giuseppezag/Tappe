using Microsoft.UI.Input; using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Controls.Primitives; using Microsoft.UI.Xaml.Input; using Microsoft.UI.Xaml.Media; using Microsoft.UI.Xaml.Shapes; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;

/// <summary>I pezzi di Forma che Tappe usa in più schermate, coi colori della fase.</summary>
static class Mattoni
{
    public static Brush Tinta(Fase f, Brush fare) => f switch { Fase.Fatto => Forma.Green, Fase.Corso => B("StudioStopBrush"), Fase.Ritardo => Forma.Red, _ => fare };
    static string Faccia(Fase f) => f switch { Fase.Fatto => "Done", Fase.Corso => "Stop", _ => "Danger" };
    /// <summary>Fondo, bordo e scritta di un blocco: gli stessi delle schede in alto.</summary>
    public static (Brush Fondo, Brush Bordo, Brush Scritta) Blocco(Fase f) => f == Fase.Fare ? (B("StudioWindowLineBrush"), B("StudioWindowEdgeBrush"), Forma.Text) : (B($"Studio{Faccia(f)}FaceBrush"), B($"Studio{Faccia(f)}EdgeBrush"), B($"Studio{Faccia(f)}InkBrush"));

    /// <summary>Casella di spunta di Video Creator Studio: cerchio da 18 che dice anche lo stato.</summary>
    public static Grid Cerchio(Fase f)
    {
        var c = Tinta(f, Forma.LineStrong); var g = new Grid { Width = 18, Height = 18, VerticalAlignment = VerticalAlignment.Center, Children = { new Ellipse { Fill = f == Fase.Fatto ? c : Forma.Transparent, Stroke = c, StrokeThickness = 1.5 } } };
        if (f == Fase.Fatto) g.Children.Add(Ic("\uE73E", 10, C("000000")).At(x => x.HorizontalAlignment = HorizontalAlignment.Center)); return g;
    }
    public static Button Spunta(Step s)
    {
        var b = new Button { Style = S("FlatButtonStyle"), Content = Cerchio(Dati.Fase(s)), Width = 34, Height = 34, MinWidth = 0, MinHeight = 0, Padding = T(0), Margin = new(-8, 0, 0, 0), CornerRadius = new(17), Background = Forma.Transparent, BorderThickness = T(0), VerticalAlignment = VerticalAlignment.Center };
        bool fatto = Dati.Chiuso(s); AutomationProperties.SetName(b, (fatto ? "Riapri " : "Segna come fatto ") + s.Nome); b.Click += (_, _) => Dati.Metti(Dati.Segna(s, !fatto)); return b;
    }
    /// <summary>Un trattino per ogni step; se sono tanti si stringono per stare nello spazio.</summary>
    // si riempie da sinistra, qualunque step si chiuda (Giuseppe, 2/1/2027): prima i fatti, poi chi è in corso, in ritardo e da fare
    public static StackPanel Trattini(IEnumerable<Step> step, double spazio)
    {
        var l = step.ToArray(); double w = l.Length == 0 ? 0 : Math.Clamp((spazio - 4 * (l.Length - 1)) / l.Length, 2, 24), gap = l.Length * 6 > spazio ? 1 : 4;
        return Row(gap, [.. l.Select(Dati.Fase).OrderBy(f => f switch { Fase.Fatto => 0, Fase.Corso => 1, Fase.Ritardo => 2, _ => 3 }).Select(f => (UIElement)new Rectangle { Width = w, Height = 4, RadiusX = 2, RadiusY = 2, Fill = Tinta(f, Forma.Line) })]);
    }
    /// <summary>Gli stessi trattini larghi quanto lo spazio che trovano: nelle voci di lato.</summary>
    public static Grid TrattiniLarghi(IEnumerable<Step> step)
    {
        var fasi = step.Select(Dati.Fase).OrderBy(f => f switch { Fase.Fatto => 0, Fase.Corso => 1, Fase.Ritardo => 2, _ => 3 }).ToArray(); var g = new Grid { ColumnSpacing = fasi.Length > 20 ? 1 : 4, Height = 4 };
        for (int i = 0; i < fasi.Length; i++) { g.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); var r = new Rectangle { RadiusX = 2, RadiusY = 2, Fill = Tinta(fasi[i], Forma.LineStrong) }; Grid.SetColumn(r, i); g.Children.Add(r); } return g;
    }
    /// <summary>Tasti vicini uniti in una striscia. La voce senza testo è larga 40, come i tasti della finestra.</summary>
    public static Button Voce(string testo, string segno, string nome, Action go, bool attiva = true)
    {
        var b = Strip.Item(testo, segno, -1, false, go); if (testo.Length == 0) { b.Width = 40; b.Padding = T(0); ToolTipService.SetToolTip(b, nome); } AutomationProperties.SetName(b, nome); b.IsEnabled = attiva; return b;
    }
    // Gli stessi tasti in tutte le righe: solo icone, il nome compare fermandosi col mouse. Resta scritto solo quello degli step (Giuseppe, 1/1/2027).
    public static Button Matita(string cosa, Action go) => Nominata("\uE70F", "Modifica", cosa, go);
    public static Button ConClaude(string cosa, Action go) => Nominata("\uE945", "Dividi con Claude", cosa, go);
    static Button Nominata(string segno, string nome, string cosa, Action go) { var b = Voce("", segno, nome, go); AutomationProperties.SetName(b, $"{nome} {cosa}"); return b; }
    /// <summary>Il calendario di uno step con la data: rimanda di tanti giorni, o sceglie quando inizia e quando finisce. Il resto sta nella matita.</summary>
    public static Button Calendario(Step s)
    {
        bool fine = s.Dal <= Dati.Oggi; Flyout apri = null!; void Fatto(Action go) { apri.Hide(); go(); } // chi è già iniziato di solito cambia la fine
        var mese = new Mese(d => Fatto(() => { if (fine) Dati.Metti(s with { Al = d }); else Dati.Metti(s with { Dal = d, Al = d.AddDays(s.Al.DayNumber - s.Dal.DayNumber) }); })); Button da = null!, a = null!;
        void Quale(bool f) { fine = f; Strip.Light(da, !f); Strip.Light(a, f); mese.Apri(f ? s.Al : s.Dal, f && s.Dal > Dati.Oggi ? s.Dal : Dati.Oggi); }
        da = Strip.Item("Inizio", "", -1, !fine, () => Quale(false)); a = Strip.Item("Fine", "", -1, fine, () => Quale(true));
        apri = Foglio(n => Fatto(() => Dati.Rimanda(s, n)), Stile.Striscia(Strip.Of([da, a]), "scelta"), mese);
        Button b = null!; b = Nominata("\uE787", "Rimanda o cambia le date", s.Nome, () => { Quale(s.Dal <= Dati.Oggi); apri.ShowAt(b); }); return b;
    }
    /// <summary>Il calendario di un obiettivo: la data entro cui finirlo.</summary>
    public static Button Calendario(Obiettivo o)
    {
        Flyout apri = null!; void Al(DateOnly d) { apri.Hide(); Dati.Metti(o with { Fine = d }); } var mese = new Mese(Al); apri = Foglio(n => Al((o.Fine > Dati.Oggi ? o.Fine : Dati.Oggi).AddDays(n)), St("DA FINIRE ENTRO", "SectionLabelStyle"), mese);
        Button b = null!; b = Nominata("\uE787", "Cambia la data", o.Nome, () => { mese.Apri(o.Fine, Dati.Oggi); apri.ShowAt(b); }); return b;
    }
    static Flyout Foglio(Action<int> rimanda, FrameworkElement sopra, Mese mese)
    {
        var giorni = Uniti(new[] { 2, 3, 5, 7, 14, 30 }.Select(n => Voce(n.ToString(), "", $"Rimanda di {n} giorni", () => rimanda(n)).At(b => { b.Width = 40; b.Padding = T(0); ToolTipService.SetToolTip(b, $"Rimanda di {n} giorni"); }))); sopra.Margin = new(0, 8, 0, 0);
        var tutto = Col(10, St("RIMANDA DI QUESTI GIORNI", "SectionLabelStyle"), giorni, sopra, mese); var f = BoxLook.Sheet(tutto, 7 * 36, FlyoutPlacementMode.BottomEdgeAlignedRight, 14); ((ScrollViewer)f.Content).MaxHeight = 600; return f;
    }
    /// <summary>Il cestino. Il tasto non cambia mai: si apre una finestrella che chiede conferma (Giuseppe, 2/1/2027).</summary>
    public static Button Cestino(string cosa, string domanda, Action go)
    {
        Flyout apri = null!; var no = Tasto("Annulla", "UndoButtonStyle", () => apri.Hide()); var si = Tasto("Elimina", "DangerButtonStyle", () => { apri.Hide(); go(); });
        apri = BoxLook.Sheet(Col(16, Col(6, Tx(domanda, 15, w: 600, wrap: true), Mu(cosa, 13)), Sides(no, si)), 300, FlyoutPlacementMode.BottomEdgeAlignedRight, 16); apri.Opened += (_, _) => no.Focus(FocusState.Programmatic);
        Button b = null!; b = Nominata("\uE74D", "Elimina", cosa, () => apri.ShowAt(b)); b.Foreground = B("StudioDangerInkBrush"); return b;
    }
    public static Strip Uniti(IEnumerable<UIElement> voci) => Stile.Striscia(Strip.Of(voci), "tasti-vicini");
    public static Button Tasto(string testo, string stile, Action go) { var b = K(testo, stile); b.Click += (_, _) => go(); return b; }
    /// <summary>Il nome di uno step. Non si clicca: il testo si cambia con la matita (Giuseppe, 2/1/2027). Non si taglia mai, va a capo.</summary>
    public static TextBlock Nome(string testo, double size, int peso, Brush c) => Tx(testo, size, c, peso, wrap: true).At(t => t.VerticalAlignment = VerticalAlignment.Center);
    public static StackPanel Numero(string sopra, string valore, bool puntini, UIElement sotto) => Col(4, St(sopra, "SectionLabelStyle"), St(valore, puntini ? "DotNumeralStyle" : "BigNumberStyle").At(t => { t.FontSize = 32; t.LineHeight = 34; }), sotto);
    public static ToggleSwitch Interruttore(string nome, bool acceso, Action<bool> go) { var t = new ToggleSwitch { Header = nome, OnContent = "", OffContent = "", IsOn = acceso, VerticalAlignment = VerticalAlignment.Center }; t.Toggled += (_, _) => go(t.IsOn); return t; }
    public static Grid Colonne(double[] w, double gap, params FrameworkElement[] x) { var g = new Grid { ColumnSpacing = gap }; for (int i = 0; i < x.Length; i++) { g.ColumnDefinitions.Add(new() { Width = w[i] < 0 ? new(1, GridUnitType.Star) : w[i] == 0 ? GridLength.Auto : new(w[i]) }); Grid.SetColumn(x[i], i); g.Children.Add(x[i]); } return g; }
}

/// <summary>
/// Il blocco di uno step sulla linea del tempo. In Forma non c'era: colori e angoli sono quelli delle schede in alto.
/// Si trascina per spostarlo, si tirano i bordi per allungarlo; da tastiera frecce e Invio.
/// </summary>
sealed class Blocco : ContentControl
{
    readonly Border _box; readonly TextBlock _testo = Mono("", 11); readonly Rectangle _a = Riga(HorizontalAlignment.Left), _b = Riga(HorizontalAlignment.Right);
    Presa _presa; double _x0; int _n; bool _giu, _mosso;
    /// <summary>Quanto è largo un giorno adesso.</summary>
    public Func<double> Giorno = () => 1;
    /// <summary>Mentre si trascina: presa e giorni.</summary>
    public Action<Presa, int>? Prova; public Action<Presa, int>? Lascia; public Action? Annulla; public Action? Apri;

    public Blocco()
    {
        _testo.HorizontalAlignment = HorizontalAlignment.Center; Height = 32; MinWidth = 4; IsTabStop = true; UseSystemFocusVisuals = true; HorizontalContentAlignment = HorizontalAlignment.Stretch; VerticalContentAlignment = VerticalAlignment.Stretch;
        Content = _box = new Border { CornerRadius = new(9), BorderThickness = T(1), Child = new Grid { Children = { _testo, _a, _b } } };
    }
    static Rectangle Riga(HorizontalAlignment h) => new() { Width = 1, Height = 12, Opacity = .55, HorizontalAlignment = h, VerticalAlignment = VerticalAlignment.Center, Margin = T(3, 0), IsHitTestVisible = false };
    /// <summary>Quanti giorni dura si legge sempre, anche se è uno solo (Giuseppe, 2/1/2027): se non c'è posto il blocco si allarga quel che serve.</summary>
    public void Mostra(Fase f, int giorni, double largo)
    {
        string numero = giorni.ToString(); double cifre = numero.Length * 7; largo = Math.Max(cifre + 7, largo);
        var (fondo, bordo, scritta) = Mattoni.Blocco(f); Width = largo; _box.Background = fondo; _box.BorderBrush = bordo; _testo.Foreground = _a.Fill = _b.Fill = scritta; _testo.Text = largo >= 48 ? numero + " g" : numero;
        _a.Visibility = _b.Visibility = largo >= cifre + 18 ? Visibility.Visible : Visibility.Collapsed; _box.CornerRadius = new(Math.Min(9, largo / 2));
    }
    Presa Dove(double x) { double z = Math.Min(8, ActualWidth / 4); return x < z ? Presa.Inizio : x > ActualWidth - z ? Presa.Fine : Presa.Sposta; }
    void Mano(Presa p) => ProtectedCursor = InputSystemCursor.Create(p == Presa.Sposta ? InputSystemCursorShape.SizeAll : InputSystemCursorShape.SizeWestEast);

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(this); if (!p.Properties.IsLeftButtonPressed) return; _presa = Dove(p.Position.X); _x0 = e.GetCurrentPoint(null).Position.X; _n = 0; _mosso = false; _giu = CapturePointer(e.Pointer); e.Handled = true;
    }
    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        if (!_giu) { Mano(Dove(e.GetCurrentPoint(this).Position.X)); return; }
        double dx = e.GetCurrentPoint(null).Position.X - _x0; if (Math.Abs(dx) > 3) _mosso = true; int n = (int)Math.Round(dx / Math.Max(.1, Giorno())); if (n != _n) { _n = n; Prova?.Invoke(_presa, n); } e.Handled = true;
    }
    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        if (!_giu) return; _giu = false; ReleasePointerCapture(e.Pointer); e.Handled = true;
        if (_n != 0) Lascia?.Invoke(_presa, _n); else if (!_mosso) Apri?.Invoke(); else Annulla?.Invoke();
    }
    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e) { if (_giu) { _giu = false; Annulla?.Invoke(); } }
    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        if (e.Key is Windows.System.VirtualKey.Left or Windows.System.VirtualKey.Right) { e.Handled = true; Lascia?.Invoke(Presa.Sposta, e.Key == Windows.System.VirtualKey.Left ? -1 : 1); }
        else if (e.Key is Windows.System.VirtualKey.Enter or Windows.System.VirtualKey.Space) { e.Handled = true; Apri?.Invoke(); }
    }
}

/// <summary>Gli step di un obiettivo: a sinistra cerchio, nome e giorni, in mezzo i blocchi nel tempo con la linea di oggi, in fondo a destra matita e cestino, come nelle altre righe.</summary>
sealed class Linea : Grid
{
    const double Nomi = 260, Tasti = 100, Alta = 48, Testa = 50;
    sealed record Riga(int Id, Canvas Pista, Blocco Blocco, TextBlock Quando);
    readonly List<Riga> _righe = []; readonly Canvas _fondo = new() { IsHitTestVisible = false }, _date = new(); readonly DateOnly _da, _fine; readonly bool _mesi; readonly int _giorni; Step[]? _prova;
    int Giorni => _giorni; double Largo => Math.Max(0, ActualWidth - Nomi - Tasti); double Px => Largo / Giorni;

    public Linea(Step[] step, DateOnly da, int giorni, DateOnly fine, bool mesi, Action<Step> apri, Action<int> fuoco)
    {
        _da = da; _giorni = giorni; _fine = fine; _mesi = mesi; ColumnDefinitions.Add(new() { Width = new(Nomi) }); ColumnDefinitions.Add(new()); ColumnDefinitions.Add(new() { Width = new(Tasti) }); RowDefinitions.Add(new() { Height = new(Testa) });
        SetColumn(_date, 1); Children.Add(_date); SetColumn(_fondo, 1); SetRow(_fondo, 1); if (step.Length > 0) SetRowSpan(_fondo, step.Length); Children.Add(_fondo);
        for (int i = 0; i < step.Length; i++)
        {
            var s = step[i]; RowDefinitions.Add(new() { Height = GridLength.Auto, MinHeight = 60 }); var linea = new Border { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), IsHitTestVisible = false }; SetRow(linea, i + 1); SetColumnSpan(linea, 3); Children.Add(linea);
            var quando = Mono(Dati.Dal_Al(s), 12); quando.HorizontalAlignment = HorizontalAlignment.Left;
            var chi = Col(2, Mattoni.Nome(s.Nome, 14, 400, s.Fatto ? Forma.Muted : Forma.Text), quando); chi.VerticalAlignment = VerticalAlignment.Center;
            var tasti = Mattoni.Uniti([Mattoni.Matita(s.Nome, () => apri(s)), Mattoni.Cestino(s.Nome, "Eliminare questo step?", () => Dati.Togli(s))]); tasti.HorizontalAlignment = HorizontalAlignment.Right; tasti.VerticalAlignment = VerticalAlignment.Center; SetColumn(tasti, 1); SetColumnSpan(tasti, 2); SetRow(tasti, i + 1); Canvas.SetZIndex(tasti, 1); Children.Add(tasti); // a cavallo di due colonne: «Elimina» è più largo del cestino
            var nome = Mattoni.Colonne([34, -1], 6, Mattoni.Spunta(s), chi); nome.Padding = new(0, 8, 16, 8); SetRow(nome, i + 1); Children.Add(nome);
            var b = new Blocco { Giorno = () => Px }; Canvas.SetTop(b, 8); AutomationProperties.SetName(b, $"{s.Nome}, {Dati.Dal_Al(s)}. Frecce per spostarlo"); ToolTipService.SetToolTip(b, s.Nome); int id = s.Id;
            b.Prova = (p, n) => { _prova = Dati.Muovi(Dati.Ora.Step, id, p, n, Dati.Scelte.Dopo); Metti(); }; b.Annulla = () => { _prova = null; Metti(); }; b.Apri = () => apri(s);
            b.Lascia = (p, n) => { _prova = null; fuoco(id); Dati.Cambia(Dati.Ora with { Step = Dati.Muovi(Dati.Ora.Step, id, p, n, Dati.Scelte.Dopo) }); };
            var pista = new Canvas { Height = Alta, VerticalAlignment = VerticalAlignment.Center, Children = { b } }; SetColumn(pista, 1); SetRow(pista, i + 1); Children.Add(pista); _righe.Add(new(id, pista, b, quando));
        }
        SizeChanged += (_, _) => Metti();
    }
    public void Fuoco(int id) => _righe.FirstOrDefault(r => r.Id == id)?.Blocco.Focus(FocusState.Programmatic);

    void Metti()
    {
        double w = Largo, px = Px, h = _righe.Count == 0 ? 0 : Math.Max(0, ActualHeight - Testa); // una riga col nome a capo è più alta
        if (w <= 0) return; _fondo.Children.Clear(); _date.Children.Clear(); _date.Clip = new RectangleGeometry { Rect = new(0, 0, w, Testa) };
        void Filo(double x, double largo, Brush c) { var r = new Rectangle { Width = largo, Height = h, Fill = c }; Canvas.SetLeft(r, x); _fondo.Children.Add(r); }
        void Scritta(TextBlock t, double x, double alto) { Canvas.SetLeft(t, x); Canvas.SetTop(t, alto); _date.Children.Add(t); }
        bool numeri = !_mesi && px >= 17; // c'è spazio per il numero di ogni giorno
        for (int i = 0; i < Giorni; i++)
        {
            var d = _da.AddDays(i); if (!_mesi && d.DayOfWeek is (DayOfWeek.Saturday or DayOfWeek.Sunday)) { var r = new Rectangle { Width = px, Height = h, Fill = Forma.Line, Opacity = .35 }; Canvas.SetLeft(r, i * px); _fondo.Children.Add(r); } // i fine settimana
            if (numeri) { var g = Mono(d.Day.ToString(), 11, d == Dati.Oggi ? Forma.Orange : d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? B("StudioGrayBrush") : Forma.Muted); g.Width = px; g.TextAlignment = TextAlignment.Center; Scritta(g, i * px, 28); if (d.Day == 1 || i == 0 && d.AddDays(3).Month == d.Month) Scritta(Mono(Dati.Mesi[d.Month - 1], 12), i * px + 6, 6); } // sopra i numeri basta il mese
            if (_mesi ? d.Day != 1 : d.DayOfWeek != DayOfWeek.Monday) continue; Filo(i * px, 1, Forma.Line);
            if (!numeri) Scritta(Mono(_mesi ? Dati.Mesi[d.Month - 1] : Dati.Breve(d), 12), i * px + 6, 24);
        }
        double meta = (_fine.DayNumber - _da.DayNumber + 1) * px; if (meta > 0 && meta <= w) { Filo(meta - 2, 2, Forma.LineStrong); var b = Ic("\uE7C1", 12, Forma.Orange); Canvas.SetLeft(b, meta - 14); Canvas.SetTop(b, 6); _date.Children.Add(b); } // il traguardo
        double oggi = (Dati.Oggi.DayNumber - _da.DayNumber + .5) * px; if (oggi >= 0 && oggi <= w) Filo(oggi - 1, 2, Forma.Orange);
        foreach (var r in _righe)
        {
            var s = (_prova ?? Dati.Ora.Step).FirstOrDefault(x => x.Id == r.Id); if (s is null) continue; int n = s.Al.DayNumber - s.Dal.DayNumber + 1; r.Pista.Clip = new RectangleGeometry { Rect = new(0, 0, w, Alta) };
            Canvas.SetLeft(r.Blocco, (s.Dal.DayNumber - _da.DayNumber) * px); r.Blocco.Mostra(Dati.Fase(s), n, n * px); r.Quando.Text = Dati.Dal_Al(s); r.Quando.Foreground = Dati.Fase(s) == Fase.Ritardo ? B("StudioDangerInkBrush") : Forma.Muted;
        }
    }
}
