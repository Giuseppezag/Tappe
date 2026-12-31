using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace VideoCreatorStudio.Controls;

/// <summary>
/// La Scelta (e gli Strumenti): contenitore nero, una striscia grigia con le voci, una linietta fra l'una e l'altra.
/// Quella accesa è arancione tenue con gli angoli smussati, e le liniette ai suoi lati spariscono.
/// </summary>
public sealed class Strip : StackPanel
{
    public static readonly DependencyProperty OnProperty = DependencyProperty.RegisterAttached("On", typeof(bool), typeof(Strip), new PropertyMetadata(false, (o, e) => { if (o is Button b) Look(b, (bool)e.NewValue); }));

    public Strip() { Orientation = Orientation.Horizontal; HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Center; Background = Forma.Brush("StudioPickBoxBrush"); BorderBrush = Forma.Brush("StudioPickEdgeBrush"); BorderThickness = new Thickness(1); CornerRadius = new CornerRadius(12); Padding = new Thickness(3); }

    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size size)
    {
        Dress(this); bool any = Children.Any(c => c.Visibility == Visibility.Visible); if (any != _any) { _any = any; Padding = new Thickness(any ? 3 : 0); BorderThickness = new Thickness(any ? 1 : 0); } // senza voci non resta una scatola vuota
        return base.MeasureOverride(size);
    }
    private bool _any = true;
    /// <summary>Angoli delle voci agli estremi. Solo in Forma: lo cambia «Modifica».</summary>
    public double Round = 9;

    /// <summary>Una riga di voci già fatte.</summary>
    public static Strip Of(IEnumerable<UIElement> items) { var s = new Strip(); foreach (var i in items) s.Children.Add(i); return s; }

    /// <summary>Una voce. Il numero, se c'è, sta accanto al nome.</summary>
    public static Button Item(string text, string glyph, int count, bool on, Action? go, bool small = false)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        if (glyph.Length > 0) row.Children.Add(new FontIcon { Glyph = glyph, FontSize = small ? 13 : 14 });
        if (text.Length > 0) row.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        if (count >= 0) row.Children.Add(new TextBlock { Text = count.ToString(), FontFamily = Forma.Mono, FontSize = 11, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center });
        var b = new Button { Style = (Style)Application.Current.Resources[small ? "SmallPickButtonStyle" : "PickButtonStyle"], Content = row };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(b, count >= 0 ? $"{text}, {count}" : text);
        Light(b, on); if (go is not null) b.Click += (_, _) => go(); return b;
    }

    /// <summary>Accende o spegne una voce.</summary>
    public static void Light(Button b, bool on)
    {
        b.SetValue(OnProperty, on); Look(b, on);
        for (var p = b.Parent as FrameworkElement; p is not null; p = p.Parent as FrameworkElement) if (p is Strip or StripGrid) { Dress((Panel)p); break; }
    }
    private static void Look(Button b, bool on)
    {
        b.Background = on ? Forma.Brush("StudioPickOnBrush") : Forma.Transparent;
        b.BorderBrush = on ? Forma.Brush("StudioPickOnEdgeBrush") : Forma.Transparent;
        b.Foreground = Forma.Brush(on ? "StudioPickOnTextBrush" : "StudioPickTextBrush");
    }

    // ───────── Tasti vicini ─────────

    private static readonly string[] Grey = ["StudioButtonStyle", "BarButtonStyle", "SmallBarButtonStyle", "QuietButtonStyle", "DeleteButtonStyle", "FixButtonStyle"];
    private static bool Joins(object x) => x is Button b && !Close(b) && Grey.Any(k => Is(b, k));
    /// <summary>La X resta sempre un tasto a sé: chiudere non è uno degli strumenti accanto.</summary>
    private static bool Close(Button b) => b.Content is FontIcon { Glyph: "\uE711" } || b.Content is Panel { Children: [FontIcon { Glyph: "\uE711" }] };
    private static bool Is(Button b, string key) => b.Style == (Style)Application.Current.Resources[key];

    /// <summary>I tasti grigi affiancati diventano una striscia sola, con le liniette. I colorati restano nella loro cornice.</summary>
    public static void Join(StackPanel row)
    {
        for (int i = 0; i < row.Children.Count; i++)
        {
            int n = 0; while (i + n < row.Children.Count && Joins(row.Children[i + n])) n++; if (n < 2) continue;
            var run = row.Children.Skip(i).Take(n).Cast<Button>().ToList(); foreach (var b in run) row.Children.Remove(b);
            bool small = run.All(b => b.Height <= 36 || double.IsNaN(b.Height) && (b.MinHeight <= 36 || Is(b, "StudioButtonStyle") && b.Padding.Left <= 12)); var s = new Strip(); foreach (var b in run) { Voice(b, small); s.Children.Add(b); } row.Children.Insert(i, s);
        }
    }
    /// <summary>Unisce tutte le file di tasti di una pagina, anche nelle parti ancora chiuse.</summary>
    public static void JoinAll(object? root)
    {
        switch (root)
        {
            case Strip or StripGrid or Button: break;
            case StackPanel { Orientation: Orientation.Horizontal } r: Join(r); foreach (var c in r.Children.ToList()) JoinAll(c); break;
            case Panel p: foreach (var c in p.Children.ToList()) JoinAll(c); break;
            case Border b: JoinAll(b.Child); break;
            case Viewbox v: JoinAll(v.Child); break;
            case ItemsControl: break;
            case UserControl u: JoinAll(u.Content); break;
            case ContentControl c: JoinAll(c.Content); break;
        }
    }
    /// <summary>Un tasto grigio diventa una voce: tiene icona, nome e quello che fa.</summary>
    private static void Voice(Button b, bool small)
    {
        var res = Application.Current.Resources; bool red = Is(b, "DeleteButtonStyle"), fix = Is(b, "FixButtonStyle"), on = (bool)b.GetValue(OnProperty);
        foreach (var p in new[] { HeightProperty, WidthProperty, MinHeightProperty, MinWidthProperty, MarginProperty, Control.PaddingProperty, Control.FontSizeProperty, Control.BackgroundProperty, Control.BorderBrushProperty, Control.CornerRadiusProperty }) b.ClearValue(p);
        b.Style = (Style)res[small ? "SmallPickButtonStyle" : "PickButtonStyle"]; Look(b, on); if (red) b.Foreground = Forma.Brush("StudioDeleteTextBrush"); else if (fix) b.Foreground = Forma.Brush("StudioFixTextBrush");
    }

    // Servono al file dell'aspetto: Strip.On="True" (il play acceso)
    public static bool GetOn(DependencyObject o) => (bool)o.GetValue(OnProperty);
    public static void SetOn(DependencyObject o, bool on) => o.SetValue(OnProperty, on);

    /// <summary>Una voce che sta da sola (la griglia delle posizioni): grigia, o arancione tenue se scelta.</summary>
    public static void Tint(Button b, bool on)
    {
        b.Background = Forma.Brush(on ? "StudioPickOnBrush" : "StudioKeyBrush"); b.Foreground = Forma.Brush(on ? "StudioPickOnTextBrush" : "StudioKeyTextBrush");
        b.BorderThickness = new Thickness(on ? 1 : 0); b.BorderBrush = Forma.Brush(on ? "StudioPickOnEdgeBrush" : "StudioPickEdgeBrush"); if (on) b.SetValue(OnProperty, true);
    }

    /// <summary>I passi del video: la scheda aperta prende il colore del suo stato (giallo in corso, verde fatto), neutra se è da fare.</summary>
    public static void Stage(Button b, bool open, bool working, bool done)
    {
        Light(b, open); if (!open) return; string face = done ? "Done" : working ? "Stop" : "";
        b.Background = Forma.Brush(face.Length > 0 ? $"Studio{face}FaceBrush" : "StudioWindowLineBrush"); b.BorderBrush = Forma.Brush(face.Length > 0 ? $"Studio{face}EdgeBrush" : "StudioWindowEdgeBrush"); b.Foreground = face.Length > 0 ? Forma.Brush($"Studio{face}InkBrush") : Forma.Text;
    }

    /// <summary>Accende la voce con questo Tag e spegne le altre.</summary>
    public static void Pick(Panel box, string? tag) { foreach (var b in box.Children.OfType<Button>()) Light(b, (b.Tag as string) == tag); }

    /// <summary>Angoli tondi ai due capi della striscia e liniette solo fra voci spente.</summary>
    internal static void Dress(Panel box)
    {
        var list = new List<Button>(); Collect(box, list); double r = (box as Strip)?.Round ?? 9;
        for (int i = 0; i < list.Count; i++)
        {
            var b = list[i]; bool first = i == 0, last = i == list.Count - 1;
            var corner = new CornerRadius(first ? r : 0, last ? r : 0, last ? r : 0, first ? r : 0); if (!b.CornerRadius.Equals(corner)) b.CornerRadius = corner;
            bool line = !first && !(bool)b.GetValue(OnProperty) && !(bool)list[i - 1].GetValue(OnProperty);
            var t = new Thickness(line ? 1 : 0, 0, 0, 0); if (!b.BorderThickness.Equals(t)) b.BorderThickness = t;
        }
    }
    private static void Collect(Panel p, List<Button> list) { foreach (var c in p.Children) if (c.Visibility == Visibility.Visible) { if (c is Button b) list.Add(b); else if (c is Panel q) Collect(q, list); } }
}

/// <summary>La stessa cosa a colonne, quando le voci devono riempire tutta la larghezza.</summary>
public sealed class StripGrid : Grid
{
    public StripGrid() { Background = Forma.Brush("StudioPickBoxBrush"); BorderBrush = Forma.Brush("StudioPickEdgeBrush"); BorderThickness = new Thickness(1); CornerRadius = new CornerRadius(12); Padding = new Thickness(3); }
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size size) { Strip.Dress(this); return base.MeasureOverride(size); }

    /// <summary>Voci larghe uguali.</summary>
    public static StripGrid Of(IEnumerable<Button> items) { var g = new StripGrid(); int i = 0; foreach (var b in items) { g.ColumnDefinitions.Add(new()); b.HorizontalAlignment = HorizontalAlignment.Stretch; SetColumn(b, i++); g.Children.Add(b); } return g; }
}

/// <summary>Tante voci in poco spazio: vanno a capo dentro lo stesso contenitore nero.</summary>
public static class StripWrap
{
    public static FrameworkElement Of(IEnumerable<Button> items)
    {
        var w = new WrapPanel { Spacing = 2, RunSpacing = 2 }; foreach (var b in items) { b.CornerRadius = new CornerRadius(9); w.Children.Add(b); }
        return new Border { Background = Forma.Brush("StudioPickBoxBrush"), BorderBrush = Forma.Brush("StudioPickEdgeBrush"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left, Child = w };
    }
}
