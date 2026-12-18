using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace VPetGeminiCompanion;

public class SettingsWindow : Window
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly PasswordBox _txtApiKey;
    private readonly TextBox _txtApiKeyVisible;
    private readonly CheckBox _chkShowApiKey;
    private readonly ComboBox _cmbModel;
    private readonly TextBox _txtPrompt;
    private readonly Slider _sliderInterval;
    private readonly TextBlock _lblInterval;
    private readonly CheckBox _chkEnableProactive;
    private readonly CheckBox _chkEnableOrganic;
    private readonly CheckBox _chkWellness;
    private readonly TextBox _txtWaterMin;
    private readonly TextBox _txtStretchMin;
    private readonly CheckBox _chkObserveWindow;
    private readonly CheckBox _chkConfirmDangerous;
    private readonly TextBox _txtDailyLimit;
    private readonly Slider _sliderTemperature;
    private readonly TextBlock _lblTemperature;
    private readonly CheckBox _chkToolsAgentic;
    private readonly CheckBox _chkToolsSpotify;
    private readonly CheckBox _chkToolsTerminal;
    private readonly CheckBox _chkToolsSelfCoding;
    private readonly CheckBox _chkToolsClaude;
    private readonly TextBox _txtClaudeProjects;

    // Voz
    private readonly CheckBox _chkEnableVoice;
    private readonly ComboBox _cmbVoiceEngine;
    private readonly StackPanel _panelAzureVoice;
    private readonly PasswordBox _txtAzureKey;
    private readonly TextBox _txtAzureKeyVisible;
    private readonly CheckBox _chkShowAzureKey;
    private readonly ComboBox _cmbAzureRegion;
    private readonly ComboBox _cmbAzureVoice;
    private readonly StackPanel _panelWindowsVoice;
    private readonly ComboBox _cmbWindowsVoice;
    private readonly Slider _sliderVoiceVolume;
    private readonly TextBlock _lblVoiceVolume;
    private readonly Slider _sliderVoiceSpeed;
    private readonly TextBlock _lblVoiceSpeed;
    private readonly Slider _sliderVoicePitch;
    private readonly TextBlock _lblVoicePitch;

    private readonly TextBlock _statusText;

    public SettingsWindow(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;

        Title = "Configurações da Companheira IA (Gemini)";
        Width = 600;
        Height = 740;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.FromRgb(248, 249, 250));
        ResizeMode = ResizeMode.CanResizeWithGrip;

        var mainScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var root = new StackPanel { Margin = new Thickness(24) };
        mainScroll.Content = root;
        Content = mainScroll;

        // Cabeçalho
        var header = new TextBlock
        {
            Text = "✨ VPet Gemini Companion",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(26, 115, 232)),
            Margin = new Thickness(0, 0, 0, 4)
        };
        root.Children.Add(header);

        var subHeader = new TextBlock
        {
            Text = "Conecte seu VPet ao Google Gemini para agir, conversar e falar de forma autônoma.",
            FontSize = 13,
            Foreground = Brushes.Gray,
            Margin = new Thickness(0, 0, 0, 20)
        };
        root.Children.Add(subHeader);

        // 1. Chave de API Gemini
        root.Children.Add(CreateLabel("Chave de API do Google Gemini:"));
        
        _txtApiKey = new PasswordBox 
        { 
            Password = _plugin.Config.ApiKey, 
            Height = 32, 
            Margin = new Thickness(0, 0, 0, 4),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _txtApiKeyVisible = new TextBox 
        { 
            Text = _plugin.Config.ApiKey, 
            Height = 32, 
            Visibility = Visibility.Collapsed,
            Margin = new Thickness(0, 0, 0, 4),
            VerticalContentAlignment = VerticalAlignment.Center
        };

        _chkShowApiKey = new CheckBox { Content = "Mostrar chave", Margin = new Thickness(0, 0, 0, 8) };
        _chkShowApiKey.Checked += (s, e) =>
        {
            _txtApiKeyVisible.Text = _txtApiKey.Password;
            _txtApiKey.Visibility = Visibility.Collapsed;
            _txtApiKeyVisible.Visibility = Visibility.Visible;
        };
        _chkShowApiKey.Unchecked += (s, e) =>
        {
            _txtApiKey.Password = _txtApiKeyVisible.Text;
            _txtApiKeyVisible.Visibility = Visibility.Collapsed;
            _txtApiKey.Visibility = Visibility.Visible;
        };

        root.Children.Add(_txtApiKey);
        root.Children.Add(_txtApiKeyVisible);
        root.Children.Add(_chkShowApiKey);

        // Botão Obter Chave Gemini
        var btnGetKey = new Button
        {
            Content = "🔗 Obter Chave Grátis no Google AI Studio",
            Height = 28,
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(10, 2, 10, 2),
            Margin = new Thickness(0, 0, 0, 16),
            Cursor = Cursors.Hand
        };
        btnGetKey.Click += (s, e) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://aistudio.google.com/app/apikey",
                    UseShellExecute = true
                });
            }
            catch { }
        };
        root.Children.Add(btnGetKey);

        // 2. Modelo
        root.Children.Add(CreateLabel("Modelo do Gemini:"));
        _cmbModel = new ComboBox { Height = 32, Margin = new Thickness(0, 0, 0, 16) };
        _cmbModel.Items.Add("gemini-3.1-flash-lite");
        _cmbModel.Items.Add("gemini-3.5-flash");
        _cmbModel.Items.Add("gemini-3.6-flash");
        _cmbModel.Items.Add("gemini-3.1-flash-lite-preview");
        _cmbModel.SelectedItem = _plugin.Config.Model;
        if (_cmbModel.SelectedIndex == -1) _cmbModel.SelectedIndex = 0;
        root.Children.Add(_cmbModel);

        // 2.1 Temperatura (criatividade)
        _lblTemperature = new TextBlock
        {
            Text = TemperatureLabel(_plugin.Config.Temperature),
            Margin = new Thickness(0, 0, 0, 4)
        };
        root.Children.Add(_lblTemperature);
        _sliderTemperature = new Slider
        {
            Minimum = 0,
            Maximum = 2,
            SmallChange = 0.05,
            LargeChange = 0.1,
            TickFrequency = 0.05,
            IsSnapToTickEnabled = true,
            Value = Math.Clamp(_plugin.Config.Temperature, 0, 2),
            Margin = new Thickness(0, 0, 0, 16)
        };
        _sliderTemperature.ValueChanged += (s, e) => _lblTemperature.Text = TemperatureLabel((float)e.NewValue);
        root.Children.Add(_sliderTemperature);

        // 3. Proatividade
        _chkEnableProactive = new CheckBox
        {
            Content = "Ativar iniciativa própria periódica (falar sozinho em intervalos)",
            IsChecked = _plugin.Config.EnableProactive,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 6)
        };
        root.Children.Add(_chkEnableProactive);

        _chkEnableOrganic = new CheckBox
        {
            Content = "Ativar reações orgânicas aos eventos do jogo (fome, sede, carinho, caminhada, tarefas)",
            IsChecked = _plugin.Config.EnableOrganicTriggers,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8)
        };
        root.Children.Add(_chkEnableOrganic);

        _chkWellness = new CheckBox
        {
            Content = "💧 Lembrar de beber água e alongar enquanto uso o PC (sem gastar API)",
            IsChecked = _plugin.Config.EnableWellnessReminders,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 4)
        };
        root.Children.Add(_chkWellness);
        var wellRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 0, 0, 8) };
        wellRow.Children.Add(new TextBlock { Text = "Água a cada", VerticalAlignment = VerticalAlignment.Center });
        _txtWaterMin = new TextBox { Text = _plugin.Config.WaterReminderMinutes.ToString(), Width = 40, Margin = new Thickness(6, 0, 4, 0) };
        wellRow.Children.Add(_txtWaterMin);
        wellRow.Children.Add(new TextBlock { Text = "min · alongar a cada", VerticalAlignment = VerticalAlignment.Center });
        _txtStretchMin = new TextBox { Text = _plugin.Config.StretchReminderMinutes.ToString(), Width = 40, Margin = new Thickness(6, 0, 4, 0) };
        wellRow.Children.Add(_txtStretchMin);
        wellRow.Children.Add(new TextBlock { Text = "min de uso", VerticalAlignment = VerticalAlignment.Center });
        root.Children.Add(wellRow);

        _lblInterval = new TextBlock
        {
            Text = $"Intervalo de iniciativa: a cada {_plugin.Config.ProactiveIntervalSeconds / 60.0:0.#} minutos",
            Margin = new Thickness(0, 0, 0, 4)
        };
        root.Children.Add(_lblInterval);

        _sliderInterval = new Slider
        {
            Minimum = 60,
            Maximum = 600,
            SmallChange = 30,
            LargeChange = 60,
            Value = _plugin.Config.ProactiveIntervalSeconds,
            Margin = new Thickness(0, 0, 0, 16)
        };
        _sliderInterval.ValueChanged += (s, e) =>
        {
            int sec = (int)e.NewValue;
            _lblInterval.Text = $"Intervalo de iniciativa: a cada {sec / 60.0:0.#} minutos";
        };
        root.Children.Add(_sliderInterval);

        // 4. Observar Janela Ativa
        _chkObserveWindow = new CheckBox
        {
            Content = "Observar o que estou fazendo no PC (Janela ativa: Jogos, Visual Studio, YouTube...)",
            IsChecked = _plugin.Config.ObserveActiveWindow,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 16)
        };
        root.Children.Add(_chkObserveWindow);

        // 4.0 Segurança e cota da API
        root.Children.Add(new TextBlock
        {
            Text = "🔒 Segurança e 📊 Uso da API",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(26, 115, 232)),
            Margin = new Thickness(0, 4, 0, 4)
        });

        _chkConfirmDangerous = new CheckBox
        {
            Content = "Pedir minha confirmação antes de ações perigosas (terminal, gravar/ler fora das pastas da Ada, " +
                      "recompilar, abrir programa com argumentos)",
            IsChecked = _plugin.Config.ConfirmDangerousTools,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 10)
        };
        // TextBlock dentro do CheckBox para quebrar linha
        _chkConfirmDangerous.Content = new TextBlock { Text = (string)_chkConfirmDangerous.Content, TextWrapping = TextWrapping.Wrap };
        root.Children.Add(_chkConfirmDangerous);

        root.Children.Add(CreateLabel("Ferramentas que a Ada pode usar no computador:"));
        CheckBox ToolFlag(string text, bool value)
        {
            var c = new CheckBox { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, IsChecked = value, Margin = new Thickness(0, 0, 0, 4) };
            root.Children.Add(c);
            return c;
        }
        _chkToolsAgentic = ToolFlag("Abrir programas/sites, escrever no VS Code e digitar na tela (open_application_or_url, open_editor_with_text, type_text)", _plugin.Config.EnableAgenticTools);
        _chkToolsSpotify = ToolFlag("Controlar o Spotify e as teclas de mídia/volume", _plugin.Config.EnableSpotifyControl);
        _chkToolsTerminal = ToolFlag("Rodar comandos no PowerShell (run_terminal_command) — sempre com confirmação", _plugin.Config.EnableTerminalCommands);
        _chkToolsSelfCoding = ToolFlag("Ler/gravar arquivos e recompilar o próprio mod (read_file, write_file, recompile_self)", _plugin.Config.EnableSelfCoding);
        _chkToolsClaude = ToolFlag("Abrir o Claude Code nos projetos abaixo (open_claude_code)", _plugin.Config.EnableClaudeLauncher);

        root.Children.Add(CreateLabel("Projetos do Claude Code (um por linha: apelido = pasta):"));
        _txtClaudeProjects = new TextBox
        {
            Text = string.Join(Environment.NewLine, (_plugin.Config.ClaudeProjects ?? new()).Select(kv => $"{kv.Key} = {kv.Value}")),
            AcceptsReturn = true,
            MinHeight = 56,
            MaxHeight = 140,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 12)
        };
        root.Children.Add(_txtClaudeProjects);

        root.Children.Add(CreateLabel("Uso de hoje (requisições ao Gemini):"));
        var quotaText = new TextBlock
        {
            Text = QuotaTracker.Describe(_plugin.Config),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        };
        root.Children.Add(quotaText);

        root.Children.Add(CreateLabel("Limite diário do modelo principal (0 = descobrir sozinho pelo aviso de cota do Google):"));
        _txtDailyLimit = new TextBox
        {
            Text = _plugin.Config.DailyRequestLimit.ToString(),
            Width = 100,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 4)
        };
        root.Children.Add(_txtDailyLimit);
        root.Children.Add(new TextBlock
        {
            Text = $"Perto de {_plugin.Config.QuotaSavingPercent}% do limite a Ada entra no modo economia: o chat continua " +
                   "normal, mas ela fala menos por conta própria e não manda requisição dupla quando a API demora.",
            FontSize = 12,
            Foreground = Brushes.Gray,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        });

        // 4.0.1 Log
        var logRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        var btnOpenLog = new Button { Content = "📄 Abrir logs\\ada.log", Height = 30, Padding = new Thickness(12, 2, 12, 2), Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Hand };
        btnOpenLog.Click += (s, e) =>
        {
            try { if (File.Exists(AdaLog.LogPath)) Process.Start(new ProcessStartInfo(AdaLog.LogPath) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show($"Não consegui abrir o log: {ex.Message}"); }
        };
        var btnOpenLogDir = new Button { Content = "📁 Pasta de logs", Height = 30, Padding = new Thickness(12, 2, 12, 2), Cursor = Cursors.Hand };
        btnOpenLogDir.Click += (s, e) =>
        {
            try { if (Directory.Exists(AdaLog.LogDirectory)) Process.Start(new ProcessStartInfo(AdaLog.LogDirectory) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show($"Não consegui abrir a pasta: {ex.Message}"); }
        };
        logRow.Children.Add(btnOpenLog);
        logRow.Children.Add(btnOpenLogDir);
        root.Children.Add(logRow);
        root.Children.Add(new TextBox
        {
            Text = AdaLog.Tail(12),
            IsReadOnly = true,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 10.5,
            TextWrapping = TextWrapping.NoWrap,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = 150,
            Background = new SolidColorBrush(Color.FromRgb(240, 240, 240)),
            Margin = new Thickness(0, 0, 0, 16)
        });

        // 4.1 Memória de Longo Prazo
        var memHeader = new TextBlock
        {
            Text = "🧠 Memória de Longo Prazo e Recordações",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(26, 115, 232)),
            Margin = new Thickness(0, 4, 0, 4)
        };
        root.Children.Add(memHeader);

        var memDesc = new TextBlock
        {
            Text = "A Ada extrai e guarda fatos sobre suas preferências, rotinas e compromissos para se lembrar de você com o tempo.",
            FontSize = 12,
            Foreground = Brushes.Gray,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        };
        root.Children.Add(memDesc);

        var btnOpenMemories = new Button
        {
            Content = $"🧠 Ver e Gerenciar Memórias da Ada ({_plugin.Memories.Count} fatos)",
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(14, 2, 14, 2),
            Margin = new Thickness(0, 0, 0, 16),
            Cursor = Cursors.Hand
        };
        btnOpenMemories.Click += (s, e) => _plugin.OpenMemoryManager();
        root.Children.Add(btnOpenMemories);

        // 5. Sintetizador de Voz (TTS)
        var voiceHeader = new TextBlock
        {
            Text = "🗣️ Sintetizador de Voz (Voz Falada)",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(26, 115, 232)),
            Margin = new Thickness(0, 4, 0, 8)
        };
        root.Children.Add(voiceHeader);

        _chkEnableVoice = new CheckBox
        {
            Content = "Ativar voz para a pet (Fala em voz alta quando responde ou pensa)",
            IsChecked = _plugin.Config.EnableVoice,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 10)
        };
        root.Children.Add(_chkEnableVoice);

        var voiceControlsPanel = new StackPanel { Margin = new Thickness(16, 0, 0, 16) };
        _chkEnableVoice.Checked += (s, e) => voiceControlsPanel.Visibility = Visibility.Visible;
        _chkEnableVoice.Unchecked += (s, e) => voiceControlsPanel.Visibility = Visibility.Collapsed;
        voiceControlsPanel.Visibility = _plugin.Config.EnableVoice ? Visibility.Visible : Visibility.Collapsed;

        voiceControlsPanel.Children.Add(CreateLabel("Motor de Voz:"));
        _cmbVoiceEngine = new ComboBox { Height = 32, Margin = new Thickness(0, 0, 0, 12) };
        _cmbVoiceEngine.Items.Add("Microsoft Azure Neural (Brenda - Garotinha Fofa ⭐ Mais recomendada)");
        _cmbVoiceEngine.Items.Add("Google TTS (Voz Clara Web - Online)");
        _cmbVoiceEngine.Items.Add("Windows SAPI (Voz do Sistema - Offline)");

        if (_plugin.Config.VoiceEngine == "WindowsSAPI") _cmbVoiceEngine.SelectedIndex = 2;
        else if (_plugin.Config.VoiceEngine == "GoogleTTS") _cmbVoiceEngine.SelectedIndex = 1;
        else _cmbVoiceEngine.SelectedIndex = 0; // AzureNeural padrão

        voiceControlsPanel.Children.Add(_cmbVoiceEngine);

        // Painel Azure
        _panelAzureVoice = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var azureInfoText = new TextBlock
        {
            Text = "💡 A Microsoft Azure oferece 500.000 caracteres GRÁTIS todo mês.\nA voz BrendaNeural é uma garotinha doce e alegre, ideal para a aparência da Ada.",
            FontSize = 11,
            Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 0, 0, 8),
            TextWrapping = TextWrapping.Wrap
        };
        _panelAzureVoice.Children.Add(azureInfoText);

        _panelAzureVoice.Children.Add(CreateLabel("Chave de Assinatura Azure Speech (Key 1 ou Key 2):"));
        _txtAzureKey = new PasswordBox
        {
            Password = _plugin.Config.AzureSpeechKey,
            Height = 32,
            Margin = new Thickness(0, 0, 0, 4),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _txtAzureKeyVisible = new TextBox
        {
            Text = _plugin.Config.AzureSpeechKey,
            Height = 32,
            Visibility = Visibility.Collapsed,
            Margin = new Thickness(0, 0, 0, 4),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _chkShowAzureKey = new CheckBox { Content = "Mostrar chave Azure", Margin = new Thickness(0, 0, 0, 6) };
        _chkShowAzureKey.Checked += (s, e) =>
        {
            _txtAzureKeyVisible.Text = _txtAzureKey.Password;
            _txtAzureKey.Visibility = Visibility.Collapsed;
            _txtAzureKeyVisible.Visibility = Visibility.Visible;
        };
        _chkShowAzureKey.Unchecked += (s, e) =>
        {
            _txtAzureKey.Password = _txtAzureKeyVisible.Text;
            _txtAzureKeyVisible.Visibility = Visibility.Collapsed;
            _txtAzureKey.Visibility = Visibility.Visible;
        };
        _panelAzureVoice.Children.Add(_txtAzureKey);
        _panelAzureVoice.Children.Add(_txtAzureKeyVisible);
        _panelAzureVoice.Children.Add(_chkShowAzureKey);

        var btnGetAzureKey = new Button
        {
            Content = "🔗 Abrir Portal Azure (Criar Recurso Speech Grátis)",
            Height = 28,
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(10, 2, 10, 2),
            Margin = new Thickness(0, 0, 0, 10),
            Cursor = Cursors.Hand
        };
        btnGetAzureKey.Click += (s, e) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://portal.azure.com/#create/Microsoft.CognitiveServicesSpeechServices",
                    UseShellExecute = true
                });
            }
            catch { }
        };
        _panelAzureVoice.Children.Add(btnGetAzureKey);

        _panelAzureVoice.Children.Add(CreateLabel("Região da Azure (ex: brazilsouth, eastus):"));
        _cmbAzureRegion = new ComboBox { Height = 32, Margin = new Thickness(0, 0, 0, 10), IsEditable = true };
        _cmbAzureRegion.Items.Add("brazilsouth");
        _cmbAzureRegion.Items.Add("eastus");
        _cmbAzureRegion.Items.Add("eastus2");
        _cmbAzureRegion.Items.Add("westus");
        _cmbAzureRegion.Items.Add("westeurope");
        _cmbAzureRegion.Text = string.IsNullOrWhiteSpace(_plugin.Config.AzureSpeechRegion) ? "brazilsouth" : _plugin.Config.AzureSpeechRegion;
        _panelAzureVoice.Children.Add(_cmbAzureRegion);

        _panelAzureVoice.Children.Add(CreateLabel("Voz da Azure:"));
        _cmbAzureVoice = new ComboBox { Height = 32, Margin = new Thickness(0, 0, 0, 10) };
        _cmbAzureVoice.Items.Add("pt-BR-BrendaNeural (Garotinha Fofa / Meiga ⭐)");
        _cmbAzureVoice.Items.Add("pt-BR-ThalitaNeural (Jovem / Animada)");
        _cmbAzureVoice.Items.Add("pt-BR-FranciscaNeural (Natural / Calma)");
        _cmbAzureVoice.Items.Add("pt-BR-GiovannaNeural (Expressiva)");
        _cmbAzureVoice.Items.Add("pt-BR-LeticiaNeural (Suave / Gentil)");
        _cmbAzureVoice.Items.Add("pt-BR-ElzaNeural (Casual)");
        _cmbAzureVoice.Items.Add("pt-BR-YaraNeural (Jovem)");

        // Seleciona voz salva
        int matchIdx = -1;
        for (int i = 0; i < _cmbAzureVoice.Items.Count; i++)
        {
            if (_cmbAzureVoice.Items[i]?.ToString()?.StartsWith(_plugin.Config.AzureVoiceName) == true)
            {
                matchIdx = i;
                break;
            }
        }
        _cmbAzureVoice.SelectedIndex = matchIdx >= 0 ? matchIdx : 0;
        _panelAzureVoice.Children.Add(_cmbAzureVoice);

        // Pitch / Tom
        _lblVoicePitch = new TextBlock
        {
            Text = $"Tom da Voz (Pitch): {_plugin.Config.VoicePitch:+0;-0;0}% ({( _plugin.Config.VoicePitch > 0 ? "Mais agudo/fofinho" : _plugin.Config.VoicePitch < 0 ? "Mais grave" : "Padrão" )})",
            Margin = new Thickness(0, 0, 0, 4)
        };
        _panelAzureVoice.Children.Add(_lblVoicePitch);

        _sliderVoicePitch = new Slider
        {
            Minimum = -20,
            Maximum = 20,
            SmallChange = 1,
            LargeChange = 5,
            Value = _plugin.Config.VoicePitch,
            Margin = new Thickness(0, 0, 0, 12)
        };
        _sliderVoicePitch.ValueChanged += (s, e) =>
        {
            int val = (int)e.NewValue;
            _lblVoicePitch.Text = $"Tom da Voz (Pitch): {val:+0;-0;0}% ({( val > 0 ? "Mais agudo/fofinho" : val < 0 ? "Mais grave" : "Padrão" )})";
        };
        _panelAzureVoice.Children.Add(_sliderVoicePitch);

        voiceControlsPanel.Children.Add(_panelAzureVoice);

        // Painel SAPI
        _panelWindowsVoice = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        _panelWindowsVoice.Children.Add(CreateLabel("Voz do Windows:"));
        _cmbWindowsVoice = new ComboBox { Height = 32 };
        var installedVoices = VoiceSynthesizer.GetInstalledWindowsVoices();
        foreach (var v in installedVoices)
        {
            _cmbWindowsVoice.Items.Add(v);
        }
        if (!string.IsNullOrEmpty(_plugin.Config.WindowsVoiceName) && installedVoices.Contains(_plugin.Config.WindowsVoiceName))
        {
            _cmbWindowsVoice.SelectedItem = _plugin.Config.WindowsVoiceName;
        }
        else if (_cmbWindowsVoice.Items.Count > 0)
        {
            _cmbWindowsVoice.SelectedIndex = 0;
        }
        _panelWindowsVoice.Children.Add(_cmbWindowsVoice);
        voiceControlsPanel.Children.Add(_panelWindowsVoice);

        // Visibilidade conforme o motor
        void UpdateEnginePanels()
        {
            _panelAzureVoice.Visibility = _cmbVoiceEngine.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
            _panelWindowsVoice.Visibility = _cmbVoiceEngine.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
        }
        _cmbVoiceEngine.SelectionChanged += (s, e) => UpdateEnginePanels();
        UpdateEnginePanels();

        // Volume
        _lblVoiceVolume = new TextBlock
        {
            Text = $"Volume da Voz: {_plugin.Config.VoiceVolume}%",
            Margin = new Thickness(0, 0, 0, 4)
        };
        voiceControlsPanel.Children.Add(_lblVoiceVolume);

        _sliderVoiceVolume = new Slider
        {
            Minimum = 0,
            Maximum = 100,
            SmallChange = 5,
            LargeChange = 10,
            Value = _plugin.Config.VoiceVolume,
            Margin = new Thickness(0, 0, 0, 12)
        };
        _sliderVoiceVolume.ValueChanged += (s, e) =>
        {
            _lblVoiceVolume.Text = $"Volume da Voz: {(int)e.NewValue}%";
        };
        voiceControlsPanel.Children.Add(_sliderVoiceVolume);

        // Velocidade
        _lblVoiceSpeed = new TextBlock
        {
            Text = $"Velocidade da Voz: {_plugin.Config.VoiceSpeed} (Normal: 0)",
            Margin = new Thickness(0, 0, 0, 4)
        };
        voiceControlsPanel.Children.Add(_lblVoiceSpeed);

        _sliderVoiceSpeed = new Slider
        {
            Minimum = -10,
            Maximum = 10,
            SmallChange = 1,
            LargeChange = 2,
            Value = _plugin.Config.VoiceSpeed,
            Margin = new Thickness(0, 0, 0, 12)
        };
        _sliderVoiceSpeed.ValueChanged += (s, e) =>
        {
            int val = (int)e.NewValue;
            _lblVoiceSpeed.Text = $"Velocidade da Voz: {val} ({(val == 0 ? "Normal" : val > 0 ? "Mais rápida" : "Mais lenta")})";
        };
        voiceControlsPanel.Children.Add(_sliderVoiceSpeed);

        // Botão Testar Voz
        var btnTestVoice = new Button
        {
            Content = "🔊 Ouvir Teste de Voz",
            Height = 32,
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(14, 2, 14, 2),
            Margin = new Thickness(0, 4, 0, 8),
            Cursor = Cursors.Hand
        };
        btnTestVoice.Click += async (s, e) =>
        {
            btnTestVoice.IsEnabled = false;
            string oldEngine = _plugin.Config.VoiceEngine;
            string oldVoice = _plugin.Config.WindowsVoiceName;
            string oldAzureKey = _plugin.Config.AzureSpeechKey;
            string oldAzureRegion = _plugin.Config.AzureSpeechRegion;
            string oldAzureVoice = _plugin.Config.AzureVoiceName;
            int oldVol = _plugin.Config.VoiceVolume;
            int oldSpeed = _plugin.Config.VoiceSpeed;
            int oldPitch = _plugin.Config.VoicePitch;
            bool oldEnabled = _plugin.Config.EnableVoice;

            try
            {
                _plugin.Config.EnableVoice = true;
                _plugin.Config.VoiceEngine = _cmbVoiceEngine.SelectedIndex == 0 ? "AzureNeural" :
                                            _cmbVoiceEngine.SelectedIndex == 2 ? "WindowsSAPI" : "GoogleTTS";

                _plugin.Config.AzureSpeechKey = GetCurrentAzureKey();
                _plugin.Config.AzureSpeechRegion = _cmbAzureRegion.Text.Trim();
                _plugin.Config.AzureVoiceName = ExtractVoiceName(_cmbAzureVoice.SelectedItem?.ToString());

                _plugin.Config.WindowsVoiceName = _cmbWindowsVoice.SelectedItem?.ToString() ?? "";
                _plugin.Config.VoiceVolume = (int)_sliderVoiceVolume.Value;
                _plugin.Config.VoiceSpeed = (int)_sliderVoiceSpeed.Value;
                _plugin.Config.VoicePitch = (int)_sliderVoicePitch.Value;

                if (_plugin.Config.VoiceEngine == "AzureNeural" && string.IsNullOrWhiteSpace(_plugin.Config.AzureSpeechKey))
                {
                    _statusText.Foreground = Brushes.DarkOrange;
                    _statusText.Text = "Aviso: Nenhuma chave da Azure foi inserida ainda. Tocando voz de exemplo temporária via Google TTS...";
                }

                await _plugin.Voice.SpeakAsync("Olá tutor! Eu sou a Ada. Essa é a minha voz!");
            }
            catch (Exception ex)
            {
                _statusText.Foreground = Brushes.Red;
                _statusText.Text = $"Erro no teste de voz: {ex.Message}";
            }
            finally
            {
                _plugin.Config.EnableVoice = oldEnabled;
                _plugin.Config.VoiceEngine = oldEngine;
                _plugin.Config.AzureSpeechKey = oldAzureKey;
                _plugin.Config.AzureSpeechRegion = oldAzureRegion;
                _plugin.Config.AzureVoiceName = oldAzureVoice;
                _plugin.Config.WindowsVoiceName = oldVoice;
                _plugin.Config.VoiceVolume = oldVol;
                _plugin.Config.VoiceSpeed = oldSpeed;
                _plugin.Config.VoicePitch = oldPitch;
                btnTestVoice.IsEnabled = true;
            }
        };
        voiceControlsPanel.Children.Add(btnTestVoice);

        root.Children.Add(voiceControlsPanel);

        // 6. Personalidade / Prompt
        root.Children.Add(CreateLabel("Personalidade e Instruções (Prompt):"));
        _txtPrompt = new TextBox
        {
            Text = _plugin.Config.SystemPrompt,
            Height = 100,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 16)
        };
        root.Children.Add(_txtPrompt);

        // Status
        _statusText = new TextBlock
        {
            Foreground = Brushes.Gray,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        };
        root.Children.Add(_statusText);

        // Botões de Ação
        var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

        var btnMemories = new Button
        {
            Content = $"🧠 Memórias ({_plugin.Memories.Count})",
            Height = 36,
            Padding = new Thickness(14, 0, 14, 0),
            Margin = new Thickness(0, 0, 10, 0),
            Cursor = Cursors.Hand
        };
        btnMemories.Click += (s, e) =>
        {
            _plugin.OpenMemoryManager();
        };
        buttonPanel.Children.Add(btnMemories);

        var btnHistory = new Button
        {
            Content = "💬 Ver Histórico",
            Height = 36,
            Padding = new Thickness(14, 0, 14, 0),
            Margin = new Thickness(0, 0, 10, 0),
            Cursor = Cursors.Hand
        };
        btnHistory.Click += (s, e) =>
        {
            _plugin.OpenChatHistory();
        };
        buttonPanel.Children.Add(btnHistory);

        var btnTest = new Button
        {
            Content = "⚡ Testar Conexão Gemini",
            Height = 36,
            Padding = new Thickness(14, 0, 14, 0),
            Margin = new Thickness(0, 0, 10, 0)
        };
        btnTest.Click += async (s, e) =>
        {
            string key = GetCurrentApiKey();
            if (string.IsNullOrWhiteSpace(key))
            {
                _statusText.Foreground = Brushes.Red;
                _statusText.Text = "Por favor, digite ou cole sua Chave de API primeiro.";
                return;
            }

            _statusText.Foreground = Brushes.Blue;
            _statusText.Text = "Conectando ao Google Gemini...";
            btnTest.IsEnabled = false;

            string model = _cmbModel.SelectedItem?.ToString() ?? "gemini-3.1-flash-lite";
            var (success, msg) = await _plugin.Client.TestConnectionAsync(key, model);

            btnTest.IsEnabled = true;
            if (success)
            {
                _statusText.Foreground = Brushes.Green;
                _statusText.Text = $"Conexão realizada com sucesso! Resposta da IA: \"{msg}\"";
            }
            else
            {
                _statusText.Foreground = Brushes.Red;
                _statusText.Text = $"Falha na conexão: {msg}";
            }
        };
        buttonPanel.Children.Add(btnTest);

        var btnSave = new Button
        {
            Content = "💾 Salvar Configurações",
            Height = 36,
            Background = new SolidColorBrush(Color.FromRgb(26, 115, 232)),
            Foreground = Brushes.White,
            FontWeight = FontWeights.Bold,
            Padding = new Thickness(16, 0, 16, 0)
        };
        btnSave.Click += (s, e) =>
        {
            _plugin.Config.ApiKey = GetCurrentApiKey();
            _plugin.Config.Model = _cmbModel.SelectedItem?.ToString() ?? "gemini-3.1-flash-lite";
            _plugin.Config.EnableProactive = _chkEnableProactive.IsChecked ?? true;
            _plugin.Config.EnableOrganicTriggers = _chkEnableOrganic.IsChecked ?? true;
            _plugin.Config.ProactiveIntervalSeconds = (int)_sliderInterval.Value;
            _plugin.Config.EnableWellnessReminders = _chkWellness.IsChecked ?? true;
            if (int.TryParse(_txtWaterMin.Text.Trim(), out int waterMin)) _plugin.Config.WaterReminderMinutes = Math.Clamp(waterMin, 15, 240);
            if (int.TryParse(_txtStretchMin.Text.Trim(), out int stretchMin)) _plugin.Config.StretchReminderMinutes = Math.Clamp(stretchMin, 20, 240);
            _plugin.Config.ObserveActiveWindow = _chkObserveWindow.IsChecked ?? true;
            _plugin.Config.ConfirmDangerousTools = _chkConfirmDangerous.IsChecked ?? true;
            if (int.TryParse(_txtDailyLimit.Text.Trim(), out int dailyLimit) && dailyLimit >= 0)
                _plugin.Config.DailyRequestLimit = dailyLimit;
            _plugin.Config.Temperature = (float)Math.Round(_sliderTemperature.Value, 2);
            _plugin.Config.EnableAgenticTools = _chkToolsAgentic.IsChecked ?? true;
            _plugin.Config.EnableSpotifyControl = _chkToolsSpotify.IsChecked ?? true;
            _plugin.Config.EnableTerminalCommands = _chkToolsTerminal.IsChecked ?? true;
            _plugin.Config.EnableSelfCoding = _chkToolsSelfCoding.IsChecked ?? true;
            _plugin.Config.EnableClaudeLauncher = _chkToolsClaude.IsChecked ?? true;
            _plugin.Config.ClaudeProjects = ParseClaudeProjects(_txtClaudeProjects.Text);

            // Salva configurações de Voz
            _plugin.Config.EnableVoice = _chkEnableVoice.IsChecked ?? true;
            _plugin.Config.VoiceEngine = _cmbVoiceEngine.SelectedIndex == 0 ? "AzureNeural" :
                                        _cmbVoiceEngine.SelectedIndex == 2 ? "WindowsSAPI" : "GoogleTTS";

            _plugin.Config.AzureSpeechKey = GetCurrentAzureKey();
            _plugin.Config.AzureSpeechRegion = _cmbAzureRegion.Text.Trim();
            _plugin.Config.AzureVoiceName = ExtractVoiceName(_cmbAzureVoice.SelectedItem?.ToString());

            _plugin.Config.WindowsVoiceName = _cmbWindowsVoice.SelectedItem?.ToString() ?? "";
            _plugin.Config.VoiceVolume = (int)_sliderVoiceVolume.Value;
            _plugin.Config.VoiceSpeed = (int)_sliderVoiceSpeed.Value;
            _plugin.Config.VoicePitch = (int)_sliderVoicePitch.Value;

            _plugin.Config.SystemPrompt = _txtPrompt.Text;

            _plugin.SaveConfig();
            _plugin.Proactive.Start();

            MessageBox.Show("Configurações salvas com sucesso!", "VPet Gemini Companion", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        };
        buttonPanel.Children.Add(btnSave);

        root.Children.Add(buttonPanel);
    }

    private static string TemperatureLabel(float t) =>
        $"Criatividade (temperatura): {t:0.00} — " + (t < 0.4 ? "bem previsível" : t < 0.9 ? "equilibrada" : t < 1.3 ? "criativa" : "bem solta (pode viajar)");

    /// <summary>"apelido = C:\pasta" por linha. Linhas vazias/sem "=" são ignoradas; pasta inexistente também (avisa).</summary>
    private static Dictionary<string, string> ParseClaudeProjects(string text)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var skipped = new List<string>();
        foreach (var raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            int eq = line.IndexOf('=');
            if (eq <= 0) { skipped.Add(line); continue; }
            string alias = line.Substring(0, eq).Trim();
            string dir = line.Substring(eq + 1).Trim().Trim('"');
            if (alias.Length == 0 || dir.Length == 0 || !Directory.Exists(dir)) { skipped.Add(line); continue; }
            dict[alias] = dir;
        }
        if (skipped.Count > 0)
            MessageBox.Show("Ignorei estas linhas dos projetos do Claude (formato errado ou pasta inexistente):\n\n" + string.Join("\n", skipped),
                "Projetos do Claude Code", MessageBoxButton.OK, MessageBoxImage.Warning);
        return dict;
    }

    private string GetCurrentApiKey()
    {
        return (_chkShowApiKey.IsChecked == true ? _txtApiKeyVisible.Text : _txtApiKey.Password).Trim();
    }

    private string GetCurrentAzureKey()
    {
        return (_chkShowAzureKey.IsChecked == true ? _txtAzureKeyVisible.Text : _txtAzureKey.Password).Trim();
    }

    private static string ExtractVoiceName(string? itemText)
    {
        if (string.IsNullOrWhiteSpace(itemText)) return "pt-BR-BrendaNeural";
        int spaceIdx = itemText.IndexOf(' ');
        return spaceIdx > 0 ? itemText.Substring(0, spaceIdx).Trim() : itemText.Trim();
    }

    private static TextBlock CreateLabel(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 4)
        };
    }
}
