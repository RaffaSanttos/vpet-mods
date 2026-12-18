using System;
using System.IO;
using System.Text;

namespace VPetGeminiCompanion;

/// <summary>
/// Log em arquivo do mod: <c>mod/VPetGeminiCompanion/logs/ada.log</c>, com rotação (1 MB → <c>ada.1.log</c>, <c>ada.2.log</c>).
///
/// Como o mod inteiro loga com <c>Console.WriteLine("[Componente] ...")</c> e isso não aparece em lugar nenhum
/// no jogo (não há console), <see cref="Install"/> redireciona o <c>Console.Out</c> do processo para um escritor
/// que carimba data/hora e grava no arquivo (continuando a repassar ao console original, se houver). Assim os
/// ~70 logs existentes passam a ficar visíveis sem mexer em cada chamada. Linhas vazias são ignoradas.
///
/// Para código novo prefira <see cref="Info"/>/<see cref="Warn"/>/<see cref="Error"/>, que já põem o nível.
/// Thread-safe. Nunca lança exceção (um log quebrado não pode derrubar o jogo).
/// </summary>
public static class AdaLog
{
    private const long MaxBytes = 1_000_000;
    private const int KeepFiles = 3;

    private static readonly object _lock = new();
    private static string _path = "";
    private static TextWriter? _original;
    private static bool _installed;

    public static string LogDirectory { get; private set; } = "";
    public static string LogPath => _path;

    public static void Install(string modDirectory)
    {
        lock (_lock)
        {
            if (_installed) return;
            try
            {
                LogDirectory = Path.Combine(modDirectory, "logs");
                Directory.CreateDirectory(LogDirectory);
                _path = Path.Combine(LogDirectory, "ada.log");
                _original = Console.Out;
                Console.SetOut(new TeeWriter());
                _installed = true;
            }
            catch (Exception ex)
            {
                try { _original?.WriteLine($"[AdaLog] Não consegui abrir o log: {ex.Message}"); } catch { }
            }
        }
        Info("AdaLog", $"===== Mod iniciado — VPet em {AppDomain.CurrentDomain.BaseDirectory} =====");
    }

    public static void Info(string component, string message) => Write("INFO ", component, message);
    public static void Warn(string component, string message) => Write("WARN ", component, message);
    public static void Error(string component, string message, Exception? ex = null) =>
        Write("ERROR", component, ex == null ? message : $"{message}: {ex.GetType().Name}: {ex.Message}");

    private static void Write(string level, string component, string message) =>
        WriteRaw($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} [{component}] {message}");

    /// <summary>Linha vinda do Console.WriteLine: já tem "[Componente]" no começo, só ganha o carimbo.</summary>
    private static void WriteConsoleLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        string level = line.Contains("Erro", StringComparison.OrdinalIgnoreCase) ||
                       line.Contains("Falha", StringComparison.OrdinalIgnoreCase) ||
                       line.Contains("Exception", StringComparison.Ordinal) ? "ERROR" : "INFO ";
        WriteRaw($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} {line.TrimEnd()}");
    }

    private static void WriteRaw(string line)
    {
        lock (_lock)
        {
            try
            {
                if (!_installed || string.IsNullOrEmpty(_path)) return;
                RotateIfNeeded();
                using var sw = new StreamWriter(_path, append: true, new UTF8Encoding(false));
                sw.WriteLine(line);
            }
            catch { /* nunca derruba o jogo por causa do log */ }
        }
    }

    private static void RotateIfNeeded()
    {
        try
        {
            var fi = new FileInfo(_path);
            if (!fi.Exists || fi.Length < MaxBytes) return;
            string Name(int n) => Path.Combine(LogDirectory, n == 0 ? "ada.log" : $"ada.{n}.log");
            string oldest = Name(KeepFiles - 1);
            if (File.Exists(oldest)) File.Delete(oldest);
            for (int n = KeepFiles - 2; n >= 0; n--)
                if (File.Exists(Name(n))) File.Move(Name(n), Name(n + 1), true);
        }
        catch { }
    }

    /// <summary>Últimas linhas do log (para a janela de configurações).</summary>
    public static string Tail(int lines)
    {
        lock (_lock)
        {
            try
            {
                if (!File.Exists(_path)) return "(log vazio)";
                var all = File.ReadAllLines(_path);
                int start = Math.Max(0, all.Length - lines);
                return string.Join(Environment.NewLine, all, start, all.Length - start);
            }
            catch (Exception ex) { return $"(não consegui ler o log: {ex.Message})"; }
        }
    }

    /// <summary>Escritor que grava no arquivo e repassa ao console original. Junta pedaços até o fim da linha.</summary>
    private sealed class TeeWriter : TextWriter
    {
        private readonly StringBuilder _pending = new();
        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            try { _original?.Write(value); } catch { }
            lock (_pending)
            {
                if (value == '\n') { Flush(); return; }
                if (value != '\r') _pending.Append(value);
            }
        }

        public override void Write(string? value)
        {
            if (value == null) return;
            try { _original?.Write(value); } catch { }
            lock (_pending)
            {
                foreach (char c in value)
                {
                    if (c == '\n') FlushPending();
                    else if (c != '\r') _pending.Append(c);
                }
            }
        }

        public override void WriteLine(string? value)
        {
            try { _original?.WriteLine(value); } catch { }
            lock (_pending)
            {
                if (value != null) _pending.Append(value);
                FlushPending();
            }
        }

        public override void Flush()
        {
            lock (_pending) FlushPending();
        }

        private void FlushPending()
        {
            if (_pending.Length == 0) return;
            string line = _pending.ToString();
            _pending.Clear();
            WriteConsoleLine(line);
        }
    }
}
