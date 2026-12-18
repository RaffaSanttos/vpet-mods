using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using VPet_Simulator.Core;

namespace VPetGeminiCompanion;

/// <summary>
/// Sistema de gatilhos orgânicos integrados ao ciclo de vida do VPet.
/// Conecta a IA a eventos como fome, sede, carinho, caminhadas, atividades e animações.
/// </summary>
public class OrganicTriggerSystem : IDisposable
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ConcurrentDictionary<string, DateTime> _cooldowns = new();

    private DateTime _lastSpokenTime = DateTime.MinValue;
    private DateTime _lastStateCheck = DateTime.MinValue;

    // Rastreamento do estado anterior para detectar mudanças repentinas
    private double _prevStrengthFood = -1;
    private double _prevStrengthDrink = -1;
    private double _prevHealth = -1;
    private double _prevFeeling = -1;
    private int _prevLevel = -1;
    private IGameSave.ModeType _prevMode = IGameSave.ModeType.Nomal;

    private bool _isAttached;

    public OrganicTriggerSystem(VPetGeminiCompanionPlugin plugin)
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

                // Eventos de toque do usuário
                main.Event_TouchHead += Main_Event_TouchHead;
                main.Event_TouchBody += Main_Event_TouchBody;

                // Eventos de movimentação e animações
                main.Event_MoveEnd += Main_Event_MoveEnd;
                main.GraphDisplayHandler += Main_GraphDisplayHandler;

                // Eventos de trabalho e estudos
                main.Event_WorkStart += Main_Event_WorkStart;
                main.Event_WorkEnd += Main_Event_WorkEnd;

                // Ciclo lógico para monitorar dados vitais (fome, sede, saúde)
                main.TimeHandle += Main_TimeHandle;

                _isAttached = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[OrganicTriggerSystem] Erro ao anexar gatilhos: {ex.Message}");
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
                    main.Event_TouchHead -= Main_Event_TouchHead;
                    main.Event_TouchBody -= Main_Event_TouchBody;
                    main.Event_MoveEnd -= Main_Event_MoveEnd;
                    main.GraphDisplayHandler -= Main_GraphDisplayHandler;
                    main.Event_WorkStart -= Main_Event_WorkStart;
                    main.Event_WorkEnd -= Main_Event_WorkEnd;
                    main.TimeHandle -= Main_TimeHandle;
                }
                _isAttached = false;
            }
            catch { }
        });
    }

    #region Event Handlers

    private void Main_Event_TouchHead()
    {
        if (!IsAllowed("touch_head", TimeSpan.FromSeconds(22))) return;

        _ = TriggerReactionAsync(
            "O tutor (Rafael) acabou de acariciar e fazer cafuné na sua cabeça com muito carinho.",
            "touch_head"
        );
    }

    private void Main_Event_TouchBody()
    {
        if (!IsAllowed("touch_body", TimeSpan.FromSeconds(25))) return;

        _ = TriggerReactionAsync(
            "O tutor te deu um toque/cutucãozinho carinhoso no corpinho.",
            "touch_body"
        );
    }

    // Frases locais para o fim da caminhada: não vale uma requisição à API (economia de cota)
    private static readonly string[] MoveEndPhrases =
    {
        "[anim:normal] Posição ajustada.",
        "[anim:normal] Daqui eu vejo melhor a sua tela.",
        "[anim:normal] Pronto. Voltando ao trabalho.",
        "[anim:timida] Só esticando as pernas. Pode continuar.",
        "[anim:normal] Novo lugar. Mesma vigilância.",
        "[anim:duvida] Aqui está bom. Não me arraste à toa.",
    };

    private void Main_Event_MoveEnd(GraphHelper.Move move)
    {
        // 25% de chance ao concluir uma caminhada para não falar em todas as pequenas paradas
        if (Random.Shared.NextDouble() > 0.25) return;
        if (!IsAllowed("move_end", TimeSpan.FromSeconds(90))) return;

        // Fala local, sem API: a reação de "parei aqui" é sempre parecida, não precisa do Gemini
        _cooldowns["move_end"] = DateTime.Now;
        _lastSpokenTime = DateTime.Now;
        string text = MoveEndPhrases[Random.Shared.Next(MoveEndPhrases.Length)];
        Application.Current?.Dispatcher?.BeginInvoke(() =>
        {
            try
            {
                _plugin.NotifySpeaking();
                string clean = _plugin.EmotionManager.Express(text);
                _plugin.HistoryManager.AddMessage("organic", _plugin.GetPetName(), clean);
                _ = _plugin.Voice.SpeakAsync(clean);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[OrganicTriggerSystem] Erro na fala local de move_end: {ex.Message}");
            }
        });
    }

    private void Main_GraphDisplayHandler(GraphInfo graph)
    {
        if (graph == null) return;

        // Escalar ou esconder nas laterais
        if (graph.Type == GraphInfo.GraphType.SideHide_Left_Main || 
            graph.Type == GraphInfo.GraphType.SideHide_Right_Main)
        {
            if (IsAllowed("sidehide", TimeSpan.FromSeconds(120)))
            {
                _ = TriggerReactionAsync(
                    "Você escalou a borda lateral da tela e está espiando o Rafael lá do cantinho do monitor.",
                    "sidehide"
                );
            }
        }
        // Indo dormir
        else if (graph.Type == GraphInfo.GraphType.Sleep && graph.Animat == GraphInfo.AnimatType.A_Start)
        {
            if (IsAllowed("sleep", TimeSpan.FromSeconds(180)))
            {
                _ = TriggerReactionAsync(
                    "Você está com sono e se deitando para tirar uma sonequinha relaxante.",
                    "sleep"
                );
            }
        }
    }

    private void Main_Event_WorkStart(GraphHelper.Work work)
    {
        if (work == null) return;
        if (!IsAllowed("work_start", TimeSpan.FromSeconds(30))) return;

        string workName = string.IsNullOrWhiteSpace(work.NameTrans) ? work.Name : work.NameTrans;
        string typeDesc = work.Type switch
        {
            GraphHelper.Work.WorkType.Study => "estudar",
            GraphHelper.Work.WorkType.Play => "brincar/jogar",
            _ => "trabalhar"
        };

        _ = TriggerReactionAsync(
            $"Você acabou de começar a {typeDesc}: '{workName}'.",
            "work_start"
        );
    }

    private void Main_Event_WorkEnd(WorkTimer.FinishWorkInfo info)
    {
        if (!IsAllowed("work_end", TimeSpan.FromSeconds(30))) return;

        string workName = string.IsNullOrWhiteSpace(info.work?.NameTrans) ? (info.work?.Name ?? "atividade") : info.work.NameTrans;
        string reward = info.work?.Type == GraphHelper.Work.WorkType.Work 
            ? $"rendeu ${info.count:F0} de dinheirinho" 
            : $"rendeu {info.count:F0} de EXP";

        _ = TriggerReactionAsync(
            $"Você acabou de concluir a atividade '{workName}', que {reward}!",
            "work_end"
        );
    }

    private void Main_TimeHandle(Main main)
    {
        // Limita a verificação de estado a cada 4 segundos para economizar processamento
        if ((DateTime.Now - _lastStateCheck).TotalSeconds < 4.0) return;
        _lastStateCheck = DateTime.Now;

        // Lembra qual programa o Rafael estava usando antes de clicar na pet/abrir a caixa da ADA
        if (_plugin.Config.ObserveActiveWindow) SystemMonitor.Sample();

        var save = main?.Core?.Save;
        if (save == null) return;

        // Inicialização do estado na primeira execução
        if (_prevStrengthFood < 0)
        {
            _prevStrengthFood = save.StrengthFood;
            _prevStrengthDrink = save.StrengthDrink;
            _prevHealth = save.Health;
            _prevFeeling = save.Feeling;
            _prevLevel = save.Level;
            _prevMode = save.Mode;
            return;
        }

        // 1. Detecção de Comida (alimentou)
        double foodDiff = save.StrengthFood - _prevStrengthFood;
        if (foodDiff >= 8.0 && IsAllowed("feed", TimeSpan.FromSeconds(35)))
        {
            _prevStrengthFood = save.StrengthFood;
            _ = TriggerReactionAsync(
                $"O tutor acabou de te dar comida deliciosa! Sua fome subiu para {save.StrengthFood:F0}/100.",
                "feed"
            );
            return;
        }

        // 2. Detecção de Bebida (bebeu água/suco)
        double drinkDiff = save.StrengthDrink - _prevStrengthDrink;
        if (drinkDiff >= 8.0 && IsAllowed("drink", TimeSpan.FromSeconds(35)))
        {
            _prevStrengthDrink = save.StrengthDrink;
            _ = TriggerReactionAsync(
                $"O tutor acabou de te dar uma bebida refrescante! Sua sede foi saciada ({save.StrengthDrink:F0}/100).",
                "drink"
            );
            return;
        }

        // 3. Fome baixa (ficar com fome)
        if (save.StrengthFood <= 25.0 && _prevStrengthFood > 25.0 && IsAllowed("hunger", TimeSpan.FromMinutes(4)))
        {
            _ = TriggerReactionAsync(
                $"Sua comida/saciedade caiu para {save.StrengthFood:F0}/100. Sua barriguinha está roncando de fome!",
                "hunger"
            );
        }

        // 4. Sede baixa (ficar com sede)
        if (save.StrengthDrink <= 25.0 && _prevStrengthDrink > 25.0 && IsAllowed("thirst", TimeSpan.FromMinutes(4)))
        {
            _ = TriggerReactionAsync(
                $"Sua sede está em {save.StrengthDrink:F0}/100. Você está com a garganta bem sequinha querendo água.",
                "thirst"
            );
        }

        // 5. Saúde baixa ou adoecer
        if (save.Mode == IGameSave.ModeType.Ill && _prevMode != IGameSave.ModeType.Ill && IsAllowed("ill", TimeSpan.FromMinutes(5)))
        {
            _ = TriggerReactionAsync(
                "Você acabou de ficar doentinha de cama. Precisa de carinho e remédio do seu tutor.",
                "ill"
            );
        }
        else if (save.Health <= 40.0 && _prevHealth > 40.0 && IsAllowed("health_low", TimeSpan.FromMinutes(4)))
        {
            _ = TriggerReactionAsync(
                $"Sua saúde caiu para {save.Health:F0}/100. Você não está se sentindo muito bem fisicamente.",
                "health_low"
            );
        }

        // 6. Subir de Nível
        if (save.Level > _prevLevel && _prevLevel > 0 && IsAllowed("levelup", TimeSpan.FromSeconds(15)))
        {
            int newLvl = save.Level;
            _prevLevel = save.Level;
            _ = TriggerReactionAsync(
                $"Parabéns! Você acabou de subir para o Nível {newLvl} no VPet!",
                "levelup"
            );
            return;
        }

        // 7. Tristeza / Desânimo
        if (save.Feeling <= 20.0 && _prevFeeling > 20.0 && IsAllowed("mood_low", TimeSpan.FromMinutes(4)))
        {
            _ = TriggerReactionAsync(
                $"Seu humor caiu para {save.Feeling:F0}/100. Você está tristinha ou carente de atenção.",
                "mood_low"
            );
        }

        // Atualiza registros para próxima verificação
        _prevStrengthFood = save.StrengthFood;
        _prevStrengthDrink = save.StrengthDrink;
        _prevHealth = save.Health;
        _prevFeeling = save.Feeling;
        _prevLevel = save.Level;
        _prevMode = save.Mode;
    }

    #endregion

    private bool IsAllowed(string key, TimeSpan cooldown)
    {
        if (!_plugin.Config.EnableOrganicTriggers)
            return false;

        if (string.IsNullOrWhiteSpace(_plugin.Config.ApiKey))
            return false;

        // Se o usuário estiver interagindo ativamente ou enviou mensagem nos últimos 20 segundos, não interrompe
        if (_plugin.IsUserChatting || (DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds < 20.0)
            return false;

        DateTime now = DateTime.Now;

        // Intervalo global mínimo entre duas falas consecutivas (evita atropelos)
        if ((now - _lastSpokenTime).TotalSeconds < 12.0)
            return false;

        // Não corta uma fala que ainda está sendo digitada (resposta do chat, fala proativa...)
        if (SpeechSession.IsBusy)
            return false;

        if (_cooldowns.TryGetValue(key, out DateTime lastTime))
        {
            if (now - lastTime < cooldown)
                return false;
        }

        // Modo economia de cota: só reage ao carinho do Rafael e a eventos importantes (cada reação é 1 requisição)
        if (!ImportantWhenSaving.Contains(key) && QuotaTracker.IsSaving(_plugin.Config))
            return false;

        // Rafael ausente / em tela cheia / numa chamada: a pet nem é vista — não gasta API (carinho é exceção:
        // se ele tocou na pet, ele está ali)
        if (_plugin.Config.PauseBackgroundWhenBusy && key is not ("touch_head" or "touch_body"))
        {
            string? reason = SystemMonitor.GetBackgroundPauseReason();
            if (reason != null)
            {
                if ((now - _lastPauseLog).TotalMinutes >= 10)
                {
                    _lastPauseLog = now;
                    Console.WriteLine($"[OrganicTriggerSystem] Reações pausadas: {reason}");
                }
                return false;
            }
        }

        return true;
    }

    private DateTime _lastPauseLog = DateTime.MinValue;

    private static readonly HashSet<string> ImportantWhenSaving = new() { "touch_head", "touch_body", "levelup", "ill" };

    private async Task TriggerReactionAsync(string triggerDescription, string cooldownKey)
    {
        // Tenta adquirir a trava; se já houver outra reação em processamento, ignora para não enfileirar
        if (!await _gate.WaitAsync(0)) return;

        try
        {
            _cooldowns[cooldownKey] = DateTime.Now;

            string stateDesc = _plugin.BuildCurrentStateDescription();
            var relevantMemories = _plugin.Memories.RetrieveRelevantMemories(triggerDescription, limit: 3);

            // [ADA-5] Inicia a sessão de fala em streaming para que a reação ao carinho/comida comece no 1º token
            var speech = _plugin.EmotionManager.BeginSpeech();
            string thought = await _plugin.Client.GenerateOrganicReactionAsync(
                _plugin.Config, 
                triggerDescription, 
                stateDesc,
                relevantMemories,
                onTextDelta: piece =>
                {
                    if (!_plugin.IsUserChatting && (DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds >= 20.0)
                    {
                        speech.Append(piece);
                    }
                }
            );

            if (string.IsNullOrWhiteSpace(thought))
            {
                speech.Cancel();
                return;
            }

            string cleaned = thought.Trim();
            if (cleaned.Contains("[SILENCIO]", StringComparison.OrdinalIgnoreCase) ||
                cleaned.Contains("[SILÊNCIO]", StringComparison.OrdinalIgnoreCase))
            {
                speech.Cancel();
                return;
            }

            // Checa novamente antes de concluir para garantir que o usuário não iniciou uma mensagem
            if (_plugin.IsUserChatting || (DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds < 20.0)
            {
                speech.Cancel();
                return;
            }

            _lastSpokenTime = DateTime.Now;
            _plugin.NotifySpeaking();

            if (!speech.HasText)
            {
                speech.Append(cleaned);
            }
            string cleanReaction = speech.Complete();

            // Registra no histórico do chat como fala orgânica (texto limpo)
            _plugin.HistoryManager.AddMessage("organic", _plugin.GetPetName(), cleanReaction);

            // Sintetiza a voz com o texto limpo
            _ = _plugin.Voice.SpeakAsync(cleanReaction);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OrganicTriggerSystem] Erro ao gerar reação orgânica: {ex.Message}");
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        Detach();
        _gate.Dispose();
    }
}
