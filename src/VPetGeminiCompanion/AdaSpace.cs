using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace VPetGeminiCompanion;

/// <summary>
/// O "cantinho" da ADA: a pasta mod/VPetGeminiCompanion/ada/, onde ela guarda o que é dela.
/// - tarefas.md: lista de tarefas do Rafael (checkboxes Markdown; concluídas ficam riscadas).
/// - qualquer outro arquivo de texto que ela quiser salvar (notas, ideias...) via tool ada_files.
/// Tudo fica preso a essa pasta: nenhum caminho pode sair dela.
/// </summary>
public class AdaSpace : IDisposable
{
    public string Root { get; }
    public string TasksFile => Path.Combine(Root, "tarefas.md");

    private readonly object _lock = new();
    private FileSystemWatcher? _watcher;

    /// <summary>
    /// A lista de tarefas mudou (pela ADA, pela janela de tarefas ou editada à mão no .md).
    /// Pode vir de qualquer thread — quem mexe em UI deve usar o Dispatcher.
    /// </summary>
    public event Action? TasksChanged;

    public AdaSpace(string modDirectory)
    {
        Root = Path.Combine(modDirectory, "ada");
        try
        {
            Directory.CreateDirectory(Root);
            if (!File.Exists(TasksFile)) SaveTasksNoLock(new List<TaskEntry>());

            // Edição à mão do tarefas.md (VS Code, Bloco de Notas) também atualiza a janela de tarefas
            _watcher = new FileSystemWatcher(Root, "tarefas.md")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size
            };
            _watcher.Changed += (s, e) => RaiseTasksChanged();
            _watcher.Created += (s, e) => RaiseTasksChanged();
            _watcher.Renamed += (s, e) => RaiseTasksChanged();
            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AdaSpace] Erro ao preparar a pasta da ADA: {ex.Message}");
        }
    }

    private void RaiseTasksChanged()
    {
        try { TasksChanged?.Invoke(); } catch { }
    }

    public void Dispose()
    {
        try { _watcher?.Dispose(); } catch { }
        _watcher = null;
    }

    // ── Operações por texto exato (usadas pela janela de tarefas, que já sabe qual item foi clicado) ──

    /// <summary>Marca/desmarca a 1ª tarefa com esse texto exato.</summary>
    public void SetDone(string text, bool done)
    {
        lock (_lock)
        {
            var tasks = Ordered(LoadTasksNoLock());
            var t = tasks.FirstOrDefault(x => x.Text == text && x.Done != done) ?? tasks.FirstOrDefault(x => x.Text == text);
            if (t == null || t.Done == done) return;
            t.Done = done;
            t.DoneAt = done ? DateTime.Now.ToString("dd/MM HH:mm") : null;
            SaveTasksNoLock(Ordered(tasks));
        }
    }

    /// <summary>Apaga a 1ª tarefa com esse texto exato (e esse estado).</summary>
    public void RemoveExact(string text, bool done)
    {
        lock (_lock)
        {
            var tasks = LoadTasksNoLock();
            var t = tasks.FirstOrDefault(x => x.Text == text && x.Done == done);
            if (t == null) return;
            tasks.Remove(t);
            SaveTasksNoLock(Ordered(tasks));
        }
    }

    // ───────────────────────────── Tarefas ─────────────────────────────

    public class TaskEntry
    {
        public string Text { get; set; } = "";
        public bool Done { get; set; }
        public string? DoneAt { get; set; } // "13/11 14:02"
        /// <summary>Prazo (só a data). No arquivo: "📅 2026-11-15" (mesmo formato do plugin Tasks do Obsidian).</summary>
        public DateTime? Due { get; set; }
    }

    // "- [ ] texto" / "- [x] ~~texto~~ ✅ 13/11 14:02" (também aceita "*" e "X", caso o Rafael edite à mão)
    private static readonly Regex TaskLine = new(@"^\s*[-*+]\s*\[( |x|X)\]\s*(.+?)\s*$", RegexOptions.Compiled);
    private static readonly Regex DoneSuffix = new(@"\s*✅\s*(.*)$", RegexOptions.Compiled);
    // "📅 2026-11-15", "📅 15/11", "📅 15/11/2026"
    private static readonly Regex DueToken = new(@"\s*📅\s*(\d{4}-\d{1,2}-\d{1,2}|\d{1,2}/\d{1,2}(?:/\d{2,4})?)", RegexOptions.Compiled);

    // Linhas que a própria ADA escreve (cabeçalhos/avisos): não são "texto livre" do Rafael
    private const string NotesHeader = "## Notas";
    private static readonly string[] GeneratedLines =
    {
        "# 📝 Tarefas do Rafael", "## A fazer", "## Concluídas", NotesHeader, "_Nada pendente por enquanto ✨_"
    };
    private static readonly string[] GeneratedPrefixes = { "_Lista cuidada pela ADA", "_Texto livre:" };

    public List<TaskEntry> LoadTasks()
    {
        lock (_lock) return LoadTasksNoLock();
    }

    private List<TaskEntry> LoadTasksNoLock() => ParseNoLock().Tasks;

    /// <summary>Lê o arquivo: tarefas + todo o resto que o Rafael escreveu à mão (texto livre, na ordem).</summary>
    private (List<TaskEntry> Tasks, List<string> Free) ParseNoLock()
    {
        var list = new List<TaskEntry>();
        var free = new List<string>();
        try
        {
            if (!File.Exists(TasksFile)) return (list, free);
            foreach (var line in File.ReadAllLines(TasksFile, Encoding.UTF8))
            {
                var m = TaskLine.Match(line);
                if (!m.Success)
                {
                    string tr = line.Trim();
                    bool generated = GeneratedLines.Contains(tr) || GeneratedPrefixes.Any(p => tr.StartsWith(p, StringComparison.Ordinal));
                    if (!generated) free.Add(line.TrimEnd());
                    continue;
                }

                bool done = m.Groups[1].Value != " ";
                string text = m.Groups[2].Value;
                string? doneAt = null;

                var suffix = DoneSuffix.Match(text);
                if (suffix.Success)
                {
                    doneAt = suffix.Groups[1].Value.Trim();
                    text = text.Substring(0, suffix.Index);
                }
                DateTime? due = null;
                var dm = DueToken.Match(text);
                if (dm.Success)
                {
                    due = ParseDueDate(dm.Groups[1].Value);
                    text = text.Remove(dm.Index, dm.Length);
                }
                text = text.Replace("~~", "").Trim();
                if (text.Length == 0) continue;

                list.Add(new TaskEntry { Text = text, Done = done, DoneAt = string.IsNullOrWhiteSpace(doneAt) ? null : doneAt, Due = due });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AdaSpace] Erro ao ler tarefas: {ex.Message}");
        }
        return (list, TidyFree(free));
    }

    /// <summary>Tira linhas em branco das pontas e junta várias seguidas numa só.</summary>
    private static List<string> TidyFree(List<string> free)
    {
        var outp = new List<string>();
        foreach (var l in free)
        {
            bool blank = string.IsNullOrWhiteSpace(l);
            if (blank && (outp.Count == 0 || string.IsNullOrWhiteSpace(outp[^1]))) continue;
            outp.Add(blank ? "" : l);
        }
        while (outp.Count > 0 && outp[^1].Length == 0) outp.RemoveAt(outp.Count - 1);
        return outp;
    }

    /// <summary>
    /// Regrava o arquivo no formato da ADA. O texto livre que o Rafael escreveu à mão (fora das linhas de tarefa)
    /// é preservado numa seção "## Notas" no fim — antes ele sumia a cada mudança na lista.
    /// </summary>
    private void SaveTasksNoLock(List<TaskEntry> tasks)
    {
        var free = ParseNoLock().Free; // relê na hora: pega também o que foi editado à mão há pouco

        var sb = new StringBuilder();
        sb.AppendLine("# 📝 Tarefas do Rafael");
        sb.AppendLine();
        sb.AppendLine("_Lista cuidada pela ADA. Pode editar à mão também: `- [ ]` pendente, `- [x]` feita, `📅 AAAA-MM-DD` prazo._");
        sb.AppendLine();
        sb.AppendLine("## A fazer");
        sb.AppendLine();
        var pending = tasks.Where(t => !t.Done).ToList();
        if (pending.Count == 0) sb.AppendLine("_Nada pendente por enquanto ✨_");
        foreach (var t in pending) sb.AppendLine($"- [ ] {t.Text}{DueSuffix(t)}");
        sb.AppendLine();
        sb.AppendLine("## Concluídas");
        sb.AppendLine();
        foreach (var t in tasks.Where(t => t.Done))
        {
            sb.AppendLine(string.IsNullOrWhiteSpace(t.DoneAt)
                ? $"- [x] ~~{t.Text}~~{DueSuffix(t)}"
                : $"- [x] ~~{t.Text}~~{DueSuffix(t)} ✅ {t.DoneAt}");
        }

        if (free.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine(NotesHeader);
            sb.AppendLine();
            sb.AppendLine("_Texto livre: a ADA guarda aqui o que você escrever fora das tarefas._");
            sb.AppendLine();
            foreach (var l in free) sb.AppendLine(l);
        }

        string tmp = TasksFile + ".tmp";
        File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
        File.Move(tmp, TasksFile, true);
        RaiseTasksChanged();
    }

    private static string DueSuffix(TaskEntry t) => t.Due is { } d ? $" 📅 {d:yyyy-MM-dd}" : "";

    // ───────────── Prazos ─────────────

    /// <summary>"2026-11-15", "15/11", "15/11/2026", "hoje", "amanhã". Sem ano → este ano (ou o próximo, se já passou há mais de 2 meses).</summary>
    public static DateTime? ParseDueDate(string? s)
    {
        s = (s ?? "").Trim().ToLowerInvariant();
        if (s.Length == 0) return null;
        if (s == "hoje") return DateTime.Today;
        if (s is "amanhã" or "amanha") return DateTime.Today.AddDays(1);
        var pt = new System.Globalization.CultureInfo("pt-BR");
        var st = System.Globalization.DateTimeStyles.AllowWhiteSpaces;
        if (DateTime.TryParseExact(s, new[] { "yyyy-MM-dd", "yyyy-M-d", "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy", "d/M/yy" }, pt, st, out var d))
            return d.Date;
        if (DateTime.TryParseExact(s, new[] { "dd/MM", "d/M" }, pt, st, out d))
        {
            var r = new DateTime(DateTime.Today.Year, d.Month, d.Day);
            if (r < DateTime.Today.AddMonths(-2)) r = r.AddYears(1);
            return r;
        }
        // "2026-11-15 18:00" (a IA às vezes manda com hora): fica só a data
        if (DateTime.TryParse(s, pt, st, out d)) return d.Date;
        return null;
    }

    /// <summary>"hoje", "amanhã", "sex 15/11", "ATRASADA desde 13/11".</summary>
    public static string DueLabel(DateTime due)
    {
        var pt = new System.Globalization.CultureInfo("pt-BR");
        int days = (due.Date - DateTime.Today).Days;
        if (days < 0) return $"ATRASADA desde {due:dd/MM}";
        if (days == 0) return "hoje";
        if (days == 1) return "amanhã";
        return $"{due.ToString("ddd", pt).TrimEnd('.')} {due:dd/MM}";
    }

    private static string DueNote(TaskEntry t) => t.Due is { } d && !t.Done ? $" (prazo: {DueLabel(d)})" : "";

    /// <summary>Define (ou remove, com due = null) o prazo de uma tarefa pendente.</summary>
    public string SetDue(string target, DateTime? due)
    {
        lock (_lock)
        {
            var tasks = Ordered(LoadTasksNoLock());
            var (matches, error) = Resolve(tasks, target, t => !t.Done);
            if (error != null) return error + "\n\n" + FormatTasksFrom(tasks);
            foreach (var t in matches) t.Due = due;
            SaveTasksNoLock(Ordered(tasks));
            string what = string.Join(" | ", matches.Select(m => m.Text));
            return due is { } d
                ? $"Prazo de \"{what}\": {DueLabel(d)} ({d:dd/MM/yyyy}).\n\n{FormatTasksFrom(Ordered(tasks))}"
                : $"Tirei o prazo de \"{what}\".\n\n{FormatTasksFrom(Ordered(tasks))}";
        }
    }

    /// <summary>Ordem de exibição/numeração: pendentes primeiro, depois concluídas (igual ao arquivo).</summary>
    private static List<TaskEntry> Ordered(List<TaskEntry> tasks) =>
        tasks.Where(t => !t.Done).Concat(tasks.Where(t => t.Done)).ToList();

    /// <summary>Lista numerada para a IA (os números servem para concluir/remover depois).</summary>
    public string FormatTasks(bool includeDone = true, int maxDone = 10)
    {
        var tasks = Ordered(LoadTasks());
        var sb = new StringBuilder();
        var pending = tasks.Where(t => !t.Done).ToList();
        var done = tasks.Where(t => t.Done).ToList();

        sb.AppendLine(pending.Count == 0 ? "A FAZER: (nenhuma tarefa pendente)" : $"A FAZER ({pending.Count}):");
        for (int i = 0; i < pending.Count; i++) sb.AppendLine($"{i + 1}. {pending[i].Text}{DueNote(pending[i])}");

        if (includeDone && done.Count > 0)
        {
            sb.AppendLine($"CONCLUÍDAS ({done.Count}, mostrando as últimas {Math.Min(maxDone, done.Count)}):");
            int start = Math.Max(0, done.Count - maxDone);
            for (int i = start; i < done.Count; i++)
                sb.AppendLine($"{pending.Count + i + 1}. ✔ {done[i].Text}{(done[i].DoneAt != null ? $" ({done[i].DoneAt})" : "")}");
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>Resumo curto das pendências para o contexto de todo prompt (null se não houver nenhuma).</summary>
    public string? PendingSummary(int max = 8)
    {
        var pending = LoadTasks().Where(t => !t.Done).ToList();
        if (pending.Count == 0) return null;
        var items = pending.Take(max).Select((t, i) => $"{i + 1}) {Shorten(t.Text, 70)}{DueNote(t)}");
        string more = pending.Count > max ? $" (+{pending.Count - max})" : "";
        return string.Join("; ", items) + more;
    }

    /// <param name="due">Prazo para todas as tarefas desta chamada (ou null). Um "📅 15/11" no próprio texto também vale.</param>
    public string AddTasks(IEnumerable<string> texts, DateTime? due = null)
    {
        lock (_lock)
        {
            var tasks = LoadTasksNoLock();
            var added = new List<string>();
            var skipped = new List<string>();
            var redated = new List<string>();
            foreach (var raw in texts)
            {
                string text = CleanTaskText(raw);
                DateTime? itemDue = due;
                var dm = DueToken.Match(text);
                if (dm.Success)
                {
                    itemDue = ParseDueDate(dm.Groups[1].Value) ?? itemDue;
                    text = text.Remove(dm.Index, dm.Length).Trim();
                }
                if (text.Length == 0) continue;
                var existing = tasks.FirstOrDefault(t => !t.Done && Normalize(t.Text) == Normalize(text));
                if (existing != null)
                {
                    // Já anotada: se veio com prazo novo, só atualiza o prazo
                    if (itemDue != null && existing.Due != itemDue) { existing.Due = itemDue; redated.Add(text); }
                    else skipped.Add(text);
                    continue;
                }
                tasks.Add(new TaskEntry { Text = text, Due = itemDue });
                added.Add(itemDue is { } d ? $"{text} (prazo: {DueLabel(d)})" : text);
            }
            if (added.Count > 0 || redated.Count > 0) SaveTasksNoLock(Ordered(tasks));

            var sb = new StringBuilder();
            if (added.Count > 0) sb.AppendLine($"Anotei {added.Count} tarefa(s): {string.Join(" | ", added)}.");
            if (redated.Count > 0) sb.AppendLine($"Já estavam na lista; atualizei o prazo de: {string.Join(" | ", redated)}.");
            if (skipped.Count > 0) sb.AppendLine($"Já estavam na lista: {string.Join(" | ", skipped)}.");
            if (added.Count == 0 && skipped.Count == 0 && redated.Count == 0) sb.AppendLine("Nenhuma tarefa válida para anotar.");
            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>complete / reopen / remove, por número(s) ("2", "1,3") ou por texto aproximado.</summary>
    public string ChangeTasks(string action, string target)
    {
        lock (_lock)
        {
            var tasks = Ordered(LoadTasksNoLock());
            if (tasks.Count == 0) return "A lista de tarefas está vazia.";

            // complete só faz sentido em pendentes; reopen só em concluídas
            Func<TaskEntry, bool> eligible = action switch
            {
                "complete" => t => !t.Done,
                "reopen" => t => t.Done,
                _ => _ => true
            };

            var (matches, error) = Resolve(tasks, target, eligible);
            if (error != null && action != "remove")
            {
                // Talvez a tarefa exista mas já esteja no estado pedido (ex: reabrir uma que já está pendente)
                var (any, err2) = Resolve(tasks, target, _ => true);
                if (err2 == null && any.All(t => !eligible(t)))
                {
                    string state = action == "complete" ? "já estava riscada como feita" : "já está pendente";
                    return $"\"{string.Join(" | ", any.Select(t => t.Text))}\" {state}.\n\n{FormatTasksFrom(tasks)}";
                }
            }
            if (error != null) return error + "\n\n" + FormatTasksFrom(tasks);

            string now = DateTime.Now.ToString("dd/MM HH:mm");
            foreach (var t in matches)
            {
                switch (action)
                {
                    case "complete": t.Done = true; t.DoneAt = now; break;
                    case "reopen": t.Done = false; t.DoneAt = null; break;
                    case "remove": tasks.Remove(t); break;
                }
            }
            SaveTasksNoLock(Ordered(tasks));

            string verb = action switch { "complete" => "Riscada(s) como feita(s)", "reopen" => "Reaberta(s)", _ => "Removida(s)" };
            return $"{verb}: {string.Join(" | ", matches.Select(m => m.Text))}.\n\n{FormatTasksFrom(Ordered(tasks))}";
        }
    }

    public string ClearDone()
    {
        lock (_lock)
        {
            var tasks = LoadTasksNoLock();
            int n = tasks.RemoveAll(t => t.Done);
            if (n > 0) SaveTasksNoLock(Ordered(tasks));
            return n > 0 ? $"Apaguei {n} tarefa(s) concluída(s) da lista." : "Não havia tarefas concluídas para apagar.";
        }
    }

    private string FormatTasksFrom(List<TaskEntry> ordered)
    {
        var sb = new StringBuilder("Lista atual:\n");
        for (int i = 0; i < ordered.Count; i++)
            sb.AppendLine($"{i + 1}. {(ordered[i].Done ? "✔ " : "")}{ordered[i].Text}{DueNote(ordered[i])}");
        return sb.ToString().TrimEnd();
    }

    private static (List<TaskEntry> Matches, string? Error) Resolve(List<TaskEntry> ordered, string target, Func<TaskEntry, bool> eligible)
    {
        target = (target ?? "").Trim();
        if (target.Length == 0) return (new(), "Diga qual tarefa (número ou parte do texto).");

        // Números: "2", "1, 3", "#2", "1 e 3"
        var nums = Regex.Matches(target, @"\d+").Select(m => int.Parse(m.Value)).ToList();
        string withoutNums = Regex.Replace(target, @"[\d#,;\s]|\be\b", "");
        if (nums.Count > 0 && withoutNums.Length == 0)
        {
            var picked = new List<TaskEntry>();
            foreach (var n in nums.Distinct())
            {
                if (n < 1 || n > ordered.Count) return (new(), $"Não existe tarefa número {n}.");
                picked.Add(ordered[n - 1]);
            }
            return (picked, null);
        }

        // Texto: igual > contém > mais palavras em comum
        string q = Normalize(target);
        var pool = ordered.Where(eligible).ToList();
        if (pool.Count == 0) return (new(), $"Não achei nenhuma tarefa parecida com \"{target}\".");

        var exact = pool.Where(t => Normalize(t.Text) == q).ToList();
        if (exact.Count > 0) return (exact.Take(1).ToList(), null);

        var contains = pool.Where(t => Normalize(t.Text).Contains(q) || q.Contains(Normalize(t.Text))).ToList();
        if (contains.Count == 1) return (contains, null);

        var qWords = Words(target);
        var scored = (contains.Count > 1 ? contains : pool)
            .Select(t =>
            {
                var w = Words(t.Text);
                int common = w.Count(x => qWords.Contains(x));
                double score = qWords.Count == 0 ? 0 : (double)common / Math.Min(qWords.Count, Math.Max(1, w.Count));
                return (t, score);
            })
            .Where(x => x.score >= 0.5)
            .OrderByDescending(x => x.score)
            .ToList();

        if (scored.Count == 0) return (new(), $"Não achei nenhuma tarefa parecida com \"{target}\".");
        if (scored.Count > 1 && scored[1].score >= scored[0].score - 0.01)
        {
            var opts = string.Join(" | ", scored.Take(4).Select(x => x.t.Text));
            return (new(), $"Fiquei em dúvida entre: {opts}. Pergunte qual é (ou use o número).");
        }
        return (new List<TaskEntry> { scored[0].t }, null);
    }

    private static string CleanTaskText(string raw)
    {
        string t = (raw ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        t = Regex.Replace(t, @"^\s*([-*+]\s*)?(\[[ xX]\]\s*)?", "");   // tira "- [ ]" se a IA mandar junto
        t = t.Replace("~~", "").Replace("✅", "").Trim();
        return Shorten(t, 300);
    }

    private static string Shorten(string s, int max) => s.Length <= max ? s : s.Substring(0, max - 1) + "…";

    private static HashSet<string> Words(string s) =>
        new(Regex.Matches(Normalize(s), @"[a-z0-9]{3,}").Select(m => m.Value));

    private static string Normalize(string s)
    {
        var d = (s ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (char c in d)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return Regex.Replace(sb.ToString(), @"\s+", " ").Trim().TrimEnd('.', '!', '?');
    }

    /// <summary>Abre um arquivo da pasta da ADA no VS Code (ou no app padrão) para o Rafael ver.</summary>
    public string OpenInEditor(string fullPath, string? vsCodeExe)
    {
        if (vsCodeExe != null)
        {
            Process.Start(new ProcessStartInfo { FileName = vsCodeExe, Arguments = $"\"{fullPath}\"", UseShellExecute = false });
            return "VS Code";
        }
        Process.Start(new ProcessStartInfo { FileName = fullPath, UseShellExecute = true });
        return "editor padrão";
    }

    // ───────────────────────────── Arquivos livres da ADA ─────────────────────────────

    /// <summary>Caminho dentro da pasta da ADA; null se tentar sair dela (.., caminho absoluto, etc.).</summary>
    public string? SafePath(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        string clean = name.Trim().Replace('/', '\\').TrimStart('\\');
        if (Path.IsPathRooted(clean)) return null;
        string full = Path.GetFullPath(Path.Combine(Root, clean));
        string root = Path.GetFullPath(Root).TrimEnd('\\') + "\\";
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    public string ListFiles()
    {
        try
        {
            var files = Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                .Select(f => $"- {Path.GetRelativePath(Root, f)} ({new FileInfo(f).Length} bytes, {File.GetLastWriteTime(f):dd/MM HH:mm})")
                .ToList();
            return files.Count == 0 ? "(pasta vazia)" : string.Join("\n", files);
        }
        catch (Exception ex)
        {
            return $"Erro ao listar: {ex.Message}";
        }
    }

    private static string Shown(string fullPath, string root) => Path.GetRelativePath(root, fullPath);

    public string ReadFile(string name)
    {
        var path = SafePath(name);
        if (path == null) return "Caminho inválido: só posso mexer em arquivos dentro da minha pasta.";
        if (!File.Exists(path)) return $"Arquivo '{name}' não existe na minha pasta. Arquivos:\n{ListFiles()}";
        string content = File.ReadAllText(path, Encoding.UTF8);
        return content.Length > 5000 ? content.Substring(0, 5000) + $"\n...[truncado, {content.Length} caracteres]" : content;
    }

    public string WriteFile(string name, string content, bool append)
    {
        var path = SafePath(name);
        if (path == null) return "Caminho inválido: só posso mexer em arquivos dentro da minha pasta.";
        if (string.Equals(path, TasksFile, StringComparison.OrdinalIgnoreCase))
            return "Para a lista de tarefas use a ferramenta manage_tasks (assim a lista não se desorganiza).";
        if (string.IsNullOrEmpty(Path.GetExtension(path))) path += ".md";

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (append) File.AppendAllText(path, (File.Exists(path) ? "\n" : "") + content, new UTF8Encoding(false));
        else File.WriteAllText(path, content, new UTF8Encoding(false));
        return $"{(append ? "Acrescentei em" : "Salvei")} '{Shown(path, Root)}' na minha pasta.";
    }
}
