using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Automation; using Microsoft.UI.Xaml.Controls; using VideoCreatorStudio; using VideoCreatorStudio.Controls;
using static TappeApp.P;
namespace TappeApp;
public sealed partial class MainWindow
{
    /// <summary>Gli step proposti da Claude per un obiettivo: in Tappe entrano solo quelli che Giuseppe tiene.</summary>
    sealed class Proposta(int di) { public readonly int Di = di; public readonly CancellationTokenSource Stop = new(); public readonly DateTime Da = DateTime.Now; public List<(Step Cosa, bool Tieni)>? Step; public string? Guaio; }
    Proposta? _proposta;

    void Dividi(Obiettivo o)
    {
        if (_proposta is { Guaio: null } gia && gia.Di == o.Id) { Vai(Vista.Proposta); return; } // sta già lavorando, o aspetta una risposta
        _proposta?.Stop.Cancel(); var p = _proposta = new(o.Id); Vai(Vista.Proposta); _ = Lavora();
        async Task Lavora()
        {
            try { p.Step = [.. (await Task.Run(() => Claude.Dividi(o, p.Stop.Token))).Select(s => (s, true))]; }
            catch (Claude.Guaio e) { p.Guaio = e.Message; } catch (OperationCanceledException) { return; } catch (Exception e) { App.Log("Claude: " + e); p.Guaio = "Qualcosa non ha funzionato: " + e.Message; }
            if (_proposta == p && _vista == Vista.Proposta && _velo is null) Ridisegna();
        }
    }
    void Scarta(int di) { _proposta?.Stop.Cancel(); _proposta = null; _vista = Vista.Obiettivi; _scroll = null; Apri(di); }

    /// <summary>Null se non c'è niente da mostrare.</summary>
    FrameworkElement? PaginaProposta()
    {
        if (_proposta is not { } p || Dati.Ora.Obiettivi.FirstOrDefault(x => x.Id == p.Di) is not { } o) { _vista = Vista.Obiettivi; return null; }
        var l = Col(0); var conto = Mono("", 12); l.Children.Add(Sides(St(p.Step is null ? "DIVIDI CON CLAUDE" : "CLAUDE PROPONE QUESTI STEP", "SectionLabelStyle"), conto).At(g => g.Margin = new(0, 0, 0, 12))); Border Linea(FrameworkElement x, double alto, double sopra = 0) => new() { BorderBrush = Forma.Line, BorderThickness = new(0, 1, 0, 0), MinHeight = alto, Padding = new(0, sopra, 0, 0), Child = x };
        var metti = K("", "StudioAccentButtonStyle"); var piede = Sides(Mattoni.Tasto(p.Step is null && p.Guaio is null ? "Annulla" : "Scarta tutto", "UndoButtonStyle", () => Scarta(o.Id)), metti);
        if (p.Step is not { } step)
        {
            l.Children.Add(Linea(Tx(p.Guaio ?? "Claude sta pensando agli step e alle date. Di solito serve meno di un minuto.", 14, p.Guaio is null ? Forma.Muted : B("StudioDangerInkBrush"), wrap: true), 56, 14)); metti.Content = "Riprova"; metti.Visibility = p.Guaio is null ? Visibility.Collapsed : Visibility.Visible; metti.Click += (_, _) => Dividi(o);
            if (p.Guaio is null) { void Ora() => conto.Text = $"{(int)(DateTime.Now - p.Da).TotalSeconds} s"; Ora(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; t.Tick += (_, _) => Ora(); conto.Loaded += (_, _) => t.Start(); conto.Unloaded += (_, _) => t.Stop(); }
        }
        else
        {
            void Conta() { int n = step.Count(x => x.Tieni); conto.Text = $"{n} su {step.Count}"; metti.Content = n == 1 ? "Metti uno step in Tappe" : $"Metti {n} step in Tappe"; metti.IsEnabled = n > 0; }
            for (int i = 0; i < step.Count; i++)
            {
                int k = i; var nome = new TextBox { Text = step[k].Cosa.Nome, MaxLength = 1000, TextWrapping = TextWrapping.Wrap, BorderBrush = Forma.Transparent, VerticalAlignment = VerticalAlignment.Center }; BoxLook.Apply(nome.Resources); Stile.Campo(nome, "campo-testo"); nome.MinHeight = double.IsNaN(nome.Height) ? nome.MinHeight : nome.Height; nome.Height = double.NaN; nome.Background = Forma.Transparent; AutomationProperties.SetName(nome, "Nome dello step"); nome.TextChanged += (_, _) => step[k] = (step[k].Cosa with { Nome = nome.Text }, step[k].Tieni);
                var tieni = new Button { Style = S("FlatButtonStyle"), Width = 34, Height = 34, MinWidth = 0, MinHeight = 0, Padding = T(0), Margin = new(-8, 0, 0, 0), CornerRadius = new(17), Background = Forma.Transparent, BorderThickness = T(0), VerticalAlignment = VerticalAlignment.Center };
                void Segno() { bool on = step[k].Tieni; tieni.Content = Mattoni.Cerchio(on ? Fase.Fatto : Fase.Fare); nome.Opacity = on ? 1 : .55; AutomationProperties.SetName(tieni, (on ? "Togli " : "Tieni ") + step[k].Cosa.Nome); Conta(); }
                tieni.Click += (_, _) => { step[k] = (step[k].Cosa, !step[k].Tieni); Segno(); }; Segno();
                var quando = Mattoni.Voce(Dati.Dal_Al(step[k].Cosa), "", "Le date", () => { }); quando.Width = 150; quando.Padding = T(0); quando.IsHitTestVisible = false; quando.IsTabStop = false; var scritta = (TextBlock)((StackPanel)quando.Content).Children[0]; scritta.FontFamily = Forma.Mono; scritta.FontSize = 12;
                void Sposta(int g) { var s = step[k].Cosa; if (s.Dal.AddDays(g) < Dati.Oggi) return; step[k] = (s with { Dal = s.Dal.AddDays(g), Al = s.Al.AddDays(g) }, step[k].Tieni); scritta.Text = Dati.Dal_Al(step[k].Cosa); }
                l.Children.Add(Linea(Mattoni.Colonne([34, -1, 0], 8, tieni, nome, Mattoni.Uniti([Mattoni.Voce("", "\uE76B", "Un giorno prima", () => Sposta(-1)), quando, Mattoni.Voce("", "\uE76C", "Un giorno dopo", () => Sposta(1))])), 57));
            }
            l.Children.Add(Linea(Mu("Togli la spunta a quelli che non vuoi. Nomi e giorni si cambiano qui."), 0, 14));
            metti.Click += (_, _) => { var tengo = step.Where(x => x.Tieni && x.Cosa.Nome.Trim().Length > 0).Select(x => x.Cosa with { Nome = x.Cosa.Nome.Trim() }).ToArray(); _proposta = null; _vista = Vista.Obiettivi; _scroll = null; Dati.Imposta(Dati.Scelte with { Aperto = o.Id }, false); if (tengo.Length > 0) Dati.Metti(tengo); else Ridisegna(); };
        }
        var corpo = Col(24, Col(4, ACapo(Titolo(o.Nome)), Tx("Da finire entro " + Dati.Entro(o.Fine), 14, Forma.Muted)), Stile.Riquadro(Box(l, Forma.Surface, 16, T(20)), "scheda"), piede); corpo.Margin = new(32, 28, 32, 48); return Scorre(corpo);
    }
}
