using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VideoCreatorStudio.Controls;

/// <summary>
/// Le finestre di domanda dell'app: a sinistra il tasto che esce, a destra quello che fa. Rosso se elimina, con la
/// spunta verde se chiude tenendo quello che hai fatto, arancione negli altri casi.
/// </summary>
public sealed class Ask : ContentDialog
{
    public Ask() => Style = Res("StudioDialogStyle");
    private static Style Res(string key) => (Style)Application.Current.Resources[key];

    public new Windows.Foundation.IAsyncOperation<ContentDialogResult> ShowAsync()
    {
        bool acts = !string.IsNullOrEmpty(PrimaryButtonText) || !string.IsNullOrEmpty(SecondaryButtonText);
        PrimaryButtonStyle = Res(Is(PrimaryButtonText, "Elimin", "Cancell", "Togli", "Scolleg", "Butta", "Chiudi senza") ? "DangerButtonStyle" : Is(PrimaryButtonText, "Fatto", "Tieni") ? "DoneButtonStyle" : "StudioAccentButtonStyle");
        SecondaryButtonStyle = Res("StudioButtonStyle");
        CloseButtonStyle = Res(CloseButtonText is "Fatto" ? "DoneButtonStyle" : CloseButtonText is "Annulla" ? "UndoButtonStyle" : acts || CloseButtonText is "Chiudi" ? "CancelButtonStyle" : "StudioButtonStyle");
        return base.ShowAsync();
    }
    private static bool Is(string? text, params string[] starts) => text is { Length: > 0 } && starts.Any(s => text.StartsWith(s, StringComparison.CurrentCultureIgnoreCase));
}
