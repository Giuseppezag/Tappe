using System.Diagnostics; using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Input; using Microsoft.UI.Xaml.Media; using Windows.System;
namespace TappeApp;
/// <summary>
/// Lo scorrimento di pagina ed elenco. Quello del motore grafico fa partire un'animazione di un secondo a ogni impulso: col mouse va a strappi,
/// col touchpad corre avanti e si ferma tardi. Qui il touchpad segue le dita punto per punto e la rotella si muove liscia e si ferma subito.
/// </summary>
sealed class Scorri
{
    const double Notch = 120, Step = 100; // uno scatto della rotella = 100 punti, come nei browser
    readonly ScrollViewer _view; double _at, _to, _speed; long _last; bool _on;
    public static ScrollViewer Liscio(ScrollViewer v) { _ = new Scorri(v); return v; }
    Scorri(ScrollViewer v)
    {
        _view = v; v.PointerWheelChanged += Wheel; // prima di quello del motore, che così non parte
        v.Unloaded += (_, _) => Stop();
    }

    void Wheel(object sender, PointerRoutedEventArgs e)
    {
        var p = e.GetCurrentPoint(_view).Properties; if (e.Handled || p.IsHorizontalMouseWheel || e.KeyModifiers.HasFlag(VirtualKeyModifiers.Shift) || e.KeyModifiers.HasFlag(VirtualKeyModifiers.Control) || p.MouseWheelDelta == 0) return;
        e.Handled = true; if (_view.ScrollableHeight <= 0) return; if (!_on) _at = _to = _view.VerticalOffset;
        bool fine = Math.Abs(p.MouseWheelDelta) < Notch; // touchpad: tanti impulsi piccoli
        double move = -p.MouseWheelDelta / Notch * Step; if (Math.Sign(move) != Math.Sign(_to - _at)) _to = _at; // se cambi verso, cambia subito
        _to = Math.Clamp(_to + move, 0, _view.ScrollableHeight); _speed = fine ? 18 : 55; Go();
    }

    void Go() { if (_on) return; _on = true; _last = Stopwatch.GetTimestamp(); CompositionTarget.Rendering += Frame; Frame(null, null!); }
    void Stop() { if (!_on) return; _on = false; CompositionTarget.Rendering -= Frame; }

    void Frame(object? sender, object e)
    {
        if (sender is not null && Math.Abs(_view.VerticalOffset - _at) > 2) { Stop(); return; } // l'ha spostata qualcun altro: la barra, un cambio di pagina
        long now = Stopwatch.GetTimestamp(); double ms = Math.Clamp((now - _last) * 1000.0 / Stopwatch.Frequency, 8, 100); _last = now; _to = Math.Min(_to, _view.ScrollableHeight);
        double next = _at + (_to - _at) * (1 - Math.Exp(-ms / _speed)); bool end = Math.Abs(_to - next) < .5; _at = end ? _to : next;
        _view.ChangeView(null, _at, null, true); _at = _view.VerticalOffset is var v && Math.Abs(v - _at) < 2 ? _at : v; if (end) Stop();
    }
}
