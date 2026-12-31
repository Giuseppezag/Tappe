using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace VideoCreatorStudio;

/// <summary>Accesso da codice ai colori e ai caratteri di Forma, nel tema in uso.</summary>
public static class Forma
{
    public static Brush Brush(string key)
    {
        var res = Application.Current.Resources;
        string theme = Application.Current.RequestedTheme == ApplicationTheme.Light ? "Light" : "Dark";
        if (res.ThemeDictionaries.TryGetValue(theme, out var dict) && dict is ResourceDictionary rd &&
            rd.TryGetValue(key, out var value) && value is Brush themed)
            return themed;
        return res.TryGetValue(key, out var plain) && plain is Brush brush
            ? brush
            : new SolidColorBrush(Microsoft.UI.Colors.Gray);
    }

    public static Brush Text => Brush("StudioTextBrush");
    public static Brush Muted => Brush("StudioTextSecondaryBrush");
    public static Brush Surface => Brush("StudioCardBrush");
    public static Brush Raised => Brush("StudioCardRaisedBrush");
    public static Brush Line => Brush("StudioStrokeBrush");
    public static Brush LineStrong => Brush("StudioStrokeStrongBrush");
    /// <summary>Fondo di una scheda scelta: l'arancione, molto trasparente.</summary>
    public static Brush OrangeSoft { get { var c = (Orange as SolidColorBrush)!.Color; return new SolidColorBrush(Windows.UI.Color.FromArgb(0x2E, c.R, c.G, c.B)); } }
    public static Brush Orange => Brush("StudioAccentBrush");
    public static Brush Red => Brush("StudioRedBrush");
    public static Brush Yellow => Brush("StudioYellowBrush");
    public static Brush Green => Brush("StudioGreenBrush");
    public static Brush Violet => Brush("StudioPurpleBrush");
    public static Brush Transparent => new SolidColorBrush(Microsoft.UI.Colors.Transparent);

    public static FontFamily Mono => (FontFamily)Application.Current.Resources["FormaMono"];
    public static FontFamily Dot => (FontFamily)Application.Current.Resources["FormaDot"];
}
