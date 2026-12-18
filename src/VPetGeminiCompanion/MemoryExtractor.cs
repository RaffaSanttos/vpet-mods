using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace VPetGeminiCompanion;

public class ExtractedMemoryDto
{
    public string? Action { get; set; } = "ADD"; // "ADD", "UPDATE", "RESOLVE", "DELETE"
    public string? TargetId { get; set; }
    public string? Fact { get; set; }
    public string? Category { get; set; }
    public int Importance { get; set; } = 3;
    public string? FollowUp { get; set; }
    public bool? IsFollowUpPending { get; set; }
}

public class MemoryExtractor : IDisposable
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly object _lock = new();
    private DateTime _lastExtractionTime = DateTime.MinValue;
    private int _unprocessedUserMessagesCount = 0;
    private bool _isExtracting = false;
    private Timer? _idleTimer;

    public MemoryExtractor(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;
    }

    public void Attach()
    {
        _plugin.HistoryManager.MessageAdded += OnMessageAdded;
        _idleTimer = new Timer(OnIdleTimerTick, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
    }

    public void Detach()
    {
        _plugin.HistoryManager.MessageAdded -= OnMessageAdded;
        _idleTimer?.Dispose();
        _idleTimer = null;
    }

    private void OnMessageAdded(ChatMessage msg)
    {
        if (msg.IsUser)
        {
            lock (_lock)
            {
                _unprocessedUserMessagesCount++;
            }
            // Deixa a extração para o momento de ócio (OnIdleTimerTick),
            // garantindo que NUNCA dispute conexão ou cause lentidão no chat ativo.
        }
    }

    private void OnIdleTimerTick(object? state)
    {
        // Só extrai com a conversa parada (≥ 25 s sem mensagem do Rafael e nada sendo gerado): a chamada
        // de memória gasta a mesma cota por minuto da API, e um 429 no meio do chat atrasava a resposta
        // Modo economia de cota: no máximo uma extração a cada 10 min (junta mais conversa por chamada)
        double minGap = QuotaTracker.IsSaving(_plugin.Config) ? 600 : 30;
        if (_unprocessedUserMessagesCount > 0 &&
            (DateTime.Now - _lastExtractionTime).TotalSeconds >= minGap &&
            !_plugin.IsUserChatting &&
            (DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds >= 25)
        {
            _ = TriggerExtractionAsync();
        }
    }

    public async Task TriggerExtractionAsync()
    {
        lock (_lock)
        {
            if (_isExtracting) return;
            if (string.IsNullOrWhiteSpace(_plugin.Config.ApiKey)) return;
            _isExtracting = true;
            _unprocessedUserMessagesCount = 0;
            _lastExtractionTime = DateTime.Now;
        }

        try
        {
            await Task.Run(async () =>
            {
                // Pega as últimas 10 mensagens do histórico
                var allMessages = _plugin.HistoryManager.GetAllMessages();
                if (allMessages.Count == 0) return;

                // No modo economia a extração é mais espaçada: manda mais mensagens para não perder nada
                var recent = allMessages.TakeLast(QuotaTracker.IsSaving(_plugin.Config) ? 24 : 10).ToList();

                var dialogueBuilder = new System.Text.StringBuilder();
                foreach (var m in recent)
                {
                    string speaker = m.IsUser ? "Rafael (Tutor)" : "ADA (Pet)";
                    dialogueBuilder.AppendLine($"{speaker}: {m.Text}");
                }

                // Lista de memórias atuais da ADA para que o modelo saiba o que atualizar ou resolver
                var currentMemories = _plugin.Memories.GetAllMemories();
                var memBuilder = new System.Text.StringBuilder();
                if (currentMemories.Count > 0)
                {
                    foreach (var m in currentMemories)
                    {
                        string pendingStr = m.IsFollowUpPending && !string.IsNullOrWhiteSpace(m.FollowUpHint)
                            ? $"[PENDÊNCIA: '{m.FollowUpHint}']"
                            : "[Sem pendências]";
                        memBuilder.AppendLine($"- ID: \"{m.Id}\" | Categoria: {m.Category} | Fato: \"{m.Fact}\" | {pendingStr}");
                    }
                }
                else
                {
                    memBuilder.AppendLine("(Nenhuma memória registrada ainda)");
                }

                string prompt = 
                    "Você é o módulo de memória de longo prazo da ADA (companheira virtual do Rafael).\n" +
                    "Sua missão é manter as memórias da ADA sobre o Rafael precisas, sem contradições e sem repetir perguntas sobre coisas que ele já respondeu ou concluiu!\n\n" +
                    "MEMÓRIAS ATUAIS DA ADA:\n" +
                    memBuilder.ToString() + "\n\n" +
                    "DIÁLOGO RECENTE:\n" +
                    dialogueBuilder.ToString() + "\n\n" +
                    "AÇÕES DISPONÍVEIS:\n" +
                    "1. \"UPDATE\": Se uma memória existente foi atualizada, teve progresso, mudou de estado ou foi CONCLUÍDA/FINALIZADA pelo Rafael (ex: projeto de voz concluído, tarefa terminada, preferência atualizada).\n" +
                    "   Informe 'targetId', 'fact' com o estado atualizado (ex: 'Rafael concluiu o projeto de voz para a ADA com sucesso'), 'category', 'importance' (1-5), e coloque 'isFollowUpPending': false e 'followUp': null.\n" +
                    "2. \"RESOLVE\": Se a ADA tinha um assunto/pergunta pendente sobre uma memória existente e o Rafael já falou sobre isso ou concluiu.\n" +
                    "   Informe 'targetId' e defina 'isFollowUpPending': false.\n" +
                    "3. \"ADD\": Se o Rafael revelou um fato novo, preferência, rotina ou plano que ainda não consta nas memórias.\n" +
                    "   Informe 'fact' na 3ª pessoa, 'category' ('perfil', 'preferencia', 'rotina', 'plano', 'fato'), 'importance' (1-5), 'followUp' (pergunta futura ou null), e 'isFollowUpPending' (true se houver followUp pendente).\n" +
                    "4. \"DELETE\": Se uma memória existente for totalmente incorreta, duplicada ou obsoleta.\n" +
                    "   Informe 'targetId'.\n\n" +
                    "Se o diálogo recente não contiver fatos novos, mudanças de estado ou conclusões, retorne uma lista vazia: []\n\n" +
                    "Retorne APENAS o JSON puro com a lista de objetos, no formato:\n" +
                    "[\n" +
                    "  {\n" +
                    "    \"action\": \"UPDATE\",\n" +
                    "    \"targetId\": \"ID_DA_MEMORIA\",\n" +
                    "    \"fact\": \"Rafael concluiu o projeto de implementação de voz para a ADA.\",\n" +
                    "    \"category\": \"fato\",\n" +
                    "    \"importance\": 5,\n" +
                    "    \"followUp\": null,\n" +
                    "    \"isFollowUpPending\": false\n" +
                    "  }\n" +
                    "]";

                string response = await _plugin.Client.GenerateMemoryExtractionAsync(_plugin.Config, prompt);
                if (string.IsNullOrWhiteSpace(response)) return;

                var extractedItems = ParseExtractedMemories(response);
                if (extractedItems.Count > 0)
                {
                    foreach (var item in extractedItems)
                    {
                        _plugin.Memories.ApplyExtractionAction(item);
                        Console.WriteLine($"[MemoryExtractor] Ação executada: {item.Action} (ID: {item.TargetId ?? "novo"}) - {item.Fact}");
                    }
                }
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MemoryExtractor] Erro na extração de memória: {ex.Message}");
            // Falhou (ex: 503/429): tenta de novo num próximo ciclo em vez de perder essas mensagens
            lock (_lock) _unprocessedUserMessagesCount++;
        }
        finally
        {
            lock (_lock)
            {
                _isExtracting = false;
            }
        }
    }

    private static List<ExtractedMemoryDto> ParseExtractedMemories(string response)
    {
        var result = new List<ExtractedMemoryDto>();
        try
        {
            string clean = response.Trim();
            // Remove markdown tags de bloco de código ```json ... ``` se houver
            clean = Regex.Replace(clean, @"^```(?:json)?\s*", "", RegexOptions.Multiline);
            clean = Regex.Replace(clean, @"\s*```$", "", RegexOptions.Multiline).Trim();

            int startIndex = clean.IndexOf('[');
            int endIndex = clean.LastIndexOf(']');
            if (startIndex >= 0 && endIndex > startIndex)
            {
                clean = clean.Substring(startIndex, endIndex - startIndex + 1);
            }

            // Tolera "importance": "4" (string) — antes um único número entre aspas fazia perder a lista inteira
            var opts = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
            };
            var list = JsonSerializer.Deserialize<List<ExtractedMemoryDto>>(clean, opts);
            if (list != null)
            {
                result.AddRange(list);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MemoryExtractor] Erro ao fazer parse do JSON: {ex.Message}\nResposta bruta: {response}");
        }

        return result;
    }

    public void Dispose()
    {
        Detach();
    }
}
