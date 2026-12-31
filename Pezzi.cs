using Microsoft.UI.Text; using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Media; using Microsoft.UI.Xaml.Media.Imaging; using Microsoft.UI.Xaml.Shapes; using VideoCreatorStudio;
using FontWeight = Windows.UI.Text.FontWeight;
namespace TappeApp;

/// <summary>Mattoncini per scrivere i campioni in poche righe.</summary>
static class P
{
    public static Style S(string key) => (Style)Application.Current.Resources[key];
    public static Brush B(string key) => Forma.Brush(key);
    public static Brush C(string hex, double a = 1) { uint c = Convert.ToUInt32(hex.TrimStart('#'), 16); return new SolidColorBrush(Windows.UI.Color.FromArgb((byte)(a * 255), (byte)(c >> 16), (byte)(c >> 8), (byte)c)); }
    public static Thickness T(double a) => new(a);
    public static Thickness T(double x, double y) => new(x, y, x, y);
    public static FontWeight W(int w) => new() { Weight = (ushort)w };

    public static StackPanel Row(double gap, params UIElement[] x) { var s = new StackPanel { Orientation = Orientation.Horizontal, Spacing = gap, HorizontalAlignment = HorizontalAlignment.Left }; foreach (var e in x) { if (e is FrameworkElement f && f.VerticalAlignment == VerticalAlignment.Stretch) f.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(e); } return s; }
    public static StackPanel Col(double gap, params UIElement[] x) { var s = new StackPanel { Spacing = gap }; foreach (var e in x) s.Children.Add(e); return s; }
    /// <summary>Una riga con qualcosa a sinistra (che si allarga) e qualcosa a destra.</summary>
    public static Grid Sides(UIElement left, UIElement right, double gap = 16)
    {
        var g = new Grid { ColumnSpacing = gap }; g.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        foreach (var e in new[] { left, right }) if (e is FrameworkElement f) f.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(left); Grid.SetColumn((FrameworkElement)right, 1); g.Children.Add(right); return g;
    }
    public static TextBlock Tx(string t, double size = 14, Brush? c = null, int w = 400, FontFamily? f = null, double sp = 0, bool wrap = false)
    {
        var x = new TextBlock { Text = t, FontSize = size, Foreground = c ?? Forma.Text, FontWeight = W(w), CharacterSpacing = (int)sp, VerticalAlignment = VerticalAlignment.Center };
        if (f is not null) x.FontFamily = f; if (wrap) x.TextWrapping = TextWrapping.Wrap; return x;
    }
    public static TextBlock Mu(string t, double size = 12) => Tx(t, size, Forma.Muted, wrap: true);
    public static TextBlock Mono(string t, double size = 12, Brush? c = null, double sp = 0, int w = 400) => Tx(t, size, c ?? Forma.Muted, w, Forma.Mono, sp);
    public static TextBlock St(string t, string style) { var x = new TextBlock { Text = t, Style = S(style) }; return style == "SectionLabelStyle" ? Stile.Scritta(x, "etichetta") : x; }
    /// <summary>Il titolo di una pagina.</summary>
    public static TextBlock Titolo(string t) => Stile.Scritta(Tx(t, 22, w: 500), "titolo");
    public static FontIcon Ic(string g, double size = 16, Brush? c = null) { var i = new FontIcon { Glyph = g, FontSize = size, VerticalAlignment = VerticalAlignment.Center }; if (c is not null) i.Foreground = c; return i; }
    public static Ellipse Dot(double d, Brush c) => new() { Width = d, Height = d, Fill = c, VerticalAlignment = VerticalAlignment.Center };
    public static Border Box(UIElement? child, Brush? bg, double r, Thickness pad, Brush? line = null, double lw = 1) => new() { Child = child, Background = bg, CornerRadius = new(r), Padding = pad, BorderBrush = line, BorderThickness = T(line is null ? 0 : lw) };
    public static FrameworkElement Img(string name, double d) => new Image { Source = new BitmapImage(new Uri($"ms-appx:///Assets/{name}.png")), Width = d, Height = d, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
    public static T At<T>(this T e, Action<T> set) { set(e); return e; }

    /// <summary>Tasto con uno stile dell'app.</summary>
    public static Button K(object content, string style, bool on = true) => Stile.Tasto(new() { Content = content, Style = S(style), IsEnabled = on, VerticalAlignment = VerticalAlignment.Center }, style);
    /// <summary>Tasto disegnato a mano dall'app, sul tasto di Windows.</summary>
    public static Button Win(object content) => new() { Content = content, Style = S("DefaultButtonStyle"), VerticalAlignment = VerticalAlignment.Center };
    /// <summary>Tasto delle app fatte con pagine web: misure e colori presi dal loro foglio di stile.</summary>
    public static Button Web(object content, Brush bg, Brush fg, Brush? line, double r, double h, double px, double size = 14, int w = 500) => new()
    {
        Style = S("FlatButtonStyle"), Content = content, Background = bg, Foreground = fg, BorderBrush = line, BorderThickness = T(line is null ? 0 : 1), CornerRadius = new(r), Height = h, MinHeight = 0, MinWidth = 0,
        Padding = T(px, 0), FontSize = size, FontWeight = W(w), VerticalAlignment = VerticalAlignment.Center,
    };
    /// <summary>I passi/schede si accendono davvero cliccandoli.</summary>
    public static StackPanel Choose(int n, int first, double gap, Func<int, bool, Button> make)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = gap }; int on = first;
        void Draw() { row.Children.Clear(); for (int i = 0; i < n; i++) { int k = i; var b = make(i, i == on); b.Click += (_, _) => { on = k; Draw(); }; row.Children.Add(b); } }
        Draw(); return row;
    }
    /// <summary>Interruttore delle pagine web.</summary>
    public static Grid WebSwitch(double w, double h, double knob, bool on, Brush bg, Brush line, Brush dim, Brush gold, Brush ink)
    {
        var g = new Grid { Width = w, Height = h, VerticalAlignment = VerticalAlignment.Center }; var track = new Border { CornerRadius = new(h / 2), BorderThickness = T(1) }; var k = new Ellipse { Width = knob, Height = knob, VerticalAlignment = VerticalAlignment.Center, Margin = T(4, 0) };
        g.Children.Add(track); g.Children.Add(k); void Draw() { track.Background = on ? gold : bg; track.BorderBrush = on ? gold : line; k.Fill = on ? ink : dim; k.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left; }
        g.Tapped += (_, _) => { on = !on; Draw(); }; Draw(); return g;
    }
}

