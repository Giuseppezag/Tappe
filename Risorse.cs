// Le misure e i colori scelti in Forma dentro i controlli di Windows (menu, tendine, interruttori, messaggi…) e la tavolozza dell'app.
// Lo usano la copia comune di SeguiForma e, uguale, Tappe e Tela: non contiene niente di una sola app. Si cambia qui e si copia là.
using System.Globalization; using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Markup; using Microsoft.UI.Xaml.Media; using Color = Windows.UI.Color;
namespace SeguiForma;

/// <summary>Il design voluto per un componente. Tinte: «Voci|scritta» → «#FFRRGGBB»; il colore unico di un pezzo solo ha il nome vuoto («|fondo»).</summary>
public sealed record Voluto(string Id, string Variante, bool Nata, IReadOnlyDictionary<string, double> Diff, IReadOnlyDictionary<string, string> Tinte);

public static class Risorse
{
    static ResourceDictionary Res => Application.Current.Resources;
    static readonly Dictionary<SolidColorBrush, Color> _era = []; static readonly Dictionary<GradientStop, Color> _eraSfumo = []; static readonly Dictionary<object, object?> _eraStile = []; static ResourceDictionary? _mio; static string _print = "";

    /// <summary>Quali pezzi arrivano da soli, e con che nomi li chiama Windows. «*» = anche col mouse sopra e premuto.</summary>
    // I nomi «StudioLista…» sono quelli di Tela, che disegna da sé l'elenco delle tendine
    static readonly Dictionary<string, string[]> Chiavi = new()
    {
        ["menu|Riquadro|fondo"] = ["MenuFlyoutPresenterBackground"], ["menu|Riquadro|bordo"] = ["MenuFlyoutPresenterBorderBrush"], ["menu|Linea|fondo"] = ["MenuFlyoutSeparatorBackground"],
        ["menu|Voci|fondo"] = ["MenuFlyoutItemBackground", "MenuFlyoutSubItemBackground", "ToggleMenuFlyoutItemBackground"], ["menu|Voci|scritta"] = ["MenuFlyoutItemForeground", "MenuFlyoutSubItemForeground", "MenuFlyoutSubItemChevron"],
        ["menu|Voce col mouse|fondo"] = ["MenuFlyoutItemBackgroundPointerOver", "MenuFlyoutItemBackgroundPressed", "MenuFlyoutSubItemBackgroundPointerOver", "MenuFlyoutSubItemBackgroundPressed", "MenuFlyoutSubItemBackgroundSubMenuOpened"],
        ["menu|Voce col mouse|scritta"] = ["MenuFlyoutItemForegroundPointerOver", "MenuFlyoutItemForegroundPressed", "MenuFlyoutSubItemForegroundPointerOver", "MenuFlyoutSubItemForegroundPressed", "MenuFlyoutSubItemForegroundSubMenuOpened"],
        ["elenco-tendina|Riquadro|fondo"] = ["StudioListaBrush", "ComboBoxDropDownBackground"], ["elenco-tendina|Riquadro|bordo"] = ["StudioListaBordoBrush", "ComboBoxDropDownBorderBrush"], ["elenco-tendina|Segno|fondo"] = ["ComboBoxItemPillFillBrush"],
        ["elenco-tendina|Voci|fondo"] = ["ComboBoxItemBackground"], ["elenco-tendina|Voci|scritta"] = ["StudioListaTestoBrush", "ComboBoxItemForeground"], ["elenco-tendina|Voce col mouse|fondo"] = ["StudioListaSopraBrush", "ComboBoxItemBackgroundPointerOver", "ComboBoxItemBackgroundPressed"], ["elenco-tendina|Voce col mouse|scritta"] = ["StudioListaSopraTestoBrush", "ComboBoxItemForegroundPointerOver", "ComboBoxItemForegroundPressed"],
        ["elenco-tendina|Voce scelta|fondo"] = ["StudioListaSceltaBrush", "ComboBoxItemBackgroundSelected", "ComboBoxItemBackgroundSelectedUnfocused", "ComboBoxItemBackgroundSelectedPointerOver", "ComboBoxItemBackgroundSelectedPressed"], ["elenco-tendina|Voce scelta|bordo"] = ["StudioListaSceltaBordoBrush", "ComboBoxItemBorderBrushSelected", "ComboBoxItemBorderBrushSelectedUnfocused", "ComboBoxItemBorderBrushSelectedPointerOver", "ComboBoxItemBorderBrushSelectedPressed"], ["elenco-tendina|Voce scelta|scritta"] = ["StudioListaSceltaTestoBrush", "ComboBoxItemForegroundSelected", "ComboBoxItemForegroundSelectedUnfocused", "ComboBoxItemForegroundSelectedPointerOver", "ComboBoxItemForegroundSelectedPressed"],
        ["tendina||fondo"] = ["ComboBoxBackground*", "ComboBoxBackgroundUnfocused"], ["tendina||scritta"] = ["ComboBoxForeground", "ComboBoxForegroundFocused", "ComboBoxForegroundFocusedPressed", "ComboBoxDropDownGlyphForeground"], ["tendina||spento"] = ["ComboBoxBackgroundDisabled"], ["tendina||scritta spenta"] = ["ComboBoxForegroundDisabled", "ComboBoxDropDownGlyphForegroundDisabled"],
        ["campo-testo||scritta"] = ["TextControlForeground", "TextControlForegroundPointerOver", "TextControlForegroundFocused"], ["campo-testo||spento"] = ["TextControlBackgroundDisabled"], ["campo-testo||scritta spenta"] = ["TextControlForegroundDisabled"],
        ["suggerimento|Riquadro|fondo"] = ["ToolTipBackgroundBrush"], ["suggerimento|Riquadro|bordo"] = ["ToolTipBorderBrush"], ["suggerimento|Testo|scritta"] = ["ToolTipForegroundBrush"],
        ["domanda|Riquadro|fondo"] = ["ContentDialogTopOverlay"], ["domanda|Riquadro|bordo"] = ["ContentDialogBorderBrush"], ["domanda|Fascia|fondo"] = ["ContentDialogBackground"], ["domanda|Titolo|scritta"] = ["ContentDialogForeground"], ["domanda|Testo|scritta"] = ["ContentDialogForeground"],
        ["interruttore|Acceso|fondo"] = ["ToggleSwitchFillOn*"], ["interruttore|Acceso|bordo"] = ["ToggleSwitchStrokeOn*"], ["interruttore|Pallino da acceso|fondo"] = ["ToggleSwitchKnobFillOn*"], ["interruttore|Spento|fondo"] = ["ToggleSwitchFillOff*"], ["interruttore|Spento|bordo"] = ["ToggleSwitchStrokeOff*"], ["interruttore|Pallino da spento|fondo"] = ["ToggleSwitchKnobFillOff*"], ["interruttore|Parola|scritta"] = ["ToggleSwitchContentForeground"], ["interruttore|Nome|scritta"] = ["ToggleSwitchHeaderForeground"],
        ["spunta|Piena|fondo"] = ["CheckBoxCheckBackgroundFillChecked*", "CheckBoxCheckBackgroundFillIndeterminate*"], ["spunta|Piena|bordo"] = ["CheckBoxCheckBackgroundStrokeChecked*", "CheckBoxCheckBackgroundStrokeIndeterminate*"], ["spunta|Piena|icona"] = ["CheckBoxCheckGlyphForegroundChecked*", "CheckBoxCheckGlyphForegroundIndeterminate*"], ["spunta|Vuota|fondo"] = ["CheckBoxCheckBackgroundFillUnchecked*"], ["spunta|Vuota|bordo"] = ["CheckBoxCheckBackgroundStrokeUnchecked*"],
        ["cursore|Nome|scritta"] = ["SliderHeaderForeground"], ["cursore|Linea vuota|fondo"] = ["SliderTrackFill*"], ["cursore|Linea piena|fondo"] = ["SliderTrackValueFill*"], ["cursore|Pallino|fondo"] = ["SliderOuterThumbBackground"], ["cursore|Cerchietto dentro|fondo"] = ["SliderThumbBackground*"],
        ["avanzamento|Parte vuota|fondo"] = ["ProgressBarBackground"], ["avanzamento|Parte piena|fondo"] = ["ProgressBarForeground"],
        ["messaggio|Informazione|fondo"] = ["InfoBarInformationalSeverityBackgroundBrush"], ["messaggio|Fatto|fondo"] = ["InfoBarSuccessSeverityBackgroundBrush"], ["messaggio|Attenzione|fondo"] = ["InfoBarWarningSeverityBackgroundBrush"], ["messaggio|Errore|fondo"] = ["InfoBarErrorSeverityBackgroundBrush"],
        ["messaggio|Informazione|pallino"] = ["InfoBarInformationalSeverityIconBackground"], ["messaggio|Fatto|pallino"] = ["InfoBarSuccessSeverityIconBackground"], ["messaggio|Attenzione|pallino"] = ["InfoBarWarningSeverityIconBackground"], ["messaggio|Errore|pallino"] = ["InfoBarErrorSeverityIconBackground"], ["messaggio|Scritte|scritta"] = ["InfoBarTitleForeground", "InfoBarMessageForeground"],
        ["rotellina|Cerchio|bordo"] = ["ProgressRingForegroundThemeBrush"], ["scorrimento|Pezzo che scorre|fondo"] = ["ScrollBarThumbFill*", "ScrollBarPanningThumbBackground"], ["scorrimento|Fondo|fondo"] = ["ScrollBarTrackFill", "ScrollBarTrackFillPointerOver"], ["selezione|Selezione|fondo"] = ["TextControlSelectionHighlightColor"],
        ["finestra|Riquadro|fondo"] = ["StudioWindowBrush"], ["finestra|Riquadro|bordo"] = ["StudioWindowEdgeBrush"], ["finestra|Testata|fondo"] = ["StudioWindowHeadBrush"], ["finestra|Testata|bordo"] = ["StudioWindowLineBrush"],
    };
    /// <summary>Scelta una variante diversa da com'è nata l'app, questi sono i suoi colori di partenza.</summary>
    static readonly Dictionary<string, (string, string)[]> Partenze = new()
    {
        ["elenco-tendina|Come i menu dell'app"] = [("Riquadro|fondo", "#FF18181A"), ("Riquadro|bordo", "#FF45454C"), ("Voce scelta|fondo", "#0FFFFFFF"), ("Voce scelta|bordo", "#00FFFFFF"), ("Voce scelta|scritta", "#FFEDEDEB")], ["elenco-tendina|Accesa come nelle strisce"] = [("Riquadro|fondo", "#FF18181A"), ("Riquadro|bordo", "#FF45454C"), ("Voce scelta|fondo", "#FF3D2013"), ("Voce scelta|bordo", "#52FF6B1A"), ("Voce scelta|scritta", "#FFFF7A30"), ("Segno|fondo", "#00FFFFFF")], ["elenco-tendina|Quello di Windows"] = [("Riquadro|fondo", "#FF2C2C2C"), ("Riquadro|bordo", "#FF1F1F1F"), ("Voce scelta|fondo", "#0FFFFFFF"), ("Voce scelta|bordo", "#00FFFFFF"), ("Voce scelta|scritta", "#FFFFFFFF")],
        ["scorrimento|Sottile, del canale"] = [("Pezzo che scorre|fondo", "#FF66666E")], ["scorrimento|Scura, staccata dal bordo"] = [("Pezzo che scorre|fondo", "#FF303033")], ["selezione|Quella di Windows, blu"] = [("Selezione|fondo", "#FF3367D1")], ["selezione|Arancione"] = [("Selezione|fondo", "#FFFF6B1A")],
    };
    static readonly HashSet<string> Solo = ["spunta", "cursore", "avanzamento"]; // di questi arrivano solo i ritocchi alla variante di Windows

    static readonly string[] Posti = ["Sfondo", "Riquadri", "Rialzato", "Linee", "Bordi", "Testo", "Testo grigio", "Agisci", "Pericolo", "Controlla", "Fatto", "AI"];
    static readonly Dictionary<string, string> Sinonimi = new() { ["Spento"] = "Bordi", ["Canale"] = "Agisci", ["Arancione"] = "Agisci", ["Rosso"] = "Pericolo", ["Giallo"] = "Controlla", ["Verde"] = "Fatto", ["Viola"] = "AI" };
    static string[] Tavolozza(string v) => v switch { "Forma col colore del canale" => ["0F0F10", "18181A", "222225", "2C2C30", "66666E", "EDEDEB", "9B9B9F", "F2B705", "FF5C52", "FFD60A", "32D74B", "B57CFF"], "Più chiari e un po' caldi" => ["161617", "1D1D1F", "262628", "303033", "5C5B58", "EDECE8", "8E8D89", "FF7A1A", "F2412D", "FFC21A", "2FCB6B", "8B5CF6"], _ => ["0F0F10", "18181A", "222225", "2C2C30", "66666E", "EDEDEB", "AAAAAE", "FF6B1A", "FF5C52", "FFD60A", "32D74B", "B57CFF"] };
    static readonly string[][] Neutri = [["StudioBackgroundBrush", "StudioPaneBrush"], ["StudioCardBrush"], ["StudioCardRaisedBrush"], ["StudioStrokeBrush"], ["StudioStrokeStrongBrush"], ["StudioTextBrush"], ["StudioTextSecondaryBrush"]];

    /// <summary>Applica tutto da capo: prima rimette com'era, poi mette le scelte di adesso. Vero se i controlli già aperti vanno riletti.</summary>
    /// <param name="nate">I colori con cui è nata l'app, se non sono quelli di «Forma».</param>
    public static bool Metti(IReadOnlyList<Voluto> voluti, Action<string> detto)
    {
        var print = string.Join("\n", voluti.Where(v => !v.Nata || v.Tinte.Count > 0 || v.Diff.Values.Any(d => d != 0)).Select(v => $"{v.Id}|{v.Variante}|{string.Join(";", v.Tinte.Select(t => t.Key + t.Value))}|{string.Join(";", v.Diff.Where(d => d.Value != 0).Select(d => d.Key + d.Value))}")); if (print == _print) return false; _print = print;
        void Prova(string cosa, Action fai) { try { fai(); } catch (Exception e) { detto($"{cosa}: {e}"); } }
        Prova("rimetti", Rimetti); if (print.Length == 0) return true; var nuove = new Dictionary<string, string>(); var misure = new List<string>();
        foreach (var v in voluti) if (v.Id == "colori") Prova("colori", () => Basi(v));
        foreach (var v in voluti)
        {
            if (v.Id == "colori" || Solo.Contains(v.Id) && !(v.Variante.Contains("di Windows") || v.Id == "avanzamento" && v.Nata)) continue; var tinte = new Dictionary<string, string>(); if (!v.Nata && Partenze.TryGetValue(v.Id + "|" + v.Variante, out var p)) foreach (var (k, c) in p) tinte[k] = c; foreach (var (k, c) in v.Tinte) tinte[k] = c;
            if (v.Id == "tendina" && tinte.TryGetValue("|fondo", out var f) && !tinte.ContainsKey("|scritta")) tinte["|scritta"] = Su(f); if (v.Id == "domanda" && tinte.ContainsKey("Testo|scritta")) tinte.Remove("Titolo|scritta");
            foreach (var (k, c) in tinte) if (Chiavi.TryGetValue(v.Id + "|" + k, out var chiavi)) foreach (var n in chiavi) foreach (var nome in n.EndsWith('*') ? [n[..^1], n[..^1] + "PointerOver", n[..^1] + "Pressed"] : new[] { n }) if (!Cambia(nome, c) && !nome.StartsWith("Studio")) nuove[nome] = c;
            Prova(v.Id, () => Stili(v, tinte, misure));
        }
        if (nuove.Count + misure.Count > 0) Prova("dizionario", () =>
        {
            var colori = string.Concat(nuove.Select(x => $"<SolidColorBrush x:Key=\"{x.Key}\" Color=\"{x.Value}\" />")); _mio = (ResourceDictionary)XamlReader.Load($"<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"><ResourceDictionary.ThemeDictionaries><ResourceDictionary x:Key=\"Dark\">{colori}</ResourceDictionary><ResourceDictionary x:Key=\"Light\">{colori}</ResourceDictionary></ResourceDictionary.ThemeDictionaries>{string.Concat(misure)}</ResourceDictionary>"); Res.MergedDictionaries.Add(_mio);
        });
        return true;
    }
    /// <summary>È arrivato un altro dizionario: la prossima volta si rimette tutto, sopra a quello.</summary>
    public static void Scorda() => _print = "\0";
    static void Rimetti()
    {
        foreach (var (b, c) in _era) b.Color = c; _era.Clear(); foreach (var (g, c) in _eraSfumo) g.Color = c; _eraSfumo.Clear(); if (_mio is not null) Res.MergedDictionaries.Remove(_mio); _mio = null;
        foreach (var (k, s) in _eraStile) if (s is null) Res.Remove(k); else Res[k] = s; _eraStile.Clear();
    }

    // ───────── Colori ─────────

    /// <summary>I dizionari dove l'app tiene i suoi colori: il suo e quelli portati da SeguiForma (gli stessi nomi con «Fm» davanti).</summary>
    static IEnumerable<ResourceDictionary> Temi(string tema) { foreach (var d in new[] { Res }.Concat(Res.MergedDictionaries)) { object? t = null; try { d.ThemeDictionaries.TryGetValue(tema, out t); } catch { } if (t is ResourceDictionary r) yield return r; } }
    static void Tingi(SolidColorBrush b, Color c) { _era.TryAdd(b, b.Color); b.Color = c; }
    /// <summary>Se l'app ha già un suo colore con questo nome si cambia quello, così cambia anche dove è già sullo schermo.</summary>
    static bool Cambia(string nome, string hex)
    {
        bool si = false; foreach (var tema in new[] { "Dark", "Light" }) if (Res.ThemeDictionaries.TryGetValue(tema, out var t) && t is ResourceDictionary d && Suo(d, nome) is { } b) { Tingi(b, Di(hex)); si = true; }
        if (nome.StartsWith("Studio")) foreach (var d in Temi("Dark")) if (Suo(d, "Fm" + nome) is { } b) Tingi(b, Di(hex)); return si;
    }
    static readonly Dictionary<ResourceDictionary, HashSet<string>> _nomi = [];
    /// <summary>Il pennello che sta proprio in quel dizionario: cercandolo per nome può arrivare quello di Windows, che è in comune con altri pezzi.</summary>
    static SolidColorBrush? Suo(ResourceDictionary d, string nome)
    {
        if (!_nomi.TryGetValue(d, out var k)) { k = []; foreach (var x in d) if (x.Key is string s) k.Add(s); _nomi[d] = k; } try { return k.Contains(nome) && d.TryGetValue(nome, out var v) ? v as SolidColorBrush : null; } catch { return null; }
    }

    /// <summary>La tavolozza: i neutri per nome; i colori con un significato si riconoscono dalla tinta e si spostano con tutte le loro sfumature.</summary>
    static void Basi(Voluto v)
    {
        var nata = Tavolozza("Forma"); var ora = (string[])nata.Clone(); if (!v.Nata) ora = (string[])Tavolozza(v.Variante).Clone(); foreach (var (k, c) in v.Tinte) { var n = k.Split('|')[0]; int i = Array.IndexOf(Posti, Sinonimi.GetValueOrDefault(n, n)); if (i >= 0) ora[i] = c[^6..]; }
        for (int i = 0; i < 7; i++) if (ora[i] != nata[i]) foreach (var n in Neutri[i]) Cambia(n, "#FF" + ora[i]);
        var mosse = Enumerable.Range(7, 5).Where(i => ora[i] != nata[i]).Select(i => (Da: Tinta(Di(nata[i])), A: Tinta(Di(ora[i])), Hex: ora[i])).ToArray(); if (mosse.Length == 0) return;
        Color? Sposta(Color c)
        {
            var (h, s, l) = Tinta(c); if (s < .3 || l < .15) return null; foreach (var (da, a, _) in mosse) { double lontano = Math.Abs(h - da.H); lontano = Math.Min(lontano, 360 - lontano); if (lontano > (da.H is > 10 and < 30 ? 9 : da.H < 10 || da.H > 350 ? 8 : 20)) continue; return Da(a.H + (h - da.H) * (a.S < .1 ? 0 : 1), Math.Clamp(s * a.S / da.S, 0, 1), Math.Clamp(l * a.V / da.V, 0, 1), c.A); } return null;
        }
        foreach (var d in Temi("Dark")) foreach (var x in d) { if (x.Key is not string n || !(n.StartsWith("Studio") || n.StartsWith("FmStudio") || n.StartsWith("AccentText"))) continue; if (x.Value is SolidColorBrush b) { if (Sposta(b.Color) is { } c) Tingi(b, c); } else if (x.Value is GradientBrush g) foreach (var f in g.GradientStops) if (Sposta(f.Color) is { } c) { _eraSfumo.TryAdd(f, f.Color); f.Color = c; } }
        if (ora[7] == nata[7] || Application.Current.RequestedTheme != ApplicationTheme.Dark) return;
        // I controlli di Windows prendono l'arancione da pochi pennelli, sempre gli stessi: cambiati quelli cambiano tutti
        var vivo = Di(ora[7]); foreach (var (n, a) in new[] { ("AccentFillColorDefaultBrush", 255), ("AccentFillColorSecondaryBrush", 230), ("AccentFillColorTertiaryBrush", 204), ("AccentFillColorSelectedTextBackgroundBrush", 255), ("AccentTextFillColorPrimaryBrush", 255), ("AccentTextFillColorSecondaryBrush", 255), ("AccentTextFillColorTertiaryBrush", 204), ("SystemControlHighlightAccentBrush", 255), ("SystemControlForegroundAccentBrush", 255) }) try { if (Res.TryGetValue(n, out var x) && x is SolidColorBrush b) Tingi(b, Color.FromArgb((byte)a, vivo.R, vivo.G, vivo.B)); } catch { }
        if (Su("#FF" + ora[7]) == Chiaro) foreach (var n in new[] { "StudioOnAccentBrush", "StudioMainFillInkBrush", "TextOnAccentFillColorPrimaryBrush", "TextOnAccentFillColorSecondaryBrush" }) Cambia(n, Chiaro);
    }

    // ───────── Misure ─────────

    /// <summary>Uno stile nuovo sopra quello in uso, coi valori scelti: i pezzi che si aprono da ora in poi lo prendono da soli.</summary>
    static void Stili(Voluto v, Dictionary<string, string> tinte, List<string> altre)
    {
        double D(string k) => v.Diff.GetValueOrDefault(k); Brush? C(string k) => tinte.TryGetValue(k, out var c) ? new SolidColorBrush(Di(c)) : null; static string N(double x) => x.ToString("0.###", CultureInfo.InvariantCulture); static double Min0(double x) => Math.Max(0, x);
        void Stile(Type t, string nome, Action<Style, Style> fai)
        {
            object? era = null; foreach (var x in Res) if (x.Key is Type k && k == t) era = x.Value; Style? sotto = era as Style; if (sotto is null) try { if (Res.TryGetValue(t, out var y)) sotto = y as Style; } catch { } if (sotto is null && Res.TryGetValue(nome, out var z)) sotto = z as Style; if (sotto is null) return;
            var s = new Style(t) { BasedOn = sotto }; fai(s, sotto); if (s.Setters.Count == 0) return; _eraStile.TryAdd(t, era); Res[t] = s;
            if (t == typeof(ContentDialog)) foreach (var n in new[] { "DefaultContentDialogStyle", "StudioDialogStyle" }) { if (!Res.TryGetValue(n, out var q) || q is not Style suo || ReferenceEquals(suo, s)) continue; bool mio = false; foreach (var x in Res) if (x.Key is string k && k == n) mio = true; var altro = new Style(t) { BasedOn = suo }; fai(altro, suo); _eraStile.TryAdd(n, mio ? suo : null); Res[n] = altro; }
        }
        static void S(Style s, DependencyProperty p, object? x) { if (x is not null) s.Setters.Add(new Setter(p, x)); } static object? Era(Style s, DependencyProperty p) { for (var x = s; x is not null; x = x.BasedOn) foreach (var y in x.Setters) if (y is Setter z && z.Property == p) return z.Value; return null; }
        void Comuni(Style s, double angoli, double testo, string kAngoli = "angoli", string kTesto = "testo") { if (D(kAngoli) != 0) S(s, Control.CornerRadiusProperty, new CornerRadius(Min0((Era(s, Control.CornerRadiusProperty) is CornerRadius r ? r.TopLeft : angoli) + D(kAngoli)))); if (D(kTesto) != 0) S(s, Control.FontSizeProperty, Math.Max(6, (Era(s, Control.FontSizeProperty) is double t and > 0 ? t : testo) + D(kTesto))); }
        void Riquadro(Style s) { S(s, Control.BackgroundProperty, C("Riquadro|fondo")); S(s, Control.BorderBrushProperty, C("Riquadro|bordo")); }
        switch (v.Id)
        {
            case "menu":
                bool forma = v.Variante.StartsWith("Come le finestre"); Stile(typeof(MenuFlyoutPresenter), "DefaultMenuFlyoutPresenterStyle", (s, _) => { Comuni(s, forma ? 12 : 8, 14, "angoli", "-"); if (D("margine") != 0) { double m = Min0(2 + D("margine")); S(s, Control.PaddingProperty, forma ? new Thickness(m, m + 3, m, m + 3) : new Thickness(Min0(m - 2), m, Min0(m - 2), m)); } Riquadro(s); });
                foreach (var (t, n) in new[] { (typeof(MenuFlyoutItem), "DefaultMenuFlyoutItemStyle"), (typeof(MenuFlyoutSubItem), "DefaultMenuFlyoutSubItemStyle"), (typeof(ToggleMenuFlyoutItem), "DefaultToggleMenuFlyoutItemStyle") }) Stile(t, n, (s, _) => { Comuni(s, forma ? 8 : 4, 14, "Angoli delle voci|angoli"); if (D("Altezza delle voci|alto") is not 0 and var d) { S(s, Control.PaddingProperty, new Thickness(11, Min0(8 + d / 2), 11, Min0(9 + d / 2))); S(s, FrameworkElement.MinHeightProperty, Math.Max(16, 34 + d)); } });
                if (D("Altezza delle voci|alto") is not 0 and var e) altre.Add($"<Thickness x:Key=\"MenuFlyoutItemThemePaddingNarrow\">11,{N(Min0(4 + e / 2))},11,{N(Min0(5 + e / 2))}</Thickness>"); break;
            case "elenco-tendina":
                Stile(typeof(ComboBoxItem), "DefaultComboBoxItemStyle", (s, sotto) => { Comuni(s, 3, 14, "Angoli delle voci|angoli"); if (D("Altezza delle voci|alto") is not 0 and var d) S(s, Control.PaddingProperty, Era(sotto, Control.PaddingProperty) is Thickness p ? new Thickness(p.Left, Min0(p.Top + d / 2), p.Right, Min0(p.Bottom + d / 2)) : new Thickness(11, Min0(5 + d / 2), 11, Min0(7 + d / 2))); }); break;
            case "tendina":
                bool cornice = v.Variante.StartsWith("Cornice nera"); Stile(typeof(ComboBox), "DefaultComboBoxStyle", (s, _) => { Comuni(s, cornice ? 12 : 4, cornice ? 13 : 14); if (D("alto") != 0) S(s, FrameworkElement.MinHeightProperty, Math.Max(20, 40 + D("alto"))); if (D("lati") != 0) S(s, Control.PaddingProperty, cornice ? new Thickness(Min0(17 + D("lati")), 0, 0, 0) : new Thickness(Min0(12 + D("lati")), 5, 0, 7)); S(s, Control.BackgroundProperty, C("|fondo")); S(s, Control.ForegroundProperty, C("|scritta")); }); break;
            case "suggerimento":
                bool piccolo = v.Variante.StartsWith("Grigio"); Stile(typeof(ToolTip), "DefaultToolTipStyle", (s, _) => { Comuni(s, piccolo ? 7 : 4, 12); if (D("margine") is not 0 and var d) S(s, Control.PaddingProperty, new Thickness(Min0(9 + d), Min0((piccolo ? 5 : 6) + d / 2), Min0(9 + d), Min0((piccolo ? 6 : 8) + d / 2))); Riquadro(s); S(s, Control.ForegroundProperty, C("Testo|scritta")); }); break;
            case "domanda": Stile(typeof(ContentDialog), "DefaultContentDialogStyle", (s, _) => { Comuni(s, v.Variante.Contains("com'è") ? 8 : 16, 0, "angoli", "-"); S(s, Control.BackgroundProperty, C("Fascia|fondo")); S(s, Control.BorderBrushProperty, C("Riquadro|bordo")); S(s, Control.ForegroundProperty, C("Testo|scritta") ?? C("Titolo|scritta")); }); break;
            case "interruttore": Stile(typeof(ToggleSwitch), "DefaultToggleSwitchStyle", (s, _) => { var k = v.Diff.ContainsKey("Nome|testo") ? "Nome|testo" : "Parola|testo"; Comuni(s, 0, 14, "-", k); S(s, Control.ForegroundProperty, C("Parola|scritta")); }); break;
            case "spunta": Stile(typeof(CheckBox), "DefaultCheckBoxStyle", (s, _) => Comuni(s, 4, 14, "Angoli|angoli", "-")); break;
            case "messaggio": Stile(typeof(InfoBar), "DefaultInfoBarStyle", (s, _) => Comuni(s, 4, 0, "Angoli|angoli", "-")); break;
            case "rotellina": Stile(typeof(ProgressRing), "DefaultProgressRingStyle", (s, _) => S(s, Control.ForegroundProperty, C("Cerchio|bordo"))); break;
            case "cursore": foreach (var (k, da, n) in new[] { ("Linea|alto", 4.0, new[] { "SliderTrackThemeHeight" }), ("Pallino|lato", 18, ["SliderHorizontalThumbWidth", "SliderHorizontalThumbHeight"]), ("Cerchietto dentro|lato", 12, ["SliderInnerThumbWidth", "SliderInnerThumbHeight"]) }) if (D(k) != 0) altre.AddRange(n.Select(x => $"<x:Double x:Key=\"{x}\">{N(Math.Max(1, da + D(k)))}</x:Double>")); break;
            case "avanzamento": foreach (var (k, da, n) in new[] { ("Altezza|alto", 3.0, "ProgressBarMinHeight"), ("Linea vuota|alto", 1, "ProgressBarTrackHeight") }) if (D(k) != 0 && v.Variante.Contains("di Windows")) altre.Add($"<x:Double x:Key=\"{n}\">{N(Math.Max(1, da + D(k)))}</x:Double>"); if (D("Altezza|alto") != 0 && v.Variante.Contains("di Windows")) Stile(typeof(ProgressBar), "DefaultProgressBarStyle", (s, _) => S(s, FrameworkElement.MinHeightProperty, Math.Max(1, 3 + D("Altezza|alto")))); break;
        }
    }

    // ───────── Conti ─────────

    const string Chiaro = "#FFEDEDEB"; static string Su(string h) { var c = Di(h); return .299 * c.R + .587 * c.G + .114 * c.B > 110 ? "#FF151619" : Chiaro; }
    static Color Di(string h) { h = h.TrimStart('#'); if (h.Length == 6) h = "FF" + h; byte B(int i) => Convert.ToByte(h.Substring(i, 2), 16); return Color.FromArgb(B(0), B(2), B(4), B(6)); }
    static (double H, double S, double V) Tinta(Color c) { double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min; double h = d == 0 ? 0 : max == r ? 60 * ((g - b) / d % 6) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4); return (h < 0 ? h + 360 : h, max == 0 ? 0 : d / max, max); }
    static Color Da(double h, double s, double v, byte a) { h = (h % 360 + 360) % 360; double c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c; var (r, g, b) = h switch { < 60 => (c, x, 0.0), < 120 => (x, c, 0.0), < 180 => (0.0, c, x), < 240 => (0.0, x, c), < 300 => (x, 0.0, c), _ => (c, 0.0, x) }; byte T(double q) => (byte)Math.Round((q + m) * 255); return Color.FromArgb(a, T(r), T(g), T(b)); }
}
