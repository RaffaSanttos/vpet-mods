using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using VPet_Simulator.Windows.Interface;

namespace VPetGeminiCompanion;

public class TalkBoxHotkeyManager : IDisposable
{
    private const int VK_B = 0x42;

    private const int HOTKEY_ID = 9527;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_NOREPEAT = 0x4000;
    private const int WM_HOTKEY = 0x0312;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BringWindowToTop(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr SetFocus(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    private const int SW_SHOW = 5;
    private const byte VK_MENU_BYTE = 0x12; // Alt key
    private const uint KEYEVENTF_KEYUP = 0x0002;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly VPetGeminiCompanionPlugin _plugin;

    private Window? _window;
    private IntPtr _hwnd = IntPtr.Zero;
    private HwndSource? _hwndSource;
    private bool _isHotKeyRegistered = false;
    private DateTime _lastToggleTime = DateTime.MinValue;

    public TalkBoxHotkeyManager(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;
    }

    public void Initialize()
    {
        Application.Current?.Dispatcher?.Invoke(() =>
        {
            try
            {
                _window = _plugin.MW as Window ?? Application.Current.MainWindow;

                // [ADA-1] Usa RegisterHotKey nativo do Windows (WM_HOTKEY) + PreviewKeyDown local na janela WPF,
                // eliminando o hook global WH_KEYBOARD_LL que interceptava cada tecla do sistema operacional.
                if (_window != null)
                {
                    if (_window.IsLoaded)
                    {
                        SetupHwndAndHotkey();
                    }
                    else
                    {
                        _window.Loaded += (s, e) => SetupHwndAndHotkey();
                    }

                    _window.PreviewKeyDown -= Window_PreviewKeyDown;
                    _window.PreviewKeyDown += Window_PreviewKeyDown;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TalkBoxHotkeyManager] Erro ao inicializar: {ex.Message}");
            }
        });
    }

    private void SetupHwndAndHotkey()
    {
        if (_isHotKeyRegistered || _window == null) return;

        try
        {
            var helper = new WindowInteropHelper(_window);
            _hwnd = helper.Handle;

            if (_hwnd != IntPtr.Zero)
            {
                _hwndSource = HwndSource.FromHwnd(_hwnd);
                _hwndSource?.AddHook(HwndHook);

                bool ok = RegisterHotKey(_hwnd, HOTKEY_ID, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_B);
                if (!ok)
                {
                    ok = RegisterHotKey(_hwnd, HOTKEY_ID, MOD_CONTROL | MOD_ALT, VK_B);
                }

                _isHotKeyRegistered = ok;
                Console.WriteLine($"[TalkBoxHotkeyManager] RegisterHotKey Ctrl+Alt+B: {ok}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TalkBoxHotkeyManager] Erro no RegisterHotKey: {ex.Message}");
        }
    }

    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            handled = true;
            if ((DateTime.UtcNow - _lastToggleTime).TotalMilliseconds > 300)
            {
                _lastToggleTime = DateTime.UtcNow;
                Application.Current?.Dispatcher?.BeginInvoke(new Action(ToggleTalkBox));
            }
        }
        return IntPtr.Zero;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.B &&
            (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) == (ModifierKeys.Control | ModifierKeys.Alt))
        {
            e.Handled = true;
            if ((DateTime.UtcNow - _lastToggleTime).TotalMilliseconds > 300)
            {
                _lastToggleTime = DateTime.UtcNow;
                ToggleTalkBox();
            }
        }
        else if (e.Key == Key.Escape && IsTalkBoxFocused())
        {
            e.Handled = true;
            CloseTalkBox();
        }
    }

    public bool IsTalkBoxFocused()
    {
        try
        {
            var talkBox = _plugin.TalkBox;
            if (talkBox == null) return false;

            var toolBar = _plugin.MW.Main?.ToolBar;
            bool isBarVisible = toolBar != null && toolBar.Visibility == Visibility.Visible;
            bool isBoxVisible = talkBox.Visibility == Visibility.Visible;

            bool isFocused = (talkBox.tbTalk != null && (talkBox.tbTalk.IsFocused || talkBox.tbTalk.IsKeyboardFocused)) ||
                             talkBox.IsKeyboardFocusWithin;

            return (isBarVisible || isBoxVisible) && isFocused;
        }
        catch
        {
            return false;
        }
    }

    public void ToggleTalkBox()
    {
        try
        {
            if (IsTalkBoxFocused())
            {
                CloseTalkBox();
            }
            else
            {
                // Antes de o VPet roubar o foco: guarda qual programa o Rafael estava usando (contexto da conversa)
                if (_plugin.Config.ObserveActiveWindow) SystemMonitor.Sample();
                // Já abre a conexão com o Gemini enquanto ele digita
                _plugin.Client.WarmUp();
                OpenAndFocusTalkBox();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TalkBoxHotkeyManager] Erro no Toggle: {ex.Message}");
        }
    }

    public static void ForceForegroundWindow(IntPtr targetHwnd)
    {
        if (targetHwnd == IntPtr.Zero) return;

        try
        {
            IntPtr foregroundHwnd = GetForegroundWindow();
            if (foregroundHwnd == targetHwnd)
            {
                BringWindowToTop(targetHwnd);
                return;
            }

            uint foregroundThreadId = GetWindowThreadProcessId(foregroundHwnd, out _);
            uint currentThreadId = GetCurrentThreadId();

            // 1. Simula toque na tecla Alt para que o Windows desbloqueie a trava de primeiro plano (LockSetForegroundWindow)
            keybd_event(VK_MENU_BYTE, 0, 0, UIntPtr.Zero);
            keybd_event(VK_MENU_BYTE, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);

            // 2. Anexa a fila de entrada da thread em primeiro plano com a thread do VPet
            bool attached = false;
            if (foregroundThreadId != 0 && foregroundThreadId != currentThreadId)
            {
                attached = AttachThreadInput(currentThreadId, foregroundThreadId, true);
            }

            try
            {
                ShowWindow(targetHwnd, SW_SHOW);
                BringWindowToTop(targetHwnd);
                SetForegroundWindow(targetHwnd);
                SetFocus(targetHwnd);
            }
            finally
            {
                if (attached)
                {
                    AttachThreadInput(currentThreadId, foregroundThreadId, false);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TalkBoxHotkeyManager] Erro no ForceForegroundWindow: {ex.Message}");
        }
    }

    public void OpenAndFocusTalkBox()
    {
        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.BeginInvoke(new Action(OpenAndFocusTalkBox));
            return;
        }

        try
        {
            if (_window == null)
            {
                _window = _plugin.MW as Window ?? Application.Current.MainWindow;
            }

            IntPtr hWnd = IntPtr.Zero;
            if (_window != null)
            {
                var helper = new WindowInteropHelper(_window);
                hWnd = helper.Handle;
            }
            if (hWnd == IntPtr.Zero && Application.Current?.MainWindow != null)
            {
                hWnd = new WindowInteropHelper(Application.Current.MainWindow).Handle;
            }
            if (hWnd == IntPtr.Zero && _hwnd != IntPtr.Zero)
            {
                hWnd = _hwnd;
            }

            // Traz a janela do VPet com força total para o primeiro plano do Windows
            if (hWnd != IntPtr.Zero)
            {
                ForceForegroundWindow(hWnd);
            }

            if (_window != null)
            {
                _window.Activate();
            }

            var talkBox = _plugin.TalkBox;
            var toolBar = _plugin.MW.Main?.ToolBar;

            if (toolBar != null && talkBox != null)
            {
                // Garante que o TalkBox esteja inserido no MainGrid da ToolBar
                if (!toolBar.MainGrid.Children.Contains(talkBox))
                {
                    try
                    {
                        dynamic mw = _plugin.MW;
                        int idx = _plugin.MW.TalkAPI.IndexOf(talkBox);
                        if (idx >= 0)
                        {
                            mw.TalkAPIIndex = idx;
                        }
                        mw.RemoveTalkBox();
                    }
                    catch { }

                    if (!toolBar.MainGrid.Children.Contains(talkBox))
                    {
                        toolBar.MainGrid.Children.Add(talkBox);
                    }
                }

                // Exibe a ToolBar e o TalkBox
                toolBar.Show();
                toolBar.Visibility = Visibility.Visible;
                SetToolBarFocus(toolBar, true); // Impede que o Closetimer esconda a barra enquanto digita
                talkBox.Visibility = Visibility.Visible;
            }

            // Esconde o balão de histórico que surge ao passar o mouse para não sobrepor
            _plugin.HideHoverBalloon();

            // Prepara a conexão com o Gemini enquanto o Rafael digita
            _plugin.Client.WarmUp();

            // Rotina para aplicar foco de teclado de forma garantida no tbTalk
            void ApplyFocus()
            {
                if (talkBox?.tbTalk != null)
                {
                    talkBox.tbTalk.Focusable = true;
                    if (_window != null)
                    {
                        FocusManager.SetFocusedElement(_window, talkBox.tbTalk);
                    }
                    talkBox.tbTalk.Focus();
                    Keyboard.Focus(talkBox.tbTalk);
                    talkBox.tbTalk.SelectAll();
                }
            }

            // Aplica o foco imediatamente
            ApplyFocus();

            // Agenda aplicação após os ciclos do dispatcher do WPF (garante após layout e rendering)
            Application.Current?.Dispatcher?.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(ApplyFocus));

            // Reforço adicional assíncrono após 60ms para casos de janelas pesadas ou jogos em tela cheia
            _ = Task.Run(async () =>
            {
                await Task.Delay(60);
                Application.Current?.Dispatcher?.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(() =>
                {
                    if (hWnd != IntPtr.Zero)
                    {
                        ForceForegroundWindow(hWnd);
                    }
                    _window?.Activate();
                    ApplyFocus();
                }));
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TalkBoxHotkeyManager] Erro ao abrir TalkBox: {ex.Message}");
        }
    }

    public void CloseTalkBox()
    {
        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.BeginInvoke(new Action(CloseTalkBox));
            return;
        }

        try
        {
            // Remove o foco do teclado
            Keyboard.ClearFocus();

            var talkBox = _plugin.TalkBox;
            if (talkBox?.tbTalk != null)
            {
                talkBox.tbTalk.Select(0, 0);
            }

            var toolBar = _plugin.MW.Main?.ToolBar;
            if (toolBar != null)
            {
                SetToolBarFocus(toolBar, false);
                toolBar.Visibility = Visibility.Collapsed;
            }

            if (talkBox != null)
            {
                talkBox.Visibility = Visibility.Collapsed;
            }

            // Retorna o pet para animação normal e limpa estado
            _plugin.MW.Main?.DisplayNomal?.Invoke();

            // Retorna o foco para a janela do pet
            _window?.Focus();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TalkBoxHotkeyManager] Erro ao fechar TalkBox: {ex.Message}");
        }
    }

    private static void SetToolBarFocus(object? toolBar, bool focused)
    {
        if (toolBar == null) return;
        try
        {
            var field = toolBar.GetType().GetField("onFocus", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(toolBar, focused);
        }
        catch { }
    }

    public void Dispose()
    {
        try
        {
            if (_isHotKeyRegistered && _hwnd != IntPtr.Zero)
            {
                UnregisterHotKey(_hwnd, HOTKEY_ID);
                _isHotKeyRegistered = false;
            }

            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(HwndHook);
                _hwndSource = null;
            }
        }
        catch { }
    }
}
