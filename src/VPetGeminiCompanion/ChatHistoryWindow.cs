using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace VPetGeminiCompanion;

public class ChatHistoryWindow : Window
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly StackPanel _messagesPanel;
    private readonly ScrollViewer _scrollViewer;
    private readonly TextBox _txtSearch;
    private readonly TextBlock _lblCount;
    private readonly Border _emptyState;
    private string _filterQuery = "";
    private DateTime _lastRenderedDate = DateTime.MinValue;

    private static readonly SolidColorBrush UserSenderBrush = CreateFrozenBrush(Color.FromRgb(37, 99, 235));
    private static readonly SolidColorBrush ModelSenderBrush = CreateFrozenBrush(Color.FromRgb(79, 70, 229));
    private static readonly SolidColorBrush ProactiveBgBrush = CreateFrozenBrush(Color.FromRgb(243, 232, 255));
    private static readonly SolidColorBrush ProactiveFgBrush = CreateFrozenBrush(Color.FromRgb(126, 34, 206));
    private static readonly SolidColorBrush ModelBorderBrush = CreateFrozenBrush(Color.FromRgb(229, 231, 235));
    private static readonly SolidColorBrush ModelTextBrush = CreateFrozenBrush(Color.FromRgb(17, 24, 39));
    private static readonly SolidColorBrush TimeTextBrush = CreateFrozenBrush(Color.FromRgb(156, 163, 175));
    private static readonly LinearGradientBrush UserBubbleBrush = CreateFrozenUserGradient();

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush CreateFrozenUserGradient()
    {
        var brush = new LinearGradientBrush(Color.FromRgb(37, 99, 235), Color.FromRgb(29, 78, 216), 90.0);
        brush.Freeze();
        return brush;
    }

    public ChatHistoryWindow(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;

        string petName = _plugin.GetPetName();
        Title = $"💬 Histórico de Chat - {petName}";
        Width = 500;
        Height = 650;
        MinWidth = 400;
        MinHeight = 450;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.FromRgb(243, 244, 246)); // #F3F4F6

        var mainGrid = new Grid();
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Search / Action bar
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Chat scroll
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom footer info

        // 1. Cabeçalho
        var headerBorder = new Border
        {
            Background = Brushes.White,
            Padding = new Thickness(16, 14, 16, 14),
            BorderBrush = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                Direction = 270,
                ShadowDepth = 1,
                Opacity = 0.04,
                BlurRadius = 4
            }
        };

        var headerGrid = new Grid();
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // Avatar pet
        var avatarBorder = new Border
        {
            Width = 42,
            Height = 42,
            CornerRadius = new CornerRadius(21),
            Background = new LinearGradientBrush(
                Color.FromRgb(59, 130, 246),
                Color.FromRgb(147, 51, 234),
                45.0),
            Margin = new Thickness(0, 0, 12, 0)
        };
        var avatarText = new TextBlock
        {
            Text = "🐾",
            FontSize = 20,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        avatarBorder.Child = avatarText;
        Grid.SetColumn(avatarBorder, 0);
        headerGrid.Children.Add(avatarBorder);

        // Informações do Pet
        var headerInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var lblPetName = new TextBlock
        {
            Text = petName,
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(17, 24, 39))
        };
        _lblCount = new TextBlock
        {
            Text = "Carregando mensagens...",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128))
        };
        headerInfo.Children.Add(lblPetName);
        headerInfo.Children.Add(_lblCount);
        Grid.SetColumn(headerInfo, 1);
        headerGrid.Children.Add(headerInfo);

        // Botões de Ação no topo (Copiar Tudo / Limpar)
        var actionBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        var btnSwitchScreen = new Button
        {
            Content = "🖥️ Mover Tela",
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 6, 0),
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(209, 213, 219)),
            Cursor = Cursors.Hand,
            ToolTip = "Alternar a pet entre o Monitor 1 e o Monitor 2"
        };
        btnSwitchScreen.Click += (s, e) => _plugin.SwitchMonitor();
        actionBtns.Children.Add(btnSwitchScreen);

        var btnCopyAll = new Button
        {
            Content = "📋 Copiar Tudo",
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 6, 0),
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(209, 213, 219)),
            Cursor = Cursors.Hand,
            ToolTip = "Copiar todo o histórico formatado para a área de transferência"
        };
        btnCopyAll.Click += BtnCopyAll_Click;
        actionBtns.Children.Add(btnCopyAll);

        var btnClear = new Button
        {
            Content = "🗑️ Limpar",
            Padding = new Thickness(10, 5, 10, 5),
            Background = Brushes.White,
            Foreground = new SolidColorBrush(Color.FromRgb(220, 38, 38)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(254, 202, 202)),
            Cursor = Cursors.Hand,
            ToolTip = "Limpar todo o histórico de conversas"
        };
        btnClear.Click += BtnClear_Click;
        actionBtns.Children.Add(btnClear);

        Grid.SetColumn(actionBtns, 2);
        headerGrid.Children.Add(actionBtns);
        headerBorder.Child = headerGrid;
        Grid.SetRow(headerBorder, 0);
        mainGrid.Children.Add(headerBorder);

        // 2. Barra de Busca / Filtro
        var searchBorder = new Border
        {
            Background = Brushes.White,
            Padding = new Thickness(14, 8, 14, 8),
            BorderBrush = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        _txtSearch = new TextBox
        {
            Height = 32,
            Padding = new Thickness(8, 4, 8, 4),
            VerticalContentAlignment = VerticalAlignment.Center,
            BorderBrush = new SolidColorBrush(Color.FromRgb(209, 213, 219)),
            ToolTip = "Digite para filtrar mensagens pelo texto..."
        };
        _txtSearch.TextChanged += (s, e) =>
        {
            _filterQuery = _txtSearch.Text.Trim();
            RefreshMessages();
        };
        searchBorder.Child = _txtSearch;
        Grid.SetRow(searchBorder, 1);
        mainGrid.Children.Add(searchBorder);

        // 3. Scroll de Mensagens
        var contentGrid = new Grid();

        _scrollViewer = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(16, 12, 16, 12)
        };

        _messagesPanel = new StackPanel();
        _scrollViewer.Content = _messagesPanel;
        contentGrid.Children.Add(_scrollViewer);

        // Estado Vazio (Placeholder)
        _emptyState = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
            Padding = new Thickness(20)
        };
        var emptyStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        emptyStack.Children.Add(new TextBlock
        {
            Text = "💭",
            FontSize = 42,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        });
        emptyStack.Children.Add(new TextBlock
        {
            Text = "Nenhuma conversa registrada ainda.",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(75, 85, 99)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        });
        emptyStack.Children.Add(new TextBlock
        {
            Text = "Converse com ela no chat ou aguarde as falas espontâneas!",
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        _emptyState.Child = emptyStack;
        contentGrid.Children.Add(_emptyState);

        Grid.SetRow(contentGrid, 2);
        mainGrid.Children.Add(contentGrid);

        // 4. Rodapé
        var footerBorder = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(249, 250, 251)),
            Padding = new Thickness(14, 8, 14, 8),
            BorderBrush = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
            BorderThickness = new Thickness(0, 1, 0, 0)
        };
        var lblTip = new TextBlock
        {
            Text = "💡 Dica: Clique com o botão direito numa mensagem para copiar seu texto individual.",
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        footerBorder.Child = lblTip;
        Grid.SetRow(footerBorder, 3);
        mainGrid.Children.Add(footerBorder);

        Content = mainGrid;

        // Escuta atualizações no histórico em tempo real
        _plugin.HistoryManager.MessageAdded += OnMessageAddedLive;
        _plugin.HistoryManager.HistoryCleared += OnHistoryClearedLive;

        Closed += (s, e) =>
        {
            _plugin.HistoryManager.MessageAdded -= OnMessageAddedLive;
            _plugin.HistoryManager.HistoryCleared -= OnHistoryClearedLive;
        };

        Loaded += (s, e) =>
        {
            RefreshMessages();
            _scrollViewer.ScrollToEnd();
        };
    }

    private void OnMessageAddedLive(ChatMessage msg)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            // [ADA-6] Quando não há filtro de busca ativo, apenas acrescenta a nova bolha
            // em vez de limpar e recriar até 500 controles WPF a cada mensagem.
            if (string.IsNullOrWhiteSpace(_filterQuery))
            {
                int total = _plugin.HistoryManager.Count;
                _lblCount.Text = $"{total} mensagem(ns) no total";
                _emptyState.Visibility = Visibility.Collapsed;

                if (msg.Timestamp.Date != _lastRenderedDate.Date)
                {
                    _lastRenderedDate = msg.Timestamp.Date;
                    _messagesPanel.Children.Add(CreateDateSeparator(_lastRenderedDate));
                }

                _messagesPanel.Children.Add(CreateMessageBubble(msg));
                _scrollViewer.ScrollToEnd();
            }
            else
            {
                RefreshMessages();
                _scrollViewer.ScrollToEnd();
            }
        }));
    }

    private void OnHistoryClearedLive()
    {
        Dispatcher.BeginInvoke(new Action(RefreshMessages));
    }

    public void RefreshMessages()
    {
        _messagesPanel.Children.Clear();
        _lastRenderedDate = DateTime.MinValue;
        var all = _plugin.HistoryManager.GetAllMessages();

        var filtered = string.IsNullOrWhiteSpace(_filterQuery)
            ? all
            : all.Where(m => m.Text.Contains(_filterQuery, StringComparison.OrdinalIgnoreCase) ||
                             m.Sender.Contains(_filterQuery, StringComparison.OrdinalIgnoreCase)).ToList();

        _lblCount.Text = $"{all.Count} mensagem(ns) no total" + 
            (filtered.Count != all.Count ? $" ({filtered.Count} encontradas)" : "");

        if (filtered.Count == 0)
        {
            _emptyState.Visibility = Visibility.Visible;
            return;
        }

        _emptyState.Visibility = Visibility.Collapsed;

        foreach (var msg in filtered)
        {
            // Separador de data
            if (msg.Timestamp.Date != _lastRenderedDate.Date)
            {
                _lastRenderedDate = msg.Timestamp.Date;
                _messagesPanel.Children.Add(CreateDateSeparator(_lastRenderedDate));
            }

            _messagesPanel.Children.Add(CreateMessageBubble(msg));
        }
    }

    private UIElement CreateDateSeparator(DateTime date)
    {
        var border = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 10, 0, 10),
            Background = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 3, 10, 3)
        };
        var text = new TextBlock
        {
            Text = date.Date == DateTime.Today ? "Hoje" : date.ToString("dd 'de' MMMM 'de' yyyy"),
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128))
        };
        border.Child = text;
        return border;
    }

    private UIElement CreateMessageBubble(ChatMessage msg)
    {
        var container = new Grid
        {
            Margin = new Thickness(0, 4, 0, 6)
        };

        var bubbleWrapper = new StackPanel
        {
            MaxWidth = 360,
            HorizontalAlignment = msg.IsUser ? HorizontalAlignment.Right : HorizontalAlignment.Left
        };

        // Header da mensagem (remetente ou tag de iniciativa própria)
        var topRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(2, 0, 2, 2),
            HorizontalAlignment = msg.IsUser ? HorizontalAlignment.Right : HorizontalAlignment.Left
        };

        var lblSender = new TextBlock
        {
            Text = msg.Sender,
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = msg.IsUser ? UserSenderBrush : ModelSenderBrush,
            Margin = new Thickness(0, 0, 6, 0)
        };
        topRow.Children.Add(lblSender);

        if (msg.IsProactive)
        {
            var badge = new Border
            {
                Background = ProactiveBgBrush,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(5, 1, 5, 1),
                Margin = new Thickness(0, 0, 4, 0)
            };
            badge.Child = new TextBlock
            {
                Text = "✨ Espontâneo",
                FontSize = 10,
                Foreground = ProactiveFgBrush,
                FontWeight = FontWeights.SemiBold
            };
            topRow.Children.Add(badge);
        }

        bubbleWrapper.Children.Add(topRow);

        // [ADA-6] Balão sem DropShadowEffect individual (evita centenas de passes de shader no scroll)
        var bubbleBorder = new Border
        {
            CornerRadius = msg.IsUser 
                ? new CornerRadius(14, 4, 14, 14) 
                : new CornerRadius(4, 14, 14, 14),
            Background = msg.IsUser ? UserBubbleBrush : Brushes.White,
            BorderBrush = msg.IsUser ? Brushes.Transparent : ModelBorderBrush,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 9, 12, 9)
        };

        var txtContent = new TextBox
        {
            Text = msg.Text,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = msg.IsUser ? Brushes.White : ModelTextBrush,
            FontSize = 13.5,
            Cursor = Cursors.IBeam
        };

        // Menu de contexto com opção de copiar
        var ctxMenu = new ContextMenu();
        var miCopy = new MenuItem { Header = "Copiar texto" };
        miCopy.Click += (s, e) =>
        {
            try
            {
                Clipboard.SetText(msg.Text);
            }
            catch { }
        };
        ctxMenu.Items.Add(miCopy);
        txtContent.ContextMenu = ctxMenu;

        bubbleBorder.Child = txtContent;
        bubbleWrapper.Children.Add(bubbleBorder);

        // Horário abaixo do balão
        var lblTime = new TextBlock
        {
            Text = msg.Timestamp.ToString("HH:mm"),
            FontSize = 10,
            Foreground = TimeTextBrush,
            Margin = new Thickness(4, 2, 4, 0),
            HorizontalAlignment = msg.IsUser ? HorizontalAlignment.Right : HorizontalAlignment.Left
        };
        bubbleWrapper.Children.Add(lblTime);

        container.Children.Add(bubbleWrapper);
        return container;
    }

    private void BtnCopyAll_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var msgs = _plugin.HistoryManager.GetAllMessages();
            if (msgs.Count == 0)
            {
                MessageBox.Show("Não há mensagens para copiar.", "Histórico de Chat", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"=== HISTÓRICO DE CONVERSAS COM {_plugin.GetPetName().ToUpper()} ===");
            sb.AppendLine($"Gerado em: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
            sb.AppendLine(new string('-', 50));

            foreach (var m in msgs)
            {
                string tag = m.IsProactive ? " [Espontâneo]" : "";
                sb.AppendLine($"[{m.Timestamp:dd/MM HH:mm}] {m.Sender}{tag}: {m.Text}");
            }

            Clipboard.SetText(sb.ToString());
            MessageBox.Show("Histórico copiado para a área de transferência com sucesso!", "Histórico de Chat", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao copiar histórico: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        var res = MessageBox.Show(
            "Tem certeza que deseja apagar todo o histórico de conversas?\nEsta ação não poderá ser desfeita.",
            "Confirmar Limpeza",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (res == MessageBoxResult.Yes)
        {
            _plugin.HistoryManager.Clear();
            RefreshMessages();
        }
    }
}
