using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace VPetGeminiCompanion;

/// <summary>
/// Liga a lista de tarefas do Rafael (ada/tarefas.md) à personalidade da ADA:
///
/// - <see cref="GetProactiveFocus"/>: de vez em quando (≥ 2 h entre lembretes, das 8h às 23h) o ProactiveLoop pede
///   para ela lembrar com carinho de UMA tarefa pendente, alternando entre elas (a lembrada há mais tempo primeiro).
///   Só conta como lembrada se ela de fato falou (<see cref="MarkNudged"/>).
/// - Comemoração local, sem API: quando uma tarefa é riscada pela janela 📝 ou à mão no .md, ela comemora com uma
///   frase pronta. Riscada pelo chat não (a própria resposta do chat já comemora).
/// </summary>
public class TaskCompanion
{
    private static readonly TimeSpan NudgeInterval = TimeSpan.FromHours(2);

    private static readonly string[] CelebratePhrases =
    {
        "[anim:feliz] \"{0}\" concluída. Uma a menos.",
        "[anim:feliz] Registrado: \"{0}\" feita. Bom trabalho. ✔️",
        "[anim:normal] \"{0}\" riscada. Próxima?",
        "[anim:feliz] \"{0}\" resolvida. Assim eu gosto.",
    };
    private static readonly string[] CelebrateManyPhrases =
    {
        "[anim:feliz] {0} tarefas concluídas de uma vez. Eficiente.",
        "[anim:feliz] {0} tarefas a menos. Agora uma pausa e um copo d'água.",
    };

    private readonly VPetGeminiCompanionPlugin _plugin;
    private readonly object _lock = new();
    private HashSet<string> _doneSnapshot = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTime> _lastNudgedTask = new(StringComparer.Ordinal);
    private DateTime _lastNudge;
    private DispatcherTimer? _debounce;
    private bool _attached;

    public TaskCompanion(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;
        // Não lembra de tarefa logo que o jogo abre: o 1º lembrete pode sair ~30 min depois
        _lastNudge = DateTime.Now - NudgeInterval + TimeSpan.FromMinutes(30);
    }

    /// <summary>Chamar na UI thread (GameLoaded).</summary>
    public void Attach()
    {
        if (_attached || _plugin.Space == null) return;
        lock (_lock) _doneSnapshot = DoneSet();
        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _debounce.Tick += (s, e) => { _debounce!.Stop(); CheckNewlyDone(); };
        _plugin.Space.TasksChanged += OnTasksChanged;

        LoadDueNotified();
        _attachedAt = DateTime.Now;
        _dueTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
        _dueTimer.Tick += (s, e) => CheckDueDates();
        _dueTimer.Start();
        _attached = true;
    }

    public void Detach()
    {
        if (!_attached) return;
        if (_plugin.Space != null) _plugin.Space.TasksChanged -= OnTasksChanged;
        _debounce?.Stop();
        _dueTimer?.Stop();
        _attached = false;
    }

    // ───────────── Avisos de prazo (sem API) ─────────────

    private DispatcherTimer? _dueTimer;
    private DateTime _attachedAt;
    // "texto|AAAA-MM-DD|tipo" já avisados (tipo: amanha, hoje, venceu). Gravado em ada/.prazos_avisados.json
    private HashSet<string> _dueNotified = new(StringComparer.Ordinal);

    private string? DueNotifiedFile => _plugin.Space == null ? null : System.IO.Path.Combine(_plugin.Space.Root, ".prazos_avisados.json");

    private void LoadDueNotified()
    {
        try
        {
            var f = DueNotifiedFile;
            if (f != null && System.IO.File.Exists(f))
                _dueNotified = new HashSet<string>(
                    System.Text.Json.JsonSerializer.Deserialize<List<string>>(System.IO.File.ReadAllText(f)) ?? new(),
                    StringComparer.Ordinal);
        }
        catch (Exception ex) { Console.WriteLine($"[TaskCompanion] Erro ao ler avisos de prazo: {ex.Message}"); }
    }

    private void SaveDueNotified(List<AdaSpace.TaskEntry> pending)
    {
        try
        {
            var f = DueNotifiedFile;
            if (f == null) return;
            // Esquece avisos de tarefas que não estão mais pendentes (ou mudaram de prazo)
            var alive = new HashSet<string>(pending.Where(t => t.Due != null).Select(t => $"{t.Text}|{t.Due:yyyy-MM-dd}|"), StringComparer.Ordinal);
            _dueNotified.RemoveWhere(k => !alive.Any(a => k.StartsWith(a, StringComparison.Ordinal)));
            System.IO.File.WriteAllText(f, System.Text.Json.JsonSerializer.Serialize(_dueNotified.ToList()));
        }
        catch (Exception ex) { Console.WriteLine($"[TaskCompanion] Erro ao gravar avisos de prazo: {ex.Message}"); }
    }

    /// <summary>
    /// A cada minuto: tarefa com prazo amanhã (a partir das 18h), hoje (a partir das 9h) ou vencida (1 vez) → fala
    /// local. Várias do mesmo tipo viram uma fala só. Não fala por cima de outra fala, com o Rafael digitando nem
    /// quando ninguém vai ver (ausente/tela cheia/chamada) — nesses casos tenta no minuto seguinte.
    /// </summary>
    private void CheckDueDates()
    {
        try
        {
            if (_plugin.Space == null) return;
            if ((DateTime.Now - _attachedAt).TotalSeconds < 20) return; // balão ainda não está pronto ao abrir
            if (SpeechSession.IsBusy || _plugin.IsUserChatting || _plugin.IsSpeaking) return;
            if ((DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds < 30) return;
            if (SystemMonitor.GetBackgroundPauseReason() != null) return;

            var now = DateTime.Now;
            var pending = _plugin.Space.LoadTasks().Where(t => !t.Done && t.Due != null).ToList();
            if (pending.Count == 0) return;

            string Key(AdaSpace.TaskEntry t, string kind) => $"{t.Text}|{t.Due:yyyy-MM-dd}|{kind}";
            var today = DateTime.Today;

            var overdue = now.Hour >= 9 ? pending.Where(t => t.Due!.Value.Date < today && !_dueNotified.Contains(Key(t, "venceu"))).ToList() : new();
            var dueToday = now.Hour >= 9 ? pending.Where(t => t.Due!.Value.Date == today && !_dueNotified.Contains(Key(t, "hoje"))).ToList() : new();
            var dueTomorrow = now.Hour >= 18 ? pending.Where(t => t.Due!.Value.Date == today.AddDays(1) && !_dueNotified.Contains(Key(t, "amanha"))).ToList() : new();

            string? text = null;
            List<AdaSpace.TaskEntry> batch;
            string kind;
            if (dueToday.Count > 0)
            {
                batch = dueToday; kind = "hoje";
                text = batch.Count == 1
                    ? $"[anim:seria] 📅 Rafael, hoje vence: {Short(batch[0].Text)}. Quer ajuda?"
                    : $"[anim:duvida] 📅 Rafa, hoje vence o prazo de {batch.Count} tarefas: {string.Join("; ", batch.Take(3).Select(t => Short(t.Text)))}{(batch.Count > 3 ? "…" : "")}.";
            }
            else if (overdue.Count > 0)
            {
                batch = overdue; kind = "venceu";
                text = batch.Count == 1
                    ? $"[anim:seria] 📅 O prazo de \"{Short(batch[0].Text)}\" passou ({batch[0].Due:dd/MM}). Faço agora ou mudo a data?"
                    : $"[anim:duvida] 📅 Tem {batch.Count} tarefas com prazo vencido: {string.Join("; ", batch.Take(3).Select(t => Short(t.Text)))}{(batch.Count > 3 ? "…" : "")}. Revemos as datas?";
            }
            else if (dueTomorrow.Count > 0)
            {
                batch = dueTomorrow; kind = "amanha";
                text = batch.Count == 1
                    ? $"[anim:normal] 📅 Aviso: amanhã vence {Short(batch[0].Text)}."
                    : $"[anim:pensando] 📅 Amanhã vencem {batch.Count} tarefas: {string.Join("; ", batch.Take(3).Select(t => Short(t.Text)))}{(batch.Count > 3 ? "…" : "")}.";
            }
            else return;

            foreach (var t in batch) _dueNotified.Add(Key(t, kind));
            // Quem já recebeu "hoje" não precisa do "amanhã" atrasado (jogo aberto só no dia)
            if (kind == "hoje") foreach (var t in batch) _dueNotified.Add(Key(t, "amanha"));
            SaveDueNotified(_plugin.Space.LoadTasks().Where(t => !t.Done).ToList());

            _plugin.NotifySpeaking();
            string clean = _plugin.EmotionManager.Express(text);
            _plugin.HistoryManager.AddMessage("proactive", _plugin.GetPetName(), clean);
            _ = _plugin.Voice.SpeakAsync(clean);
            Console.WriteLine($"[TaskCompanion] Aviso de prazo ({kind}): {batch.Count} tarefa(s)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TaskCompanion] Erro ao conferir prazos: {ex.Message}");
        }
    }

    private void OnTasksChanged()
    {
        // O evento vem de qualquer thread e repetido (gravação + FileSystemWatcher): junta num tick só
        Application.Current?.Dispatcher?.BeginInvoke(() => { _debounce?.Stop(); _debounce?.Start(); });
    }

    private HashSet<string> DoneSet()
    {
        try
        {
            return new HashSet<string>(
                (_plugin.Space?.LoadTasks() ?? new List<AdaSpace.TaskEntry>()).Where(t => t.Done).Select(t => t.Text),
                StringComparer.Ordinal);
        }
        catch { return new HashSet<string>(StringComparer.Ordinal); }
    }

    private void CheckNewlyDone()
    {
        try
        {
            List<string> newly;
            lock (_lock)
            {
                var now = DoneSet();
                newly = now.Where(t => !_doneSnapshot.Contains(t)).ToList();
                _doneSnapshot = now;
            }
            if (newly.Count == 0) return;

            // Riscada pelo chat (manage_tasks durante uma resposta): a resposta já comemora
            if (_plugin.IsUserChatting || (DateTime.Now - _plugin.LastUserInteractionTime).TotalSeconds < 30) return;
            if (SpeechSession.IsBusy) return; // não atropela outra fala; a comemoração é só um mimo

            string text = newly.Count == 1
                ? string.Format(CelebratePhrases[Random.Shared.Next(CelebratePhrases.Length)], Short(newly[0]))
                : string.Format(CelebrateManyPhrases[Random.Shared.Next(CelebrateManyPhrases.Length)], newly.Count);

            _plugin.NotifySpeaking();
            string clean = _plugin.EmotionManager.Express(text);
            _plugin.HistoryManager.AddMessage("organic", _plugin.GetPetName(), clean);
            _ = _plugin.Voice.SpeakAsync(clean);
            Console.WriteLine($"[TaskCompanion] Comemorou {newly.Count} tarefa(s) concluída(s)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TaskCompanion] Erro ao comemorar tarefa: {ex.Message}");
        }
    }

    private static string Short(string s) => s.Length <= 60 ? s : s.Substring(0, 57).TrimEnd() + "…";

    /// <summary>
    /// Instrução extra para a fala proativa (ou null se não é hora de lembrar tarefa).
    /// <paramref name="task"/> = a tarefa escolhida, para passar ao <see cref="MarkNudged"/> se ela falar.
    /// </summary>
    public string? GetProactiveFocus(out string? task)
    {
        task = null;
        try
        {
            var now = DateTime.Now;
            if (now - _lastNudge < NudgeInterval) return null;
            if (now.Hour < 8 || now.Hour >= 23) return null;

            var pending = (_plugin.Space?.LoadTasks() ?? new List<AdaSpace.TaskEntry>())
                .Where(t => !t.Done).ToList();
            if (pending.Count == 0) return null;

            AdaSpace.TaskEntry pick;
            lock (_lock)
            {
                // Prazo mais próximo primeiro; depois a lembrada há mais tempo
                pick = pending
                    .OrderBy(t => t.Due ?? DateTime.MaxValue)
                    .ThenBy(t => _lastNudgedTask.TryGetValue(t.Text, out var at) ? at : DateTime.MinValue)
                    .First();
            }
            task = pick.Text;
            string extra = pending.Count > 1 ? $" (ele tem {pending.Count} tarefas pendentes no total)" : "";
            string dueInfo = pick.Due is { } d
                ? $" Prazo: {AdaSpace.DueLabel(d)} ({d:dd/MM}) — pode mencionar."
                : " NÃO invente prazo, data nem urgência (a tarefa não tem data).";
            return $"[FOCO DESTA FALA]: lembre de forma objetiva e gentil, sem bronca, da tarefa pendente do Rafael: " +
                   $"\"{Short(task)}\"{extra}.{dueInfo} Ofereça uma ajuda concreta se der (dividir em passos, anotar um lembrete, " +
                   "abrir algo). Se ele estiver claramente concentrado em outra coisa importante, pode responder [SILENCIO].";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TaskCompanion] Erro ao escolher tarefa para lembrar: {ex.Message}");
            return null;
        }
    }

    /// <summary>Ela falou sobre a tarefa: conta como lembrada.</summary>
    public void MarkNudged(string task)
    {
        lock (_lock)
        {
            _lastNudge = DateTime.Now;
            _lastNudgedTask[task] = DateTime.Now;
        }
    }
}
