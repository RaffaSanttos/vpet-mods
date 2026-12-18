using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace VPetGeminiCompanion;

/// <summary>
/// Pílula "💭 pensando…" acima da cabeça da pet enquanto a resposta do chat não começa a chegar.
/// Só aparece se a espera passar de 0,6 s (resposta rápida não pisca nada) e some no 1º pedaço de texto,
/// num erro ou ao fim. Os pontinhos animam (·, ··, ···) para mostrar que não travou. Seguro de chamar de
/// qualquer thread: tudo é feito via Dispatcher.BeginInvoke.
/// </summary>
public class ThinkingIndicator
{
    private static readonly TimeSpan ShowDelay = TimeSpan.FromMilliseconds(600);

    private readonly VPetGeminiCompanionPlugin _plugin;
    private Border? _pill;
    private TextBlock? _text;
    private DispatcherTimer? _timer;
    private DateTime _requestedAt;
    private bool _active;
    private int _dots;

    public ThinkingIndicator(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;
    }

    /// <summary>Começa a contar; a pílula aparece se nada for falado em 0,6 s.</summary>
    public void Show() => OnUi(() =>
    {
        if (!EnsureCreated()) return;
        _active = true;
        _requestedAt = DateTime.Now;
        _dots = 0;
        _timer!.Start();
    });

    /// <summary>Esconde (pode chamar várias vezes).</summary>
    public void Hide() => OnUi(() =>
    {
        _active = false;
        _timer?.Stop();
        if (_pill != null) _pill.Visibility = Visibility.Collapsed;
    });

    private void Tick(object? sender, EventArgs e)
    {
        try
        {
            if (!_active || _pill == null || _text == null) { _timer?.Stop(); return; }
            var elapsed = DateTime.Now - _requestedAt;
            if (elapsed < ShowDelay) return;

            // Desistência de segurança: nenhuma resposta passa de ~2 min (os timeouts do GeminiClient são menores)
            if (elapsed.TotalSeconds > 120) { Hide(); return; }

            if (_pill.Visibility != Visibility.Visible)
            {
                _plugin.HideHoverBalloon(); // a pílula do histórico ocupa o mesmo lugar
                _pill.Visibility = Visibility.Visible;
            }
            _dots = (_dots % 3) + 1;
            string label = elapsed.TotalSeconds >= 8 ? "💭 pensando com calma" : "💭 pensando";
            _text.Text = label + new string('.', _dots) + new string(' ', 3 - _dots);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThinkingIndicator] Erro: {ex.Message}");
            _timer?.Stop();
        }
    }

    private bool EnsureCreated()
    {
        if (_pill != null) return true;
        var main = _plugin.MW?.Main;
        if (main?.UIGrid == null) return false;

        _text = new TextBlock
        {
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(88, 28, 135)),
            FontFamily = new FontFamily("Segoe UI Emoji, Segoe UI")
        };
        _pill = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            // Dentro da janela da pet: com -25 (como a pílula do histórico) ela ficava acima da borda e só aparecia
            // um risco roxo cortado (visto em 2026-11-17)
            Margin = new Thickness(0, 4, 0, 0),
            CornerRadius = new CornerRadius(16),
            Background = new SolidColorBrush(Color.FromArgb(240, 250, 245, 255)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(168, 85, 247)),
            BorderThickness = new Thickness(1.6),
            Padding = new Thickness(12, 5, 12, 5),
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
            Child = _text,
            Effect = new DropShadowEffect { Color = Colors.Black, Direction = 270, ShadowDepth = 2, BlurRadius = 8, Opacity = 0.25 }
        };
        main.UIGrid.ClipToBounds = false;
        main.UIGrid.Children.Add(_pill);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _timer.Tick += Tick;
        return true;
    }

    /// <summary>Tira a pílula da tela (EndGame).</summary>
    public void Detach() => OnUi(() =>
    {
        try
        {
            _timer?.Stop();
            var grid = _plugin.MW?.Main?.UIGrid;
            if (_pill != null && grid != null && grid.Children.Contains(_pill)) grid.Children.Remove(_pill);
            _pill = null;
            _text = null;
        }
        catch { }
    });

    private static void OnUi(Action a)
    {
        var d = Application.Current?.Dispatcher;
        if (d == null) return;
        void Run() { try { a(); } catch (Exception ex) { Console.WriteLine($"[ThinkingIndicator] Erro: {ex.Message}"); } }
        if (d.CheckAccess()) Run(); else d.BeginInvoke(new Action(Run));
    }
}
