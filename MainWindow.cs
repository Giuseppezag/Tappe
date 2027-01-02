using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Input; using Microsoft.UI.Xaml.Media; using Microsoft.UI.Xaml.Shapes; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;
public sealed partial class MainWindow : Window
{
    enum Vista { Oggi, Obiettivi, Calendario, Impostazioni, Revisione, Proposta }
    /// <summary>La scheda accesa: la revisione sta in Oggi, gli step proposti da Claude in Obiettivi.</summary>
    static string NomeScheda(Vista v) => v == Vista.Oggi ? "Da fare" : v.ToString(); // si chiamava Oggi fino alla 1.1.3: il conto resta quello di oggi
    Vista Scheda => _vista switch { Vista.Revisione => Vista.Oggi, Vista.Proposta => Vista.Obiettivi, var v => v };
    readonly Grid _root, _bar; readonly Strip _tabs = new(), _keys; readonly StackPanel _tools; readonly Grid _page = new();
    Vista _vista = Vista.Obiettivi; ScrollViewer? _scroll; DateOnly _giorno = Dati.Oggi, _mese, _da; int _fuoco;
    /// <summary>L'obiettivo aperto: l'ultimo guardato, o il primo.</summary>
    Obiettivo? Aperto => Dati.Ora.Obiettivi.FirstOrDefault(o => o.Id == Dati.Scelte.Aperto) ?? Dati.Ora.Obiettivi.FirstOrDefault();

    public MainWindow()
    {
        Stile.Avvia(); Title = "Tappe"; var problema = Dati.Leggi(); _mese = new(_giorno.Year, _giorno.Month, 1); Inizio();
        _root = new Grid { Background = B("StudioBackgroundBrush"), RequestedTheme = ElementTheme.Dark }; _root.RowDefinitions.Add(new() { Height = new(72) }); _root.RowDefinitions.Add(new());
        _tools = Row(8); Strumenti(); _keys = TastiFinestra.Make(this);
        var right = Row(12, _tools, _keys); right.HorizontalAlignment = HorizontalAlignment.Right; right.VerticalAlignment = VerticalAlignment.Center; _tabs.HorizontalAlignment = HorizontalAlignment.Center;
        _bar = new Grid { BorderBrush = Forma.Line, BorderThickness = new(0, 0, 0, 1), Children = { Row(8, Img("segno", 26), Tx("TAPPE", 22, w: 700, f: Forma.Dot), Dot(7, Forma.Orange)), _tabs, right } }; _root.Children.Add(_bar); Grid.SetRow(_page, 1); _root.Children.Add(_page);
        Content = _root; CreaSchede(); Dati.Cambiato += Ridisegna; Stile.Cambiato += () => { Strumenti(); CreaSchede(); if (_velo is null) Ridisegna(); }; Dati.Problema += t => _ = Dico("Non ho salvato", t); Ridisegna(); Aggiorna.Start(); Tasti(); Unite();
        Dati.Raccogli(); Scorciatoia.DaFinestra(this);
        if (problema is not null) _root.Loaded += (_, _) => _ = Dico("I tuoi obiettivi", problema);
        var minuto = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) }; minuto.Tick += (_, _) => { if (!Dati.Scelte.Avvio) Avvisi.Controlla(); if (Dati.Oggi != _giorno && _velo is null) { _giorno = Dati.Oggi; Inizio(); Ridisegna(); } }; minuto.Start(); var coda = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; coda.Tick += (_, _) => { if (_velo is null) Dati.Raccogli(); }; coda.Start(); // a mezzanotte cambia «oggi»
        Avvisi.Avvio(Dati.Scelte.Avvio); try { if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter pr) { pr.Maximize(); pr.PreferredMinimumWidth = 1100; pr.PreferredMinimumHeight = 640; } } catch (Exception e) { App.Log("Finestra: " + e.Message); }
    }

    /// <summary>Aggiorna e impostazioni, in alto a destra.</summary>
    void Strumenti()
    {
        Button Icona(string g, string nome, Action go) { var b = K(Ic(g), "QuietButtonStyle"); ToolTipService.SetToolTip(b, nome); AutomationProperties.SetName(b, nome); b.Click += (_, _) => go(); return b; }
        _tools.Children.Clear(); _tools.Children.Add(Icona("\uE895", "Aggiorna ora", async () => { if (Aggiorna.Force() is { } why) await Dico("Aggiorna ora", why); })); _tools.Children.Add(Icona("\uE713", "Impostazioni", () => Vai(Vista.Impostazioni)));
    }

    /// <summary>La linea del tempo parte due settimane fa, o dal primo del mese.</summary>
    void Inizio() => _da = Dati.Scelte.Mesi ? new(Dati.Oggi.Year, Dati.Oggi.Month, 1) : Dati.Lunedi(Dati.Oggi); // si parte da questa settimana, non dal passato

    void Tasti()
    {
        void Su(Windows.System.VirtualKey k, Action go) { var a = new KeyboardAccelerator { Key = k, Modifiers = Windows.System.VirtualKeyModifiers.Control }; a.Invoked += (_, e) => { if (_velo is not null) return; e.Handled = true; go(); }; _root.KeyboardAccelerators.Add(a); }
        _root.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden; Su(Windows.System.VirtualKey.Z, Dati.Torna); Su(Windows.System.VirtualKey.Y, Dati.Rifai);
    }

    // ───────── Barra della finestra, come in Forma ─────────

    void Unite()
    {
        _bar.Padding = new(20, 0, 16, 0); _tabs.Margin = new(0, 0, 4, 0);
        try
        {
            
#if FINESTRE
            AppWindow.TitleBar.ExtendsContentIntoTitleBar = true;
#else
            ExtendsContentIntoTitleBar = true;
#endif
            AppWindow.TitleBar.PreferredHeightOption = Microsoft.UI.Windowing.TitleBarHeightOption.Collapsed;
            var icon = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Tappe.ico"); if (File.Exists(icon)) AppWindow.SetIcon(icon);
        }
        catch (Exception e) { App.Log("Barra: " + e.Message); }
        _root.Loaded += (_, _) => Grip(); _root.SizeChanged += (_, _) => DispatcherQueue.TryEnqueue(Grip); _tabs.SizeChanged += (_, _) => DispatcherQueue.TryEnqueue(Grip);
    }
    /// <summary>I due pezzi vuoti della barra da cui si sposta la finestra: mai sopra schede e tasti, che non si cliccherebbero più.</summary>
    void Grip()
    {
        try
        {
            if (_root.XamlRoot is null || _tabs.ActualWidth <= 0) return; double s = _root.XamlRoot.RasterizationScale, h = _bar.ActualHeight;
            double At(FrameworkElement e) => e.TransformToVisual(_root).TransformPoint(new(0, 0)).X; double from = At(_tabs) + _tabs.ActualWidth;
            Windows.Graphics.RectInt32 R(double x, double w) => new() { X = (int)Math.Round(x * s), Y = 0, Width = (int)Math.Max(0, Math.Round(w * s)), Height = (int)Math.Round(h * s) };
            AppWindow.TitleBar.SetDragRectangles([R(0, At(_tabs) - 4), R(from + 4, At(_tools) - from - 8)]); _root.InvalidateArrange();
        }
        catch (Exception e) { App.Log("Barra: " + e.Message); }
    }

    // ───────── Schede ─────────

    void Vai(Vista v) { _vista = v; _filtro = 0; _mostraOggi = v == Vista.Calendario; Schede(); Pagina(0); }
    void Ridisegna() { Schede(); Pagina(_scroll?.VerticalOffset ?? 0); }
    void Pagina(double y)
    {
        _linea = null; Mostra(_vista switch { Vista.Oggi => PaginaOggi(), Vista.Revisione => PaginaRevisione(), Vista.Proposta when PaginaProposta() is { } p => p, Vista.Calendario => PaginaCalendario(), Vista.Impostazioni => PaginaImpostazioni(), _ when Aperto is { } o => PaginaObiettivo(o), _ => PaginaVuota() });
        if (y > 0 && _scroll is { } s) { s.UpdateLayout(); s.ChangeView(null, y, null, true); }
        if (_fuoco != 0 && _linea is { } l) { int id = _fuoco; _fuoco = 0; l.Loaded += (_, _) => l.Fuoco(id); }
    }

    FrameworkElement? _inVista, _pronta; int _attesa;
    /// <summary>
    /// Cambia pagina senza lampo. Il motore ci mette qualche fotogramma a disegnare una pagina nuova: intanto resta quella di prima,
    /// e si scambiano in un colpo solo quando la nuova è disegnata, già al suo punto di scorrimento.
    /// </summary>
    void Mostra(FrameworkElement nuova)
    {
        if (_pronta is not null) { _page.Children.Remove(_pronta); _pronta = null; CompositionTarget.Rendering -= Scambia; }
        if (_inVista is null) { _inVista = nuova; _page.Children.Add(nuova); return; }
        _inVista.IsHitTestVisible = false; nuova.Opacity = 0; _pronta = nuova; _attesa = 0; _page.Children.Add(nuova); CompositionTarget.Rendering += Scambia;
    }
    void Scambia(object? sender, object e)
    {
        if (_pronta is not { } nuova) { CompositionTarget.Rendering -= Scambia; return; } if (!nuova.IsLoaded || ++_attesa < 3) return;
        CompositionTarget.Rendering -= Scambia; var prima = _inVista; _inVista = nuova; _pronta = null; nuova.Opacity = 1; if (prima is not null) _page.Children.Remove(prima);
    }
    ScrollViewer Scorre(FrameworkElement x) => _scroll = new ScrollViewer { Content = new Grid { Children = { x } }, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollMode = ScrollMode.Disabled, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };

    /// <summary>Altezza delle schede: 46 di nascita, più quello che è cambiato in Forma.</summary>
    static double Alta => Stile.Mis("schede", "alto", 46);
    /// <summary>
    /// L'avanzamento vero (31/12/2026). Barra: verde, un pezzo per ogni step fatto. Cerchio e scheda aperta: grigi se non c'è niente di
    /// fatto (o niente da fare), gialli in corso, verdi con la spunta quando è tutto fatto.
    /// </summary>
    void Schede()
    {
        (int Fatti, int Tutti)[] conti = [Dati.ContoOggi, Dati.ContoObiettivi, Dati.ContoMese]; string[] vuote = ["oggi niente da fare", "ancora nessuno step", "nessuno step questo mese"];
        for (int i = 0; i < 3; i++)
        {
            var (b, cerchi, testo, barra) = _schede[i]; var (fatti, tutti) = conti[i]; bool aperta = (Vista)i == Scheda, fatto = tutti > 0 && fatti == tutti, corso = fatti > 0 && !fatto;
            var f = fatto ? Fase.Fatto : corso ? Fase.Corso : Fase.Fare; foreach (var (fase, c) in cerchi) c.Visibility = fase == f ? Visibility.Visible : Visibility.Collapsed;
            testo.FontWeight = W(aperta ? 600 : 400); barra.Width = tutti == 0 ? 0 : Largo * fatti / tutti; Strip.Stage(b, aperta, corso, fatto); Stile.Scheda(b, Detto(f), aperta, cerchi[f], [.. ((Panel)((Grid)b.Content).Children[0]).Children.OfType<TextBlock>()]);
            var conto = tutti == 0 ? vuote[i] : $"{fatti} su {tutti}"; AutomationProperties.SetName(b, $"{NomeScheda((Vista)i)}, {conto}"); ToolTipService.SetToolTip(b, Dati.Maiuscola(conto));
        }
    }
    static string Detto(Fase f) => f switch { Fase.Fatto => "Fatto", Fase.Corso => "In corso", _ => "Da fare" };
    const double Largo = 134; readonly (Button Tasto, Dictionary<Fase, Grid> Cerchi, TextBlock Nome, Rectangle Barra)[] _schede = new (Button, Dictionary<Fase, Grid>, TextBlock, Rectangle)[3];
    /// <summary>Si fanno una volta sola e poi cambiano aspetto: rifarle a ogni clic le faceva lampeggiare.</summary>
    void CreaSchede()
    {
        _tabs.Children.Clear(); _tabs.Round = Stile.Mis("schede", "angoli", 9); Stile.Cornice(_tabs, "schede");
        for (int i = 0; i < 3; i++)
        {
            var v = (Vista)i; var cerchi = new[] { Fase.Fare, Fase.Corso, Fase.Fatto }.ToDictionary(f => f, Mattoni.Cerchio); var cerchio = new Grid(); foreach (var c in cerchi.Values) cerchio.Children.Add(c);
            var nome = new TextBlock { Text = NomeScheda(v), FontSize = Stile.Mis("schede", "testo", 14) }; var verde = new Rectangle { RadiusX = 1, RadiusY = 1, Width = 0, HorizontalAlignment = HorizontalAlignment.Left, Fill = Forma.Green };
            var grigia = new Rectangle { RadiusX = 1, RadiusY = 1, Fill = B("StudioPickLineBrush"), Opacity = .6 }; var barra = new Grid { Height = Stile.Mis("schede", "Barra|alto", 2), Width = Largo, VerticalAlignment = VerticalAlignment.Bottom, Margin = new(0, 0, 0, 5), Children = { grigia, verde } }; Stile.SchedaNata(grigia, verde);
            var g = new Grid { Width = Largo, Height = Alta, Children = { Row(8, new TextBlock { Text = $"0{i + 1}", FontFamily = Forma.Mono, FontSize = 12, Opacity = .6 }, cerchio, nome), barra } };
            var b = Strip.Item("", "", -1, false, () => Vai(v)); b.Content = g; b.Height = Alta; b.Padding = T(Stile.Mis("schede", "lati", 12), 0); b.FontSize = 14; _tabs.Children.Add(b); _schede[i] = (b, cerchi, nome, verde);
        }
    }
}
