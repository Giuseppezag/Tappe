using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace VideoCreatorStudio.Controls;

/// <summary>
/// Il numero di un cursore: un clic e si scrive il valore, trascinandolo a destra o a sinistra si regola di fino.
/// Non deve sapere cosa misura: prende la stessa scritta che si vede («+1,78 EV», «5600 K», «2:30 min») e cerca il valore che la dà.
/// </summary>
public sealed partial class NumberCell : Grid
{
    private const double PixelsPerStep = 4;
    private readonly TextBlock _text; private readonly Slider _slider; private readonly Func<double, string> _say; private readonly Border _hover;
    private TextBox? _box; private bool _down, _moved; private double _x, _raw; private readonly Level.Pull _pull;
    public double Step { get; }

    public NumberCell(TextBlock text, Slider slider, Func<double, string> say)
    {
        _text = text; _slider = slider; _say = say; Step = StepOf(slider, say); _pull = new Level.Pull(slider, Step); Background = Forma.Transparent;
        _hover = new Border { Background = Forma.Brush("StudioHoverBrush"), Opacity = 0, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 4, 0, 4), IsHitTestVisible = false };
        Children.Add(_hover); Children.Add(text);
        ToolTipService.SetToolTip(this, "Clicca per scrivere il valore. Trascina a destra o a sinistra per regolarlo di fino");
        try { ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast); } catch { }
        PointerEntered += (_, _) => { if (_slider.IsEnabled && _box is null && !Level.GetMoving(_slider)) _hover.Opacity = 0.1; };
        PointerExited += (_, _) => { if (!_down) _hover.Opacity = 0; };
        PointerPressed += (_, e) => { if (!_slider.IsEnabled || _box is not null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return; _down = CapturePointer(e.Pointer); _moved = false; _x = e.GetCurrentPoint(this).Position.X; _raw = _slider.Value; e.Handled = true; };
        PointerMoved += (_, e) =>
        {
            if (!_down) return; double dx = e.GetCurrentPoint(this).Position.X - _x; if (!_moved && Math.Abs(dx) < 3) return; if (!_moved) { _moved = true; _pull.Begin(); }
            _pull.To(_raw + Math.Truncate(dx / PixelsPerStep) * Step); e.Handled = true;
        };
        PointerReleased += (_, e) => { if (!_down) return; _down = false; _pull.End(); _hover.Opacity = 0; ReleasePointerCapture(e.Pointer); if (!_moved) Write(); e.Handled = true; };
        PointerCaptureLost += (_, _) => { _down = false; _pull.End(); _hover.Opacity = 0; }; Unloaded += (_, _) => { _down = false; _pull.End(); };
        DoubleTapped += (_, e) => e.Handled = true;
    }

    private void Set(double v) => _slider.Value = Math.Clamp(v, _slider.Minimum, _slider.Maximum);

    private void Write()
    {
        var box = _box = new TextBox
        {
            Text = Digits(_text.Text), FontFamily = Forma.Mono, FontSize = 12, TextAlignment = TextAlignment.Right, MinWidth = 0, MinHeight = 0, Height = 26, Padding = new Thickness(5, 4, 5, 2),
            VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(6), Width = Math.Max(56, ActualWidth),
        };
        _text.Opacity = 0; _hover.Opacity = 0; Children.Add(box); bool done = false;
        void Close(bool keep)
        {
            if (done) return; done = true; _box = null; _text.Opacity = 1; Children.Remove(box);
            if (keep && box.Text.Trim() != Digits(_text.Text) && Find(_slider, _say, box.Text) is { } v) Set(v);
        }
        box.Loaded += (_, _) => { box.Focus(FocusState.Programmatic); box.SelectAll(); };
        box.LostFocus += (_, _) => Close(true);
        box.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is VirtualKey.Enter or VirtualKey.Escape) { Close(e.Key == VirtualKey.Enter); _slider.Focus(FocusState.Pointer); e.Handled = true; }
            else if (e.Key is VirtualKey.Up or VirtualKey.Down) { if (Find(_slider, _say, box.Text) is { } v) Set(v); Set(_slider.Value + (e.Key == VirtualKey.Up ? Step : -Step)); box.Text = Digits(_say(_slider.Value)); box.SelectAll(); e.Handled = true; }
        };
    }

    // ───────── Dal numero scritto al valore ─────────

    /// <summary>La parte che si scrive: «+1,78» di «+1,78 EV», «2:30» di «2:30 min».</summary>
    private static string Digits(string said) => said == "normale" ? "0" : Written().Match(said.Replace('−', '-')) is { Success: true } m ? m.Value.Replace(" ", "") : "";

    internal static double? Number(string said)
    {
        string t = Digits(said); if (t.Length == 0) return null;
        if (t.Split(':') is { Length: 2 } two && double.TryParse(two[0], NumberStyles.Any, CultureInfo.InvariantCulture, out double min) && double.TryParse(two[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double sec)) return min + sec / 60;
        return double.TryParse(t.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double n) ? n : null;
    }

    /// <summary>Si può scrivere solo dove la scritta è un numero che cambia col cursore (non «rilassata», «media»…).</summary>
    internal static bool Works(Slider s, Func<double, string> say) => Number(say(s.Maximum)) is { } b && Number(say(s.Minimum + (s.Maximum - s.Minimum) * 0.4)) is { } a && Math.Abs(a - b) > 1e-9;

    /// <summary>Quanto muovere il cursore perché la scritta cambi di una unità: 1%, 0,01 EV, 0,1 dB…</summary>
    private static double StepOf(Slider s, Func<double, string> say)
    {
        double span = s.Maximum - s.Minimum; var seen = new HashSet<double>(); for (int i = 0; i <= 3000; i++) if (Number(say(s.Minimum + span * i / 3000)) is { } n) seen.Add(n);
        return seen.Count > 1 ? span / (seen.Count - 1) : span / 100;
    }

    internal static double? Find(Slider s, Func<double, string> say, string typed)
    {
        if (Number(typed) is not { } want) return null;
        double low = s.Minimum, high = s.Maximum; const int n = 4000; double Of(int i) => low + (high - low) * i / n;
        var all = new double?[n + 1]; for (int i = 0; i <= n; i++) all[i] = Number(say(Of(i)));
        double least = all.Min() ?? 0, most = all.Max() ?? 0;
        // «24» dove si contano solo valori sotto zero vuol dire −24
        if ((want < least || want > most) && -want >= least && -want <= most) want = -want;
        double gap = all.Where(a => a is not null).Min(a => Math.Abs(a!.Value - want));
        int first = Array.FindIndex(all, a => a is not null && Math.Abs(a.Value - want) <= gap + 1e-9), last = first; while (last < n && all[last + 1] is { } next && Math.Abs(next - want) <= gap + 1e-9) last++;
        // Il punto di mezzo di quelli che danno quella scritta; agli estremi, l'estremo
        if (first == 0 && last < n) return low; if (last == n && first > 0) return high;
        // Fra i valori che danno quella scritta, il più tondo: 0 è proprio 0, 36% è 0,36
        double middle = Of(first) + (Of(last) - Of(first)) / 2; string same = say(middle);
        for (int d = 0; d <= 5; d++) if (Math.Round(middle, d) is var round && round >= low && round <= high && say(round) == same) return round;
        return middle;
    }

    [GeneratedRegex(@"[+-]?\s?\d+(?:[.,:]\d+)?")] private static partial Regex Written();
}
