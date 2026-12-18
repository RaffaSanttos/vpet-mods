using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace VPetGeminiCompanion;

public class ProactiveLoop : IDisposable
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private CancellationTokenSource? _cts;
    private Task? _loopTask;
    private DateTime _lastProactiveAttempt = DateTime.MinValue;
    private DateTime _lastPauseLog = DateTime.MinValue;

    public ProactiveLoop(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;
    }

    public void Start()
    {
        Stop();
        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => WorkerLoopAsync(_cts.Token));
    }

    public void Stop()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }
    }

    private async Task WorkerLoopAsync(CancellationToken token)
    {
        // Aguarda 15 segundos iniciais após abrir o jogo para não falar imediatamente
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(15), token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        bool retrySoon = false;
        while (!token.IsCancellationRequested)
        {
            try
            {
                // Se a última tentativa foi adiada só porque a pet estava falando, tenta de novo logo
                int intervalSec = retrySoon ? 20 : Math.Max(30, _plugin.Config.ProactiveIntervalSeconds);
                retrySoon = false;
                await Task.Delay(TimeSpan.FromSeconds(intervalSec), token);

                if (!_plugin.Config.EnableProactive || string.IsNullOrWhiteSpace(_plugin.Config.ApiKey))
                {
                    continue;
                }

                // Se o usuário estiver interagindo ou conversou recentemente (nos últimos 90 segundos),
                // NÃO interrompa a conversa com perguntas ou falas de rotina!
                if (_plugin.IsUserChatting || (DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds < 90)
                {
                    continue;
                }

                // Não atropela uma fala em andamento (reação orgânica, resposta ainda sendo digitada, voz)
                if (_plugin.IsSpeaking || SpeechSession.IsBusy)
                {
                    retrySoon = true;
                    continue;
                }

                // Rafael ausente há 30+ min, em app de tela cheia ou numa chamada: ninguém vai ver/ouvir — pula
                if (_plugin.Config.PauseBackgroundWhenBusy)
                {
                    string? reason = SystemMonitor.GetBackgroundPauseReason();
                    if (reason != null)
                    {
                        if ((DateTime.Now - _lastPauseLog).TotalMinutes >= 10)
                        {
                            _lastPauseLog = DateTime.Now;
                            Console.WriteLine($"[ProactiveLoop] Fala proativa pausada: {reason}");
                        }
                        continue;
                    }
                }

                // Modo economia de cota: fala por conta própria só a cada 3× o intervalo (a cota fica para o chat)
                if (QuotaTracker.IsSaving(_plugin.Config) &&
                    (DateTime.Now - _lastProactiveAttempt).TotalSeconds < 3 * Math.Max(30, _plugin.Config.ProactiveIntervalSeconds))
                {
                    continue;
                }
                _lastProactiveAttempt = DateTime.Now;

                string stateDesc = _plugin.BuildCurrentStateDescription();
                var followUps = _plugin.Memories.GetPendingFollowUps(2);
                var pendingMemories = followUps.Count > 0
                    ? followUps
                    : _plugin.Memories.RetrieveRelevantMemories(stateDesc, limit: 3);

                // De vez em quando (≥ 2 h) o foco da fala é uma tarefa pendente do tarefas.md (follow-up tem prioridade)
                string? nudgeTask = null;
                string? focus = followUps.Count == 0 ? _plugin.TaskBuddy.GetProactiveFocus(out nudgeTask) : null;

                // [ADA-5] Fala proativa em streaming para começar a digitar no 1º token (tags [SILENCIO] são retidas pelo SpeechSession)
                var speech = _plugin.EmotionManager.BeginSpeech();
                string thought = await _plugin.Client.GenerateProactiveThoughtAsync(
                    _plugin.Config,
                    stateDesc,
                    pendingMemories,
                    focusHint: focus,
                    onTextDelta: piece =>
                    {
                        if (!_plugin.IsUserChatting && (DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds >= 90)
                        {
                            speech.Append(piece);
                        }
                    });

                if (string.IsNullOrWhiteSpace(thought))
                {
                    speech.Cancel();
                    continue;
                }

                string cleaned = thought.Trim();
                if (cleaned.Contains("[SILENCIO]", StringComparison.OrdinalIgnoreCase) ||
                    cleaned.Contains("[SILÊNCIO]", StringComparison.OrdinalIgnoreCase))
                {
                    // IA optou por não atrapalhar
                    speech.Cancel();
                    continue;
                }

                // Checa novamente se o usuário não iniciou uma mensagem enquanto a IA pensava
                if (_plugin.IsUserChatting || (DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds < 90)
                {
                    speech.Cancel();
                    continue;
                }

                _plugin.NotifySpeaking();
                if (!speech.HasText)
                {
                    speech.Append(cleaned);
                }
                string cleanThought = speech.Complete();

                // Só agora (ela falou de fato) as pendências contam como "sugeridas"
                if (followUps.Count > 0) _plugin.Memories.MarkFollowUpsSuggested(followUps);
                if (nudgeTask != null)
                {
                    _plugin.TaskBuddy.MarkNudged(nudgeTask);
                    Console.WriteLine($"[ProactiveLoop] Lembrou a tarefa pendente: {nudgeTask}");
                }

                // Registra fala espontânea no histórico (texto limpo)
                _plugin.HistoryManager.AddMessage("proactive", _plugin.GetPetName(), cleanThought);

                // Sintetiza voz com o texto limpo
                _ = _plugin.Voice.SpeakAsync(cleanThought);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ProactiveLoop] Erro no loop de proatividade: {ex.Message}");
            }
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
