using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace VideoCreatorStudio.Controls;

/// <summary>Caselle, elenchi e finestrelle con l'aspetto dell'app, uguali in tutte le schede che le usano.</summary>
public static class BoxLook
{
    /// <summary>Fondo e bordo sottile, niente riga sotto. Da chiamare prima di costruire la pagina.</summary>
    public static void Apply(ResourceDictionary to)
    {
        foreach (var (key, brush) in new[]
        {
            ("TextControlBackground", "StudioCardBrush"), ("TextControlBackgroundPointerOver", "StudioCardBrush"), ("TextControlBackgroundFocused", "StudioCardBrush"),
            ("TextControlBorderBrush", "StudioStrokeBrush"), ("TextControlBorderBrushPointerOver", "StudioWindowLineBrush"), ("TextControlBorderBrushFocused", "StudioStrokeStrongBrush"),
            ("ComboBoxBackground", "StudioCardBrush"), ("ComboBoxBackgroundPointerOver", "StudioWindowHeadBrush"), ("ComboBoxBorderBrush", "StudioWindowLineBrush"), ("ComboBoxBorderBrushPointerOver", "StudioWindowLineBrush"),
            ("CalendarDatePickerBackground", "StudioCardBrush"), ("CalendarDatePickerBackgroundPointerOver", "StudioWindowHeadBrush"), ("CalendarDatePickerBorderBrush", "StudioWindowLineBrush"), ("CalendarDatePickerBorderBrushPointerOver", "StudioWindowLineBrush"),
        }) to[key] = Forma.Brush(brush);
        to["TextControlBorderThemeThicknessFocused"] = new Thickness(1);
    }

    /// <summary>Una finestrella che si apre da un tasto.</summary>
    public static Flyout Sheet(UIElement content, double width, FlyoutPlacementMode at = FlyoutPlacementMode.BottomEdgeAlignedRight, double padding = 10)
    {
        var skin = new Style(typeof(FlyoutPresenter));
        foreach (var (property, value) in new (DependencyProperty, object)[]
        {
            (Control.PaddingProperty, new Thickness(padding)), (Control.CornerRadiusProperty, new CornerRadius(12)), (Control.BackgroundProperty, Forma.Surface),
            (Control.BorderBrushProperty, Forma.Brush("StudioWindowLineBrush")), (FrameworkElement.MaxWidthProperty, width + 2 * padding + 20),
        }) skin.Setters.Add(new Setter(property, value));
        return new Flyout { FlyoutPresenterStyle = skin, Placement = at, Content = new ScrollViewer { Width = width, MaxHeight = 420, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content } };
    }

    /// <summary>Capisce «18», «18:30», «18.30» e «1830»; null se non è un'ora.</summary>
    public static TimeSpan? ReadTime(string text)
    {
        string digits = new(text.Where(char.IsDigit).ToArray()); int split = text.IndexOfAny([':', '.', ',']);
        string h = split > 0 ? text[..split] : digits.Length > 2 ? digits[..^2] : digits, m = split > 0 ? text[(split + 1)..] : digits.Length > 2 ? digits[^2..] : "0";
        return int.TryParse(h, out int hour) && int.TryParse(m, out int minute) && hour is >= 0 and < 24 && minute is >= 0 and < 60 ? new TimeSpan(hour, minute, 0) : null;
    }
}
