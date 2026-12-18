using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VPetGeminiCompanion;

public class MemoryManager : IDisposable
{
    private readonly string _filePath;
    private readonly List<MemoryItem> _memories = new();
    private readonly object _lock = new();

    // Estatísticas de recordação (RecallCount/LastRecalledAt) mudam a cada fala da ADA.
    // Em vez de regravar o arquivo toda vez, marca como "sujo" e grava no máximo 1x por minuto.
    private bool _isDirty;
    private readonly System.Threading.Timer _flushTimer;
    private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(60);

    public event Action? MemoriesChanged;

    private static readonly HashSet<string> PortugueseStopwords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "o", "os", "as", "um", "uma", "uns", "umas", "de", "do", "da", "dos", "das",
        "em", "no", "na", "nos", "nas", "por", "pelo", "pela", "pelos", "pelas", "para", "pra",
        "com", "sem", "sob", "sobre", "e", "ou", "mas", "que", "se", "como", "quando", "onde",
        "quem", "porque", "porquê", "por que", "é", "são", "era", "eram", "foi", "foram",
        "ser", "estar", "tem", "têm", "tinha", "tinham", "ter", "havia", "eu", "tu", "ele", "ela",
        "nós", "você", "vocês", "eles", "elas", "me", "te", "se", "lhe", "nos", "lhes",
        "meu", "minha", "meus", "minhas", "teu", "tua", "teus", "tuas", "seu", "sua", "seus", "suas",
        "esse", "essa", "esses", "essas", "este", "esta", "estes", "estas", "aquele", "aquela",
        "aqueles", "aquelas", "isto", "isso", "aquilo", "já", "não", "sim", "também", "só",
        "apenas", "muito", "mais", "menos", "bem", "mal", "aqui", "ali", "lá", "agora", "depois"
    };

    public MemoryManager(string modDirectory)
    {
        _filePath = Path.Combine(modDirectory, "memories.json");
        Load();
        EnsureDefaultSeedMemories();
        _flushTimer = new System.Threading.Timer(_ => Flush(), null, FlushInterval, FlushInterval);
    }

    /// <summary>
    /// Grava no disco alterações pendentes (estatísticas de recordação). Chamado pelo timer, no Save() e no EndGame().
    /// </summary>
    public void Flush()
    {
        lock (_lock)
        {
            if (_isDirty) SaveNoLock();
        }
    }

    public void Dispose()
    {
        _flushTimer.Dispose();
        Flush();
    }

    private void EnsureDefaultSeedMemories()
    {
        lock (_lock)
        {
            if (_memories.Count == 0)
            {
                _memories.Add(new MemoryItem
                {
                    Fact = "O tutor se chama Rafael e é uma pessoa especial com quem convivo todos os dias.",
                    Category = "perfil",
                    Importance = 5,
                    CreatedAt = DateTime.Now
                });
                _memories.Add(new MemoryItem
                {
                    Fact = "Eu sou ADA, uma companheira de mesa virtual fofa, inteligente e atenciosa, que gosta de ser útil de verdade para o Rafael.",
                    Category = "perfil",
                    Importance = 5,
                    CreatedAt = DateTime.Now
                });
                SaveNoLock();
            }
        }
    }

    public IReadOnlyList<MemoryItem> GetAllMemories()
    {
        lock (_lock)
        {
            return _memories.OrderByDescending(m => m.Importance).ThenByDescending(m => m.CreatedAt).ToList();
        }
    }

    public int Count
    {
        get
        {
            lock (_lock) return _memories.Count;
        }
    }

    public void ApplyExtractionAction(ExtractedMemoryDto item)
    {
        if (item == null) return;
        string action = (item.Action ?? "ADD").Trim().ToUpperInvariant();

        lock (_lock)
        {
            if (action == "DELETE" && !string.IsNullOrWhiteSpace(item.TargetId))
            {
                int removed = _memories.RemoveAll(m => m.Id == item.TargetId);
                if (removed > 0)
                {
                    SaveNoLock();
                    NotifyChanged();
                }
                return;
            }

            if (action == "RESOLVE" && !string.IsNullOrWhiteSpace(item.TargetId))
            {
                var target = _memories.FirstOrDefault(m => m.Id == item.TargetId);
                if (target != null)
                {
                    target.IsFollowUpPending = false;
                    SaveNoLock();
                    NotifyChanged();
                }
                return;
            }

            if (action == "UPDATE" && !string.IsNullOrWhiteSpace(item.TargetId))
            {
                var target = _memories.FirstOrDefault(m => m.Id == item.TargetId);
                if (target != null)
                {
                    if (!string.IsNullOrWhiteSpace(item.Fact))
                        target.Fact = item.Fact.Trim();
                    if (!string.IsNullOrWhiteSpace(item.Category))
                        target.Category = item.Category.Trim().ToLowerInvariant();
                    if (item.Importance > 0)
                        target.Importance = Math.Clamp(item.Importance, 1, 5);

                    target.FollowUpHint = string.IsNullOrWhiteSpace(item.FollowUp) ? null : item.FollowUp.Trim();
                    target.IsFollowUpPending = item.IsFollowUpPending ?? (!string.IsNullOrWhiteSpace(item.FollowUp));
                    target.FollowUpRecalledCount = 0;
                    SaveNoLock();
                    NotifyChanged();
                    return;
                }
            }

            // Fallback para ADD
            if (!string.IsNullOrWhiteSpace(item.Fact))
            {
                AddOrUpdateMemory(
                    item.Fact,
                    item.Category ?? "fato",
                    item.Importance,
                    item.FollowUp,
                    item.IsFollowUpPending ?? (!string.IsNullOrWhiteSpace(item.FollowUp))
                );
            }
        }
    }

    public void AddOrUpdateMemory(string fact, string category = "fato", int importance = 3, string? followUp = null, bool? isFollowUpPending = null)
    {
        if (string.IsNullOrWhiteSpace(fact)) return;
        string cleanFact = fact.Trim();

        lock (_lock)
        {
            // 1. Verifica se já existe um fato muito similar
            var existing = _memories.FirstOrDefault(m => AreFactsSimilar(m.Fact, cleanFact));
            if (existing != null)
            {
                existing.Fact = cleanFact;
                existing.Category = string.IsNullOrWhiteSpace(category) ? existing.Category : category.Trim().ToLowerInvariant();
                existing.Importance = Math.Clamp(importance, 1, 5);
                if (isFollowUpPending.HasValue)
                {
                    existing.IsFollowUpPending = isFollowUpPending.Value;
                }
                if (!string.IsNullOrWhiteSpace(followUp))
                {
                    existing.FollowUpHint = followUp.Trim();
                    existing.IsFollowUpPending = isFollowUpPending ?? true;
                    existing.FollowUpRecalledCount = 0;
                }
                else if (isFollowUpPending == false)
                {
                    existing.IsFollowUpPending = false;
                }
                SaveNoLock();
                NotifyChanged();
                return;
            }

            // 2. Detecção inteligente de superseding / conclusão de projeto ou tarefa
            bool indicatesCompletion = IsCompletionStatement(cleanFact);
            var keywords = ExtractKeywords(cleanFact);

            if (indicatesCompletion)
            {
                // Cancela pendências de memórias anteriores sobre o mesmo assunto
                foreach (var m in _memories)
                {
                    if (AreTopicsRelated(m.Fact, cleanFact, keywords))
                    {
                        m.IsFollowUpPending = false;
                        m.FollowUpHint = null;
                        Console.WriteLine($"[MemoryManager] Pendência anterior cancelada por conclusão: '{m.Fact}'");
                    }
                }
            }

            // 3. Adiciona a nova memória
            bool pending = isFollowUpPending ?? (!string.IsNullOrWhiteSpace(followUp));
            _memories.Add(new MemoryItem
            {
                Fact = cleanFact,
                Category = string.IsNullOrWhiteSpace(category) ? "fato" : category.Trim().ToLowerInvariant(),
                Importance = Math.Clamp(importance, 1, 5),
                FollowUpHint = string.IsNullOrWhiteSpace(followUp) ? null : followUp.Trim(),
                IsFollowUpPending = pending,
                CreatedAt = DateTime.Now
            });

            SaveNoLock();
        }

        NotifyChanged();
    }

    public bool DeleteMemory(string id)
    {
        bool removed = false;
        lock (_lock)
        {
            int index = _memories.FindIndex(m => m.Id == id);
            if (index >= 0)
            {
                _memories.RemoveAt(index);
                removed = true;
                SaveNoLock();
            }
        }

        if (removed) NotifyChanged();
        return removed;
    }

    public void ClearAll()
    {
        lock (_lock)
        {
            _memories.Clear();
            SaveNoLock();
        }
        NotifyChanged();
    }

    public List<MemoryItem> RetrieveRelevantMemories(string contextQuery, int limit = 6)
    {
        if (limit <= 0) return new List<MemoryItem>();

        lock (_lock)
        {
            if (_memories.Count == 0) return new List<MemoryItem>();

            var tokens = ExtractKeywords(contextQuery);
            var scored = new List<(MemoryItem item, double score)>();

            foreach (var mem in _memories)
            {
                double score = 0;

                // Pontuação base de importância (1.0 a 5.0)
                score += mem.Importance * 0.5;

                // Bônus se for perfil fundamental do tutor
                if (mem.Category == "perfil") score += 2.0;

                // Correspondência de palavras-chave por RADICAL (sem acento, sem plural: "músicas" acha "musica")
                // e por SINÔNIMO/ASSUNTO ("música" acha "Spotify", "trampo" acha "trabalho") — ver MemoryStems
                if (tokens.Count > 0)
                {
                    var targetStems = MemoryStems.StemsOf($"{mem.Fact} {mem.Category} {mem.FollowUpHint}");
                    var targetTopics = MemoryStems.TopicsOf(targetStems);
                    int matches = 0;
                    var topicsHit = new HashSet<string>();
                    foreach (var token in tokens)
                    {
                        string stem = MemoryStems.Stem(token);
                        if (targetStems.Contains(stem))
                        {
                            matches++;
                            score += 3.0 * (stem.Length >= 5 ? 1.5 : 1.0);
                        }
                        else if (MemoryStems.TopicOf(stem) is { } topic && targetTopics.Contains(topic) && topicsHit.Add(topic))
                        {
                            // Mesmo assunto, palavra diferente: vale menos que a palavra exata
                            score += 2.0;
                        }
                    }

                    if (matches > 0)
                    {
                        score += matches * 2.0;
                    }
                }

                // Penaliza ligeiramente se foi recordada muito recentemente (para variar lembranças)
                if (mem.LastRecalledAt != DateTime.MinValue)
                {
                    var timeSince = DateTime.Now - mem.LastRecalledAt;
                    if (timeSince.TotalMinutes < 5) score *= 0.8;
                }

                scored.Add((mem, score));
            }

            var result = scored
                .OrderByDescending(s => s.score)
                .Take(limit)
                .Select(s => s.item)
                .ToList();

            // Atualiza timestamp de recordação (gravado depois pelo Flush, não a cada chamada)
            foreach (var item in result)
            {
                item.LastRecalledAt = DateTime.Now;
                item.RecallCount++;
            }
            if (result.Count > 0) _isDirty = true;

            return result;
        }
    }

    /// <summary>
    /// Pendências para a fala proativa. Só consulta: a contagem de "já sugerida" é feita em
    /// MarkFollowUpsSuggested, depois que a ADA de fato falou (antes, um [SILENCIO] também contava
    /// e as pendências morriam sem nunca terem sido perguntadas).
    /// </summary>
    public List<MemoryItem> GetPendingFollowUps(int limit = 3)
    {
        lock (_lock)
        {
            return _memories
                .Where(m => m.IsFollowUpPending && !string.IsNullOrWhiteSpace(m.FollowUpHint))
                .OrderByDescending(m => m.Importance)
                .ThenBy(m => m.CreatedAt)
                .Take(limit)
                .ToList();
        }
    }

    /// <summary>
    /// Registra que essas pendências foram levadas a uma fala. Após 2 sugestões a pendência é encerrada,
    /// para a ADA não ficar insistindo no mesmo assunto.
    /// </summary>
    public void MarkFollowUpsSuggested(IEnumerable<MemoryItem> items)
    {
        bool changed = false;
        lock (_lock)
        {
            foreach (var item in items)
            {
                if (!item.IsFollowUpPending) continue;
                item.FollowUpRecalledCount++;
                changed = true;
                if (item.FollowUpRecalledCount >= 2)
                {
                    item.IsFollowUpPending = false;
                    Console.WriteLine($"[MemoryManager] Pendência '{item.FollowUpHint}' desativada após ser sugerida {item.FollowUpRecalledCount} vezes.");
                }
            }
            if (changed) SaveNoLock();
        }
        if (changed) NotifyChanged();
    }

    private static bool IsCompletionStatement(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        string lower = text.ToLowerInvariant();
        return lower.Contains("concluiu") || 
               lower.Contains("concluído") || 
               lower.Contains("concluída") || 
               lower.Contains("finalizou") || 
               lower.Contains("finalizado") || 
               lower.Contains("terminou") || 
               lower.Contains("terminado") || 
               lower.Contains("pronto") || 
               lower.Contains("acabou") || 
               lower.Contains("completou");
    }

    private static bool AreTopicsRelated(string f1, string f2, HashSet<string>? keywords2 = null)
    {
        var kw1 = ExtractKeywords(f1);
        var kw2 = keywords2 ?? ExtractKeywords(f2);
        if (kw1.Count == 0 || kw2.Count == 0) return false;

        // Palavras genéricas ignoradas na interseção temática
        var generic = new[] { "rafael", "ada", "sistema", "tutor", "coisa", "dia", "projeto" };
        var set1 = new HashSet<string>(kw1, StringComparer.OrdinalIgnoreCase);
        var set2 = new HashSet<string>(kw2, StringComparer.OrdinalIgnoreCase);
        set1.ExceptWith(generic);
        set2.ExceptWith(generic);

        // Se ambos mencionam voz ou lógica ou a mesma tecnologia/ação
        if (kw1.Contains("voz") && kw2.Contains("voz")) return true;

        int common = set1.Count(t => set2.Contains(t));
        return common >= 1;
    }

    public void MarkFollowUpResolved(string id)
    {
        lock (_lock)
        {
            var mem = _memories.FirstOrDefault(m => m.Id == id);
            if (mem != null)
            {
                mem.IsFollowUpPending = false;
                SaveNoLock();
            }
        }
        NotifyChanged();
    }

    private static readonly Regex KeywordRegex = new(@"[\p{L}\p{N}]{3,}", RegexOptions.Compiled);

    private static HashSet<string> ExtractKeywords(string text)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(text)) return result;

        var matches = KeywordRegex.Matches(text.ToLowerInvariant());
        foreach (Match m in matches)
        {
            string word = m.Value;
            if (!PortugueseStopwords.Contains(word))
            {
                result.Add(word);
            }
        }
        return result;
    }

    private static bool AreFactsSimilar(string f1, string f2)
    {
        if (string.Equals(f1, f2, StringComparison.OrdinalIgnoreCase)) return true;

        // Compara por radical: "Rafael gosta de músicas" ≈ "Rafael gosta de musica"
        var tokens1 = new HashSet<string>(ExtractKeywords(f1).Select(MemoryStems.Stem));
        var tokens2 = new HashSet<string>(ExtractKeywords(f2).Select(MemoryStems.Stem));
        if (tokens1.Count == 0 || tokens2.Count == 0) return false;

        int intersection = tokens1.Count(t => tokens2.Contains(t));
        int minSize = Math.Min(tokens1.Count, tokens2.Count);

        return (double)intersection / minSize >= 0.75;
    }

    private void Load()
    {
        lock (_lock)
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    string json = File.ReadAllText(_filePath);
                    var items = JsonSerializer.Deserialize<List<MemoryItem>>(json);
                    if (items != null)
                    {
                        _memories.Clear();
                        _memories.AddRange(items);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MemoryManager] Erro ao carregar memórias: {ex.Message}");
            }
        }
    }

    private void SaveNoLock()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var opts = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(_memories, opts);

            // Grava em arquivo temporário e troca, para não corromper o JSON se o jogo fechar no meio
            string tmp = _filePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _filePath, true);
            _isDirty = false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MemoryManager] Erro ao salvar memórias: {ex.Message}");
        }
    }

    private void NotifyChanged()
    {
        try
        {
            MemoriesChanged?.Invoke();
        }
        catch { }
    }
}
