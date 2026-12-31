using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace VideoCreatorStudio.Controls;

/// <summary>Da dove parte l'arancione di un cursore (Origin) e qual è il suo valore di partenza (Rest), quello a cui la tacca è grigia.</summary>
public static class Level
{
    public static readonly DependencyProperty OriginProperty = DependencyProperty.RegisterAttached("Origin", typeof(double), typeof(Level), new PropertyMetadata(double.NaN));
    public static double GetOrigin(DependencyObject o) => (double)o.GetValue(OriginProperty);
    public static void SetOrigin(DependencyObject o, double v) => o.SetValue(OriginProperty, v);
    public static readonly DependencyProperty RestProperty = DependencyProperty.RegisterAttached("Rest", typeof(double), typeof(Level), new PropertyMetadata(double.NaN));
    public static double GetRest(DependencyObject o) => (double)o.GetValue(RestProperty);
    public static void SetRest(DependencyObject o, double v) => o.SetValue(RestProperty, v);

    /// <summary>Le tacche col colore che danno (la temperatura della luce): dal valore al colore. Senza, grigie e arancioni.</summary>
    public static readonly DependencyProperty TintProperty = DependencyProperty.RegisterAttached("Tint", typeof(object), typeof(Level), new PropertyMetadata(null));
    public static Func<double, Windows.UI.Color>? GetTint(DependencyObject o) => o.GetValue(TintProperty) as Func<double, Windows.UI.Color>;
    public static void SetTint(DependencyObject o, Func<double, Windows.UI.Color> v) => o.SetValue(TintProperty, v);

    /// <summary>La barra di un video: una linea continua al posto delle tacche, resta solo la tacca che dice dove sei.</summary>
    public static readonly DependencyProperty LineProperty = DependencyProperty.RegisterAttached("Line", typeof(bool), typeof(Level), new PropertyMetadata(false));
    public static bool GetLine(DependencyObject o) => (bool)o.GetValue(LineProperty);
    public static void SetLine(DependencyObject o, bool v) => o.SetValue(LineProperty, v);

    /// <summary>Lo si sta trascinando: fra una tacca e l'altra compaiono gli intermezzi.</summary>
    public static readonly DependencyProperty MovingProperty = DependencyProperty.RegisterAttached("Moving", typeof(bool), typeof(Level), new PropertyMetadata(false));
    public static bool GetMoving(DependencyObject o) => (bool)o.GetValue(MovingProperty);
    public static void SetMoving(DependencyObject o, bool v) => o.SetValue(MovingProperty, v);

    /// <summary>Dove sta la tacca mentre si trascina: segue il mouse anche se il valore vero arriva un attimo dopo. NaN = fermo.</summary>
    public static readonly DependencyProperty AtProperty = DependencyProperty.RegisterAttached("At", typeof(double), typeof(Level), new PropertyMetadata(double.NaN));
    public static double GetAt(DependencyObject o) => (double)o.GetValue(AtProperty);
    public static void SetAt(DependencyObject o, double v) => o.SetValue(AtProperty, v);
    /// <summary>Il valore che si vede adesso.</summary>
    internal static double Seen(Slider s) => GetAt(s) is var a && !double.IsNaN(a) ? a : s.Value;

    /// <summary>Si comincia (true) o si finisce (false) di trascinare: chi salva su disco aspetta la fine.</summary>
    public static Action<bool>? Held { get; set; }
    /// <summary>Un cursore è in mano adesso.</summary>
    public static bool Grabbed { get; private set; }

    /// <summary>
    /// La presa di un cursore: la tacca sta sempre sotto il mouse. Con Maiusc si muove di fino. Un clic altrove porta lì la tacca,
    /// due la rimettono com'era.
    /// </summary>
    internal static void Grab(Border grip, Slider s, double step)
    {
        const double PixelsPerStep = 3; // con Maiusc
        var pull = new Pull(s, step); double last = 0; object? tip = null; s.StepFrequency = step;
        double Room() => Math.Max(1, grip.ActualWidth - 6); double Span() => s.Maximum - s.Minimum;
        void End() { if (!pull.Down) return; pull.End(); if (tip is not null) ToolTipService.SetToolTip(grip, tip); tip = null; }
        grip.PointerPressed += (_, e) =>
        {
            var p = e.GetCurrentPoint(grip); if (!s.IsEnabled || pull.Down || !p.Properties.IsLeftButtonPressed) return;
            s.Focus(FocusState.Pointer); if (!grip.CapturePointer(e.Pointer)) return;
            last = p.Position.X; pull.Begin(); tip = ToolTipService.GetToolTip(grip); if (tip is not null) ToolTipService.SetToolTip(grip, null);
            if (Math.Abs(last - 3 - (s.Value - s.Minimum) / Math.Max(1e-9, Span()) * Room()) > 12) pull.To(s.Minimum + (last - 3) / Room() * Span());
            e.Handled = true;
        };
        grip.PointerMoved += (_, e) =>
        {
            if (!pull.Down) return; double x = e.GetCurrentPoint(grip).Position.X, dx = x - last; if (dx == 0) return; last = x;
            double whole = Span() / Room(); bool fine = e.KeyModifiers.HasFlag(Windows.System.VirtualKeyModifiers.Shift);
            pull.To(pull.Raw + dx * (fine ? Math.Min(whole, step / PixelsPerStep) : whole)); e.Handled = true;
        };
        grip.PointerReleased += (_, e) => { End(); grip.ReleasePointerCapture(e.Pointer); }; grip.PointerCaptureLost += (_, _) => End(); grip.Unloaded += (_, _) => End();
        grip.DoubleTapped += (_, e) => { double r = GetRest(s); if (!double.IsNaN(r)) s.Value = r; else if (!double.IsNaN(GetOrigin(s)) || s.Minimum < 0 && s.Maximum > 0) s.Value = OriginOf(s); e.Handled = true; };
        if (ToolTipService.GetToolTip(s) is string own && !own.StartsWith("Doppio clic", StringComparison.Ordinal)) ToolTipService.SetToolTip(grip, own);
    }

    /// <summary>
    /// Un trascinamento. La tacca e il numero si muovono subito; il valore vero si passa a chi lo usa solo quando ha finito il
    /// lavoro di prima. Se quel lavoro è pesante aspetta che la mano si fermi: così il cursore non si blocca mai.
    /// </summary>
    internal sealed class Pull(Slider s, double step)
    {
        private const double Heavy = 24, Still = 90; // millisecondi
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private DispatcherTimer? _timer; private double _want, _given, _cost, _free, _moved; private bool _busy; // _given = l'ultimo passato a chi lo usa
        public bool Down { get; private set; }
        /// <summary>Dov'è la mano, anche oltre i bordi: tornando indietro la tacca riparte da sotto il mouse.</summary>
        public double Raw { get; private set; }

        // Il peso di prima resta: dal secondo trascinamento in poi un lavoro pesante non ferma nemmeno il primo passo
        public void Begin() { Down = true; Raw = _want = _given = s.Value; _free = 0; _busy = false; Grabbed = true; Held?.Invoke(true); }

        public void To(double raw)
        {
            if (!Down) return; Raw = raw; _moved = _clock.Elapsed.TotalMilliseconds;
            double v = Math.Clamp(raw, s.Minimum, s.Maximum); SetMoving(s, true); SetAt(s, v);
            _want = Math.Clamp(step > 0 ? s.Minimum + Math.Round((v - s.Minimum) / step) * step : v, s.Minimum, s.Maximum);
            if (_want != _given && Ready()) Apply(); if (_want == _given) return;
            if (_timer is null) { _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) }; _timer.Tick += (_, _) => { if (!Down || _want == _given) _timer.Stop(); else if (Ready()) Apply(); }; }
            _timer.Start();
        }

        private bool Ready() { double now = _clock.Elapsed.TotalMilliseconds; return !_busy && now >= _free && (_cost < Heavy || now - _moved >= Still); }

        private void Apply()
        {
            double from = _clock.Elapsed.TotalMilliseconds; _busy = true;
            s.Value = _given = _want;
            // Quando l'interfaccia è di nuovo libera si sa quanto è costato davvero, disegno compreso
            void Count() { double now = _clock.Elapsed.TotalMilliseconds, took = now - from; _cost = (_cost + took) / 2; _free = now + took; _busy = false; }
            if (!s.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, Count)) Count();
        }

        public void End()
        {
            if (!Down) return; Down = false; _timer?.Stop();
            try { if (_want != _given) s.Value = _given = _want; } finally { SetAt(s, double.NaN); SetMoving(s, false); Grabbed = false; Held?.Invoke(false); }
        }
    }

    /// <summary>Se il valore può salire o scendere si parte dallo zero, altrimenti dal minimo.</summary>
    internal static double OriginOf(Slider s) => GetOrigin(s) is var o && !double.IsNaN(o) ? o : s.Minimum < 0 && s.Maximum > 0 ? 0 : s.Minimum;
    internal static bool AtRest(Slider s) => Math.Abs(Seen(s) - (GetRest(s) is var r && !double.IsNaN(r) ? r : OriginOf(s))) <= Math.Max(1e-6, (s.Maximum - s.Minimum) * 0.0015);

    /// <summary>La riga completa: nome, tacche e valore nella stessa striscia. Il testo del valore lo aggiorna chi la usa.</summary>
    public static LevelRow Row(string name, TextBlock value, Slider slider, Func<double, string>? say = null, bool longNames = false) { var r = new LevelRow { Label = name, LongNames = longNames, Say = say }; r.Children.Add(slider); r.Children.Add(value); r.Dress(); return r; }

    /// <summary>La stessa, che si scrive da sola il valore.</summary>
    public static LevelRow Row(string name, Slider slider, Func<double, string> say, bool longNames = false)
    {
        var value = new TextBlock { Text = say(slider.Value) }; slider.ValueChanged += (_, e) => value.Text = say(e.NewValue); return Row(name, value, slider, say, longNames);
    }
}

/// <summary>Le tacche di un cursore: accese dall'origine al valore, con una tacca più alta che segue il mouse senza scatti.</summary>
public sealed class SegTrack : Canvas
{
    private readonly Rectangle _line = new() { Height = 4, RadiusX = 2, RadiusY = 2 }, _done = new() { Height = 4, RadiusX = 2, RadiusY = 2 };
    private const int Between = 2; // intermezzi fra due tacche
    private const double Side = 10, Pitch = 14, Wide = 6; // Side = metà della presa invisibile, così tacca e presa coincidono
    private Slider? _slider; private readonly List<Rectangle> _segs = [], _between = []; private readonly Rectangle _cursor = new() { Width = Wide, Height = 18, RadiusX = 2, RadiusY = 2 };

    public SegTrack()
    {
        IsHitTestVisible = false;
        Loaded += (_, _) => Attach(); SizeChanged += (_, _) => Lay();
    }

    private void Attach()
    {
        if (_slider is not null) { Paint(); return; }
        DependencyObject? p = this; while (p is not null and not Slider) p = VisualTreeHelper.GetParent(p);
        if (p is not Slider s) return; _slider = s;
        s.RegisterPropertyChangedCallback(RangeBase.ValueProperty, (_, _) => Paint()); s.RegisterPropertyChangedCallback(Level.AtProperty, (_, _) => Paint());
        foreach (var d in new[] { RangeBase.MinimumProperty, RangeBase.MaximumProperty, Level.OriginProperty, Level.RestProperty, Level.MovingProperty, Level.TintProperty, Level.LineProperty }) s.RegisterPropertyChangedCallback(d, (_, _) => Lay());
        Lay();
    }

    private void Lay()
    {
        if (_slider is null || ActualWidth <= 2 * Side) return;
        if (Level.GetLine(_slider))
        {
            if (!Children.Contains(_line)) { Children.Clear(); _segs.Clear(); _between.Clear(); foreach (var x in new[] { _line, _done, _cursor }) Children.Add(x); }
            _line.Width = ActualWidth - 2 * Side; _line.Fill = Forma.Brush("StudioSegBrush"); _done.Fill = Forma.Orange;
            foreach (var x in new[] { _line, _done }) { SetLeft(x, Side); SetTop(x, (ActualHeight - 4) / 2); }
            SetTop(_cursor, (ActualHeight - 18) / 2); Paint(); return;
        }
        // Un numero dispari: così c'è sempre una tacca a metà
        int n = Math.Max(5, (int)Math.Round((ActualWidth - 2 * Side) / Pitch) + 1); if (n % 2 == 0) n--;
        if (n != _segs.Count)
        {
            Children.Clear(); _segs.Clear(); _between.Clear();
            for (int i = 0; i < (n - 1) * Between; i++) { var r = new Rectangle { Width = 2, Height = 6, RadiusX = 1, RadiusY = 1 }; _between.Add(r); Children.Add(r); }
            for (int i = 0; i < n; i++) { var r = new Rectangle { Width = Wide, Height = 12, RadiusX = 2, RadiusY = 2 }; _segs.Add(r); Children.Add(r); }
            Children.Add(_cursor);
        }
        for (int i = 0; i < n; i++) { SetLeft(_segs[i], Center(i) - Wide / 2); SetTop(_segs[i], (ActualHeight - 12) / 2); }
        for (int i = 0; i < _between.Count; i++) { SetLeft(_between[i], Middle(i) - 1); SetTop(_between[i], (ActualHeight - 6) / 2); }
        SetTop(_cursor, (ActualHeight - 18) / 2);
        Paint();
    }
    private double Center(int i) => Side + i * (ActualWidth - 2 * Side) / (_segs.Count - 1);

    private double Middle(int i) { int a = i / Between; double from = Center(a) + Wide / 2, room = Center(a + 1) - Wide / 2 - from; return from + room * (i % Between + 1) / (Between + 1); }

    private void Paint()
    {
        if (_slider is { } bar && Level.GetLine(bar))
        {
            double at = Math.Clamp((bar.Value - bar.Minimum) / Math.Max(1e-9, bar.Maximum - bar.Minimum), 0, 1) * Math.Max(0, ActualWidth - 2 * Side);
            _done.Width = at; SetLeft(_cursor, Side + at - Wide / 2); _cursor.Fill = Forma.Orange; return;
        }
        if (_slider is not { } s || _segs.Count == 0) return;
        double span = Math.Max(1e-9, s.Maximum - s.Minimum), room = ActualWidth - 2 * Side;
        double At(double v) => Side + Math.Clamp((v - s.Minimum) / span, 0, 1) * room;
        double now = At(Level.Seen(s)), from = At(Level.OriginOf(s)); bool rest = Level.AtRest(s), middle = from > Side + 1 && from < Side + room - 1;
        var tint = Level.GetTint(s); Brush Own(double x) => new SolidColorBrush(tint!(s.Minimum + (x - Side) / room * span));
        Brush off = Forma.Brush("StudioSegBrush"), mid = Forma.Brush("StudioSegMidBrush");
        for (int i = 0; i < _segs.Count; i++)
        {
            double c = Center(i); bool on = c >= Math.Min(now, from) - 1 && c <= Math.Max(now, from) + 1 && Math.Abs(now - from) > 1;
            _segs[i].Fill = on ? Forma.Orange : middle && Math.Abs(c - from) < 4 ? mid : off;
            if (tint is not null) _segs[i].Fill = Own(c);
            _segs[i].Opacity = Math.Abs(c - now) < Wide + 1.5 ? 0 : tint is not null ? 0.5 : on ? 0.62 : 1; // sotto la tacca che si muove non ne resta un'altra a metà
        }
        bool moving = Level.GetMoving(s);
        for (int i = 0; i < _between.Count; i++)
        {
            double c = Middle(i); bool on = c >= Math.Min(now, from) && c <= Math.Max(now, from) && Math.Abs(now - from) > 1;
            _between[i].Fill = tint is not null ? Own(c) : on ? Forma.Orange : mid; _between[i].Opacity = !moving || Math.Abs(c - now) < Wide / 2 + 2 ? 0 : on ? 0.8 : 1;
        }
        SetLeft(_cursor, now - Wide / 2); _cursor.Fill = tint is not null ? Own(now) : rest ? Forma.Brush("StudioKeyTextBrush") : Forma.Orange;
    }
}

/// <summary>
/// Un cursore con nome e valore dentro la striscia nera. Il valore è grigio finché è quello di partenza, arancione se lo hai
/// cambiato. Se lo spazio è poco le tacche vanno sotto il nome. Si scrive anche nel file dell'aspetto, con dentro cursore e testo.
/// </summary>
public sealed class LevelRow : Grid
{
    public string Label { get; set; } = "";
    /// <summary>Nomi lunghi nello stesso gruppo: le tacche partono tutte dalla stessa altezza.</summary>
    public bool LongNames { get; set; }
    /// <summary>Sempre su due righe: le tacche sotto, larghe quanto la riga.</summary>
    public bool Tall { get; set; }
    /// <summary>Come si scrive un valore: serve per poterlo digitare. Senza, il numero si legge soltanto.</summary>
    public Func<double, string>? Say { get; set; }
    /// <summary>Nel file dell'aspetto: «x» percentuale (1 = 100%), «%» già in centesimi, «px» numero intero, «1» un decimale.</summary>
    public string Unit { get; set; } = "";
    private FrameworkElement? _cell; private readonly Border _grip = new() { Background = Forma.Transparent }; private double _step;
    private Slider? _slider; private TextBlock? _name, _value; private Border? _face; private bool? _under;
    private readonly RowDefinition _second = new() { Height = new GridLength(0) };

    public LevelRow()
    {
        Background = Forma.Brush("StudioPickBoxBrush"); BorderBrush = Forma.Brush("StudioPickEdgeBrush"); BorderThickness = new Thickness(1); CornerRadius = new CornerRadius(12); Padding = new Thickness(3);
        Loaded += (_, _) => Dress();
    }

    internal void Dress()
    {
        if (_slider is not null || Children.OfType<Slider>().FirstOrDefault() is not { } s || Children.OfType<TextBlock>().FirstOrDefault() is not { } v) return;
        _slider = s; _value = v; _face = new Border { Background = Forma.Brush("StudioPickStripBrush"), CornerRadius = new CornerRadius(9) };
        _name = new TextBlock { Text = Label, FontSize = 13, Foreground = Forma.Text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), IsHitTestVisible = false };
        ToolTipService.SetToolTip(_face, null);
        foreach (var w in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto }) ColumnDefinitions.Add(new ColumnDefinition { Width = w });
        RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) }); RowDefinitions.Add(_second);
        SetColumnSpan(_face, 3); SetRowSpan(_face, 2); Children.Insert(0, _face); Children.Insert(1, _name);
        v.FontFamily = Forma.Mono; v.FontSize = 12; v.Opacity = 1; v.MinWidth = 58; v.TextAlignment = TextAlignment.Right; v.HorizontalAlignment = HorizontalAlignment.Right; v.VerticalAlignment = VerticalAlignment.Center; v.Margin = new Thickness(0);
        Say ??= Unit switch { "x" => x => $"{x * 100:0}%", "%" => x => $"{x:0}%", "px" => x => $"{x:0}", "1" => x => $"{x:0.0}", _ => null };
        if (Unit.Length > 0 && v.Name.Length == 0 && Say is { } own) { v.Text = own(s.Value); s.ValueChanged += (_, e) => v.Text = own(e.NewValue); } // nel file dell'aspetto, senza un nome: si scrive da solo
        // Il posto del numero è quello della scritta più lunga che può uscire («6000 K · luce del giorno»): la riga nasce già alta quanto serve
        // e non cambia misura quando si tocca
        if (Say is { } all)
        {
            string now = v.Text; double most = v.MinWidth; v.MinWidth = 0;
            for (int i = 0; i <= 40; i++) { v.Text = all(s.Minimum + (s.Maximum - s.Minimum) * i / 40); v.Measure(new(double.PositiveInfinity, 40)); most = Math.Max(most, Math.Ceiling(v.DesiredSize.Width)); }
            v.Text = now; v.MinWidth = most;
        }
        _step = Math.Min(s.StepFrequency, (s.Maximum - s.Minimum) / 200); _cell = v; if (Say is { } say && NumberCell.Works(s, say)) { Children.Remove(v); var cell = new NumberCell(v, s, say); _step = cell.Step; _cell = cell; Children.Add(cell); }
        _cell.Margin = new Thickness(0, 0, 12, 0); SetColumn(_cell, 2); s.SmallChange = _step; s.LargeChange = _step * 10; Children.Add(_grip); Level.Grab(_grip, s, _step);
        s.Header = null; s.Margin = new Thickness(0); s.Height = double.NaN; s.Width = double.NaN; s.HorizontalAlignment = HorizontalAlignment.Stretch; s.VerticalAlignment = VerticalAlignment.Center; s.IsThumbToolTipEnabled = false;
        if (Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(s) is not { Length: > 0 }) Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(s, Label);
        s.ValueChanged += (_, _) => Ink(); s.RegisterPropertyChangedCallback(Level.RestProperty, (_, _) => Ink());
        s.RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => Visibility = s.Visibility); if (s.Visibility == Visibility.Collapsed) Visibility = Visibility.Collapsed;
        s.IsEnabledChanged += (_, _) => Ink();
        s.RegisterPropertyChangedCallback(Level.AtProperty, (_, _) => { if (Level.GetAt(s) is var at && !double.IsNaN(at) && Say is { } words) _value!.Text = words(_step > 0 ? Math.Clamp(s.Minimum + Math.Round((at - s.Minimum) / _step) * _step, s.Minimum, s.Maximum) : at); Ink(); });
        Place(Tall); Ink();
    }
    private void Ink() { if (_slider is null || _value is null) return; _value.Foreground = Level.AtRest(_slider) ? Forma.Muted : Forma.Orange; _name!.Opacity = _value.Opacity = _slider.IsEnabled ? 1 : 0.4; }

    private void Place(bool under)
    {
        if (_under == under || _slider is null) return; _under = under;
        _name!.MinWidth = under ? 0 : LongNames ? 136 : 80; _second.Height = new GridLength(under ? 24 : 0);
        SetRow(_slider, under ? 1 : 0); SetColumn(_slider, under ? 0 : 1); SetColumnSpan(_slider, under ? 3 : 1); SetRow(_grip, under ? 1 : 0); SetColumn(_grip, under ? 0 : 1); SetColumnSpan(_grip, under ? 3 : 1);
        SetColumnSpan(_name, under ? 2 : 1); _grip.Margin = _slider.Margin = under ? new Thickness(12, -6, 12, -2) : new Thickness(14, 0, 14, 0);
    }

    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size size)
    {
        Dress();
        if (_name is not null && _value is not null && !double.IsInfinity(size.Width))
        {
            _name.Measure(new(double.PositiveInfinity, 40)); _value.Measure(new(double.PositiveInfinity, 40));
            // Il numero più lungo visto finora tiene il posto: se no, trascinando, le tacche si allungherebbero e accorcerebbero
            if (_value.DesiredSize.Width > _value.MinWidth + 0.5) _value.MinWidth = Math.Ceiling(_value.DesiredSize.Width);
            Place(Tall || size.Width - 8 - 28 - Math.Max(_name.DesiredSize.Width, LongNames ? 148 : 92) - _value.DesiredSize.Width < 84);
        }
        return base.MeasureOverride(size);
    }
}
