using Microsoft.UI.Input; using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Input; using Microsoft.UI.Xaml.Media; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;

/// <summary>Una riga che si trascina su e giù nel suo elenco (Giuseppe, 2/1/2027). Le altre le fanno posto; l'ordine nuovo si salva quando si lascia.</summary>
sealed class RigaMobile : Grid
{
    readonly int _id; readonly Panel _elenco; readonly Func<ScrollViewer?> _pagina; readonly Action<int[]> _ordina;
    readonly TranslateTransform _spinta = new(); RigaMobile[] _righe = []; double[] _cime = []; int _da, _a; double _y0, _schermo; bool _giu, _mosso; DispatcherTimer? _bordo;

    public RigaMobile(int id, Panel elenco, Func<ScrollViewer?> pagina, Action<int[]> ordina) { _id = id; _elenco = elenco; _pagina = pagina; _ordina = ordina; Background = Forma.Transparent; RenderTransform = _spinta; PointerEntered += SuEntered; PointerPressed += SuPressed; PointerMoved += SuMoved; PointerReleased += SuReleased; PointerCaptureLost += SuCaptureLost; }
    /// <summary>I sei puntini che dicono «questa si trascina».</summary>
    public static FrameworkElement Presa()
    {
        var p = new Grid { Width = 16, Height = 20, VerticalAlignment = VerticalAlignment.Center, Background = Forma.Transparent, Children = { Row(4, Colonna(), Colonna()).At(r => { r.HorizontalAlignment = HorizontalAlignment.Center; r.VerticalAlignment = VerticalAlignment.Center; }) } }; ToolTipService.SetToolTip(p, "Trascina per cambiare l'ordine"); return p;
        static StackPanel Colonna() => Col(4, Dot(3, Forma.LineStrong), Dot(3, Forma.LineStrong), Dot(3, Forma.LineStrong));
    }

    double Y() => _elenco.TransformToVisual(null).TransformPoint(new(0, 0)).Y; // dove sta l'elenco sullo schermo: cambia se la pagina scorre
    void SuEntered(object da, PointerRoutedEventArgs e) => ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeNorthSouth);
    void SuPressed(object da, PointerRoutedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return; _righe = [.. _elenco.Children.OfType<RigaMobile>()]; if (_righe.Length < 2) return;
        _schermo = e.GetCurrentPoint(null).Position.Y; _y0 = _schermo - Y(); _cime = [.. _righe.Select(r => r.ActualOffset.Y)]; _da = _a = Array.IndexOf(_righe, this); _mosso = false; _giu = CapturePointer(e.Pointer); e.Handled = true;
    }
    void SuMoved(object da, PointerRoutedEventArgs e)
    {
        if (!_giu) return; _schermo = e.GetCurrentPoint(null).Position.Y; e.Handled = true; if (!_mosso && Math.Abs(_schermo - Y() - _y0) < 4) return;
        if (!_mosso) { _mosso = true; Canvas.SetZIndex(this, 1); Background = Forma.Raised; CornerRadius = new(9); _bordo = new() { Interval = TimeSpan.FromMilliseconds(30) }; _bordo.Tick += (_, _) => Scorri(); _bordo.Start(); } Segui();
    }
    void Segui()
    {
        double dy = Math.Clamp(_schermo - Y() - _y0, _cime[0] - _cime[_da], _cime[^1] + _righe[^1].ActualHeight - _cime[_da] - ActualHeight); _spinta.Y = dy; double su = _cime[_da] + dy, giu = su + ActualHeight; _a = _da; // una riga si scansa quando questa ne copre metà
        for (int i = 0; i < _righe.Length; i++) { double meta = _cime[i] + _righe[i].ActualHeight / 2; if (i > _da && giu > meta) _a++; else if (i < _da && su < meta) _a--; }
        for (int i = 0; i < _righe.Length; i++) if (i != _da) _righe[i]._spinta.Y = i > _da && i <= _a ? -ActualHeight : i < _da && i >= _a ? ActualHeight : 0;
    }
    /// <summary>Vicino al bordo della pagina la pagina scorre da sola.</summary>
    void Scorri()
    {
        if (_pagina() is not { } p) return; double cima = p.TransformToVisual(null).TransformPoint(new(0, 0)).Y, fondo = cima + p.ActualHeight, n = _schermo < cima + 50 ? -14 : _schermo > fondo - 50 ? 14 : 0;
        if (n != 0) { p.ChangeView(null, Math.Clamp(p.VerticalOffset + n, 0, p.ScrollableHeight), null, true); Segui(); }
    }
    void SuReleased(object da, PointerRoutedEventArgs e) { if (!_giu) return; _giu = false; ReleasePointerCapture(e.Pointer); e.Handled = true; Fine(true); }
    void SuCaptureLost(object da, PointerRoutedEventArgs e) { if (_giu) { _giu = false; Fine(false); } }
    void Fine(bool tieni)
    {
        _bordo?.Stop(); _bordo = null; if (!_mosso) return; _mosso = false;
        if (tieni && _a != _da) { var ordine = _righe.Select(r => r._id).ToList(); ordine.RemoveAt(_da); ordine.Insert(_a, _id); _ordina([.. ordine]); return; } // la pagina si ridisegna già nell'ordine nuovo
        foreach (var r in _righe) r._spinta.Y = 0; CornerRadius = new(0); Background = Forma.Transparent; Canvas.SetZIndex(this, 0);
    }
}
