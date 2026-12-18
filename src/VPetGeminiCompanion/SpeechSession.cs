using System;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using VPet_Simulator.Core;

namespace VPetGeminiCompanion;

/// <summary>
/// Uma fala da ADA no balão, com digitação fluida.
///
/// Por que existe: o MessageBar do VPet digita 2 caracteres a cada 150 ms (≈13 chars/s, com engasgos),
/// e no modo stream ele enfileira cada atualização com 150 ms de intervalo. Aqui abrimos o balão em modo
/// stream (SayInfoWithStream, sem disparar Event_Update) e escrevemos direto no MessageBar.TText a ~60 fps,
/// com velocidade adaptativa: ~42 chars/s, acelerando para nunca ficar mais de ~2,2 s atrás do texto.
///
/// Recebe o texto aos pedaços (Append, vindo do streaming do Gemini) ou inteiro (Append + Complete),
/// remove tags [anim:...] e escolhe a animação pela primeira tag (ou por sentimento, como antes).
/// </summary>
public class SpeechSession
{
    private static readonly Regex AnimTag = new(@"\[anim:([a-zA-Z0-9_\-]+)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SilenceTag = new(@"\[SIL[EÊ]NCIO\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex MultiSpace = new(@"[ \t]{2,}", RegexOptions.Compiled);

    // Campo privado do MessageBar que guarda o stream sendo exibido: usado para saber quando o balão já é "nosso"
    private static readonly FieldInfo? OldSayStreamField =
        typeof(MessageBar).GetField("oldsaystream", BindingFlags.NonPublic | BindingFlags.Instance);

    private const double BaseCharsPerSecond = 42.0;
    private const double MaxCatchUpSeconds = 2.2;
    private const int DecisionChars = 40;           // Sem tag (ou [anim:normal]), espera ~1 frase para escolher a expressão pelo conteúdo
    private const int DecisionMinSentence = 15;     // ...ou uma frase curta já terminada em . ! ? ;
    private const double BarOpenTimeoutSeconds = 3; // se o balão não abrir, segue sem ele

    private static SpeechSession? _current;

    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly string? _overrideEmotion;
    private readonly object _lock = new();
    private readonly StringBuilder _raw = new();

    private string _target = "";   // texto limpo liberado para exibição (cresce conforme chega)
    private bool _inputDone;
    private bool _started;
    private bool _cancelled;

    // Estado só tocado na UI thread
    private int _revealed;
    private double _carry;
    private double _lastTick;
    private DateTime _startedAt;
    private DateTime _lastNotify = DateTime.MinValue;
    private SayInfoWithStream? _say;
    private DispatcherTimer? _timer;
    private readonly Stopwatch _clock = new();

    public SpeechSession(VPetGeminiCompanionPlugin plugin, string? overrideEmotion = null)
    {
        _plugin = plugin;
        _overrideEmotion = string.IsNullOrWhiteSpace(overrideEmotion) ? null : overrideEmotion.ToLowerInvariant();
    }

    /// <summary>
    /// True se já chegou texto VISÍVEL (não conta uma resposta que até agora é só "[anim:feliz]" ou "[SILENCIO]";
    /// nesses casos quem chamou ainda precisa mandar o texto final, senão o balão ficaria vazio).
    /// </summary>
    public bool HasText
    {
        get { lock (_lock) return _target.Length > 0; }
    }

    /// <summary>True enquanto alguma fala está sendo digitada no balão.</summary>
    public static bool IsBusy => Volatile.Read(ref _current) != null;

    /// <summary>Acrescenta um pedaço do texto bruto (pode conter tags [anim:...]). Thread-safe.</summary>
    public void Append(string delta)
    {
        if (string.IsNullOrEmpty(delta)) return;

        bool shouldStart;
        lock (_lock)
        {
            if (_inputDone) return;
            _raw.Append(delta);
            RecomputeTargetNoLock(final: false);
            shouldStart = !_started && ReadyToDecideNoLock();
        }

        if (shouldStart) StartOnUi();
    }

    /// <summary>
    /// Sinaliza que o texto terminou. Retorna o texto limpo final (sem tags), usado no histórico e na voz.
    /// A digitação continua sozinha até o fim.
    /// </summary>
    public string Complete()
    {
        string final;
        bool shouldStart;
        lock (_lock)
        {
            _inputDone = true;
            RecomputeTargetNoLock(final: true);
            final = _target;
            shouldStart = !_started && final.Length > 0;
        }

        if (shouldStart) StartOnUi();
        return final;
    }

    private void RecomputeTargetNoLock(bool final)
    {
        string rawStr = _raw.ToString();
        string clean = rawStr;

        // [ADA-2] Só executa Regex de tags se houver '[' na string
        if (rawStr.IndexOf('[') >= 0)
        {
            clean = AnimTag.Replace(clean, "");
            clean = SilenceTag.Replace(clean, "");
        }
        if (clean.Contains("  ", StringComparison.Ordinal) || clean.Contains('\t'))
        {
            clean = MultiSpace.Replace(clean, " ");
        }

        if (!final)
        {
            // Segura um possível começo de tag ainda incompleto (ex: "[anim:fel" ou "[SILENC") para não piscar na tela
            int lb = clean.LastIndexOf('[');
            if (lb >= 0 && clean.IndexOf(']', lb) < 0 && clean.Length - lb <= 24)
            {
                clean = clean.Substring(0, lb);
            }
            clean = clean.TrimStart();
        }
        else
        {
            clean = clean.Trim();
        }

        _target = clean;
    }

    private bool ReadyToDecideNoLock()
    {
        if (_target.Length == 0) return false;
        if (_overrideEmotion != null) return true;

        string? tag = TagNoLock();
        if (tag != null && !IsNeutral(tag)) return true;

        // Sem tag ou tag neutra: a expressão sai do conteúdo, então espera a 1ª frase (≈ 0,3–0,6 s a mais no stream)
        if (_inputDone || _target.Length >= DecisionChars) return true;
        return _target.Length >= DecisionMinSentence && _target.IndexOfAny(SentenceEnd) >= DecisionMinSentence - 1;
    }

    private static readonly char[] SentenceEnd = { '.', '!', '?', ';' };
    private static bool IsNeutral(string e) => e is "normal" or "neutra";

    private string? TagNoLock()
    {
        string rawStr = _raw.ToString();
        if (rawStr.IndexOf('[') < 0) return null;
        var m = AnimTag.Match(rawStr);
        return m.Success ? m.Groups[1].Value.ToLowerInvariant() : null;
    }

    private string DecideEmotionNoLock()
    {
        if (_overrideEmotion != null) return _overrideEmotion;
        return EmotionAnimationManager.Reconcile(TagNoLock(), _target);
    }

    private void StartOnUi()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null) return;

        void StartCore()
        {
            string emotion;
            lock (_lock)
            {
                if (_started || _cancelled) return;
                _started = true;
                emotion = DecideEmotionNoLock();
            }

            try
            {
                var main = _plugin.MW?.Main;
                if (main == null) return;

                // Uma fala nova interrompe a anterior (o balão é um só)
                _current?.Cancel();
                _current = this;

                _plugin.EnsureMessageBarAboveHead();
                _plugin.NotifySpeaking();

                string? graph = _plugin.EmotionManager.ResolveGraphForEmotion(emotion);
                Console.WriteLine($"[SpeechSession] Emoção '{emotion}' → gráfico '{graph ?? "SayRnd"}'");

                if (emotion == "comemorando" && !string.IsNullOrEmpty(graph))
                {
                    main.DisplayBLoopingToNomal(graph, 1);
                }

                if (!string.IsNullOrEmpty(graph))
                {
                    _say = new SayInfoWithStream(graph, force: true);
                    main.Say(_say);
                }
                else
                {
                    _say = new SayInfoWithStream();
                    main.SayRnd(_say);
                }

                _startedAt = DateTime.Now;
                _clock.Restart();
                _lastTick = 0;

                _timer = new DispatcherTimer(DispatcherPriority.Render)
                {
                    Interval = TimeSpan.FromMilliseconds(15)
                };
                _timer.Tick += OnTick;
                _timer.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SpeechSession] Erro ao iniciar fala: {ex.Message}");
                Interlocked.CompareExchange(ref _current, null, this);
            }
        }

        if (dispatcher.CheckAccess())
        {
            StartCore();
        }
        else
        {
            dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(StartCore));
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        try
        {
            if (_say == null || _cancelled)
            {
                _timer?.Stop();
                return;
            }

            double now = _clock.Elapsed.TotalSeconds;
            double dt = Math.Min(0.1, now - _lastTick);
            _lastTick = now;

            string target;
            bool inputDone;
            lock (_lock)
            {
                target = _target;
                inputDone = _inputDone;
            }

            // Texto mudou de forma não incremental (raro): ajusta o cursor
            if (_revealed > target.Length) _revealed = target.Length;

            var bar = _plugin.MW?.Main?.MsgBar as MessageBar;
            bool canDriveBar = bar != null && OldSayStreamField != null;
            bool barIsOurs = canDriveBar &&
                             ReferenceEquals(OldSayStreamField!.GetValue(bar), _say) &&
                             bar!.Visibility == Visibility.Visible;

            // Enquanto a animação de início toca, o balão ainda não abriu: espera (até um limite)
            bool canAdvance = !canDriveBar || barIsOurs ||
                              (DateTime.Now - _startedAt).TotalSeconds > BarOpenTimeoutSeconds;

            if (canAdvance && _revealed < target.Length)
            {
                int remaining = target.Length - _revealed;
                double rate = Math.Max(BaseCharsPerSecond, remaining / MaxCatchUpSeconds);
                _carry += rate * dt;
                int n = (int)_carry;

                if (n > 0)
                {
                    _carry -= n;
                    int newRevealed = Math.Min(target.Length, _revealed + n);

                    // Não corta emoji no meio (par substituto)
                    if (newRevealed < target.Length && newRevealed > 0 && char.IsHighSurrogate(target[newRevealed - 1]))
                        newRevealed++;

                    string piece = target.Substring(_revealed, newRevealed - _revealed);
                    _revealed = newRevealed;

                    if (canDriveBar)
                    {
                        // Mantém CurrentText igual ao que já foi exibido (é o que o balão mostra ao abrir)
                        _say.CurrentText.Append(piece);
                        if (barIsOurs) bar!.TText.Text = target.Substring(0, _revealed);
                    }
                    else
                    {
                        // Tema/balão customizado: usa o caminho oficial (mais travado, mas funciona)
                        _say.UpdateText(piece);
                    }
                }
            }

            if ((DateTime.Now - _lastNotify).TotalSeconds > 1)
            {
                _lastNotify = DateTime.Now;
                _plugin.NotifySpeaking();
            }

            if (inputDone && _revealed >= target.Length)
            {
                // Garante o texto final exato e libera o balão para o fechamento normal do VPet
                if (canDriveBar)
                {
                    _say.CurrentText.Clear().Append(target);
                    if (barIsOurs) bar!.TText.Text = target;
                }
                _timer?.Stop();
                _say.FinishGenerate();
                if (barIsOurs) EnsureReadingTime(bar!, target);
                Interlocked.CompareExchange(ref _current, null, this);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SpeechSession] Erro na digitação: {ex.Message}");
            _timer?.Stop();
            Interlocked.CompareExchange(ref _current, null, this);
            try { _say?.FinishGenerate(); } catch { }
        }
    }

    private static readonly FieldInfo? TimeLeftField =
        typeof(MessageBar).GetField("timeleft", BindingFlags.NonPublic | BindingFlags.Instance);

    /// <summary>
    /// No modo stream o VPet deixa o balão aberto só (pontuações×5+10)×200 ms após terminar — metade do modo
    /// normal, curto demais para ler 2–3 frases. Garante ~15 chars/s de leitura + 2 s (entre 4 e 14 s).
    /// O VPet define o próprio valor numa Task logo após FinishGenerate, então ajustamos um pouco depois.
    /// </summary>
    private static void EnsureReadingTime(MessageBar bar, string text)
    {
        if (TimeLeftField == null) return;

        double seconds = Math.Clamp(text.Length / 15.0 + 2.0, 4.0, 14.0);
        int desiredTicks = (int)Math.Ceiling(seconds / 0.2); // EndTimer do MessageBar = 200 ms

        var once = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        once.Tick += (s, e) =>
        {
            once.Stop();
            try
            {
                // Só mexe se o balão ainda estiver mostrando esta fala
                if (bar.Visibility != Visibility.Visible || bar.TText.Text != text) return;
                if (TimeLeftField.GetValue(bar) is int current && current < desiredTicks)
                {
                    TimeLeftField.SetValue(bar, desiredTicks);
                }
            }
            catch { }
        };
        once.Start();
    }

    /// <summary>Interrompe esta fala (chamado quando outra fala começa).</summary>
    public void Cancel()
    {
        lock (_lock)
        {
            _cancelled = true;
            _inputDone = true;
        }
        _timer?.Stop();
        Interlocked.CompareExchange(ref _current, null, this);
        try { _say?.FinishGenerate(); } catch { }
    }
}
