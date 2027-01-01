using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Controls.Primitives; using Microsoft.UI.Xaml.Input; using Microsoft.UI.Xaml.Media; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;

/// <summary>Un mese dove scegliere un giorno. Fatto coi pezzi di Forma, così è in italiano e parte da lunedì.</summary>
sealed class Mese : StackPanel
{
    readonly Action<DateOnly> _scelto; DateOnly _giorno, _vista; DateOnly _minimo; // i giorni prima non si possono scegliere
    public Mese(Action<DateOnly> scelto) { Spacing = 8; _scelto = scelto; }
    public void Apri(DateOnly giorno, DateOnly? minimo = null) { _minimo = minimo ?? DateOnly.MinValue; _giorno = giorno; _vista = new(giorno.Year, giorno.Month, 1); Disegna(); }
    void Disegna()
    {
        Children.Clear(); void Vai(int n) { _vista = _vista.AddMonths(n); Disegna(); }
        Children.Add(Sides(Tx(Dati.Maiuscola($"{Dati.Mesi[_vista.Month - 1]} {_vista.Year}"), 14, w: 600), Mattoni.Uniti([Mattoni.Voce("", "\uE76B", "Mese prima", () => Vai(-1)), Mattoni.Voce("", "\uE76C", "Mese dopo", () => Vai(1))])));
        var g = new Grid(); for (int i = 0; i < 7; i++) { g.ColumnDefinitions.Add(new() { Width = new(36) }); g.RowDefinitions.Add(new() { Height = i == 0 ? new(24) : GridLength.Auto }); var t = Mono("LMMGVSD"[i].ToString(), 11).At(x => x.HorizontalAlignment = HorizontalAlignment.Center); Grid.SetColumn(t, i); g.Children.Add(t); }
        var primo = Dati.Lunedi(_vista);
        int quanti = _vista.AddMonths(1).AddDays(-1).DayNumber - primo.DayNumber < 35 ? 35 : 42; for (int i = 0; i < quanti; i++)
        {
            var d = primo.AddDays(i); bool on = d == _giorno, oggi = d == Dati.Oggi, no = d < _minimo; var b = new Button { Style = S("FlatButtonStyle"), Content = Mono(d.Day.ToString(), 13, on ? B("StudioPickOnTextBrush") : oggi ? Forma.Orange : d.Month == _vista.Month ? Forma.Text : B("StudioGrayBrush")), Width = 34, Height = 32, Margin = new(0, 0, 0, 2), MinWidth = 0, MinHeight = 0, Padding = T(0), CornerRadius = new(9), Background = on ? B("StudioPickOnBrush") : Forma.Transparent, BorderBrush = B("StudioPickOnEdgeBrush"), BorderThickness = T(on ? 1 : 0), Opacity = no ? .35 : 1, IsHitTestVisible = !no, IsTabStop = !no };
            AutomationProperties.SetName(b, Dati.Lunga(d)); b.Click += (_, _) => _scelto(d); Grid.SetColumn(b, i % 7); Grid.SetRow(b, i / 7 + 1); g.Children.Add(b);
        }
        Children.Add(g);
    }
}

/// <summary>Un giorno: si clicca e si apre il mese.</summary>
sealed class CampoGiorno : StackPanel
{
    readonly TextBlock _testo = Tx(""); readonly Button _b; DateOnly _giorno;
    public event Action? Scelto;
    public DateOnly Giorno { get => _giorno; set { _giorno = value; _testo.Text = Dati.Lunga(value); AutomationProperties.SetName(_b, $"{_nome}, {_testo.Text}"); } }
    readonly string _nome;
    public CampoGiorno(string nome, DateOnly giorno)
    {
        _nome = nome; Spacing = 6; _b = new Button { Style = S("FlatButtonStyle"), Content = Sides(_testo, Ic("\uE787", 14, Forma.Muted)), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Height = 34, MinHeight = 0, Padding = T(11, 0), CornerRadius = new(4), Background = Forma.Surface, BorderBrush = Forma.Line, BorderThickness = T(1) };
        Flyout apri = null!; var mese = new Mese(d => { Giorno = d; apri.Hide(); Scelto?.Invoke(); }); apri = BoxLook.Sheet(mese, 7 * 36, FlyoutPlacementMode.BottomEdgeAlignedLeft); Children.Add(Tx(nome, 13)); Children.Add(_b); Giorno = giorno; _b.Click += (_, _) => { mese.Apri(_giorno); apri.ShowAt(_b); };
    }
}

public sealed partial class MainWindow
{
    Grid? _velo; Action? _zitto; // _zitto toglie «cosa manca» appena si cambia qualcosa
    void Chiudi() { if (_velo is null) return; _root.Children.Remove(_velo); _velo = null; }

    /// <summary>La finestra di Forma: esci a sinistra, azione a destra. Esc annulla, Invio conferma.</summary>
    /// <param name="fatto">Fa la cosa. Restituisce cosa manca, o null se è andata.</param>
    void Finestra(string titolo, FrameworkElement[] campi, bool nuovo, Func<string?> fatto, Action? elimina, string? avviso = null)
    {
        Chiudi(); var errore = Tx("", 13, B("StudioDangerInkBrush"), wrap: true); errore.Visibility = Visibility.Collapsed;
        _zitto = () => errore.Visibility = Visibility.Collapsed; void Dico(string t) { errore.Text = t; errore.Visibility = Visibility.Visible; }
        void Vai() { if (fatto() is { } manca) Dico(manca); }
        var sinistra = Row(8, Mattoni.Tasto("Annulla", "UndoButtonStyle", Chiudi));
        if (elimina is not null)
        {
            bool sicuro = false; var del = K("Elimina", "DeleteButtonStyle"); sinistra.Children.Add(del);
            del.Click += (_, _) => { if (sicuro) { Chiudi(); elimina(); return; } sicuro = true; del.Content = "Elimina davvero"; del.Style = S("DangerButtonStyle"); Stile.Tasto(del, "DangerButtonStyle"); if (avviso is not null) Dico(avviso); };
        }
        var corpo = Col(20, [Tx(titolo, 24, w: 600), .. campi, errore, Sides(sinistra, Mattoni.Tasto(nuovo ? "Aggiungi" : "Fatto", nuovo ? "StudioAccentButtonStyle" : "DoneButtonStyle", Vai)).At(g => g.Margin = new(0, 8, 0, 0))]);
        var box = Box(new ScrollViewer { Content = corpo, HorizontalScrollMode = ScrollMode.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, B("StudioWindowBrush"), 16, T(32), B("StudioWindowLineBrush")); Stile.Riquadro(box, "domanda"); box.Width = 760; box.MaxHeight = Math.Max(300, _root.ActualHeight - 48); box.HorizontalAlignment = HorizontalAlignment.Center; box.VerticalAlignment = VerticalAlignment.Center;
        _velo = new Grid { Background = B("StudioOverlayBrush"), TabFocusNavigation = KeyboardNavigationMode.Cycle, Children = { box } }; Grid.SetRowSpan(_velo, 2); _root.Children.Add(_velo);
        _velo.KeyDown += (_, e) => { if (e.Key == Windows.System.VirtualKey.Escape) { e.Handled = true; Chiudi(); } else if (e.Key == Windows.System.VirtualKey.Enter && e.OriginalSource is TextBox) { e.Handled = true; Vai(); } };
        if (campi.OfType<StackPanel>().SelectMany(s => s.Children).OfType<TextBox>().FirstOrDefault() is not { } primo) { var esci = (Button)sinistra.Children[0]; esci.Loaded += (_, _) => esci.Focus(FocusState.Programmatic); return; } // così Esc funziona anche senza un campo
        primo.TextChanged += (_, _) => errore.Visibility = Visibility.Collapsed; primo.Loaded += (_, _) => { primo.Focus(FocusState.Programmatic); primo.Select(primo.Text.Length, 0); };
    }
    static (StackPanel Campo, TextBox Testo) CampoNome(string etichetta, string valore) { var t = new TextBox { Text = valore, MaxLength = 1000, TextWrapping = TextWrapping.Wrap }; BoxLook.Apply(t.Resources); Stile.Campo(t, "campo-testo"); t.Height = double.NaN; t.MinHeight = 168; t.FontSize = 20; t.Padding = T(18, 14); /* spazio vero per scrivere (Giuseppe, 1/1/2027) */ AutomationProperties.SetName(t, etichetta); return (Col(6, Tx(etichetta, 13), t), t); }

    /// <summary>La matita cambia solo il testo (Giuseppe, 1/1/2027): le date stanno nel calendario, eliminare nel cestino.</summary>
    void FinestraTesto(string titolo, string etichetta, string testo, Action<string> salva)
    {
        var (campo, nome) = CampoNome(etichetta, testo); Finestra(titolo, [campo], false, () => { if (nome.Text.Trim() is not { Length: > 0 } t) return "Scrivi qualcosa."; Chiudi(); if (t != testo) salva(t); return null; }, null);
    }
    void Testo(Obiettivo o) => FinestraTesto("Modifica obiettivo", "Cosa vuoi ottenere", o.Nome, t => Dati.Metti(o with { Nome = t }));
    void Testo(Step s) => FinestraTesto("Modifica step", "Cosa devi fare", s.Nome, t => Dati.Metti(s with { Nome = t }));

    void NuovoObiettivo()
    {
        var (campo, nome) = CampoNome("Cosa vuoi ottenere", ""); var fine = new CampoGiorno("Da finire entro", Dati.Oggi.AddMonths(2));
        Finestra("Nuovo obiettivo", [campo, fine], true, () =>
        {
            if (nome.Text.Trim() is not { Length: > 0 } t) return "Scrivi cosa vuoi ottenere."; Chiudi(); _vista = Vista.Obiettivi; Apri(Dati.Metti(new Obiettivo(0, t, fine.Giorno))); return null;
        }, null);
    }

    void FinestraStep(Step? s) => FinestraStep(s, s?.Obiettivo ?? Aperto?.Id ?? 0);
    /// <summary>Uno step nuovo, oppure quando farne uno che c'è già: date, ripetizioni, obiettivo e avviso.</summary>
    /// <param name="di">L'obiettivo già scelto, 0 = nessuno.</param>
    void FinestraStep(Step? s, int di)
    {
        var (campo, nome) = CampoNome("Cosa devi fare", ""); var oggi = Dati.Oggi; var tutti = Dati.Ora.Obiettivi;
        var combo = Stile.Campo(new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch }, "tendina"); if (!double.IsNaN(combo.Height)) { combo.MinHeight = combo.Height; combo.Height = double.NaN; } combo.Padding = new(14, 6, 0, 6); combo.ItemTemplate = (DataTemplate)Microsoft.UI.Xaml.Markup.XamlReader.Load("<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><TextBlock Text=\"{Binding}\" TextWrapping=\"Wrap\" /></DataTemplate>"); combo.Items.Add("Senza obiettivo"); foreach (var o in tutti) combo.Items.Add(o.Nome); combo.SelectedIndex = Array.FindIndex(tutti, o => o.Id == di) + 1; AutomationProperties.SetName(combo, "Obiettivo");
        // un nuovo step comincia il giorno dopo l'ultimo dell'obiettivo, se è ancora da venire
        var ultimo = Dati.Di(di).Select(x => x.Al).DefaultIfEmpty(oggi).Max(); var da = s is { Datato: true } ? s.Dal : ultimo > oggi ? ultimo.AddDays(1) : oggi.AddDays(1);
        var dal = new CampoGiorno("Dal", da); var al = new CampoGiorno("Al", s is { Datato: true } ? s.Al : da.AddDays(2)); int durata = al.Giorno.DayNumber - dal.Giorno.DayNumber;
        dal.Scelto += () => al.Giorno = dal.Giorno.AddDays(durata); al.Scelto += () => { if (al.Giorno < dal.Giorno) dal.Giorno = al.Giorno; durata = al.Giorno.DayNumber - dal.Giorno.DayNumber; };
        var avviso = Mattoni.Interruttore("Avvisami la mattina in cui inizia", s is { Datato: true } ? s.Avviso : true, _ => { });

        // Quando: le quattro forme stanno una sull'altra, se ne vede una
        int modo = s is null || s.Datato ? 1 : s.Senza ? 0 : s.Giorni == 127 ? 3 : 2, giorni = s is { Giorni: > 0 and < 127 } ? s.Giorni : 0;
        var sette = new Grid { ColumnSpacing = 8 }; for (int i = 0; i < 7; i++)
        {
            int bit = 1 << i; var b = new Button { Style = S("FlatButtonStyle"), Content = new TextBlock { Text = "LMMGVSD"[i].ToString() }, Height = 40, HorizontalAlignment = HorizontalAlignment.Stretch, MinWidth = 0, MinHeight = 0, Padding = T(0), CornerRadius = new(9), BorderThickness = T(1) };
            void Tinge() { bool on = (giorni & bit) != 0; b.Background = on ? B("StudioPickOnBrush") : Forma.Surface; b.BorderBrush = on ? B("StudioPickOnEdgeBrush") : Forma.Line; b.Foreground = on ? B("StudioPickOnTextBrush") : Forma.Text; AutomationProperties.SetName(b, Dati.Giorni[(bit == 64 ? 0 : System.Numerics.BitOperations.Log2((uint)bit) + 1)] + (on ? ", scelto" : "")); }
            Tinge(); b.Click += (_, _) => { giorni ^= bit; Tinge(); _zitto?.Invoke(); }; sette.ColumnDefinitions.Add(new()); Grid.SetColumn(b, i); sette.Children.Add(b);
        }
        FrameworkElement[] forme = [Mu("Resta fra i promemoria finché non lo segni fatto.", 13), Col(16, Mattoni.Colonne([-1, -1], 12, dal, al), avviso), Col(6, Tx("In questi giorni", 13), sette), Mu("Ricompare ogni mattina da fare. Se un giorno lo salti non va in ritardo.", 13)];
        foreach (var f in forme) f.VerticalAlignment = VerticalAlignment.Top; var spazio = new Grid { MinHeight = 106 }; foreach (var f in forme) spazio.Children.Add(f); var voci = new Button[4];
        void Modo(int m) { modo = m; if (_velo is not null) _zitto?.Invoke(); for (int i = 0; i < 4; i++) { forme[i].Visibility = i == m ? Visibility.Visible : Visibility.Collapsed; Strip.Light(voci[i], i == m); } }
        for (int i = 0; i < 4; i++) { int m = i; voci[i] = Strip.Item(new[] { "Senza data", "Con date", "Alcuni giorni", "Ogni giorno" }[i], "", -1, false, () => Modo(m)); voci[i].Padding = T(10, 0); }
        var quando = Stile.Striscia(Strip.Of(voci), "scelta"); foreach (var v in voci) v.Padding = T(10, 0); Modo(modo);

        Finestra(s is null ? "Nuovo step" : "Quando", [s is null ? campo : Tx(s.Nome, 16, Forma.Muted, wrap: true), Col(6, Tx("Obiettivo", 13), combo), Col(6, Tx("Quando", 13), quando), spazio], s is null, () =>
        {
            if ((s?.Nome ?? nome.Text.Trim()) is not { Length: > 0 } t) return "Scrivi cosa devi fare."; if (modo == 2 && giorni == 0) return "Scegli almeno un giorno."; Chiudi();
            bool prima = s is not null && (s.Datato ? 1 : s.Senza ? 0 : 2) == (modo == 3 ? 2 : modo); var nato = prima && modo != 1 ? s!.Dal : oggi; // cambiando forma si riparte da oggi
            Dati.Metti(new Step(s?.Id ?? 0, combo.SelectedIndex <= 0 ? 0 : tutti[combo.SelectedIndex - 1].Id, t, modo == 1 ? dal.Giorno : nato, modo == 1 ? al.Giorno : nato, modo < 2 && s is { Giorni: 0, Fatto: true }, modo == 1 && avviso.IsOn, modo < 2 ? s?.FattoIl : null, modo == 0, modo == 3 ? 127 : modo == 2 ? giorni : 0, modo >= 2 ? s?.Volte : null)); return null;
        }, s is null ? null : () => Dati.Togli(s));
    }

    async Task Dico(string titolo, string testo) { try { await new Ask { XamlRoot = _root.XamlRoot, Title = titolo, Content = new TextBlock { Text = testo, TextWrapping = TextWrapping.Wrap }, CloseButtonText = "Chiudi" }.ShowAsync(); } catch (Exception e) { App.Log("Domanda: " + e.Message); } }
}
