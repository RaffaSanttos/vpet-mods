using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace VPetGeminiCompanion;

/// <summary>
/// Janela "📝 Tarefas e Lembretes": marca/desmarca tarefas com um clique (sem gastar IA), adiciona e apaga,
/// e agenda/cancela lembretes. Atualiza sozinha quando a ADA muda algo ou quando o tarefas.md é editado à mão.
/// UI feita em código, no mesmo estilo da janela de memórias.
/// </summary>
public class TasksWindow : Window
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly StackPanel _pendingPanel = new();
    private readonly StackPanel _donePanel = new();
    private readonly StackPanel _remindersPanel = new();
    private readonly Expander _doneExpander;
    private readonly TextBlock _lblSummary;
    private readonly TextBox _txtNewTask;
    private readonly TextBox _txtReminder;
    private readonly DatePicker _dateReminder;
    private readonly TextBox _txtTime;
    private readonly ComboBox _cmbRepeat;
    private readonly DispatcherTimer _refreshDebounce;

    private static readonly Brush Accent = Frozen(Color.FromRgb(26, 115, 232));
    private static readonly Brush CardBorder = Frozen(Color.FromRgb(220, 224, 230));
    private static readonly Brush Muted = Frozen(Color.FromRgb(128, 134, 139));
    private static readonly Brush DoneText = Frozen(Color.FromRgb(154, 160, 166));

    private static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    public TasksWindow(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;

        Title = "📝 Tarefas e Lembretes — ADA";
        Width = 560;
        Height = 680;
        MinWidth = 420;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Frozen(Color.FromRgb(248, 249, 250));
        ResizeMode = ResizeMode.CanResizeWithGrip;

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });                       // header
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });  // conteúdo
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });                       // rodapé
        Content = root;

        // ── Cabeçalho ──
        var header = new StackPanel { Margin = new Thickness(20, 16, 20, 8) };
        header.Children.Add(new TextBlock
        {
            Text = "📝 Suas tarefas",
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = Accent
        });
        _lblSummary = new TextBlock { FontSize = 12, Foreground = Muted, Margin = new Thickness(0, 2, 0, 0) };
        header.Children.Add(_lblSummary);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // ── Conteúdo rolável ──
        var content = new StackPanel { Margin = new Thickness(20, 0, 20, 0) };
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content };
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);

        // Nova tarefa
        var addRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _txtNewTask = new TextBox
        {
            Height = 32,
            FontSize = 13,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(6, 0, 6, 0),
            ToolTip = "Escreva a tarefa e aperte Enter. Prazo: termine com 📅 15/11 (ou peça para a ADA: \"pagar o boleto até sexta\")"
        };
        _txtNewTask.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; AddTask(); } };
        addRow.Children.Add(_txtNewTask);
        var btnAdd = PrimaryButton("➕ Anotar");
        btnAdd.Margin = new Thickness(8, 0, 0, 0);
        btnAdd.Click += (s, e) => AddTask();
        Grid.SetColumn(btnAdd, 1);
        addRow.Children.Add(btnAdd);
        content.Children.Add(addRow);

        content.Children.Add(Card(_pendingPanel));

        _doneExpander = new Expander
        {
            Margin = new Thickness(0, 8, 0, 0),
            IsExpanded = false,
            Content = Card(_donePanel)
        };
        content.Children.Add(_doneExpander);

        // ── Lembretes ──
        content.Children.Add(new TextBlock
        {
            Text = "⏰ Lembretes com horário",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = Accent,
            Margin = new Thickness(0, 18, 0, 6)
        });

        var remAdd = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        remAdd.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        remAdd.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(118) });
        remAdd.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(62) });
        remAdd.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _txtReminder = new TextBox
        {
            Height = 30,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(6, 0, 6, 0),
            ToolTip = "Do que a ADA deve te lembrar"
        };
        remAdd.Children.Add(_txtReminder);

        _dateReminder = new DatePicker { SelectedDate = DateTime.Today, Margin = new Thickness(6, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center };
        Grid.SetColumn(_dateReminder, 1);
        remAdd.Children.Add(_dateReminder);

        var suggested = DateTime.Now.AddHours(1);
        _txtTime = new TextBox
        {
            Text = $"{suggested:HH}:00",
            Height = 30,
            Margin = new Thickness(6, 0, 0, 0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = "Hora (HH:mm)"
        };
        _txtTime.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; AddReminder(); } };
        Grid.SetColumn(_txtTime, 2);
        remAdd.Children.Add(_txtTime);

        var btnRem = PrimaryButton("Agendar");
        btnRem.Margin = new Thickness(6, 0, 0, 0);
        btnRem.Click += (s, e) => AddReminder();
        Grid.SetColumn(btnRem, 3);
        remAdd.Children.Add(btnRem);
        content.Children.Add(remAdd);

        var repeatRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        repeatRow.Children.Add(new TextBlock { Text = "🔁 Repetir:", Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 6, 0) });
        _cmbRepeat = new ComboBox { Width = 180, Height = 26, VerticalContentAlignment = VerticalAlignment.Center };
        _cmbRepeat.Items.Add(new ComboBoxItem { Content = "não repete", Tag = null });
        foreach (var (key, label) in ReminderManager.RepeatOptions)
            _cmbRepeat.Items.Add(new ComboBoxItem { Content = label, Tag = key });
        _cmbRepeat.SelectedIndex = 0;
        repeatRow.Children.Add(_cmbRepeat);
        content.Children.Add(repeatRow);

        content.Children.Add(Card(_remindersPanel));
        content.Children.Add(new TextBlock
        {
            Text = "Dica: você também pode só falar com ela — \"me lembra às 15h de ligar pro dentista\".",
            FontSize = 11,
            Foreground = Muted,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 6, 0, 12)
        });

        // ── Rodapé ──
        var footer = new DockPanel { Margin = new Thickness(20, 8, 20, 14), LastChildFill = false };
        var btnMd = LinkButton("📄 Abrir tarefas.md");
        btnMd.Click += (s, e) => OpenPath(_plugin.Space?.TasksFile);
        footer.Children.Add(btnMd);
        var btnFolder = LinkButton("📂 Pasta da ADA");
        btnFolder.Click += (s, e) => OpenPath(_plugin.Space?.Root);
        footer.Children.Add(btnFolder);
        var btnClear = LinkButton("🧹 Limpar concluídas");
        btnClear.Click += (s, e) =>
        {
            if (MessageBox.Show("Apagar todas as tarefas concluídas da lista?", "Limpar concluídas",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                _plugin.Space?.ClearDone();
        };
        footer.Children.Add(btnClear);

        var btnClose = new Button
        {
            Content = "Fechar",
            Width = 90,
            Height = 30,
            Background = Frozen(Color.FromRgb(241, 243, 244)),
            BorderBrush = Brushes.LightGray,
            FontWeight = FontWeights.SemiBold
        };
        btnClose.Click += (s, e) => Close();
        DockPanel.SetDock(btnClose, Dock.Right);
        footer.Children.Add(btnClose);
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        // Atualização ao vivo (eventos podem vir de outras threads e em rajadas → debounce na UI)
        _refreshDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _refreshDebounce.Tick += (s, e) => { _refreshDebounce.Stop(); Refresh(); };

        if (_plugin.Space != null) _plugin.Space.TasksChanged += OnDataChanged;
        if (_plugin.Reminders != null) _plugin.Reminders.Changed += OnDataChanged;
        Closed += (s, e) =>
        {
            if (_plugin.Space != null) _plugin.Space.TasksChanged -= OnDataChanged;
            if (_plugin.Reminders != null) _plugin.Reminders.Changed -= OnDataChanged;
            _refreshDebounce.Stop();
        };
        Activated += (s, e) => Refresh();

        Loaded += (s, e) => _txtNewTask.Focus();
        Refresh();
    }

    private void OnDataChanged()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _refreshDebounce.Stop();
            _refreshDebounce.Start();
        }));
    }

    // ───────────── Ações ─────────────

    private void AddTask()
    {
        string text = _txtNewTask.Text.Trim();
        if (text.Length == 0 || _plugin.Space == null) return;
        _plugin.Space.AddTasks(new[] { text });
        _txtNewTask.Text = "";
        _txtNewTask.Focus();
    }

    private void AddReminder()
    {
        var rem = _plugin.Reminders;
        if (rem == null) return;

        string text = _txtReminder.Text.Trim();
        if (text.Length == 0)
        {
            MessageBox.Show("Escreva do que a ADA deve te lembrar.", "Lembrete", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        string t = _txtTime.Text.Trim().ToLowerInvariant().Replace('h', ':').TrimEnd(':');
        if (!t.Contains(':')) t += ":00";
        if (!DateTime.TryParseExact(t, new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            MessageBox.Show("Hora inválida. Use o formato 15:30.", "Lembrete", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var date = _dateReminder.SelectedDate ?? DateTime.Today;
        var when = date.Date.AddHours(time.Hour).AddMinutes(time.Minute);
        if (when <= DateTime.Now)
        {
            MessageBox.Show("Esse horário já passou.", "Lembrete", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        rem.Add(text, when, (_cmbRepeat.SelectedItem as ComboBoxItem)?.Tag as string);
        _txtReminder.Text = "";
        _cmbRepeat.SelectedIndex = 0;
    }

    private static void OpenPath(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try { Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show($"Não consegui abrir: {ex.Message}"); }
    }

    // ───────────── Renderização ─────────────

    private void Refresh()
    {
        try
        {
            var tasks = _plugin.Space?.LoadTasks() ?? new();
            var pending = tasks.Where(t => !t.Done).ToList();
            var done = tasks.Where(t => t.Done).ToList();
            var reminders = _plugin.Reminders?.GetPending() ?? new();

            _lblSummary.Text = $"{pending.Count} pendente(s) · {done.Count} concluída(s) · {reminders.Count} lembrete(s) agendado(s)";

            _pendingPanel.Children.Clear();
            if (pending.Count == 0) _pendingPanel.Children.Add(EmptyText("Nada pendente por enquanto ✨"));
            foreach (var t in pending) _pendingPanel.Children.Add(TaskRow(t));

            _doneExpander.Header = new TextBlock { Text = $"✔ Concluídas ({done.Count})", FontWeight = FontWeights.SemiBold, Foreground = Muted };
            _donePanel.Children.Clear();
            if (done.Count == 0) _donePanel.Children.Add(EmptyText("Nenhuma concluída ainda."));
            // Mais recentes primeiro
            foreach (var t in Enumerable.Reverse(done)) _donePanel.Children.Add(TaskRow(t));

            _remindersPanel.Children.Clear();
            if (reminders.Count == 0) _remindersPanel.Children.Add(EmptyText("Nenhum lembrete agendado."));
            foreach (var r in reminders) _remindersPanel.Children.Add(ReminderRow(r));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TasksWindow] Erro ao atualizar: {ex.Message}");
        }
    }

    private UIElement TaskRow(AdaSpace.TaskEntry t)
    {
        var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var label = new TextBlock
        {
            Text = t.Text,
            FontSize = 13.5,
            TextWrapping = TextWrapping.Wrap,
            Foreground = t.Done ? DoneText : Brushes.Black,
            TextDecorations = t.Done ? TextDecorations.Strikethrough : null
        };
        var labelPanel = new StackPanel();
        labelPanel.Children.Add(label);
        if (t.Done && t.DoneAt != null)
            labelPanel.Children.Add(new TextBlock { Text = $"feita em {t.DoneAt}", FontSize = 10.5, Foreground = Muted });
        if (!t.Done && t.Due is { } due)
        {
            bool urgent = due.Date <= DateTime.Today;
            labelPanel.Children.Add(new TextBlock
            {
                Text = $"📅 prazo: {AdaSpace.DueLabel(due)}",
                FontSize = 10.5,
                FontWeight = urgent ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = urgent ? Brushes.Firebrick : Muted
            });
        }

        var check = new CheckBox
        {
            IsChecked = t.Done,
            Content = labelPanel,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = Cursors.Hand,
            ToolTip = t.Done ? "Desmarcar (voltar para pendente)" : "Marcar como feita"
        };
        string text = t.Text;
        bool wasDone = t.Done;
        check.Click += (s, e) => _plugin.Space?.SetDone(text, !wasDone);
        row.Children.Add(check);

        var del = SmallIconButton("🗑", "Apagar da lista");
        del.Click += (s, e) => _plugin.Space?.RemoveExact(text, wasDone);
        Grid.SetColumn(del, 1);
        row.Children.Add(del);
        return row;
    }

    private UIElement ReminderRow(ReminderItem r)
    {
        var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        row.Children.Add(new TextBlock
        {
            Text = ReminderManager.FormatWhen(r.DueAt),
            FontWeight = FontWeights.SemiBold,
            Foreground = Accent,
            VerticalAlignment = VerticalAlignment.Center
        });
        var txt = new TextBlock
        {
            Text = r.Repeat == null ? r.Text : $"{r.Text}  🔁 {ReminderManager.RepeatLabel(r.Repeat)}",
            FontSize = 13.5,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(txt, 1);
        row.Children.Add(txt);

        string id = r.Id;
        var cancel = SmallIconButton("✖", "Cancelar lembrete");
        cancel.Click += (s, e) => _plugin.Reminders?.CancelById(id);
        Grid.SetColumn(cancel, 2);
        row.Children.Add(cancel);
        return row;
    }

    // ───────────── Peças visuais ─────────────

    private static Border Card(UIElement child) => new()
    {
        Background = Brushes.White,
        BorderBrush = CardBorder,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 8, 12, 8),
        Child = child
    };

    private static TextBlock EmptyText(string s) => new() { Text = s, Foreground = Muted, FontStyle = FontStyles.Italic, Margin = new Thickness(0, 4, 0, 4) };

    private static Button PrimaryButton(string text) => new()
    {
        Content = text,
        Height = 30,
        Padding = new Thickness(12, 0, 12, 0),
        Background = Accent,
        Foreground = Brushes.White,
        FontWeight = FontWeights.SemiBold,
        BorderThickness = new Thickness(0),
        Cursor = Cursors.Hand
    };

    private static Button LinkButton(string text) => new()
    {
        Content = text,
        Background = Brushes.Transparent,
        BorderThickness = new Thickness(0),
        Foreground = Accent,
        FontWeight = FontWeights.SemiBold,
        Margin = new Thickness(0, 0, 12, 0),
        Cursor = Cursors.Hand
    };

    private static Button SmallIconButton(string icon, string tip) => new()
    {
        Content = icon,
        ToolTip = tip,
        Width = 28,
        Height = 26,
        Margin = new Thickness(6, 0, 0, 0),
        Background = Brushes.Transparent,
        BorderThickness = new Thickness(0),
        Cursor = Cursors.Hand,
        VerticalAlignment = VerticalAlignment.Center
    };
}
