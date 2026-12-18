using System;
using System.Threading.Tasks;
using System.Windows;
using VPet_Simulator.Windows.Interface;

namespace VPetGeminiCompanion;

public class GeminiTalkBox : TalkBox
{
    private readonly VPetGeminiCompanionPlugin _plugin;

    public GeminiTalkBox(VPetGeminiCompanionPlugin plugin) : base(plugin)
    {
        _plugin = plugin;

        Loaded += (s, e) => SetupControls();
        IsVisibleChanged += GeminiTalkBox_IsVisibleChanged;
        SetupControls();
    }

    private void GeminiTalkBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (Visibility == Visibility.Visible)
        {
            // Prepara a conexão com o Gemini enquanto o Rafael digita
            _plugin.Client.WarmUp();
        }

        if (Visibility == Visibility.Visible && tbTalk != null)
        {
            Application.Current?.Dispatcher?.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(() =>
            {
                tbTalk.Focus();
                System.Windows.Input.Keyboard.Focus(tbTalk);
                tbTalk.SelectAll();
            }));
        }
    }

    private void SetupControls()
    {
        try
        {
            if (tbTalk != null)
            {
                tbTalk.PreviewKeyDown -= TbTalk_PreviewKeyDown;
                tbTalk.PreviewKeyDown += TbTalk_PreviewKeyDown;
            }
            if (btnSend != null)
            {
                btnSend.Click -= BtnSend_Click;
                btnSend.Click += BtnSend_Click;
            }
        }
        catch { }
    }

    private void BtnSend_Click(object sender, RoutedEventArgs e)
    {
        _plugin.HotkeyManager.CloseTalkBox();
    }

    private void TbTalk_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            e.Handled = true;
            _plugin.HotkeyManager.CloseTalkBox();
            return;
        }

        if (e.Key == System.Windows.Input.Key.H &&
            (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
        {
            e.Handled = true;
            _plugin.OpenChatHistory();
            return;
        }

        if (e.Key == System.Windows.Input.Key.B &&
            (System.Windows.Input.Keyboard.Modifiers & (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Alt)) == (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Alt))
        {
            e.Handled = true;
            _plugin.HotkeyManager.CloseTalkBox();
            return;
        }

        if (e.Key == System.Windows.Input.Key.Enter && 
            (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Shift) == 0)
        {
            e.Handled = true;
            string text = tbTalk?.Text ?? "";
            if (!string.IsNullOrWhiteSpace(text))
            {
                if (tbTalk != null) tbTalk.Text = "";
                _plugin.HotkeyManager.CloseTalkBox();
                Responded(text);
            }
        }
    }

    public override string APIName => "Gemini AI";

    public override void Setting()
    {
        _plugin.Setting();
    }

    public override async void Responded(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        // Fecha a caixa de escrita imediatamente para não sobrepor o balão de fala
        _plugin.HotkeyManager.CloseTalkBox();

        _plugin.IsUserChatting = true;
        _plugin.LastUserInteractionTime = DateTime.Now;

        // Fala em streaming: o balão começa a digitar assim que o primeiro pedaço da resposta chega
        SpeechSession? speech = null;

        try
        {
            // Registra mensagem do usuário no histórico (gravação em disco é feita em segundo plano)
            _plugin.HistoryManager.AddMessage("user", "Você", text);

            // Garante que o balão de fala fique acima da cabeça
            _plugin.EnsureMessageBarAboveHead();

            // Animação de pensamento no pet enquanto a IA processa
            _plugin.NotifySpeaking();
            DisplayThink();

            string context = _plugin.BuildCurrentStateDescription();
            var relevantMemories = _plugin.Memories.RetrieveRelevantMemories(text, limit: 6);

            speech = _plugin.EmotionManager.BeginSpeech();
            var session = speech;
            _plugin.Thinking.Show(); // "💭 pensando…" se a resposta demorar mais de 0,6 s

            // Mantém o contexto da UI thread (as tools — Spotify, foco de janela, clipboard — dependem disso);
            // a leitura do stream é leve e cada pedaço vai direto para a sessão de fala
            string reply = await _plugin.Client.GenerateReplyAsync(
                _plugin.Config, text, context, relevantMemories, _plugin.Tools,
                onTextDelta: piece =>
                {
                    session.Append(piece);
                    if (session.HasText) _plugin.Thinking.Hide();
                });
            _plugin.Thinking.Hide();

            if (string.IsNullOrWhiteSpace(reply))
            {
                reply = "... (Fiquei sem palavras)";
            }

            // Se nada veio pelo stream (ex: só tools, ou fallback "Prontinho!"), fala o texto final inteiro
            if (!session.HasText)
            {
                session.Append(reply);
            }

            string cleanReply = session.Complete();

            // Registra resposta da IA no histórico (texto limpo sem tags de animação)
            _plugin.HistoryManager.AddMessage("model", _plugin.GetPetName(), cleanReply);

            // Sintetiza a fala com voz
            _ = _plugin.Voice.SpeakAsync(cleanReply);
        }
        catch (Exception ex) when (speech != null && speech.HasText)
        {
            // Erro no meio do stream: mantém o que já foi dito em vez de trocar por mensagem de erro
            Console.WriteLine($"[GeminiTalkBox] Stream interrompido: {ex.Message}");
            string partial = speech.Complete();
            _plugin.HistoryManager.AddMessage("model", _plugin.GetPetName(), partial);
            _ = _plugin.Voice.SpeakAsync(partial);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GeminiTalkBox] Erro detalhado da API: {ex}");
            string friendlyMsg;
            string err = ex.Message;
            // "(503)" com parênteses: o corpo de um 429 traz números soltos ("retry in 16.503s") que casariam com "503"
            if (ex is GeminiClient.OfflineException)
            {
                friendlyMsg = "Tutor, acho que a internet caiu... 🥺 Não consigo falar com a nuvem agora. Quando voltar, me chama de novo?";
            }
            else if (err.Contains("(503)") || err.Contains("high demand") || err.Contains("UNAVAILABLE", StringComparison.OrdinalIgnoreCase))
            {
                friendlyMsg = "Ai, me deu uma tonturinha por conta da sobrecarga nos servidores da nuvem... 🥺 Me dá um minutinho e fala comigo de novo?";
            }
            else if ((err.Contains("429") || err.Contains("quota") || err.Contains("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase))
                     && GeminiClient.IsDailyQuota(err))
            {
                // Cota diária do plano grátis acabou: não adianta "esperar uns segundinhos"
                var wait = GeminiClient.ParseRetryDelay(err);
                string quando = wait is { } w
                    ? (w.TotalHours >= 1 ? $"daqui a umas {Math.Ceiling(w.TotalHours):0} horas" : $"daqui a uns {Math.Max(1, Math.Ceiling(w.TotalMinutes)):0} minutos")
                    : "amanhã";
                friendlyMsg = $"Tutor, acabou a cota de mensagens de hoje do plano grátis do Gemini... 🥺 Ela volta {quando}. Se quiser, dá para usar outra chave nas configurações!";
            }
            else if (err.Contains("429") || err.Contains("quota") || err.Contains("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase))
            {
                var wait = GeminiClient.ParseRetryDelay(err);
                string quanto = wait is { } w && w.TotalSeconds >= 1 ? $"uns {Math.Ceiling(w.TotalSeconds):0} segundinhos" : "alguns segundinhos";
                friendlyMsg = $"Falei rápido demais e bati no limite de mensagens por minuto da API! Espera {quanto} que eu já volto ao normal! ⏳";
            }
            else if (err.Contains("API_KEY_INVALID", StringComparison.OrdinalIgnoreCase) || err.Contains("API key not valid", StringComparison.OrdinalIgnoreCase))
            {
                friendlyMsg = "Tutor, parece que a minha chave de API do Gemini não está válida ou expirou. Dá uma olhadinha nas configurações do mod?";
            }
            else if (err.Contains("timeout", StringComparison.OrdinalIgnoreCase) || err.Contains("canceled", StringComparison.OrdinalIgnoreCase) || err.Contains("tempo limite", StringComparison.OrdinalIgnoreCase) || err.Contains("TaskCanceledException"))
            {
                friendlyMsg = "A conexão com o Gemini demorou um pouquinho além do normal para responder... Vamos tentar de novo? 🌸";
            }
            else
            {
                friendlyMsg = "Ai, me deu um branco por um instante... Me pergunta de novo? 🥺";
            }

            string cleanFriendly = _plugin.EmotionManager.Express(friendlyMsg, overrideEmotion: "desanimada");
            _ = _plugin.Voice.SpeakAsync(cleanFriendly);
        }
        finally
        {
            _plugin.Thinking.Hide();
            _plugin.IsUserChatting = false;
            _plugin.LastUserInteractionTime = DateTime.Now;
        }
    }
}
