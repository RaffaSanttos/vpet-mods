using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VPetGeminiCompanion;

public class MemoryManagerWindow : Window
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly StackPanel _listPanel;
    private readonly TextBox _txtNewFact;
    private readonly ComboBox _cmbCategory;
    private readonly ComboBox _cmbImportance;
    private readonly TextBox _txtFollowUp;
    private readonly TextBlock _lblCount;

    public MemoryManagerWindow(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;

        Title = "🧠 Memórias de Longo Prazo da ADA";
        Width = 660;
        Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.FromRgb(248, 249, 250));
        ResizeMode = ResizeMode.CanResizeWithGrip;

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Add Memory Box
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // List
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Footer
        Content = grid;

        // 1. Header
        var headerPanel = new StackPanel { Margin = new Thickness(20, 16, 20, 10) };
        var headerTitle = new TextBlock
        {
            Text = "🧠 O que a ADA lembra sobre você",
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(26, 115, 232))
        };
        headerPanel.Children.Add(headerTitle);

        _lblCount = new TextBlock
        {
            Text = "Carregando lembranças...",
            FontSize = 12,
            Foreground = Brushes.Gray,
            Margin = new Thickness(0, 2, 0, 0)
        };
        headerPanel.Children.Add(_lblCount);
        Grid.SetRow(headerPanel, 0);
        grid.Children.Add(headerPanel);

        // 2. Add New Memory Box
        var addBox = new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(220, 224, 230)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(20, 0, 20, 12),
            Padding = new Thickness(14)
        };

        var addGrid = new StackPanel();
        var addTitle = new TextBlock
        {
            Text = "➕ Adicionar uma lembrança manualmente",
            FontWeight = FontWeights.SemiBold,
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 8)
        };
        addGrid.Children.Add(addTitle);

        _txtNewFact = new TextBox
        {
            Height = 32,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(6, 0, 6, 0),
            Margin = new Thickness(0, 0, 0, 8),
            FontSize = 13
        };
        _txtNewFact.ToolTip = "Ex: O Rafael prefere café sem açúcar, estuda engenharia de software, etc.";
        addGrid.Children.Add(_txtNewFact);

        var rowOptions = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        rowOptions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        rowOptions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
        rowOptions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });

        _txtFollowUp = new TextBox
        {
            Height = 28,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(6, 0, 6, 0),
            Margin = new Thickness(0, 0, 8, 0)
        };
        _txtFollowUp.ToolTip = "Lembrete opcional para ela puxar assunto (Ex: Perguntar sobre a prova na sexta)";
        Grid.SetColumn(_txtFollowUp, 0);
        rowOptions.Children.Add(_txtFollowUp);

        _cmbCategory = new ComboBox { Height = 28, Margin = new Thickness(0, 0, 8, 0) };
        _cmbCategory.Items.Add("perfil");
        _cmbCategory.Items.Add("preferencia");
        _cmbCategory.Items.Add("rotina");
        _cmbCategory.Items.Add("plano");
        _cmbCategory.Items.Add("fato");
        _cmbCategory.SelectedIndex = 1; // preferencia
        Grid.SetColumn(_cmbCategory, 1);
        rowOptions.Children.Add(_cmbCategory);

        _cmbImportance = new ComboBox { Height = 28 };
        _cmbImportance.Items.Add("⭐⭐⭐⭐⭐ (5)");
        _cmbImportance.Items.Add("⭐⭐⭐⭐ (4)");
        _cmbImportance.Items.Add("⭐⭐⭐ (3)");
        _cmbImportance.Items.Add("⭐⭐ (2)");
        _cmbImportance.Items.Add("⭐ (1)");
        _cmbImportance.SelectedIndex = 2; // 3
        Grid.SetColumn(_cmbImportance, 2);
        rowOptions.Children.Add(_cmbImportance);

        addGrid.Children.Add(rowOptions);

        var btnAdd = new Button
        {
            Content = "Gravar na Memória da Ada",
            Height = 32,
            Background = new SolidColorBrush(Color.FromRgb(26, 115, 232)),
            Foreground = Brushes.White,
            FontWeight = FontWeights.SemiBold,
            BorderThickness = new Thickness(0)
        };
        btnAdd.Click += (s, e) => AddMemoryFromUI();
        addGrid.Children.Add(btnAdd);

        addBox.Child = addGrid;
        Grid.SetRow(addBox, 1);
        grid.Children.Add(addBox);

        // 3. Scrollable List
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(20, 0, 20, 0) };
        _listPanel = new StackPanel();
        scroll.Content = _listPanel;
        Grid.SetRow(scroll, 2);
        grid.Children.Add(scroll);

        // 4. Footer
        var footer = new DockPanel { Margin = new Thickness(20, 10, 20, 16) };
        var btnClearAll = new Button
        {
            Content = "🗑️ Limpar Todas",
            Background = Brushes.Transparent,
            Foreground = Brushes.Crimson,
            BorderThickness = new Thickness(0),
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        btnClearAll.Click += (s, e) =>
        {
            var res = MessageBox.Show(
                "Tem certeza que deseja apagar todas as lembranças da Ada? Ela esquecerá os fatos acumulados sobre você.",
                "Confirmar Limpeza",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                _plugin.Memories.ClearAll();
            }
        };
        DockPanel.SetDock(btnClearAll, Dock.Left);
        footer.Children.Add(btnClearAll);

        var btnClose = new Button
        {
            Content = "Fechar",
            Width = 90,
            Height = 32,
            Background = new SolidColorBrush(Color.FromRgb(241, 243, 244)),
            BorderThickness = new Thickness(1),
            BorderBrush = Brushes.LightGray,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        btnClose.Click += (s, e) => Close();
        DockPanel.SetDock(btnClose, Dock.Right);
        footer.Children.Add(btnClose);

        Grid.SetRow(footer, 3);
        grid.Children.Add(footer);

        _plugin.Memories.MemoriesChanged += OnMemoriesChanged;
        RefreshList();
    }

    private void AddMemoryFromUI()
    {
        string fact = _txtNewFact.Text.Trim();
        if (string.IsNullOrWhiteSpace(fact))
        {
            MessageBox.Show("Digite o fato ou informação que a Ada deve lembrar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        string cat = _cmbCategory.SelectedItem?.ToString() ?? "fato";
        int importance = 5 - _cmbImportance.SelectedIndex;
        string? followUp = string.IsNullOrWhiteSpace(_txtFollowUp.Text) ? null : _txtFollowUp.Text.Trim();

        _plugin.Memories.AddOrUpdateMemory(fact, cat, importance, followUp);

        _txtNewFact.Text = "";
        _txtFollowUp.Text = "";
    }

    private void OnMemoriesChanged()
    {
        Dispatcher.InvokeAsync(RefreshList);
    }

    private void RefreshList()
    {
        _listPanel.Children.Clear();
        var all = _plugin.Memories.GetAllMemories();

        _lblCount.Text = $"{all.Count} lembrança(s) gravadas no cérebro da Ada:";

        if (all.Count == 0)
        {
            var emptyText = new TextBlock
            {
                Text = "A Ada ainda não possui memórias salvas. Converse com ela ou adicione uma acima!",
                Foreground = Brushes.Gray,
                FontStyle = FontStyles.Italic,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 30, 0, 0)
            };
            _listPanel.Children.Add(emptyText);
            return;
        }

        foreach (var mem in all)
        {
            _listPanel.Children.Add(CreateMemoryCard(mem));
        }
    }

    private UIElement CreateMemoryCard(MemoryItem mem)
    {
        var card = new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(230, 233, 238)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Margin = new Thickness(0, 0, 0, 8),
            Padding = new Thickness(12)
        };

        var dock = new DockPanel();

        // Botão excluir
        var btnDel = new Button
        {
            Content = "✕",
            Width = 24,
            Height = 24,
            Background = Brushes.Transparent,
            Foreground = Brushes.Gray,
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = "Excluir esta lembrança",
            VerticalAlignment = VerticalAlignment.Top
        };
        btnDel.Click += (s, e) => _plugin.Memories.DeleteMemory(mem.Id);
        DockPanel.SetDock(btnDel, Dock.Right);
        dock.Children.Add(btnDel);

        var contentStack = new StackPanel();

        // Linha de tags
        var tagRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };

        // Badge de categoria
        var catBadge = new Border
        {
            Background = GetCategoryBrush(mem.Category),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 2, 6, 2),
            Margin = new Thickness(0, 0, 6, 0)
        };
        catBadge.Child = new TextBlock
        {
            Text = mem.Category.ToUpperInvariant(),
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White
        };
        tagRow.Children.Add(catBadge);

        // Badge de importância
        var impBadge = new TextBlock
        {
            Text = new string('⭐', Math.Clamp(mem.Importance, 1, 5)),
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        tagRow.Children.Add(impBadge);

        // Data
        var dateText = new TextBlock
        {
            Text = $"{mem.CreatedAt:dd/MM/yyyy HH:mm} (Lembrada {mem.RecallCount}x)",
            FontSize = 10,
            Foreground = Brushes.Gray,
            VerticalAlignment = VerticalAlignment.Center
        };
        tagRow.Children.Add(dateText);

        contentStack.Children.Add(tagRow);

        // Texto do Fato
        var factText = new TextBlock
        {
            Text = mem.Fact,
            FontSize = 13,
            FontWeight = FontWeights.Normal,
            Foreground = new SolidColorBrush(Color.FromRgb(32, 33, 36)),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 2, 0, 0)
        };
        contentStack.Children.Add(factText);

        // Lembrete pendente de Follow-up se houver
        if (!string.IsNullOrWhiteSpace(mem.FollowUpHint))
        {
            var followUpBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(30, 255, 193, 7)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(255, 193, 7)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 3, 6, 3),
                Margin = new Thickness(0, 6, 0, 0)
            };
            followUpBorder.Child = new TextBlock
            {
                Text = $"📌 Assunto pendente para ela perguntar: {mem.FollowUpHint}",
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(160, 100, 0)),
                TextWrapping = TextWrapping.Wrap
            };
            contentStack.Children.Add(followUpBorder);
        }

        dock.Children.Add(contentStack);
        card.Child = dock;
        return card;
    }

    private static Brush GetCategoryBrush(string category)
    {
        return category.ToLowerInvariant() switch
        {
            "perfil" => new SolidColorBrush(Color.FromRgb(26, 115, 232)),      // Azul
            "preferencia" => new SolidColorBrush(Color.FromRgb(40, 167, 69)),  // Verde
            "rotina" => new SolidColorBrush(Color.FromRgb(253, 126, 20)),      // Laranja
            "plano" => new SolidColorBrush(Color.FromRgb(111, 66, 193)),       // Roxo
            "emocao" => new SolidColorBrush(Color.FromRgb(232, 62, 140)),      // Rosa
            _ => new SolidColorBrush(Color.FromRgb(108, 117, 125))             // Cinza
        };
    }

    protected override void OnClosed(EventArgs e)
    {
        _plugin.Memories.MemoriesChanged -= OnMemoriesChanged;
        base.OnClosed(e);
    }
}
