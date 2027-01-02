using System.Text.Json; using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Media; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using Color = Windows.UI.Color;
using static TappeApp.P;
namespace TappeApp;
/// <summary>
/// I componenti scelti in Forma, dal vivo. Forma scrive in IPForma\FORMA due file: scelte.json (cosa ha scelto Giuseppe e le sue modifiche) e varianti.json
/// (le misure di ogni variante). Qui si leggono, si guardano ogni 2 secondi e, se cambiano, Tappe si ridisegna. Senza file resta com'è nata.
/// Da soli arrivano misure, angoli, testi e colori. Un componente fatto in modo diverso (un altro interruttore, un'altra barra) va scritto a mano.
/// </summary>
static class Stile
{
    const string App_ = "Tappe"; static string Casa => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "IPForma", "FORMA");
    static string FScelte => Environment.GetEnvironmentVariable("TAPPE_SCELTE") ?? Path.Combine(Casa, "scelte.json");
    static string FVarianti => Path.Combine(Casa, "varianti.json");
    public static event Action? Cambiato;

    /// <summary>Di che variante è fatta Tappe. La stessa lista sta in Forma (Seguaci.cs).</summary>
    static readonly Dictionary<string, string> Nate = new()
    {
        ["tasto-principale"] = "Arancione pieno nella cornice", ["tasto-azione"] = "Grigio nella cornice nera", ["tasto-icona"] = "Grigio nella cornice nera", ["tasto-elimina"] = "Grigio con scritta rossa, rosso solo alla conferma",
        ["tasto-significato"] = "Icona o colore secondo cosa fa", ["tasti-vicini"] = "Uniti in una striscia", ["schede"] = "Passi uniti, la barra si riempie di verde", ["voci-lato"] = "Pallino colorato e numero a destra", ["scelta"] = "Striscia, accesa arancione tenue",
        ["tendina"] = "Cornice nera come i tasti", ["campo-testo"] = "Bordo sottile, niente riga sotto", ["titolo"] = "Medio, compatto", ["etichetta"] = "Maiuscola a larghezza fissa", ["scheda"] = "Senza bordo", ["riga-impostazione"] = "Riquadro senza bordo",
        ["riga-elenco"] = "Miniatura, passi colorati, numeri", ["vuoto"] = "Titolo a puntini grande e azione larga", ["domanda"] = "Esci a sinistra, azione a destra",
        ["menu"] = "Come le finestre dell'app", ["elenco-tendina"] = "Come i menu dell'app", ["suggerimento"] = "Grigio, piccolo", ["interruttore"] = "Nome a sinistra, interruttore in fondo a destra", ["scorrimento"] = "Quella di Windows", ["selezione"] = "Arancione", ["colori"] = "Forma",
    };
    /// <summary>Quelle disegnate con uno stile già pronto in App.xaml. Le altre si rifanno dalle misure.</summary>
    static readonly Dictionary<string, string> Stili = new() { ["tasto-principale | Arancione piatto"] = "OldStudioAccentButtonStyle", ["tasto-azione | Solo bordo"] = "OldStudioButtonStyle", ["tasto-icona | Senza fondo"] = "OldQuietButtonStyle" };

    sealed record Misure(Dictionary<string, double> N, Dictionary<string, string> C) { public static readonly Misure Vuote = new([], []); }
    /// <param name="Altra">La variante, se non è quella di Tappe.</param>
    sealed record Scelta(string? Altra, Misure Sua, Misure Nata, Dictionary<string, double> Diff, string? Colore, string? Spento, string? Scritta, string? Inchiostro, string? Conferma, string? ConfermaScritta, Dictionary<string, string> Pezzi);
    static Dictionary<string, Scelta> _ora = []; static (DateTime, DateTime) _visti; static DispatcherTimer? _timer;

    public static void Avvia() { Presentati(); Leggi(); Risorse_(); _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; _timer.Tick += (_, _) => { if (Quando() != _visti && Leggi()) { Risorse_(); Cambiato?.Invoke(); } }; _timer.Start(); }
    /// <summary>I pezzi che disegna Windows e la tavolozza: passano da Risorse.cs, la stessa copia di SeguiForma.</summary>
    static readonly string[] DiWindows = ["colori", "menu", "elenco-tendina", "suggerimento", "interruttore", "scorrimento", "selezione"];
    static void Risorse_()
    {
        try
        {
            SeguiForma.Risorse.Metti([.. DiWindows.Where(_ora.ContainsKey).Select(id =>
            {
                var s = _ora[id]; string E(string c) { var x = Hex(c); return $"#FF{x.R:X2}{x.G:X2}{x.B:X2}"; } var t = s.Pezzi.ToDictionary(p => p.Key, p => E(p.Value)); foreach (var (k, c) in new[] { ("|fondo", s.Colore), ("|scritta", s.Inchiostro), ("|spento", s.Spento), ("|scritta spenta", s.Scritta) }) if (c is not null) t[k] = E(c);
                return new SeguiForma.Voluto(id, s.Altra ?? Nate[id], s.Altra is null, s.Diff, t);
            })], m => App.Log("Risorse: " + m));
        }
        catch (Exception e) { App.Log("Risorse: " + e.Message); }
    }
    /// <summary>L'app si presenta a Forma: in IPForma\\FORMA\\App scrive di che varianti è fatta e la sua icona. Così Forma la mette nell'elenco da sola.</summary>
    static void Presentati()
    {
        try
        {
            if (!Directory.Exists(Casa) || Environment.GetEnvironmentVariable(App_.ToUpperInvariant() + "_SCELTE") is not null) return; var dove = Path.Combine(Casa, "App"); Directory.CreateDirectory(dove); var f = Path.Combine(dove, App_ + ".json"); var ora = JsonSerializer.Serialize(new { nome = App_, varianti = Nate }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            if (!File.Exists(f) || File.ReadAllText(f) != ora) File.WriteAllText(f, ora); var icona = Path.Combine(AppContext.BaseDirectory, "Assets", App_.ToLowerInvariant() + ".png"); if (File.Exists(icona) && !File.Exists(Path.Combine(dove, App_ + ".png"))) File.Copy(icona, Path.Combine(dove, App_ + ".png"));
        }
        catch (Exception e) { App.Log("Presentarsi a Forma: " + e.Message); }
    }
    static (DateTime, DateTime) Quando() => (File.GetLastWriteTimeUtc(FScelte), File.GetLastWriteTimeUtc(FVarianti)); // un file che non c'è ha una data fissa
    static string Solo(string id) => id[(id.IndexOf(" | ") + 3)..];

    static bool Leggi()
    {
        var quando = Quando(); try
        {
            if (!File.Exists(FScelte)) { _visti = quando; bool c = _ora.Count > 0; _ora = []; return c; }
            var varianti = new Dictionary<string, Misure>();
            using (var v = JsonDocument.Parse(File.ReadAllText(File.Exists(FVarianti) ? FVarianti : Path.Combine(AppContext.BaseDirectory, "Assets", "varianti.json"))))
                foreach (var x in v.RootElement.GetProperty("varianti").EnumerateArray())
                {
                    var m = new Misure([], []); foreach (var p in x.GetProperty("misure").EnumerateObject()) if (p.Value.ValueKind == JsonValueKind.Number) m.N[p.Name] = p.Value.GetDouble(); else m.C[p.Name] = p.Value.GetString()!;
                    varianti[x.GetProperty("id").GetString() + " | " + Solo(x.GetProperty("variante").GetString()!)] = m;
                }
            using var d = JsonDocument.Parse(File.ReadAllText(FScelte)); var r = d.RootElement; var tiene = r.TryGetProperty("tengono_il_loro", out var l) ? l.EnumerateArray().Select(x => x.GetString()).ToHashSet() : []; var nuove = new Dictionary<string, Scelta>();
            foreach (var s in r.GetProperty("scelte").EnumerateArray())
            {
                var id = s.GetProperty("id").GetString()!; if (!Nate.TryGetValue(id, out var nata)) continue; var qui = $"{id} | {App_} | {nata}"; // interruttore spento: il suo design, se è stato modificato in Forma, se no com'è nata
                if ((tiene.Contains(qui) ? r.TryGetProperty("design_per_app", out var per) && per.TryGetProperty(qui, out var suo) ? suo.GetString() : null : s.GetProperty("scelta").GetString()) is not { } scelta) continue;
                var diff = new Dictionary<string, double>(); var pezzi = new Dictionary<string, string>(); string? colore = null, spento = null, scritta = null, inchiostro = null, conferma = null, confermaScritta = null; var baseId = scelta;
                if (scelta.StartsWith("Tua | "))
                {
                    int n = int.Parse(scelta[6..]); var mia = r.GetProperty("versioni_mie").EnumerateArray().First(x => x.GetProperty("id").GetString() == id && x.GetProperty("numero").GetInt32() == n); baseId = mia.GetProperty("parte_da").GetString()!;
                    foreach (var p in mia.GetProperty("misure_prima_e_dopo").EnumerateObject()) diff[p.Name] = p.Value[1].GetDouble() - p.Value[0].GetDouble();
                    string? T(string k) => mia.TryGetProperty(k, out var v) ? v.GetString() : null; (colore, spento, scritta) = (T("colore"), T("fondo_da_spento"), T("scritta_da_spento")); (inchiostro, conferma, confermaScritta) = (T("colore_scritta"), T("conferma_fondo"), T("conferma_scritta")); if (mia.TryGetProperty("pezzi", out var pz) && pz.ValueKind == JsonValueKind.Object) foreach (var q in pz.EnumerateObject()) if (q.Value.GetString() is { } tinta) pezzi[q.Name] = tinta;
                }
                var nome = Solo(baseId); nuove[id] = new(nome == nata ? null : nome, varianti.GetValueOrDefault(id + " | " + nome) ?? Misure.Vuote, varianti.GetValueOrDefault(id + " | " + nata) ?? Misure.Vuote, diff, colore, spento, scritta, inchiostro, conferma, confermaScritta, pezzi);
            }
            _ora = nuove; _visti = quando; return true;
        }
        catch (Exception e) { App.Log("Stile: " + e.Message); if (e is not IOException) _visti = quando; return false; } // file a metà mentre Forma lo scrive: si riprova
    }

    // ───────── Cosa cambia ─────────

    /// <summary>Quanto si sposta una misura rispetto a com'è nata Tappe.</summary>
    static double Diff(string id, string k) => _ora.TryGetValue(id, out var s) ? (s.Altra is not null && s.Sua.N.TryGetValue(k, out var a) && s.Nata.N.TryGetValue(k, out var b) ? a - b : 0) + s.Diff.GetValueOrDefault(k) : 0;
    public static double Mis(string id, string k, double nata) => Math.Max(0, nata + Diff(id, k));
    /// <summary>Un colore, se non è più quello di Tappe.</summary>
    static Brush? Tinta(string id, string k)
    {
        if (!_ora.TryGetValue(id, out var s)) return null;
        if (s.Colore is { } c) { var f = Hex(c); if (k == "fondo") return new SolidColorBrush(f); if (k == "scritta") return Scura(f); }
        return s.Altra is null ? null : s.Sua.C.TryGetValue(k, out var h) ? new SolidColorBrush(Hex(h)) : k == "scritta" ? null : Forma.Transparent;
    }
    static Brush Scura(Color c) => C(.299 * c.R + .587 * c.G + .114 * c.B > 110 ? "151619" : "EDEDEB");
    static readonly Dictionary<string, string> Nomi = new() { ["Arancione"] = "FF6B1A", ["Grigio scuro"] = "18181A", ["Grigio"] = "2C2C30", ["Bianco"] = "EDEDEB", ["Verde"] = "32D74B", ["Giallo"] = "FFD60A", ["Rosso"] = "FF453A", ["Canale"] = "F2B705" };
    static Color Hex(string s) { var h = Nomi.GetValueOrDefault(s) ?? s.TrimStart('#'); uint n = Convert.ToUInt32(h, 16); return Color.FromArgb(h.Length == 8 ? (byte)(n >> 24) : (byte)255, (byte)(n >> 16), (byte)(n >> 8), (byte)n); }

    /// <summary>Il colore scelto in Forma per un pezzo: Pezzo("scelta", "Accesa", "fondo"). Null = il suo.</summary>
    static SolidColorBrush? Pezzo(string id, string pezzo, string tinta) => _ora.TryGetValue(id, out var s) && s.Pezzi.TryGetValue(pezzo + "|" + tinta, out var c) ? new SolidColorBrush(Hex(c)) : null;
    static bool Viva(Color c) => Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) > 40;
    static Brush Anello(Color c) => Viva(c) ? new SolidColorBrush(Color.FromArgb(255, (byte)(c.R * .64), (byte)(c.G * .64), (byte)(c.B * .64))) : B("StudioPickEdgeBrush");
    static void Icone(DependencyObject o, Brush c) { if (o is FontIcon i) { i.Foreground = c; return; } for (int n = VisualTreeHelper.GetChildrenCount(o), k = 0; k < n; k++) Icone(VisualTreeHelper.GetChild(o, k), c); }
    /// <summary>I colori di un tasto o di una voce, pezzo per pezzo. Restituisce la scritta, se cambia.</summary>
    static Brush? Dipingi(Button b, string id, string pezzo, bool anello, bool fondo = true, bool icone = true)
    {
        Brush? su = Pezzo(id, pezzo, "scritta"); if (fondo && Pezzo(id, pezzo, "fondo") is { } f) { b.Background = f; if (anello) b.BorderBrush = Anello(f.Color); su ??= Scura(f.Color); foreach (var q in new[] { "PointerOver", "Pressed" }) b.Resources["ButtonBackground" + q] = f; }
        if (fondo && Pezzo(id, pezzo, "bordo") is { } e) b.BorderBrush = e; if (su is not null) { b.Foreground = su; foreach (var q in new[] { "PointerOver", "Pressed" }) b.Resources["ButtonForeground" + q] = su; }
        if (icone && Pezzo(id, pezzo, "icona") is { } i) { if (b.IsLoaded) Icone(b, i); else b.Loaded += (_, _) => Icone(b, i); } return su;
    }
    /// <summary>La cornice di una striscia.</summary>
    public static Strip Cornice(Strip s, string id) { s.Background = Pezzo(id, "Cornice", "fondo") ?? B("StudioPickBoxBrush"); s.BorderBrush = Pezzo(id, "Cornice", "bordo") ?? B("StudioPickEdgeBrush"); return s; }
    /// <summary>Una voce di lato, accesa o spenta.</summary>
    public static Button Voce(Button b, string id, bool accesa) { Dipingi(b, id, accesa ? "Accesa" : "Spente", false); return b; }
    /// <summary>I colori di una scheda con avanzamento che non cambiano da un momento all'altro: le due barre.</summary>
    public static void SchedaNata(Microsoft.UI.Xaml.Shapes.Rectangle vuota, Microsoft.UI.Xaml.Shapes.Rectangle piena)
    {
        if (Pezzo("schede", "Barra vuota", "fondo") is { } v) { vuota.Fill = v; vuota.Opacity = 1; } if (Pezzo("schede", "Barra piena", "fondo") is { } p) piena.Fill = p;
    }
    sealed record Nati(Brush Giro, Brush Dentro);
    /// <summary>Fondo e scritta di una scheda secondo a che punto è. Va chiamata dopo Strip.Stage, che rimette i suoi.</summary>
    public static void Scheda(Button b, string stato, bool aperta, Grid cerchio, params TextBlock[] scritte)
    {
        var q = aperta ? stato + " selezionata" : stato; var su = Dipingi(b, "schede", q, true, aperta, false); // la scheda selezionata ha colori suoi
        foreach (var e in cerchio.Children.OfType<Microsoft.UI.Xaml.Shapes.Ellipse>()) { if (e.Tag is not Nati n) e.Tag = n = new(e.Stroke, e.Fill); var p = Pezzo("schede", q, "pallino"); e.Stroke = p ?? n.Giro; e.Fill = p is not null && stato == "Fatto" ? p : n.Dentro; }
        foreach (var x in cerchio.Children.OfType<FontIcon>()) { if (x.Tag is not Brush nato) x.Tag = nato = x.Foreground; x.Foreground = Pezzo("schede", q, "icona") ?? nato; }
        foreach (var t in scritte) if (su is null) t.ClearValue(TextBlock.ForegroundProperty); else t.Foreground = su; }

    // ───────── Come si mette ─────────

    static readonly Dictionary<string, string> DaStile = new() { ["StudioAccentButtonStyle"] = "tasto-principale", ["StudioButtonStyle"] = "tasto-azione", ["QuietButtonStyle"] = "tasto-icona", ["DeleteButtonStyle"] = "tasto-elimina", ["DoneButtonStyle"] = "tasto-significato", ["UndoButtonStyle"] = "tasto-significato", ["FixButtonStyle"] = "tasto-significato", ["DangerButtonStyle"] = "tasto-elimina" };
    /// <summary>Un tasto, dal nome del suo stile.</summary>
    public static Button Tasto(Button b, string stile)
    {
        bool sicuro = stile == "DangerButtonStyle"; /* «Elimina davvero»: stesse misure di «Elimina», colori suoi */ if (!DaStile.TryGetValue(stile, out var id) || !_ora.TryGetValue(id, out var s)) return b; if (sicuro) { foreach (var p in new[] { Control.BackgroundProperty, Control.ForegroundProperty, Control.BorderBrushProperty }) b.ClearValue(p); foreach (var k in b.Resources.Keys.ToArray()) b.Resources.Remove(k); if (s.Altra is not null) return b; } bool icona = id == "tasto-icona", rifatto = false;
        if (s.Altra is not null)
        {
            if (Stili.TryGetValue($"{id} | {s.Altra}", out var key)) b.Style = S(key);
            else if (s.Sua.N.Count > 0)
            {
                rifatto = true; b.Style = S("FlatButtonStyle"); b.MinHeight = b.MinWidth = 0; b.Height = s.Sua.N.GetValueOrDefault("alto", 40); b.CornerRadius = new(s.Sua.N.GetValueOrDefault("angoli", 10)); b.FontSize = s.Sua.N.GetValueOrDefault("testo", 14); b.FontWeight = W(500);
                b.Padding = T(icona ? 0 : s.Sua.N.GetValueOrDefault("lati", 16), 0); if (icona) b.Width = b.Height; b.BorderThickness = T(s.Sua.C.ContainsKey("bordo") ? 1 : 0); foreach (var (k, p) in new[] { ("fondo", Control.BackgroundProperty), ("scritta", Control.ForegroundProperty), ("bordo", Control.BorderBrushProperty) }) if (Tinta(id, k) is { } t) b.SetValue(p, t);
            }
        }
        double alto = s.Diff.GetValueOrDefault("alto"), lati = s.Diff.GetValueOrDefault("lati"), testo = s.Diff.GetValueOrDefault("testo"), angoli = s.Diff.GetValueOrDefault("angoli"), grande = s.Diff.GetValueOrDefault("icona");
        double base0 = (s.Altra is null ? s.Nata : s.Sua).N.GetValueOrDefault("alto", 40); if (alto != 0) { b.MinHeight = 0; b.Height = Math.Max(16, base0 + alto); if (icona) { b.MinWidth = 0; b.Width = b.Height; } }
        if (lati != 0 && !icona) b.Padding = new(Math.Max(0, b.Padding.Left + lati), b.Padding.Top, Math.Max(0, b.Padding.Right + lati), b.Padding.Bottom); if (testo != 0) b.FontSize = Math.Max(6, b.FontSize + testo); if (grande != 0 && b.Content is FontIcon i) i.FontSize = Math.Max(6, i.FontSize + grande);
        if (angoli != 0) if (rifatto) b.CornerRadius = new(Math.Max(0, b.CornerRadius.TopLeft + angoli)); else if (b.IsLoaded) b.DispatcherQueue.TryEnqueue(() => { b.ApplyTemplate(); Angoli(b, angoli); }); else b.Loaded += (_, _) => Angoli(b, angoli);
        if ((sicuro ? s.Conferma : s.Colore) is { } c && id != "tasto-significato")
        {
            var f = Hex(c); Brush fondo = new SolidColorBrush(f), su = Scura(f); b.Background = fondo; b.Foreground = su; b.BorderBrush = new SolidColorBrush(Color.FromArgb(255, (byte)(f.R * .64), (byte)(f.G * .64), (byte)(f.B * .64)));
            foreach (var p in new[] { "Button", "AccentButton" }) foreach (var q in new[] { "PointerOver", "Pressed" }) { b.Resources[p + "Background" + q] = fondo; b.Resources[p + "Foreground" + q] = su; }
        }
        if ((sicuro ? s.ConfermaScritta : s.Inchiostro) is { } penna && id != "tasto-significato")
        {
            Brush su = new SolidColorBrush(Hex(penna)); b.Foreground = su; foreach (var p in new[] { "Button", "AccentButton" }) foreach (var q in new[] { "PointerOver", "Pressed" }) b.Resources[p + "Foreground" + q] = su;
        }
        if (id == "tasto-significato" && s.Altra is null) Dipingi(b, id, stile switch { "DoneButtonStyle" => "Fatto", "UndoButtonStyle" => "Annulla", _ => "Sistema" }, true); // pezzo per pezzo
        if (s.Spento is not null || s.Scritta is not null || rifatto)
        {
            Brush? sf = s.Spento is { } x ? new SolidColorBrush(Hex(x)) : null, ss = s.Scritta is { } y ? new SolidColorBrush(Hex(y)) : null; var (f, t) = (b.Background, b.Foreground);
            foreach (var p in new[] { "Button", "AccentButton" }) { if (sf is not null) b.Resources[p + "BackgroundDisabled"] = sf; if (ss is not null) b.Resources[p + "ForegroundDisabled"] = ss; }
            void Vedi() { b.Background = !b.IsEnabled && sf is not null ? sf : f; b.Foreground = !b.IsEnabled && ss is not null ? ss : t; if (rifatto) b.Opacity = b.IsEnabled ? 1 : .4; } b.IsEnabledChanged += (_, _) => Vedi(); Vedi();
        }
        return b;
    }
    /// <summary>La cornice e il tasto dentro si arrotondano insieme.</summary>
    static void Angoli(DependencyObject o, double d)
    {
        CornerRadius R(CornerRadius r) { double F(double x) => x < 4 ? x : Math.Max(0, x + d); return new(F(r.TopLeft), F(r.TopRight), F(r.BottomRight), F(r.BottomLeft)); }
        switch (o) { case Border b: b.CornerRadius = R(b.CornerRadius); break; case Grid g: g.CornerRadius = R(g.CornerRadius); break; case ContentPresenter p: p.CornerRadius = R(p.CornerRadius); break; }
        for (int i = 0, n = VisualTreeHelper.GetChildrenCount(o); i < n; i++) Angoli(VisualTreeHelper.GetChild(o, i), d);
    }

    /// <summary>Tasti uniti («tasti-vicini») o una scelta fra poche voci («scelta»).</summary>
    public static Strip Striscia(Strip s, string id)
    {
        if (!_ora.ContainsKey(id)) return s; s.Round = Mis(id, "angoli", 9); double alto = Diff(id, "alto"), testo = Diff(id, "testo"), lati = Diff(id, "lati"); foreach (var b in s.Children.OfType<Button>()) Uno(b, id, alto, testo, lati);
        if (_ora[id].Pezzi.Count > 0) { Cornice(s, id); foreach (var b in s.Children.OfType<Button>()) { void Veste() => Dipingi(b, id, id == "tasti-vicini" ? "Tasti" : Strip.GetOn(b) ? "Accesa" : "Spente", false); Veste(); b.RegisterPropertyChangedCallback(Strip.OnProperty, (_, _) => b.DispatcherQueue.TryEnqueue(Veste)); } } return s;
    }
    static void Uno(Button b, string id, double alto, double testo, double lati)
    {
        if (alto != 0) { b.MinHeight = 0; b.Height = Math.Max(16, (double.IsNaN(b.Height) ? _ora[id].Nata.N.GetValueOrDefault("alto", 32) : b.Height) + alto); } if (testo != 0) b.FontSize = Math.Max(6, b.FontSize + testo); if (lati != 0 && b.Padding.Left > 0) b.Padding = T(Math.Max(0, b.Padding.Left + lati), b.Padding.Top);
        if (Strip.GetOn(b)) { if (Tinta(id, "fondo") is { } f) b.Background = _ora[id].Colore is { } c ? new SolidColorBrush(Hex(c)) { Opacity = .22 } : f; if (_ora[id].Colore is { } c2) { b.Foreground = new SolidColorBrush(Hex(c2)); b.BorderBrush = new SolidColorBrush(Hex(c2)) { Opacity = .32 }; } else if (Tinta(id, "scritta") is { } t) { b.Foreground = t; if (Tinta(id, "bordo") is { } e) b.BorderBrush = e; } }
    }

    /// <summary>Un riquadro: angoli, margine dentro, fondo e bordo.</summary>
    public static Border Riquadro(Border b, string id)
    {
        if (!_ora.ContainsKey(id)) return b; b.CornerRadius = new(Mis(id, "angoli", b.CornerRadius.TopLeft)); double d = Diff(id, "margine"); if (d != 0 && b.Padding.Left > 0) b.Padding = new(Math.Max(0, b.Padding.Left + d), Math.Max(0, b.Padding.Top + d), Math.Max(0, b.Padding.Right + d), Math.Max(0, b.Padding.Bottom + d));
        if (Tinta(id, "fondo") is { } f) b.Background = f; if (_ora[id].Altra is not null) { bool con = _ora[id].Sua.C.ContainsKey("bordo"); b.BorderThickness = T(con ? 1 : 0); b.BorderBrush = con ? Tinta(id, "bordo") : null; } if (Pezzo(id, "Riquadro", "fondo") is { } pf) b.Background = pf; if (Pezzo(id, "Riquadro", "bordo") is { } pb) b.BorderBrush = pb; return b;
    }
    /// <summary>Una scritta: grandezza e colore.</summary>
    public static TextBlock Scritta(TextBlock t, string id)
    {
        if (!_ora.TryGetValue(id, out var s)) return t; double d = Diff(id, "testo"); if (d != 0) { t.FontSize = Math.Max(6, t.FontSize + d); if (t.LineHeight > 0) t.LineHeight = Math.Max(8, t.LineHeight + d * 1.2); }
        if (s.Colore is { } c) t.Foreground = new SolidColorBrush(Hex(c)); else if (s.Altra is not null && s.Sua.C.TryGetValue("scritta", out var h)) t.Foreground = new SolidColorBrush(Hex(h)); if (id == "titolo" && s.Altra == "A puntini") { t.FontFamily = Forma.Dot; t.FontWeight = W(800); } return t;
    }
    /// <summary>Un campo dove si scrive o una tendina.</summary>
    public static T Campo<T>(T c, string id) where T : Control
    {
        if (!_ora.TryGetValue(id, out var s)) return c; double alto = Diff(id, "alto"), testo = Diff(id, "testo"), lati = Diff(id, "lati"); if (testo != 0) c.FontSize = Math.Max(6, c.FontSize + testo);
        if (alto != 0) { c.MinHeight = 0; c.Height = Math.Max(16, s.Nata.N.GetValueOrDefault("alto", 32) + alto); if (c is TextBox) c.Padding = new(c.Padding.Left, Math.Max(0, c.Padding.Top + (alto - testo * 1.3) / 2), c.Padding.Right, c.Padding.Bottom); } if (lati != 0) c.Padding = new(Math.Max(0, c.Padding.Left + lati), c.Padding.Top, Math.Max(0, c.Padding.Right + lati), c.Padding.Bottom);
        if (Diff(id, "angoli") is var r && r != 0) c.CornerRadius = new(Math.Max(0, s.Nata.N.GetValueOrDefault("angoli", 4) + r)); string p = c is TextBox ? "TextControl" : "ComboBox";
        if (Tinta(id, "fondo") is { } f) { c.Background = f; foreach (var q in new[] { "", "PointerOver", "Focused" }) c.Resources[p + "Background" + q] = f; if (s.Colore is not null && Tinta(id, "scritta") is { } su) { c.Foreground = su; foreach (var q in new[] { "", "PointerOver", "Focused" }) c.Resources[p + "Foreground" + q] = su; } } if (s.Inchiostro is { } penna) { var su = new SolidColorBrush(Hex(penna)); c.Foreground = su; foreach (var q in new[] { "", "PointerOver", "Focused" }) c.Resources[p + "Foreground" + q] = su; } return c;
    }
}
