using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace VPetGeminiCompanion;

public class ChatMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Role { get; set; } = "user"; // "user", "model", "proactive"
    public string Sender { get; set; } = "Você";
    public string Text { get; set; } = "";
    public DateTime Timestamp { get; set; } = DateTime.Now;

    public bool IsUser => Role == "user";
    public bool IsProactive => Role == "proactive" || Role == "organic";
    public bool IsOrganic => Role == "organic";
}

public class ChatHistoryManager
{
    private readonly string _historyFilePath;
    private readonly List<ChatMessage> _messages = new();
    private readonly object _lock = new();

    public event Action<ChatMessage>? MessageAdded;
    public event Action? HistoryCleared;

    private const int MaxActiveMessages = 500;
    private readonly string _archiveDir;
    private readonly object _archiveLock = new();

    public ChatHistoryManager(string modDirectory)
    {
        _historyFilePath = Path.Combine(modDirectory, "chat_history.json");
        _archiveDir = Path.Combine(modDirectory, "chat_archive");
        Load();
    }

    /// <summary>
    /// Move mensagens antigas para chat_archive/chat_AAAA-MM.json (um arquivo por mês), em vez de descartá-las.
    /// </summary>
    private void ArchiveMessages(List<ChatMessage> oldMessages)
    {
        lock (_archiveLock)
        {
            try
            {
                Directory.CreateDirectory(_archiveDir);

                foreach (var group in oldMessages.GroupBy(m => m.Timestamp.ToString("yyyy-MM")))
                {
                    string file = Path.Combine(_archiveDir, $"chat_{group.Key}.json");
                    var existing = new List<ChatMessage>();
                    if (File.Exists(file))
                    {
                        existing = JsonSerializer.Deserialize<List<ChatMessage>>(File.ReadAllText(file)) ?? new List<ChatMessage>();
                    }

                    var known = new HashSet<string>(existing.Select(m => m.Id));
                    existing.AddRange(group.Where(m => known.Add(m.Id)));

                    string tmp = file + ".tmp";
                    File.WriteAllText(tmp, JsonSerializer.Serialize(existing, new JsonSerializerOptions { WriteIndented = true }));
                    File.Move(tmp, file, true);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChatHistory] Erro ao arquivar mensagens antigas: {ex.Message}");
            }
        }
    }

    public IReadOnlyList<ChatMessage> GetAllMessages()
    {
        lock (_lock)
        {
            return new List<ChatMessage>(_messages);
        }
    }

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _messages.Count;
            }
        }
    }

    public void AddMessage(string role, string sender, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        var msg = new ChatMessage
        {
            Role = role,
            Sender = sender,
            Text = text.Trim(),
            Timestamp = DateTime.Now
        };

        List<ChatMessage>? overflow = null;
        lock (_lock)
        {
            _messages.Add(msg);

            // Mantém até 500 mensagens no histórico ativo; as mais antigas vão para o arquivo morto
            if (_messages.Count > MaxActiveMessages)
            {
                int excess = _messages.Count - MaxActiveMessages;
                overflow = _messages.GetRange(0, excess);
                _messages.RemoveRange(0, excess);
            }
        }

        if (overflow != null)
        {
            // Arquivo morto também fora da UI thread
            _ = Task.Run(() => ArchiveMessages(overflow));
        }

        // Grava em segundo plano: serializar ~500 mensagens (~200 KB) na UI thread atrasava o envio ao Gemini
        RequestSave();

        try
        {
            MessageAdded?.Invoke(msg);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ChatHistory] Erro no callback MessageAdded: {ex.Message}");
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _messages.Clear();
        }

        Flush(); // passa pela mesma trava das gravações em segundo plano

        try
        {
            HistoryCleared?.Invoke();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ChatHistory] Erro no callback HistoryCleared: {ex.Message}");
        }
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_historyFilePath))
            {
                string json = File.ReadAllText(_historyFilePath);
                var loaded = JsonSerializer.Deserialize<List<ChatMessage>>(json);
                if (loaded != null)
                {
                    lock (_lock)
                    {
                        _messages.Clear();
                        _messages.AddRange(loaded);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ChatHistory] Erro ao carregar histórico: {ex.Message}");
        }
    }

    private int _savePending;
    private readonly SemaphoreSlim _saveGate = new(1, 1);

    /// <summary>Agenda uma gravação em segundo plano; pedidos seguidos são agrupados.</summary>
    private void RequestSave()
    {
        if (Interlocked.Exchange(ref _savePending, 1) == 1) return;

        _ = Task.Run(async () =>
        {
            await _saveGate.WaitAsync();
            try
            {
                Interlocked.Exchange(ref _savePending, 0);
                Save();
            }
            finally
            {
                _saveGate.Release();
            }
        });
    }

    /// <summary>Grava agora, de forma síncrona (chamado ao fechar o jogo).</summary>
    public void Flush()
    {
        bool acquired = _saveGate.Wait(TimeSpan.FromSeconds(5));
        try
        {
            Interlocked.Exchange(ref _savePending, 0);
            Save();
        }
        finally
        {
            if (acquired) _saveGate.Release();
        }
    }

    private void Save()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_historyFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json;
            lock (_lock)
            {
                json = JsonSerializer.Serialize(_messages, new JsonSerializerOptions
                {
                    WriteIndented = true
                });
            }

            string tmp = _historyFilePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _historyFilePath, true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ChatHistory] Erro ao salvar histórico: {ex.Message}");
        }
    }
}
