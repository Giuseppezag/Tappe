using Microsoft.UI.Input; using Microsoft.UI.Windowing; using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Media; using Microsoft.UI.Xaml.Shapes; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
namespace TappeApp;

/// <summary>
/// Riduci, ingrandisci e chiudi: una striscia con tre tasti identici, 40 × 32 nella cornice alta 40, il segno sempre in un
/// riquadro 12 × 12 (scelta di Giuseppe, 31/12/2026). Prendono il posto di quelli di Windows in tutte le app.
/// </summary>
static class TastiFinestra
{
    /// <summary>La striscia. Senza finestra è solo da guardare (il campione nel catalogo).</summary>
    public static Strip Make(Window? window = null)
    {
        var strip = new Strip(); var win = window?.AppWindow; OverlappedPresenter? Now() => win?.Presenter as OverlappedPresenter;
        Button small = One("Riduci", "M1,6 L11,6"), big = One("Ingrandisci", ""), close = One("Chiudi", "M1.25,1.25 L10.75,10.75 M10.75,1.25 L1.25,10.75");
        void State() { bool full = Now()?.State == OverlappedPresenterState.Maximized; big.Content = Sign(full ? "M1.25,3.75 L8.25,3.75 L8.25,10.75 L1.25,10.75 Z M3.75,3.5 L3.75,1.25 L10.75,1.25 L10.75,8.25 L8.5,8.25" : "M1.25,1.25 L10.75,1.25 L10.75,10.75 L1.25,10.75 Z"); Name(big, full ? "Ripristina" : "Ingrandisci"); }
        close.PointerEntered += (_, _) => { close.Background = Forma.Brush("StudioDangerFillBrush"); close.Foreground = Forma.Brush("StudioDangerFillInkBrush"); Ink(close); };
        close.PointerExited += (_, _) => { close.Background = Forma.Transparent; close.Foreground = Forma.Brush("StudioPickTextBrush"); Ink(close); };
        if (window is not null)
        {
            small.Click += (_, _) => Now()?.Minimize(); close.Click += (_, _) => window.Close();
            big.Click += (_, _) => { if (Now() is not { } p) return; if (p.State == OverlappedPresenterState.Maximized) p.Restore(); else p.Maximize(); };
            win!.Changed += (_, _) => strip.DispatcherQueue.TryEnqueue(State);
        }
        State(); strip.Children.Add(small); strip.Children.Add(big); strip.Children.Add(close); return strip;
    }

    /// <summary>Dice a Windows dov'è «ingrandisci»: così fermandosi sopra compare il riquadro per affiancare le finestre.</summary>
    public static void Place(Window window, Strip strip, FrameworkElement root)
    {
        var b = (Button)strip.Children[1]; if (b.ActualWidth <= 0 || root.XamlRoot is null) return; double s = root.XamlRoot.RasterizationScale; var at = b.TransformToVisual(root).TransformPoint(new(0, 0));
        InputNonClientPointerSource.GetForWindowId(window.AppWindow.Id).SetRegionRects(NonClientRegionKind.Maximize, [new() { X = (int)Math.Round(at.X * s), Y = (int)Math.Round(at.Y * s), Width = (int)Math.Round(b.ActualWidth * s), Height = (int)Math.Round(b.ActualHeight * s) }]);
    }

    static Button One(string name, string path) { var b = new Button { Style = P.S("PickButtonStyle"), Width = 40, Padding = new(0), IsTabStop = false, Content = Sign(path) }; Name(b, name); return b; }
    static void Name(Button b, string name) { AutomationProperties.SetName(b, name); if ((ToolTipService.GetToolTip(b) as string) != name && name != "Ingrandisci" && name != "Ripristina") ToolTipService.SetToolTip(b, name); } // su «ingrandisci» parla già Windows
    static void Ink(Button b) { if (b.Content is Grid { Children: [Microsoft.UI.Xaml.Shapes.Path p] }) p.Stroke = b.Foreground; }
    static Grid Sign(string path)
    {
        var g = new PathGeometry();
        foreach (var piece in path.Split('M', StringSplitOptions.RemoveEmptyEntries))
        {
            bool closed = piece.Contains('Z'); var p = piece.Replace("Z", "").Split('L', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => { var c = x.Split(','); return new Windows.Foundation.Point(double.Parse(c[0], System.Globalization.CultureInfo.InvariantCulture), double.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture)); }).ToList();
            var f = new PathFigure { StartPoint = p[0], IsClosed = closed, IsFilled = false }; foreach (var x in p.Skip(1)) f.Segments.Add(new LineSegment { Point = x }); g.Figures.Add(f);
        }
        return new Grid { Width = 12, Height = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { new Microsoft.UI.Xaml.Shapes.Path { Data = g, Stroke = Forma.Brush("StudioPickTextBrush"), StrokeThickness = 1.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round } } };
    }
}
