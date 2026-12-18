using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace VPetGeminiCompanion;

/// <summary>
/// Escreve um texto "aos poucos" na janela em foco, como a ADA faz no balão de fala.
///
/// Como funciona: o texto é quebrado em pedacinhos (2–N caracteres) e cada um é colado com Ctrl+V a cada ~60 ms.
/// Colar (em vez de simular teclas) evita que o VS Code mexa no texto: auto-indentação no Enter, fechamento
/// automático de ( [ { " e sugestões do IntelliSense aceitas por engano. Os pedaços vão para a área de
/// transferência marcados para NÃO entrar no histórico do Win+V, e o conteúdo antigo dela é restaurado no fim.
///
/// Segurança: antes de cada pedaço confere se a janela-alvo ainda está em foco. Se o usuário trocar de janela,
/// a escrita pausa (até 2 min) e continua quando ele voltar — nunca cola em outra janela.
///
/// Tudo aqui precisa rodar na UI thread (STA) por causa do Clipboard.
/// </summary>
public static class GradualTyper
{
    [DllImport("user32.dll")] private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const byte VK_CONTROL = 0x11, VK_SHIFT = 0x10, VK_MENU = 0x12, VK_LWIN = 0x5B, VK_RWIN = 0x5C;
    private const byte VK_V = 0x56, VK_A = 0x41, VK_S = 0x53;
    private const int SW_RESTORE = 9;

    private const int TickMs = 60;                 // intervalo entre pedaços
    private const double BaseCharsPerSecond = 45;  // ~ a velocidade do balão de fala
    private const double MaxTotalSeconds = 25;     // textos longos aceleram para terminar em até ~25 s
    private static readonly TimeSpan FocusLostTimeout = TimeSpan.FromMinutes(2);

    private static readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>Tempo aproximado (s) que a escrita vai levar.</summary>
    public static int EstimateSeconds(string text)
    {
        int len = Normalize(text).Length;
        double cps = Math.Max(BaseCharsPerSecond, len / MaxTotalSeconds);
        return (int)Math.Ceiling(len / cps);
    }

    /// <summary>
    /// Cola o texto aos poucos em <paramref name="target"/> (precisa já estar em foco).
    /// Retorna false se o usuário saiu da janela por tempo demais ou a janela fechou.
    /// </summary>
    public static async Task<bool> TypeAsync(IntPtr target, string text, CancellationToken ct = default)
        => (await TypeCoreAsync(target, text, ct, takeLock: true, titleNeedle: null)).ok;

    /// <param name="takeLock">false quando quem chama já segura o <see cref="_lock"/> (fluxo do editor).</param>
    /// <param name="titleNeedle">Se informado, o título da janela precisa conter este texto antes de cada pedaço
    /// (no VS Code o título muda com a aba ativa: evita colar em outro arquivo se o usuário trocar de aba).</param>
    private static async Task<(bool ok, int typedChunks)> TypeCoreAsync(IntPtr target, string text, CancellationToken ct,
        bool takeLock, string? titleNeedle)
    {
        if (takeLock) await _lock.WaitAsync(ct);
        string? oldClipboard = null;
        int typed = 0;
        try
        {
            try { if (Clipboard.ContainsText()) oldClipboard = Clipboard.GetText(); } catch { }

            foreach (var chunk in SplitIntoChunks(Normalize(text)))
            {
                if (!await WaitUntilReadyAsync(target, ct, titleNeedle)) return (false, typed);
                if (!await SetClipboardHiddenAsync(chunk.Replace("\n", "\r\n"))) return (false, typed);
                await Task.Delay(12, ct);
                // A espera pelo clipboard pode levar até ~1,5 s: confere o foco/aba de novo logo antes de colar
                if (!await WaitUntilReadyAsync(target, ct, titleNeedle)) return (false, typed);
                SendCtrl(VK_V);
                typed++;
                await Task.Delay(TickMs, ct);
            }
            await Task.Delay(250, ct); // deixa a última colagem ser processada antes de restaurar o clipboard
            return (true, typed);
        }
        catch (OperationCanceledException) { return (false, typed); }
        catch (Exception ex)
        {
            Console.WriteLine($"[GradualTyper] Erro ao digitar: {ex.Message}");
            return (false, typed);
        }
        finally
        {
            try { if (oldClipboard != null) Clipboard.SetDataObject(oldClipboard, true); } catch { }
            if (takeLock) _lock.Release();
        }
    }

    /// <summary>
    /// Fluxo do editor, inteiro dentro da fila (<see cref="_lock"/>): abre o editor (<paramref name="launchEditor"/>),
    /// espera a janela do arquivo aparecer, digita aos poucos, salva (Ctrl+S) e confere o arquivo no disco. Se alguma
    /// colagem saiu errada (corrida no clipboard), substitui tudo pelo texto certo e salva de novo.
    ///
    /// A fila cobre o fluxo todo (e não só a digitação) porque o VS Code usa uma janela só para vários arquivos:
    /// se a 2ª escrita abrisse o arquivo dela enquanto a 1ª digita, a 1ª passaria a colar no arquivo errado.
    /// </summary>
    public static async Task WriteInEditorAsync(string fullPath, string text, Action launchEditor, string[] processNames)
    {
        string fileName = Path.GetFileName(fullPath);
        // Bloco de Notas pode esconder a extensão no título → confere pelo nome sem extensão
        string needle = Path.GetFileNameWithoutExtension(fileName);
        await _lock.WaitAsync();
        try
        {
            try { launchEditor(); }
            catch (Exception ex)
            {
                Console.WriteLine($"[GradualTyper] Não consegui abrir o editor: {ex.Message}");
                await File.WriteAllTextAsync(fullPath, text, new UTF8Encoding(false));
                return;
            }

            IntPtr hwnd = await FindWindowForFileAsync(fileName, processNames, TimeSpan.FromSeconds(25));
            if (hwnd == IntPtr.Zero)
            {
                Console.WriteLine("[GradualTyper] Janela do editor não apareceu; gravando o texto direto no arquivo.");
                await File.WriteAllTextAsync(fullPath, text, new UTF8Encoding(false));
                return;
            }

            ForceForeground(hwnd);
            // VS Code demora um pouco para focar o editor depois que a janela aparece
            bool isCode = IsProcess(hwnd, "Code");
            await Task.Delay(isCode ? 1300 : 500);
            ForceForeground(hwnd);
            await Task.Delay(150);

            var (ok, typed) = await TypeCoreAsync(hwnd, text, default, takeLock: false, titleNeedle: needle);
            if (!ok)
            {
                Console.WriteLine("[GradualTyper] Escrita no editor interrompida (foco perdido ou janela fechada).");
                // Nada foi colado (o editor nunca ganhou foco, ex.: usuário num jogo) → o buffer está limpo,
                // então gravar no disco é seguro e o VS Code recarrega sozinho. Assim o texto não se perde.
                // Se a janela do editor FECHOU no meio (ex.: o VS Code fechou para se atualizar — visto em 2026-11-13),
                // o que foi colado se perdeu com ela: grava o texto completo no disco para a nota não ficar pela metade.
                if (typed == 0 || !IsWindow(hwnd)) await File.WriteAllTextAsync(fullPath, text, new UTF8Encoding(false));
                return;
            }

            if (!await WaitUntilReadyAsync(hwnd, default, needle)) return;
            SendCtrl(VK_S);

            if (await FileMatchesAsync(fullPath, text, TimeSpan.FromSeconds(3))) return;

            // Conserto: algo colou fora de ordem → troca tudo pelo texto certo e salva de novo
            Console.WriteLine("[GradualTyper] Conteúdo salvo difere do esperado; corrigindo.");
            string? old = null;
            try { if (Clipboard.ContainsText()) old = Clipboard.GetText(); } catch { }
            // Clipboard primeiro (pode demorar), depois confere foco/aba e só então Ctrl+A + Ctrl+V em sequência
            if (await SetClipboardHiddenAsync(Normalize(text).Replace("\n", "\r\n"))
                && await WaitUntilReadyAsync(hwnd, default, needle))
            {
                SendCtrl(VK_A);
                await Task.Delay(80);
                SendCtrl(VK_V);
                await Task.Delay(300);
                SendCtrl(VK_S);
                await Task.Delay(300);
            }
            try { if (old != null) Clipboard.SetDataObject(old, true); } catch { }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GradualTyper] Erro no fluxo do editor: {ex.Message}");
        }
        finally
        {
            _lock.Release();
        }
    }

    // ---------------------------------------------------------------------------------------------

    private static string Normalize(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    /// <summary>Quebra em pedaços sem partir emoji/surrogate e com tamanho ajustado ao comprimento do texto.</summary>
    private static List<string> SplitIntoChunks(string text)
    {
        var elements = new List<string>();
        var e = StringInfo.GetTextElementEnumerator(text);
        while (e.MoveNext()) elements.Add(e.GetTextElement());

        double cps = Math.Max(BaseCharsPerSecond, elements.Count / MaxTotalSeconds);
        int size = Math.Max(1, (int)Math.Round(cps * TickMs / 1000.0));

        var chunks = new List<string>();
        var sb = new StringBuilder();
        foreach (var el in elements)
        {
            sb.Append(el);
            if (sb.Length >= size) { chunks.Add(sb.ToString()); sb.Clear(); }
        }
        if (sb.Length > 0) chunks.Add(sb.ToString());
        return chunks;
    }

    /// <summary>
    /// Espera a janela-alvo estar em foco (e, se <paramref name="titleNeedle"/> vier, com esse texto no título — ou
    /// seja, com a aba certa ativa) e o usuário não estar segurando Shift/Alt/Win.
    /// </summary>
    private static async Task<bool> WaitUntilReadyAsync(IntPtr target, CancellationToken ct, string? titleNeedle = null)
    {
        var sw = Stopwatch.StartNew();
        while (true)
        {
            if (!IsWindow(target)) return false;
            bool focused = GetForegroundWindow() == target
                           && (titleNeedle == null || GetTitle(target).IndexOf(titleNeedle, StringComparison.OrdinalIgnoreCase) >= 0);
            bool modifiers = IsDown(VK_SHIFT) || IsDown(VK_MENU) || IsDown(VK_LWIN) || IsDown(VK_RWIN);
            if (focused && !modifiers) return true;
            if (sw.Elapsed > FocusLostTimeout) return false;
            await Task.Delay(250, ct);
        }
    }

    private static bool IsDown(byte vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    private static string GetTitle(IntPtr hwnd)
    {
        var sb = new StringBuilder(512);
        GetWindowText(hwnd, sb, 512);
        return sb.ToString();
    }

    /// <summary>Nome do processo dono da janela ("" se não der para ler).</summary>
    public static string GetProcessName(IntPtr hwnd)
    {
        try
        {
            GetWindowThreadProcessId(hwnd, out uint pid);
            return Process.GetProcessById((int)pid).ProcessName;
        }
        catch { return ""; }
    }

    private static void SendCtrl(byte key)
    {
        keybd_event(VK_CONTROL, 0, 0, 0);
        keybd_event(key, 0, 0, 0);
        keybd_event(key, 0, KEYEVENTF_KEYUP, 0);
        keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, 0);
    }

    /// <summary>
    /// Põe o texto no clipboard sem entrar no histórico do Win+V nem na nuvem. Outros programas (o próprio VS Code
    /// logo depois de colar, gerenciadores de clipboard) seguram o clipboard por instantes: visto em 2026-11-13 ficar
    /// ocupado por mais de 150 ms. Por isso tenta por ~1,5 s, esperando sem travar a UI thread.
    /// </summary>
    private static async Task<bool> SetClipboardHiddenAsync(string text)
    {
        const int attempts = 30;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            try
            {
                var data = new DataObject();
                data.SetData(DataFormats.UnicodeText, text);
                data.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
                data.SetData("CanIncludeInClipboardHistory", new MemoryStream(new byte[4]));
                data.SetData("CanUploadToCloudClipboard", new MemoryStream(new byte[4]));
                Clipboard.SetDataObject(data, true);
                return true;
            }
            catch (Exception ex)
            {
                if (attempt == attempts - 1) Console.WriteLine($"[GradualTyper] Clipboard ocupado, desisti: {ex.Message}");
                await Task.Delay(50);
            }
        }
        return false;
    }

    private static async Task<IntPtr> FindWindowForFileAsync(string fileName, string[] processNames, TimeSpan timeout)
    {
        // Bloco de Notas pode esconder a extensão no título → casa pelo nome sem extensão
        string needle = Path.GetFileNameWithoutExtension(fileName);
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < timeout)
        {
            var pids = new HashSet<uint>();
            foreach (var name in processNames)
                foreach (var p in Process.GetProcessesByName(name)) pids.Add((uint)p.Id);

            IntPtr found = IntPtr.Zero;
            EnumWindows((h, _) =>
            {
                if (!IsWindowVisible(h)) return true;
                GetWindowThreadProcessId(h, out uint pid);
                if (!pids.Contains(pid)) return true;
                var sb = new StringBuilder(512);
                GetWindowText(h, sb, 512);
                if (sb.ToString().IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0) { found = h; return false; }
                return true;
            }, IntPtr.Zero);

            if (found != IntPtr.Zero) return found;
            await Task.Delay(250);
        }
        return IntPtr.Zero;
    }

    private static bool IsProcess(IntPtr hwnd, string processName)
    {
        try
        {
            GetWindowThreadProcessId(hwnd, out uint pid);
            return string.Equals(Process.GetProcessById((int)pid).ProcessName, processName, StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    private static void ForceForeground(IntPtr hWnd)
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == hWnd) return;
            if (IsIconic(hWnd)) ShowWindow(hWnd, SW_RESTORE);
            uint fgThread = GetWindowThreadProcessId(fg, out _);
            uint cur = GetCurrentThreadId();
            if (fgThread != 0 && fgThread != cur)
            {
                AttachThreadInput(cur, fgThread, true);
                SetForegroundWindow(hWnd);
                AttachThreadInput(cur, fgThread, false);
            }
            else SetForegroundWindow(hWnd);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GradualTyper] Erro ao focar janela: {ex.Message}");
        }
    }

    private static async Task<bool> FileMatchesAsync(string path, string expected, TimeSpan timeout)
    {
        string want = Normalize(expected).TrimEnd();
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < timeout)
        {
            await Task.Delay(300);
            try
            {
                string got = Normalize(await File.ReadAllTextAsync(path)).TrimStart('﻿').TrimEnd();
                if (got == want) return true;
            }
            catch { /* arquivo sendo gravado */ }
        }
        return false;
    }
}
