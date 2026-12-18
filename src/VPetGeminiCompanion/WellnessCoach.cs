using System;
using System.Text.RegularExpressions;
using System.Windows.Threading;

namespace VPetGeminiCompanion;

/// <summary>
/// Lembretes de cuidado durante o trabalho (água e alongamento), com frases prontas — sem API.
///
/// Conta só o tempo em que o Rafael está de fato usando o PC (ocioso &lt; 3 min). Uma pausa longa
/// (ocioso ≥ 10 min) zera o alongamento; ≥ 30 min zera os dois. "Bebi água"/"alonguei" no chat também zeram.
/// Não fala por cima de outra fala, com ele digitando para a ADA, nem quando ninguém vai ver
/// (ausente/tela cheia/chamada) — tenta de novo no minuto seguinte.
/// </summary>
public class WellnessCoach
{
    private static readonly string[] WaterPhrases =
    {
        "[anim:normal] Rafael, {0} min sem água. Um copo agora, por favor. 💧",
        "[anim:seria] Hora da água, Rafael. Eu espero. 💧",
        "[anim:normal] Lembrete: hidratação. Faz {0} min. 💧",
        "[anim:seria] Rafael, beba água. Não é sugestão. 💧",
    };
    private static readonly string[] StretchPhrases =
    {
        "[anim:normal] {0} min sentado, Rafael. Levante e se espreguice um pouco.",
        "[anim:seria] Pausa de 1 minuto: ombros, pescoço e costas. Agora, por favor.",
        "[anim:normal] Hora de alongar, Rafael. Seu corpo agradece; eu também.",
        "[anim:seria] Rafael, levante da cadeira. Trinta segundos bastam.",
    };
    private static readonly string[] BothPhrases =
    {
        "[anim:seria] Rafael, {0} min sem pausa. Levante, alongue e pegue um copo d'água. 💧",
        "[anim:normal] Pausa rápida: espreguiçar e beber água. Eu cuido da tela enquanto isso. 💧",
    };

    private static readonly Regex WaterRx = new(@"\b(bebi|tomei|bebendo|tomando|peguei)\b.{0,25}\b(agua|água|copo)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex StretchRx = new(@"\b(alonguei|alongando|espreguicei|espreguiçei|espreguiçando|espreguicando|levantei|dei uma volta|fiz uma pausa)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly object _lock = new();
    private DispatcherTimer? _timer;
    private DateTime _attachedAt;
    private DateTime _lastTick;
    private double _activeSinceWater;   // minutos de uso desde a última água
    private double _activeSinceStretch; // minutos de uso desde a última pausa/alongamento
    private double _activeStreak;       // minutos de uso contínuo (para o contexto da IA)
    private DateTime _lastSpoke = DateTime.MinValue;

    public WellnessCoach(VPetGeminiCompanionPlugin plugin) => _plugin = plugin;

    /// <summary>Chamar na UI thread (GameLoaded).</summary>
    public void Attach()
    {
        if (_timer != null) return;
        _attachedAt = _lastTick = DateTime.Now;
        _plugin.HistoryManager.MessageAdded += OnMessage;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
        _timer.Tick += (s, e) => Tick();
        _timer.Start();
    }

    public void Detach()
    {
        if (_timer == null) return;
        _timer.Stop();
        _timer = null;
        try { _plugin.HistoryManager.MessageAdded -= OnMessage; } catch { }
    }

    private void OnMessage(ChatMessage msg)
    {
        if (msg.Role != "user" || string.IsNullOrWhiteSpace(msg.Text)) return;
        lock (_lock)
        {
            if (WaterRx.IsMatch(msg.Text)) { _activeSinceWater = 0; Console.WriteLine("[Wellness] Rafael disse que bebeu água"); }
            if (StretchRx.IsMatch(msg.Text)) { _activeSinceStretch = 0; Console.WriteLine("[Wellness] Rafael disse que alongou/pausou"); }
        }
    }

    /// <summary>Linha para o contexto da IA (ou null se não há o que dizer).</summary>
    public string? Describe()
    {
        lock (_lock)
        {
            if (_activeStreak < 15) return null;
            return $"Rafael está usando o PC há {(int)_activeStreak} min sem pausa longa; " +
                   $"~{(int)_activeSinceWater} min desde a última água, ~{(int)_activeSinceStretch} min desde o último alongamento.";
        }
    }

    private void Tick()
    {
        try
        {
            var now = DateTime.Now;
            double elapsed = Math.Clamp((now - _lastTick).TotalMinutes, 0, 5);
            _lastTick = now;

            var idle = SystemMonitor.GetIdleTime();
            lock (_lock)
            {
                if (idle.TotalMinutes >= 30) { _activeSinceWater = 0; _activeSinceStretch = 0; _activeStreak = 0; }
                else if (idle.TotalMinutes >= 10) { _activeSinceStretch = 0; _activeStreak = 0; }
                else if (idle.TotalMinutes < 3)
                {
                    _activeSinceWater += elapsed;
                    _activeSinceStretch += elapsed;
                    _activeStreak += elapsed;
                }
            }

            var cfg = _plugin.Config;
            if (!cfg.EnableWellnessReminders) return;
            if ((now - _attachedAt).TotalSeconds < 30) return;
            if ((now - _lastSpoke).TotalMinutes < 5) return;
            if (idle.TotalMinutes >= 3) return; // não está no PC agora
            if (SpeechSession.IsBusy || _plugin.IsUserChatting || _plugin.IsSpeaking) return;
            if ((now - _plugin.LastUserInteractionTime).TotalSeconds < 30) return;
            if (SystemMonitor.GetBackgroundPauseReason() != null) return;

            int waterMin = Math.Max(15, cfg.WaterReminderMinutes);
            int stretchMin = Math.Max(20, cfg.StretchReminderMinutes);

            bool water, stretch;
            int minutes;
            lock (_lock)
            {
                water = _activeSinceWater >= waterMin;
                // Se a água está perto (≥ 75%), junta tudo numa fala só
                stretch = _activeSinceStretch >= stretchMin;
                if (stretch && !water && _activeSinceWater >= waterMin * 0.75) water = true;
                if (water && !stretch && _activeSinceStretch >= stretchMin * 0.75) stretch = true;
                if (!water && !stretch) return;
                minutes = (int)Math.Round(stretch ? _activeSinceStretch : _activeSinceWater);
                if (water) _activeSinceWater = 0;
                if (stretch) _activeSinceStretch = 0;
            }

            var set = water && stretch ? BothPhrases : water ? WaterPhrases : StretchPhrases;
            string text = string.Format(set[Random.Shared.Next(set.Length)], minutes);

            _lastSpoke = now;
            _plugin.NotifySpeaking();
            string clean = _plugin.EmotionManager.Express(text);
            _plugin.HistoryManager.AddMessage("proactive", _plugin.GetPetName(), clean);
            _ = _plugin.Voice.SpeakAsync(clean);
            Console.WriteLine($"[Wellness] Lembrete: {(water ? "água " : "")}{(stretch ? "alongamento" : "")} ({minutes} min)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Wellness] Erro no lembrete de cuidado: {ex.Message}");
        }
    }
}
