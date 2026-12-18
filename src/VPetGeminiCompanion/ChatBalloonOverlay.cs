using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace VPetGeminiCompanion;

public class ChatBalloonOverlay
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private Border? _balloon;
    private TextBlock? _lblText;
    private TextBlock? _lblBadge;
    private DispatcherTimer? _hideTimer;
    private bool _isAttached;
    private bool _isFadingIn;
    private bool _isFadingOut;
    private DateTime _lastMouseMoveCheck = DateTime.MinValue;

    private static readonly SolidColorBrush BgDefaultBrush = CreateFrozenBrush(Color.FromArgb(245, 255, 255, 255));
    private static readonly SolidColorBrush BgHoverBrush = CreateFrozenBrush(Color.FromRgb(239, 246, 255));
    private static readonly SolidColorBrush BorderDefaultBrush = CreateFrozenBrush(Color.FromRgb(59, 130, 246));
    private static readonly SolidColorBrush BorderHoverBrush = CreateFrozenBrush(Color.FromRgb(29, 78, 216));
    private static readonly SolidColorBrush ScreenHoverBrush = CreateFrozenBrush(Color.FromRgb(219, 234, 254));

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    public ChatBalloonOverlay(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;
    }

    public void Attach()
    {
        if (_isAttached) return;

        Application.Current?.Dispatcher?.Invoke(() =>
        {
            try
            {
                var main = _plugin.MW?.Main;
                if (main == null) return;

                // Garante que o container não corte elementos acima da cabeça
                main.ClipToBounds = false;
                if (main.UIGrid != null)
                {
                    main.UIGrid.ClipToBounds = false;
                }

                _balloon = CreateBalloonElement();

                // Timer para fechamento suave após tirar o mouse
                _hideTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(800)
                };
                _hideTimer.Tick += HideTimer_Tick;

                // Escuta eventos de mouse no pet principal
                main.MouseEnter += Main_MouseEnter;
                main.MouseMove += Main_MouseMove;
                main.MouseLeave += Main_MouseLeave;

                // Adiciona o balão na camada de UI sobre o pet
                if (main.UIGrid != null && !main.UIGrid.Children.Contains(_balloon))
                {
                    main.UIGrid.Children.Add(_balloon);
                }

                _plugin.HistoryManager.MessageAdded += HistoryManager_MessageAdded;
                _plugin.HistoryManager.HistoryCleared += HistoryManager_HistoryCleared;

                _isAttached = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChatBalloonOverlay] Erro ao anexar balão: {ex.Message}");
            }
        });
    }

    public void Detach()
    {
        if (!_isAttached) return;

        Application.Current?.Dispatcher?.Invoke(() =>
        {
            try
            {
                var main = _plugin.MW?.Main;
                if (main != null)
                {
                    main.MouseEnter -= Main_MouseEnter;
                    main.MouseMove -= Main_MouseMove;
                    main.MouseLeave -= Main_MouseLeave;

                    if (_balloon != null && main.UIGrid != null && main.UIGrid.Children.Contains(_balloon))
                    {
                        main.UIGrid.Children.Remove(_balloon);
                    }
                }

                if (_hideTimer != null)
                {
                    _hideTimer.Stop();
                    _hideTimer = null;
                }

                _plugin.HistoryManager.MessageAdded -= HistoryManager_MessageAdded;
                _plugin.HistoryManager.HistoryCleared -= HistoryManager_HistoryCleared;

                _isAttached = false;
            }
            catch { }
        });
    }

    private Border CreateBalloonElement()
    {
        // Container do balão estilo fala/pill flutuante
        var border = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -25, 0, 0), // Acima da cabeça do pet sem sobrepor
            CornerRadius = new CornerRadius(16),
            Background = new SolidColorBrush(Color.FromArgb(245, 255, 255, 255)), // Branco translúcido suave
            BorderBrush = new SolidColorBrush(Color.FromRgb(59, 130, 246)), // Azul amigável
            BorderThickness = new Thickness(1.8),
            Padding = new Thickness(12, 6, 12, 6),
            Cursor = Cursors.Hand,
            Visibility = Visibility.Collapsed,
            Opacity = 0.0,
            ToolTip = "💬 Clique para ver o histórico de conversas com ela",
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                Direction = 270,
                ShadowDepth = 2,
                Opacity = 0.22,
                BlurRadius = 8
            }
        };

        Panel.SetZIndex(border, 9999);

        var stack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        _lblText = new TextBlock
        {
            Text = "💬 Histórico",
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(30, 58, 138)), // Azul escuro moderno
            VerticalAlignment = VerticalAlignment.Center
        };
        stack.Children.Add(_lblText);

        _lblBadge = new TextBlock
        {
            Text = GetBadgeText(),
            FontSize = 10.5,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(59, 130, 246)),
            Margin = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        stack.Children.Add(_lblBadge);

        // Separador sutil
        var sep = new Border
        {
            Width = 1,
            Height = 14,
            Background = new SolidColorBrush(Color.FromRgb(209, 213, 219)),
            Margin = new Thickness(8, 0, 8, 0)
        };
        stack.Children.Add(sep);

        // Botão para alternar de tela
        var btnScreen = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(4, 1, 4, 1),
            Cursor = Cursors.Hand,
            ToolTip = "🖥️ Alternar de Tela (Mover pet para outro monitor)"
        };
        var txtScreen = new TextBlock
        {
            Text = "🖥️",
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        btnScreen.Child = txtScreen;

        btnScreen.MouseEnter += (s, e) => btnScreen.Background = ScreenHoverBrush;
        btnScreen.MouseLeave += (s, e) => btnScreen.Background = Brushes.Transparent;
        btnScreen.MouseLeftButtonUp += (s, e) =>
        {
            e.Handled = true;
            _plugin.SwitchMonitor();
        };

        // Botão de tarefas e lembretes (antes do de tela)
        var btnTasks = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(4, 1, 4, 1),
            Margin = new Thickness(0, 0, 2, 0),
            Cursor = Cursors.Hand,
            ToolTip = "📝 Tarefas e lembretes"
        };
        btnTasks.Child = new TextBlock { Text = "📝", FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        btnTasks.MouseEnter += (s, e) => btnTasks.Background = ScreenHoverBrush;
        btnTasks.MouseLeave += (s, e) => btnTasks.Background = Brushes.Transparent;
        btnTasks.MouseLeftButtonUp += (s, e) =>
        {
            e.Handled = true;
            _plugin.OpenTasksWindow();
        };
        stack.Children.Add(btnTasks);

        stack.Children.Add(btnScreen);

        border.Child = stack;

        // Menu de contexto com clique direito
        var menu = new ContextMenu();
        var miHistory = new MenuItem { Header = "💬 Ver Histórico de Chat" };
        miHistory.Click += (s, e) => _plugin.OpenChatHistory();
        menu.Items.Add(miHistory);

        var miTasks = new MenuItem { Header = "📝 Tarefas e Lembretes" };
        miTasks.Click += (s, e) => _plugin.OpenTasksWindow();
        menu.Items.Add(miTasks);

        var miSwitch = new MenuItem { Header = "🖥️ Trocar de Monitor (Tela 1 ⇄ 2)" };
        miSwitch.Click += (s, e) => _plugin.SwitchMonitor();
        menu.Items.Add(miSwitch);

        var miSettings = new MenuItem { Header = "⚙️ Configurações" };
        miSettings.Click += (s, e) => _plugin.Setting();
        menu.Items.Add(miSettings);

        border.ContextMenu = menu;

        // Feedback visual no hover do próprio balão
        border.MouseEnter += (s, e) =>
        {
            _hideTimer?.Stop();
            border.Background = BgHoverBrush;
            border.BorderBrush = BorderHoverBrush;
        };

        border.MouseLeave += (s, e) =>
        {
            border.Background = BgDefaultBrush;
            border.BorderBrush = BorderDefaultBrush;
            StartHideGraceTimer();
        };

        // Clique no balão para abrir o histórico de chat
        border.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true; // Impede que o pet processe clique/arrasto
        };

        border.MouseLeftButtonUp += (s, e) =>
        {
            e.Handled = true; // Impede que o pet processe soltura do clique
            _plugin.OpenChatHistory();
        };

        return border;
    }

    private string GetBadgeText()
    {
        int count = _plugin.HistoryManager.Count;
        return count > 0 ? $"({count})" : "";
    }

    private void HistoryManager_MessageAdded(ChatMessage msg)
    {
        // BeginInvoke: quem adiciona mensagem (loop proativo, gatilhos) não precisa esperar a UI
        Application.Current?.Dispatcher?.BeginInvoke(() =>
        {
            if (_lblBadge != null)
            {
                _lblBadge.Text = GetBadgeText();
            }
        });
    }

    private void HistoryManager_HistoryCleared()
    {
        Application.Current?.Dispatcher?.BeginInvoke(() =>
        {
            if (_lblBadge != null)
            {
                _lblBadge.Text = GetBadgeText();
            }
        });
    }

    public void HideImmediate()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null) return;

        void HideCore()
        {
            if (_balloon != null)
            {
                _hideTimer?.Stop();
                _isFadingIn = false;
                _isFadingOut = false;
                if (_balloon.Visibility != Visibility.Collapsed)
                {
                    _balloon.BeginAnimation(UIElement.OpacityProperty, null);
                    _balloon.Opacity = 0.0;
                    _balloon.Visibility = Visibility.Collapsed;
                }
            }
        }

        if (dispatcher.CheckAccess())
        {
            HideCore();
        }
        else
        {
            dispatcher.BeginInvoke(new Action(HideCore));
        }
    }

    private bool IsTalkBoxOpen()
    {
        try
        {
            if (_plugin.IsUserChatting) return true;

            var talkBox = _plugin.TalkBox;
            if (talkBox != null && talkBox.Visibility == Visibility.Visible) return true;

            var toolBar = _plugin.MW?.Main?.ToolBar;
            if (toolBar != null && toolBar.Visibility == Visibility.Visible) return true;

            if (_plugin.HotkeyManager != null && _plugin.HotkeyManager.IsTalkBoxFocused()) return true;

            return false;
        }
        catch
        {
            return false;
        }
    }

    private bool IsMessageBarVisible()
    {
        try
        {
            if (_plugin.IsSpeaking) return true;
            if ((DateTime.Now - _plugin.LastSpeakTime).TotalSeconds < 8) return true;
            if (_plugin.Voice != null && _plugin.Voice.IsSpeaking) return true;

            var msgBar = _plugin.MW?.Main?.MsgBar;
            if (msgBar != null && msgBar.Visibility == Visibility.Visible) return true;

            return false;
        }
        catch
        {
            return false;
        }
    }

    private void Main_MouseEnter(object sender, MouseEventArgs e)
    {
        // Mouse sobre a pet = provável carinho ou conversa logo em seguida: já abre a conexão com o Gemini
        _plugin.Client.WarmUp();
        ShowBalloon();
    }

    private void Main_MouseMove(object sender, MouseEventArgs e)
    {
        // [ADA-4] Throttle de 150ms no MouseMove para não alocar DoubleAnimation nem reavaliar visibilidade a cada pixel
        DateTime now = DateTime.UtcNow;
        if ((now - _lastMouseMoveCheck).TotalMilliseconds < 150) return;
        _lastMouseMoveCheck = now;

        if (_balloon != null && _balloon.Visibility == Visibility.Visible && (_isFadingIn || _balloon.Opacity >= 0.95) && !_isFadingOut)
        {
            if (IsTalkBoxOpen() || IsMessageBarVisible())
            {
                HideImmediate();
            }
            return;
        }

        ShowBalloon();
    }

    private void Main_MouseLeave(object sender, MouseEventArgs e)
    {
        StartHideGraceTimer();
    }

    private void ShowBalloon()
    {
        if (_balloon == null) return;

        // Se a caixa de escrita estiver aberta ou a pet estiver falando/pensando,
        // JAMAIS exibe o balão de histórico para não cobrir o balão de fala nem a caixa de digitação!
        if (IsTalkBoxOpen() || IsMessageBarVisible())
        {
            if (_balloon.Visibility != Visibility.Collapsed)
            {
                HideImmediate();
            }
            return;
        }

        _hideTimer?.Stop();
        _isFadingOut = false;

        if (_balloon.Visibility != Visibility.Visible || (!_isFadingIn && _balloon.Opacity < 0.95))
        {
            _balloon.Margin = new Thickness(0, -22, 0, 0);
            _balloon.Visibility = Visibility.Visible;
            if (_lblBadge != null)
            {
                _lblBadge.Text = GetBadgeText();
            }

            _isFadingIn = true;
            var fadeIn = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(180));
            fadeIn.Completed += (s, a) => _isFadingIn = false;
            _balloon.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }
    }

    private void StartHideGraceTimer()
    {
        _hideTimer?.Stop();
        _hideTimer?.Start();
    }

    private void HideTimer_Tick(object? sender, EventArgs e)
    {
        _hideTimer?.Stop();

        if (IsTalkBoxOpen() || IsMessageBarVisible())
        {
            HideImmediate();
            return;
        }

        var main = _plugin.MW?.Main;
        bool isOverMain = main != null && main.IsMouseOver;
        bool isOverBalloon = _balloon != null && _balloon.IsMouseOver;

        // Se o mouse ainda estiver sobre o pet ou sobre o próprio balão, cancela o fechamento
        if (isOverMain || isOverBalloon)
        {
            return;
        }

        if (_balloon != null && !_isFadingOut && _balloon.Visibility == Visibility.Visible)
        {
            _isFadingOut = true;
            var fadeOut = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(220));
            fadeOut.Completed += (s, a) =>
            {
                if (_isFadingOut && _balloon != null)
                {
                    _balloon.Visibility = Visibility.Collapsed;
                    _isFadingOut = false;
                }
            };
            _balloon.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }
    }
}
