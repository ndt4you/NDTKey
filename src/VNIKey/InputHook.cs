using System.Runtime.InteropServices;
using VNIKey.Core;
using static VNIKey.NativeMethods;

namespace VNIKey;

/// <summary>
/// Bắt phím toàn hệ thống bằng WH_KEYBOARD_LL, chuyển cho <see cref="VniEngine"/>
/// rồi gửi lại ký tự Unicode bằng SendInput.
/// </summary>
internal sealed class InputHook : IDisposable
{
    private readonly VniEngine _engine = new();
    private readonly HookProc _keyboardProc;
    private readonly HookProc _mouseProc;
    private IntPtr _keyboardHook;
    private IntPtr _mouseHook;
    private IntPtr _lastWindow;

    public bool Enabled { get; set; } = true;

    /// <summary>Phát ra khi người dùng nhấn Ctrl+Shift+Space để bật/tắt.</summary>
    public event Action? ToggleRequested;

    public InputHook()
    {
        _keyboardProc = KeyboardCallback; // giữ tham chiếu để GC không thu hồi
        _mouseProc = MouseCallback;
    }

    public void Install()
    {
        IntPtr hMod = GetModuleHandle(null);
        _keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, hMod, 0);
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);
        if (_keyboardHook == IntPtr.Zero)
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "Không cài được keyboard hook");
    }

    public void ResetWord() => _engine.Reset();

    private IntPtr KeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            int msg = (int)wParam;
            if ((info.flags & LLKHF_INJECTED) == 0 && HandleKey(msg, (int)info.vkCode))
                return (IntPtr)1; // chặn phím gốc
        }
        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private IntPtr MouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = (int)wParam;
            if (msg is WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN)
                _engine.Reset(); // con trỏ có thể đã đổi chỗ
        }
        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    /// <returns>true nếu cần chặn phím gốc.</returns>
    private bool HandleKey(int msg, int vk)
    {
        bool down = msg is WM_KEYDOWN or WM_SYSKEYDOWN;
        if (!down) return false;

        // ----- Phím tắt Ctrl+Shift+Space: bật/tắt tiếng Việt -----
        if (vk == VK_SPACE && IsDown(VK_CONTROL) && IsDown(VK_SHIFT)
            && !IsDown(VK_MENU) && !IsDown(VK_LWIN) && !IsDown(VK_RWIN))
        {
            _engine.Reset();
            ToggleRequested?.Invoke();
            return true; // không gửi dấu cách vào ứng dụng
        }

        // Phím bổ trợ đứng một mình không kết thúc từ (ví dụ giữ Shift để gõ chữ hoa)
        if (vk is VK_SHIFT or VK_LSHIFT or VK_RSHIFT or VK_CONTROL or VK_LCONTROL or VK_RCONTROL
            or VK_MENU or VK_LMENU or VK_RMENU or VK_CAPITAL or VK_LWIN or VK_RWIN) return false;

        // Đổi cửa sổ -> bắt đầu từ mới
        IntPtr fg = GetForegroundWindow();
        if (fg != _lastWindow) { _lastWindow = fg; _engine.Reset(); }

        if (!Enabled) return false;

        // Phím tắt có Ctrl/Alt/Win: không can thiệp
        if (IsDown(VK_CONTROL) || IsDown(VK_MENU) || IsDown(VK_LWIN) || IsDown(VK_RWIN))
        {
            _engine.Reset();
            return false;
        }

        if (vk == VK_BACK)
        {
            _engine.Backspace();
            return false;
        }

        bool shiftDown = IsDown(VK_SHIFT);
        char c;
        if (vk is >= 0x41 and <= 0x5A) // A..Z
        {
            bool caps = (GetKeyState(VK_CAPITAL) & 1) != 0;
            bool upper = shiftDown ^ caps;
            c = (char)(upper ? vk : vk + 32);
        }
        else if (vk is >= 0x30 and <= 0x39 && !shiftDown) // 0..9 hàng trên
        {
            c = (char)vk;
        }
        else
        {
            // Dấu cách, Enter, dấu câu, phím mũi tên, Home/End... -> kết thúc từ
            _engine.Reset();
            return false;
        }

        var r = _engine.Process(c);
        if (!r.Handled) return false;
        Send(r.Backspaces, r.Insert);
        return true;
    }

    private static void Send(int backspaces, string text)
    {
        var inputs = new List<INPUT>(backspaces * 2 + text.Length * 2);
        for (int i = 0; i < backspaces; i++)
        {
            inputs.Add(Key(VK_BACK, '\0', 0));
            inputs.Add(Key(VK_BACK, '\0', KEYEVENTF_KEYUP));
        }
        foreach (char ch in text)
        {
            inputs.Add(Key(0, ch, KEYEVENTF_UNICODE));
            inputs.Add(Key(0, ch, KEYEVENTF_UNICODE | KEYEVENTF_KEYUP));
        }
        if (inputs.Count > 0)
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
    }

    private static INPUT Key(int vk, char scan, uint flags) => new()
    {
        type = INPUT_KEYBOARD,
        u = new InputUnion
        {
            ki = new KEYBDINPUT { wVk = (ushort)vk, wScan = scan, dwFlags = flags },
        },
    };

    public void Dispose()
    {
        if (_keyboardHook != IntPtr.Zero) { UnhookWindowsHookEx(_keyboardHook); _keyboardHook = IntPtr.Zero; }
        if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
    }
}
