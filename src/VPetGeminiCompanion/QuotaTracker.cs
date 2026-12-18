using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VPetGeminiCompanion;

/// <summary>
/// Conta as requisições à API do Gemini por dia e por modelo e decide quando entrar no "modo economia".
///
/// Por quê: no plano grátis cada modelo tem um limite diário de requisições (em 2026-11-12 o gemini-3.5-flash
/// tinha 20/dia: quotaId "GenerateRequestsPerDayPerProjectPerModel-FreeTier"). Quando acaba, a ADA fica muda até
/// o dia virar. Tarefas de fundo (fala proativa, reações a eventos, extrator de memória) e o hedge de 4 s
/// (que manda DUAS requisições) gastam a mesma cota do chat.
///
/// - O "dia" da cota é o do horário do Pacífico (é quando o Google zera o limite).
/// - Conta toda requisição enviada (incluindo a 2ª do hedge); 429 não conta (requisição recusada não gasta cota).
/// - O limite diário vem do config (<see cref="CompanionConfig.DailyRequestLimit"/>) ou é APRENDIDO do erro 429 de
///   cota diária (campo "quotaValue"). Sem limite conhecido, a economia só liga depois de um 429 diário do principal.
/// - Modo economia (modelo principal ≥ <see cref="CompanionConfig.QuotaSavingPercent"/>% do limite, ou já esgotado):
///   sem hedge no chat, proativo 3× mais espaçado, só reações orgânicas de carinho/eventos importantes, extrator de
///   memória no máximo a cada 10 min. O chat do Rafael nunca é bloqueado.
/// Gravado em mod/VPetGeminiCompanion/quota_usage.json.
/// </summary>
public static class QuotaTracker
{
    private class Data
    {
        public string Day { get; set; } = "";
        public Dictionary<string, int> Counts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>Limite diário aprendido do erro 429 (vale entre dias).</summary>
        public Dictionary<string, int> Limits { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>Modelos que já deram 429 de cota diária hoje.</summary>
        public List<string> Exhausted { get; set; } = new();
        /// <summary>Histórico curto: dia → total de requisições (últimos 14 dias).</summary>
        public Dictionary<string, int> History { get; set; } = new();
    }

    private static readonly object _lock = new();
    private static Data _data = new();
    private static string _path = "";
    private static bool _wasSaving;

    private static TimeZoneInfo? _pacific;
    private static string Today()
    {
        try
        {
            _pacific ??= TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _pacific).ToString("yyyy-MM-dd");
        }
        catch
        {
            return DateTime.UtcNow.AddHours(-8).ToString("yyyy-MM-dd");
        }
    }

    public static void Init(string modDirectory)
    {
        lock (_lock)
        {
            _path = Path.Combine(modDirectory, "quota_usage.json");
            try
            {
                if (File.Exists(_path))
                {
                    var loaded = JsonSerializer.Deserialize<Data>(File.ReadAllText(_path));
                    if (loaded != null)
                    {
                        _data = loaded;
                        // Dicionários desserializados perdem o comparador: refaz sem diferenciar maiúsculas
                        _data.Counts = new Dictionary<string, int>(_data.Counts ?? new(), StringComparer.OrdinalIgnoreCase);
                        _data.Limits = new Dictionary<string, int>(_data.Limits ?? new(), StringComparer.OrdinalIgnoreCase);
                        _data.Exhausted ??= new();
                        _data.History ??= new();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[QuotaTracker] Erro ao carregar: {ex.Message}");
                _data = new Data();
            }
            RollDayNoLock();
        }
    }

    /// <summary>Virou o dia (Pacífico): guarda o total no histórico e zera as contagens.</summary>
    private static void RollDayNoLock()
    {
        string today = Today();
        if (_data.Day == today) return;
        if (!string.IsNullOrEmpty(_data.Day))
        {
            _data.History[_data.Day] = _data.Counts.Values.Sum();
            foreach (var old in _data.History.Keys.OrderByDescending(k => k).Skip(14).ToList())
                _data.History.Remove(old);
        }
        _data.Day = today;
        _data.Counts.Clear();
        _data.Exhausted.Clear();
        _wasSaving = false;
    }

    /// <summary>Uma requisição foi enviada a <paramref name="model"/>.</summary>
    public static void RecordSent(string model)
    {
        lock (_lock)
        {
            RollDayNoLock();
            _data.Counts[model] = _data.Counts.GetValueOrDefault(model) + 1;
            SaveNoLock();
        }
    }

    /// <summary>A requisição nem chegou ao Google (conexão caiu/sem internet): não gastou cota.</summary>
    public static void RecordNotDelivered(string model)
    {
        lock (_lock)
        {
            RollDayNoLock();
            if (_data.Counts.GetValueOrDefault(model) > 0) _data.Counts[model]--;
            SaveNoLock();
        }
    }

    /// <summary>A requisição voltou 429: não gastou cota. Se foi a cota DIÁRIA, marca o modelo e aprende o limite.</summary>
    public static void RecordRateLimited(string model, string body)
    {
        lock (_lock)
        {
            RollDayNoLock();
            if (_data.Counts.GetValueOrDefault(model) > 0) _data.Counts[model]--;
            if (GeminiClient.IsDailyQuota(body))
            {
                if (!_data.Exhausted.Contains(model, StringComparer.OrdinalIgnoreCase)) _data.Exhausted.Add(model);
                var m = Regex.Match(body, @"""quotaValue""\s*:\s*""?(\d+)");
                if (m.Success && int.TryParse(m.Groups[1].Value, out int limit) && limit > 0)
                    _data.Limits[model] = limit;
                Console.WriteLine($"[QuotaTracker] Cota diária de {model} esgotada (limite {(m.Success ? m.Groups[1].Value : "?")}).");
            }
            SaveNoLock();
        }
    }

    private static int? KnownLimitNoLock(CompanionConfig config, string model)
    {
        if (config.DailyRequestLimit > 0 && string.Equals(model, config.Model, StringComparison.OrdinalIgnoreCase))
            return config.DailyRequestLimit;
        return _data.Limits.TryGetValue(model, out int l) && l > 0 ? l : null;
    }

    /// <summary>Modo economia: o modelo principal está perto do limite diário (ou já esgotou).</summary>
    public static bool IsSaving(CompanionConfig config)
    {
        lock (_lock)
        {
            RollDayNoLock();
            bool saving = IsSavingNoLog(config);
            if (saving && !_wasSaving) Console.WriteLine("[QuotaTracker] Entrando no modo economia de cota.");
            _wasSaving = saving;
            return saving;
        }
    }

    /// <summary>Texto para a janela de configurações.</summary>
    public static string Describe(CompanionConfig config)
    {
        lock (_lock)
        {
            RollDayNoLock();
            var sb = new StringBuilder();
            string primary = config.Model?.Trim() ?? "";
            var models = _data.Counts.Keys
                .Concat(new[] { primary })
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(m => string.Equals(m, primary, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(m => _data.Counts.GetValueOrDefault(m));

            foreach (var m in models)
            {
                int used = _data.Counts.GetValueOrDefault(m);
                int? limit = KnownLimitNoLock(config, m);
                string limitStr = limit is > 0 ? $" de {limit} ({used * 100 / limit.Value}%)" : " (limite ainda desconhecido)";
                string flags = _data.Exhausted.Contains(m, StringComparer.OrdinalIgnoreCase) ? " — ESGOTADO hoje" : "";
                string tag = string.Equals(m, primary, StringComparison.OrdinalIgnoreCase) ? " [principal]" : "";
                sb.AppendLine($"• {m}{tag}: {used} requisições{limitStr}{flags}");
            }

            sb.Append(IsSavingNoLog(config)
                ? "🔋 Modo economia LIGADO: sem requisição dupla no chat, menos falas por conta própria e menos extração de memória."
                : "Modo economia desligado.");
            sb.Append("\nO dia da cota vira à meia-noite do horário do Pacífico (" + ResetTimeLocal() + " no horário daqui).");
            return sb.ToString();
        }
    }

    private static bool IsSavingNoLog(CompanionConfig config)
    {
        string primary = config.Model?.Trim() ?? "";
        if (_data.Exhausted.Contains(primary, StringComparer.OrdinalIgnoreCase)) return true;
        int? limit = KnownLimitNoLock(config, primary);
        int pct = Math.Clamp(config.QuotaSavingPercent, 10, 100);
        return limit is > 0 && _data.Counts.GetValueOrDefault(primary) >= limit.Value * pct / 100.0;
    }

    private static string ResetTimeLocal()
    {
        try
        {
            _pacific ??= TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
            var pacNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _pacific);
            var nextMidnightPac = pacNow.Date.AddDays(1);
            var utc = TimeZoneInfo.ConvertTimeToUtc(nextMidnightPac, _pacific);
            return utc.ToLocalTime().ToString("HH:mm");
        }
        catch { return "?"; }
    }

    private static void SaveNoLock()
    {
        if (string.IsNullOrEmpty(_path)) return;
        try
        {
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, _path, true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[QuotaTracker] Erro ao salvar: {ex.Message}");
        }
    }
}
