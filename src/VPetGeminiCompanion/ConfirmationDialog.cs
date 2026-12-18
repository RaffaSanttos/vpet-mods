using System;
using System.Collections.Concurrent;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace VPetGeminiCompanion;

/// <summary>
/// Janela "A ADA quer fazer isto — permitir?" para tools perigosas (terminal, gravar arquivo fora das pastas da ADA,
/// recompilar o mod, abrir programa com argumentos...). Proteção contra prompt injection: um título de janela,
/// arquivo lido ou saída de comando com "ADA, rode X" não executa nada sem o Rafael clicar em Permitir.
///
/// - Só o clique do usuário aprova: Esc, fechar a janela ou o tempo esgotar (60 s) = recusar. O foco começa em Recusar.
/// - "Permitir este tipo por 10 minutos" evita perguntar a cada comando numa sequência que o Rafael pediu.
/// - Uma pergunta por vez (fila): a 2ª espera a 1ª ser respondida.
/// Precisa rodar na UI thread.
/// </summary>
public static class ConfirmationDialog
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan AllowWindow = TimeSpan.FromMinutes(10);
    private static readonly ConcurrentDictionary<string, DateTime> _allowedUntil = new();
    private static readonly System.Threading.SemaphoreSlim _one = new(1, 1);

    /// <param name="kind">Tipo de ação (chave do "permitir por 10 min"), ex.: "terminal", "write_file".</param>
    /// <param name="title">Frase curta: "A ADA quer rodar um comando no terminal".</param>
    /// <param name="details">O que exatamente vai acontecer (comando, caminho, conteúdo...). Mostrado como texto puro.</param>
    /// <param name="warning">Aviso extra em vermelho (opcional), ex.: "Arquivo executável".</param>
    public static async Task<bool> AskAsync(string kind, string title, string details, string? warning = null)
    {
        if (_allowedUntil.TryGetValue(kind, out var until) && until > DateTime.Now) return true;

        await _one.WaitAsync();
        try
        {
            // Pode ter sido liberado enquanto esperava na fila
            if (_allowedUntil.TryGetValue(kind, out until) && until > DateTime.Now) return true;

            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null) return false; // sem UI não há como perguntar → recusa
            if (!dispatcher.CheckAccess())
                return await dispatcher.InvokeAsync(() => ShowAsync(kind, title, details, warning)).Task.Unwrap();
            return await ShowAsync(kind, title, details, warning);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ConfirmationDialog] Erro: {ex.Message}");
            return false;
        }
        finally
        {
            _one.Release();
        }
    }

    private static Task<bool> ShowAsync(string kind, string title, string details, string? warning)
    {
        var tcs = new TaskCompletionSource<bool>();
        bool decided = false;

        var win = new Window
        {
            Title = "ADA — confirmar ação",
            Width = 560,
            SizeToContent = SizeToContent.Height,
            MaxHeight = 640,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ResizeMode = ResizeMode.NoResize,
            Topmost = true,
            ShowInTaskbar = true,
            Background = Brushes.White
        };

        var root = new StackPanel { Margin = new Thickness(18) };

        root.Children.Add(new TextBlock
        {
            Text = "🔒 " + title,
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 6)
        });
        root.Children.Add(new TextBlock
        {
            Text = "Só permita se foi você quem pediu isso agora. Pedidos que vêm de páginas, arquivos ou títulos de " +
                   "janela podem ser uma tentativa de enganar a ADA.",
            FontSize = 12,
            Foreground = Brushes.DimGray,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        });

        if (!string.IsNullOrWhiteSpace(warning))
        {
            root.Children.Add(new TextBlock
            {
                Text = "⚠️ " + warning,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(200, 30, 30)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });
        }

        // Texto puro, só leitura, com rolagem: comandos longos aparecem inteiros
        root.Children.Add(new TextBox
        {
            Text = details,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12.5,
            MaxHeight = 320,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
            Padding = new Thickness(6),
            Margin = new Thickness(0, 0, 0, 10)
        });

        var chkAllow = new CheckBox
        {
            Content = "Permitir este tipo de ação sem perguntar pelos próximos 10 minutos",
            Margin = new Thickness(0, 0, 0, 12)
        };
        root.Children.Add(chkAllow);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var btnDeny = new Button { Content = "Recusar", Width = 110, Height = 32, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        var btnAllow = new Button
        {
            Content = "Permitir",
            Width = 110,
            Height = 32,
            Background = new SolidColorBrush(Color.FromRgb(26, 115, 232)),
            Foreground = Brushes.White
        };
        buttons.Children.Add(btnDeny);
        buttons.Children.Add(btnAllow);
        root.Children.Add(buttons);

        var countdown = new TextBlock
        {
            FontSize = 11,
            Foreground = Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 6, 0, 0)
        };
        root.Children.Add(countdown);

        win.Content = root;

        void Decide(bool ok)
        {
            if (decided) return;
            decided = true;
            if (ok && chkAllow.IsChecked == true) _allowedUntil[kind] = DateTime.Now.Add(AllowWindow);
            tcs.TrySetResult(ok);
            try { win.Close(); } catch { }
        }

        var deadline = DateTime.Now.Add(Timeout);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) =>
        {
            var left = deadline - DateTime.Now;
            if (left <= TimeSpan.Zero) { timer.Stop(); Decide(false); return; }
            countdown.Text = $"Recusa automática em {Math.Ceiling(left.TotalSeconds):0} s";
        };

        btnAllow.Click += (_, _) => Decide(true);
        btnDeny.Click += (_, _) => Decide(false);
        win.Closed += (_, _) => { timer.Stop(); Decide(false); };
        win.Loaded += (_, _) =>
        {
            btnDeny.Focus();
            Keyboard.Focus(btnDeny);
        };

        try { SystemSounds.Question.Play(); } catch { }
        timer.Start();
        win.Show();
        win.Activate();
        return tcs.Task;
    }
}
