using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;

namespace VPetGeminiCompanion;

public class ReminderItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
    public string Text { get; set; } = "";
    public DateTime DueAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool Fired { get; set; }
    /// <summary>Último disparo (nos recorrentes também — eles nunca ficam com Fired = true).</summary>
    public DateTime? FiredAt { get; set; }
    /// <summary>null = uma vez só; "daily", "weekdays" (seg–sex), "weekly", "monthly".</summary>
    public string? Repeat { get; set; }
}

/// <summary>
/// Lembretes com horário ("me lembra às 15h de ligar pro dentista"), salvos em ada/lembretes.json.
/// Um DispatcherTimer confere a cada 10 s; no horário a ADA fala sozinha (texto fixo, sem depender da API —
/// o lembrete dispara mesmo sem internet ou sem cota). Lembretes que venceram com o jogo fechado são avisados
/// ao abrir. Funciona mesmo com o loop proativo e os gatilhos orgânicos desligados.
/// </summary>
public class ReminderManager : IDisposable
{
    private readonly string _filePath;
    private readonly object _lock = new();
    private readonly List<ReminderItem> _items = new();
    private DispatcherTimer? _timer;
    private Func<ReminderItem, bool>? _fire;
    private DateTime _lastFire = DateTime.MinValue;

    /// <summary>Algo mudou (adicionado, cancelado, disparado). Pode vir de qualquer thread.</summary>
    public event Action? Changed;

    public ReminderManager(string adaFolder)
    {
        _filePath = Path.Combine(adaFolder, "lembretes.json");
        Load();
    }

    // ───────────── Persistência ─────────────

    private void Load()
    {
        lock (_lock)
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    var list = JsonSerializer.Deserialize<List<ReminderItem>>(File.ReadAllText(_filePath, Encoding.UTF8));
                    if (list != null) _items.AddRange(list);
                }
                // Disparados há mais de 7 dias não servem para nada
                _items.RemoveAll(r => r.Fired && r.FiredAt is { } f && (DateTime.Now - f).TotalDays > 7);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Reminders] Erro ao carregar lembretes: {ex.Message}");
            }
        }
    }

    private void SaveNoLock()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            string tmp = _filePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_items, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            File.Move(tmp, _filePath, true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Reminders] Erro ao salvar lembretes: {ex.Message}");
        }
    }

    private void RaiseChanged()
    {
        try { Changed?.Invoke(); } catch { }
    }

    // ───────────── Consulta / edição ─────────────

    public List<ReminderItem> GetPending()
    {
        lock (_lock) return _items.Where(r => !r.Fired).OrderBy(r => r.DueAt).Select(Clone).ToList();
    }

    private static ReminderItem Clone(ReminderItem r) => new()
    {
        Id = r.Id, Text = r.Text, DueAt = r.DueAt, CreatedAt = r.CreatedAt, Fired = r.Fired, FiredAt = r.FiredAt, Repeat = r.Repeat
    };

    public ReminderItem Add(string text, DateTime dueAt, string? repeat = null)
    {
        var item = new ReminderItem { Text = Clean(text), DueAt = dueAt, Repeat = NormalizeRepeat(repeat) };
        // "Dias úteis às 8h" pedido num sábado: o 1º não pode cair no fim de semana
        if (item.Repeat == "weekdays" && item.DueAt.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            item.DueAt = NextWeekday(item.DueAt);
        lock (_lock)
        {
            _items.Add(item);
            SaveNoLock();
        }
        RaiseChanged();
        return Clone(item);
    }

    public bool CancelById(string id)
    {
        bool removed;
        lock (_lock)
        {
            removed = _items.RemoveAll(r => r.Id == id && !r.Fired) > 0;
            if (removed) SaveNoLock();
        }
        if (removed) RaiseChanged();
        return removed;
    }

    /// <summary>Cancela por número (na ordem de GetPending) ou por parte do texto. Devolve a mensagem para a IA.</summary>
    public string Cancel(string target)
    {
        var pending = GetPending();
        if (pending.Count == 0) return "Não há lembretes agendados.";
        target = (target ?? "").Trim();

        List<ReminderItem> picked;
        var nums = Regex.Matches(target, @"\d+").Select(m => int.Parse(m.Value)).ToList();
        if (nums.Count > 0 && Regex.Replace(target, @"[\d#,;\s]|\be\b", "").Length == 0)
        {
            if (nums.Any(n => n < 1 || n > pending.Count)) return $"Número inválido.\n\n{FormatPending()}";
            picked = nums.Distinct().Select(n => pending[n - 1]).ToList();
        }
        else
        {
            string q = Norm(target);
            picked = pending.Where(r => Norm(r.Text).Contains(q) || (q.Length > 0 && q.Contains(Norm(r.Text)))).ToList();
            if (picked.Count == 0)
            {
                var qw = Words(target);
                picked = pending.Where(r => Words(r.Text).Count(w => qw.Contains(w)) >= Math.Max(1, (qw.Count + 1) / 2)).ToList();
            }
            if (picked.Count == 0) return $"Não achei lembrete parecido com \"{target}\".\n\n{FormatPending()}";
            if (picked.Count > 1) return $"Achei mais de um: {string.Join(" | ", picked.Select(Describe))}. Qual (use o número)?\n\n{FormatPending()}";
        }

        foreach (var r in picked) CancelById(r.Id);
        return $"Cancelado(s): {string.Join(" | ", picked.Select(Describe))}.";
    }

    public string FormatPending()
    {
        var pending = GetPending();
        if (pending.Count == 0) return "LEMBRETES: nenhum agendado.";
        var sb = new StringBuilder($"LEMBRETES AGENDADOS ({pending.Count}):\n");
        for (int i = 0; i < pending.Count; i++) sb.AppendLine($"{i + 1}. {Describe(pending[i])}");
        return sb.ToString().TrimEnd();
    }

    /// <summary>Resumo para o contexto de todo prompt (null se não houver).</summary>
    public string? PendingSummary(int max = 5)
    {
        var pending = GetPending();
        if (pending.Count == 0) return null;
        string more = pending.Count > max ? $" (+{pending.Count - max})" : "";
        return string.Join("; ", pending.Take(max).Select(Describe)) + more;
    }

    public static string Describe(ReminderItem r) =>
        r.Repeat == null ? $"{FormatWhen(r.DueAt)} — {r.Text}" : $"{FormatWhen(r.DueAt)} — {r.Text} (🔁 {RepeatLabel(r.Repeat)})";

    // ───────────── Recorrência / adiar ─────────────

    public static readonly (string Key, string Label)[] RepeatOptions =
    {
        ("daily", "todo dia"), ("weekdays", "dias úteis (seg–sex)"), ("weekly", "toda semana"), ("monthly", "todo mês")
    };

    public static string RepeatLabel(string? repeat) =>
        RepeatOptions.FirstOrDefault(o => o.Key == repeat).Label ?? "";

    /// <summary>Aceita as chaves e palavras em pt ("todo dia", "diario", "dias uteis", "semanal", "mensal"...). Desconhecido → null.</summary>
    public static string? NormalizeRepeat(string? s)
    {
        string n = Norm(s ?? "").Replace("-", " ").Replace("_", " ");
        if (n.Length == 0 || n is "none" or "nao" or "nunca" or "once" or "uma vez") return null;
        if (n.Contains("weekday") || n.Contains("util") || n.Contains("uteis") || n.Contains("seg") && n.Contains("sex")) return "weekdays";
        if (n.Contains("daily") || n.Contains("dia") || n.Contains("diari")) return "daily";
        if (n.Contains("week") || n.Contains("seman")) return "weekly";
        if (n.Contains("month") || n.Contains("mes") || n.Contains("mensal")) return "monthly";
        return null;
    }

    /// <summary>Próxima ocorrência de um recorrente, sempre depois de <paramref name="after"/> (pula as que passaram com o jogo fechado).</summary>
    public static DateTime NextOccurrence(DateTime due, string repeat, DateTime after)
    {
        var next = due;
        for (int guard = 0; guard < 2000 && next <= after; guard++)
        {
            next = repeat switch
            {
                "weekdays" => NextWeekday(next),
                "weekly" => next.AddDays(7),
                "monthly" => next.AddMonths(1),
                _ => next.AddDays(1)
            };
        }
        return next;
    }

    private static DateTime NextWeekday(DateTime d)
    {
        do d = d.AddDays(1); while (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
        return d;
    }

    /// <summary>
    /// "Me lembra de novo em 10 min": cria um lembrete avulso com o mesmo texto. Sem alvo → o último que tocou
    /// (nas últimas 3 h). Devolve a mensagem para a IA.
    /// </summary>
    public string Snooze(string? target, double minutes)
    {
        if (minutes <= 0) minutes = 10;
        ReminderItem? src;
        lock (_lock)
        {
            var recent = _items.Where(r => r.FiredAt is { } f && (DateTime.Now - f).TotalHours < 3)
                               .OrderByDescending(r => r.FiredAt).ToList();
            string q = Norm(target ?? "");
            src = q.Length == 0
                ? recent.FirstOrDefault()
                : recent.FirstOrDefault(r => Norm(r.Text).Contains(q) || q.Contains(Norm(r.Text)))
                  ?? _items.Where(r => !r.Fired).FirstOrDefault(r => Norm(r.Text).Contains(q));
        }
        if (src == null)
        {
            if (string.IsNullOrWhiteSpace(target)) return "Nenhum lembrete tocou nas últimas horas para adiar. Pergunte ao Rafael do que lembrar (ou use action 'add').";
            return $"Não achei lembrete parecido com \"{target}\" para adiar. Use action 'add' com text e in_minutes.";
        }
        var item = Add(src.Text, DateTime.Now.AddMinutes(minutes));
        return $"Adiado: {Describe(item)}.";
    }

    /// <summary>"hoje às 15:00", "amanhã às 09:30", "sex 15/11 às 09:00".</summary>
    public static string FormatWhen(DateTime when)
    {
        var pt = new CultureInfo("pt-BR");
        string hora = when.ToString("HH:mm");
        if (when.Date == DateTime.Today) return $"hoje às {hora}";
        if (when.Date == DateTime.Today.AddDays(1)) return $"amanhã às {hora}";
        if (when.Date < DateTime.Today) return $"{when:dd/MM} às {hora}";
        return $"{when.ToString("ddd", pt).TrimEnd('.')} {when:dd/MM} às {hora}";
    }

    /// <summary>
    /// Interpreta o horário pedido pela IA: in_minutes (relativo) ou "AAAA-MM-DD HH:mm" / "dd/MM HH:mm" / "HH:mm".
    /// Só hora e já passou hoje → amanhã.
    /// </summary>
    public static bool TryParseWhen(string? at, double? inMinutes, out DateTime when, out string error)
    {
        error = "";
        when = default;
        if (inMinutes is > 0)
        {
            when = DateTime.Now.AddMinutes(inMinutes.Value);
            return true;
        }

        string s = (at ?? "").Trim().ToLowerInvariant().Replace("às", "").Replace("as ", "").Trim();
        if (s.Length == 0) { error = "Faltou dizer quando (at ou in_minutes)."; return false; }

        // "15h", "15h30", "9h05"
        s = Regex.Replace(s, @"\b(\d{1,2})h(\d{2})?\b", m => $"{m.Groups[1].Value}:{(m.Groups[2].Success ? m.Groups[2].Value : "00")}");

        var pt = new CultureInfo("pt-BR");
        string[] full = { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd H:mm",
                          "dd/MM/yyyy HH:mm", "dd/MM/yyyy H:mm", "d/M/yyyy H:mm" };
        if (DateTime.TryParseExact(s, full, pt, DateTimeStyles.AllowWhiteSpaces, out when)) return true;

        string[] noYear = { "dd/MM HH:mm", "d/M H:mm", "dd/MM H:mm" };
        if (DateTime.TryParseExact(s, noYear, pt, DateTimeStyles.AllowWhiteSpaces, out var d))
        {
            when = new DateTime(DateTime.Today.Year, d.Month, d.Day, d.Hour, d.Minute, 0);
            if (when < DateTime.Now.AddDays(-1)) when = when.AddYears(1);
            return true;
        }

        string[] timeOnly = { "HH:mm", "H:mm" };
        if (DateTime.TryParseExact(s, timeOnly, pt, DateTimeStyles.AllowWhiteSpaces, out var t))
        {
            when = DateTime.Today.AddHours(t.Hour).AddMinutes(t.Minute);
            if (when <= DateTime.Now) when = when.AddDays(1);
            return true;
        }

        if (DateTime.TryParse(s, pt, DateTimeStyles.AllowWhiteSpaces, out when)) return true;

        error = $"Não entendi o horário \"{at}\". Use 'AAAA-MM-DD HH:mm' ou in_minutes.";
        return false;
    }

    // ───────────── Disparo ─────────────

    /// <summary>
    /// Começa a conferir (chamar na UI thread, no GameLoaded). fire devolve false se não deu para falar agora
    /// (ex: outra fala sendo digitada) — tenta de novo no próximo ciclo.
    /// </summary>
    public void Start(Func<ReminderItem, bool> fire)
    {
        _fire = fire;
        _timer?.Stop();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        _timer.Tick += (s, e) => Check();
        _timer.Start();
    }

    private void Check()
    {
        if (_fire == null) return;
        // Dois lembretes no mesmo minuto: um de cada vez, com tempo para ler
        if ((DateTime.Now - _lastFire).TotalSeconds < 12) return;

        ReminderItem? due;
        lock (_lock) due = _items.Where(r => !r.Fired && r.DueAt <= DateTime.Now).OrderBy(r => r.DueAt).FirstOrDefault();
        if (due == null) return;

        bool spoke;
        try { spoke = _fire(Clone(due)); }
        catch (Exception ex) { Console.WriteLine($"[Reminders] Erro ao disparar: {ex.Message}"); spoke = true; }
        if (!spoke) return;

        _lastFire = DateTime.Now;
        lock (_lock)
        {
            due.FiredAt = DateTime.Now;
            if (due.Repeat != null)
            {
                // Recorrente: reagenda para a próxima ocorrência futura (as perdidas com o jogo fechado tocam uma vez só)
                due.DueAt = NextOccurrence(due.DueAt, due.Repeat, DateTime.Now);
                Console.WriteLine($"[Reminders] Recorrente '{due.Text}' → próximo {due.DueAt:dd/MM HH:mm}");
            }
            else
            {
                due.Fired = true;
            }
            SaveNoLock();
        }
        RaiseChanged();
    }

    public void Dispose()
    {
        _timer?.Stop();
        _timer = null;
    }

    // ───────────── util ─────────────

    private static string Clean(string s)
    {
        s = (s ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        return s.Length > 200 ? s.Substring(0, 199) + "…" : s;
    }

    private static string Norm(string s)
    {
        var d = (s ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
    }

    private static HashSet<string> Words(string s) => new(Regex.Matches(Norm(s), @"[a-z0-9]{3,}").Select(m => m.Value));
}
