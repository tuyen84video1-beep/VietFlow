using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VietFlow;

public sealed class KeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int VK_BACK = 0x08;
    private const int VK_SPACE = 0x20;
    private const int VK_RETURN = 0x0D;
    private const int VK_TAB = 0x09;
    private const int VK_ESCAPE = 0x1B;
    private const int VK_F12 = 0x7B;
    private const int LLKHF_INJECTED = 0x10;

    private readonly LowLevelKeyboardProc _proc;
    private IntPtr _hook;
    private readonly VietFlowEngine _engine = new();
    private string _lastRendered = "";
    private IntPtr _lastWindow = IntPtr.Zero;
    private bool _enabled = true;
    private bool _disposed;

    public event Action<bool>? EnabledChanged;
    public bool Enabled => _enabled;

    public KeyboardHook()
    {
        _proc = HookCallback;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException("Không thể cài keyboard hook. Hãy thử chạy ứng dụng lại.");
    }

    public void SetEnabled(bool value)
    {
        _enabled = value;
        _engine.Reset();
        _lastRendered = "";
        EnabledChanged?.Invoke(_enabled);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
        {
            var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            if ((data.flags & LLKHF_INJECTED) != 0)
                return CallNextHookEx(_hook, nCode, wParam, lParam);

            IntPtr foreground = GetForegroundWindow();
            if (_lastWindow != IntPtr.Zero && foreground != _lastWindow)
            {
                _engine.Reset();
                _lastRendered = "";
            }
            _lastWindow = foreground;

            if (!_enabled)
                return CallNextHookEx(_hook, nCode, wParam, lParam);

            // Ctrl+Shift+F12 toggles VietFlow. The shortcut is consumed.
            if (data.vkCode == VK_F12 && IsDown(0x11) && IsDown(0x10))
            {
                SetEnabled(!_enabled);
                return (IntPtr)1;
            }

            // Never interfere with common Ctrl/Alt/Win shortcuts.
            if (IsDown(0x11) || IsDown(0x12) || IsDown(0x5B) || IsDown(0x5C))
            {
                CommitComposition();
                return CallNextHookEx(_hook, nCode, wParam, lParam);
            }

            uint vk = data.vkCode;
            bool shift = IsDown(0x10);

            if (vk == VK_BACK && _engine.HasComposition)
            {
                ReplaceRendered("");
                _engine.Backspace();
                RenderCurrent();
                return (IntPtr)1;
            }

            if (TryGetTone(vk, shift, out ToneMark tone))
            {
                if (_engine.TryApplyTone(tone))
                {
                    RenderCurrent();
                    return (IntPtr)1;
                }
                // A tone key without a valid vowel is literal.
                char literal = vk == 0xBA ? (shift ? ':' : ';') : (shift ? '"' : '\'');
                _engine.AddLiteral(literal);
                RenderCurrent();
                return (IntPtr)1;
            }

            if (vk >= 0x41 && vk <= 0x5A)
            {
                char c = (char)(shift ? vk : vk + 32);
                _engine.AddLetter(c);
                RenderCurrent();
                return (IntPtr)1;
            }

            // A separator commits the current composition; let Windows type it.
            if (vk == VK_SPACE || vk == VK_RETURN || vk == VK_TAB || vk == VK_ESCAPE ||
                (vk >= 0x30 && vk <= 0x39) || IsPunctuation(vk))
            {
                CommitComposition();
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private void RenderCurrent()
    {
        string next = _engine.Output;
        ReplaceRendered(next);
        _lastRendered = next;
    }

    private void ReplaceRendered(string next)
    {
        int backspaces = _lastRendered.Length;
        if (backspaces > 0)
        {
            var inputs = new INPUT[backspaces];
            for (int i = 0; i < backspaces; i++)
                inputs[i] = INPUT.Key(VK_BACK, false);
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }
        if (!string.IsNullOrEmpty(next))
        {
            var inputs = next.SelectMany(c => new[] { INPUT.Unicode(c, false), INPUT.Unicode(c, true) }).ToArray();
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        }
        _lastRendered = next;
    }

    private void CommitComposition()
    {
        _engine.Reset();
        _lastRendered = "";
    }

    private static bool TryGetTone(uint vk, bool shift, out ToneMark tone)
    {
        tone = vk switch
        {
            0x4A => ToneMark.Acute,       // J
            0x4B => ToneMark.Grave,       // K
            0x4C => ToneMark.HookAbove,   // L
            0xBA when !shift => ToneMark.Tilde, // ;
            0xDE when !shift => ToneMark.DotBelow, // '
            _ => ToneMark.None
        };
        return tone != ToneMark.None;
    }

    private static bool IsPunctuation(uint vk) =>
        vk is 0xBC or 0xBE or 0xBF or 0xBA or 0xDE or 0xDB or 0xDD or 0xDC or 0xC0;

    private static bool IsDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_hook != IntPtr.Zero) UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode, scanCode, flags, time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
        public static INPUT Key(ushort vk, bool up) => new()
        {
            type = 1,
            U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? 0x0002u : 0u } }
        };
        public static INPUT Unicode(char c, bool up) => new()
        {
            type = 1,
            U = new InputUnion { ki = new KEYBDINPUT { wScan = c, dwFlags = 0x0004u | (up ? 0x0002u : 0u) } }
        };
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk, wScan;
        public uint dwFlags, time;
        public UIntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
}
