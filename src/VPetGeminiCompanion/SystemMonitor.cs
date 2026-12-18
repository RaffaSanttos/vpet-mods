using System;
using System.Runtime.InteropServices;
using System.Text;

namespace VPetGeminiCompanion;

public static class SystemMonitor
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint dwFlags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

    // Processos de chamada/reunião: a ADA não fala sozinha enquanto um deles está em foco
    private static readonly string[] CallProcesses = { "Zoom", "ms-teams", "Teams", "Discord", "Skype", "Webex", "slack" };
    private static readonly string[] CallTitleHints = { "Google Meet", "Meet –", "Meet -", "Zoom Meeting", "Reunião", "Meeting", "Chamada", "Call" };

    /// <summary>
    /// Motivo para a ADA NÃO falar por conta própria agora (ou null se pode): o Rafael está ausente há muito
    /// tempo (≥ 30 min sem mexer no PC), num app em tela cheia (jogo/filme — a pet nem aparece) ou numa chamada
    /// (Discord/Teams/Zoom/Meet em foco). Cada fala de fundo é uma requisição à API; nessas horas é gasto à toa.
    /// </summary>
    public static string? GetBackgroundPauseReason()
    {
        try
        {
            if (GetIdleTime().TotalMinutes >= 30) return "ausente há 30+ min";

            IntPtr hWnd = GetForegroundWindow();
            if (hWnd == IntPtr.Zero) return null;
            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == OwnProcessId) return null;

            string proc = "";
            try { proc = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName; } catch { }

            // Tela cheia: a janela cobre o monitor inteiro (e não é a área de trabalho)
            var cls = new StringBuilder(64);
            GetClassName(hWnd, cls, 64);
            string className = cls.ToString();
            if (className != "Progman" && className != "WorkerW" && !proc.Equals("explorer", StringComparison.OrdinalIgnoreCase)
                && GetWindowRect(hWnd, out RECT r))
            {
                var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                IntPtr mon = MonitorFromWindow(hWnd, 2 /* MONITOR_DEFAULTTONEAREST */);
                if (mon != IntPtr.Zero && GetMonitorInfo(mon, ref mi))
                {
                    var m = mi.rcMonitor;
                    if (r.Left <= m.Left && r.Top <= m.Top && r.Right >= m.Right && r.Bottom >= m.Bottom)
                        return $"app em tela cheia ({proc})";
                }
            }

            // Chamada/reunião
            if (Array.Exists(CallProcesses, p => p.Equals(proc, StringComparison.OrdinalIgnoreCase)))
                return $"chamada/reunião ({proc})";
            int len = GetWindowTextLength(hWnd);
            if (len > 0)
            {
                var sb = new StringBuilder(len + 1);
                GetWindowText(hWnd, sb, sb.Capacity);
                string title = sb.ToString();
                if (Array.Exists(CallTitleHints, h => title.Contains(h, StringComparison.OrdinalIgnoreCase)))
                    return $"reunião no navegador ({title.Substring(0, Math.Min(40, title.Length))})";
            }
        }
        catch { }
        return null;
    }

    private static readonly int OwnProcessId = Environment.ProcessId;
    private static string _lastExternalTitle = "";
    private static IntPtr _lastExternalHwnd = IntPtr.Zero;
    private static DateTime _lastExternalAt = DateTime.MinValue;

    /// <summary>
    /// Janela em foco, ou — se o foco estiver no próprio VPet — a última janela de outro programa vista nos últimos
    /// 15 min. Usado pelo <c>type_text</c> para não digitar na caixa da própria ADA. IntPtr.Zero se não houver.
    /// </summary>
    public static IntPtr GetUserTargetWindow()
    {
        try
        {
            IntPtr hWnd = GetForegroundWindow();
            if (hWnd != IntPtr.Zero)
            {
                GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid != OwnProcessId) return hWnd;
            }
            return (DateTime.Now - _lastExternalAt).TotalMinutes <= 15 ? _lastExternalHwnd : IntPtr.Zero;
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    /// <summary>
    /// Título da janela em foco. Se o foco estiver no próprio VPet (ex: o Rafael digitando na caixa da ADA),
    /// devolve a última janela de OUTRO programa vista nos últimos 15 min — é isso que interessa como contexto
    /// ("o que ele está fazendo"), e não "VPet".
    /// </summary>
    public static string GetActiveWindowTitle()
    {
        try
        {
            IntPtr hWnd = GetForegroundWindow();
            if (hWnd == IntPtr.Zero) return "";

            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == OwnProcessId)
            {
                return (DateTime.Now - _lastExternalAt).TotalMinutes <= 15 ? _lastExternalTitle : "";
            }

            int length = GetWindowTextLength(hWnd);
            if (length == 0) return "";

            var builder = new StringBuilder(length + 1);
            GetWindowText(hWnd, builder, builder.Capacity);
            string title = builder.ToString().Trim();
            if (title.Length > 0)
            {
                _lastExternalTitle = title;
                _lastExternalHwnd = hWnd;
                _lastExternalAt = DateTime.Now;
            }
            return title;
        }
        catch
        {
            return "";
        }
    }

    /// <summary>Atualiza o cache da última janela externa (chamado periodicamente).</summary>
    public static void Sample() => GetActiveWindowTitle();

    public static TimeSpan GetIdleTime()
    {
        try
        {
            var lii = new LASTINPUTINFO();
            lii.cbSize = (uint)Marshal.SizeOf(lii);
            if (GetLastInputInfo(ref lii))
            {
                uint idleTicks = (uint)Environment.TickCount - lii.dwTime;
                return TimeSpan.FromMilliseconds(idleTicks);
            }
        }
        catch
        {
        }
        return TimeSpan.Zero;
    }
}
