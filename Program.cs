using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace MouseGestures;

// ---------------------------------------------------------------------------
// Mouse buttons / keyboard virtual keys
// ---------------------------------------------------------------------------
internal enum Button { Left, Right, Middle, X1 }

// ---------------------------------------------------------------------------
// Native structs
// ---------------------------------------------------------------------------
[StructLayout(LayoutKind.Sequential)]
internal struct POINT
{
    public int x;
    public int y;
}

[StructLayout(LayoutKind.Sequential)]
internal struct KBDLLHOOKSTRUCT
{
    public int idHook;
    public uint threadId;
    public uint flags;
    public uint vk;
    public uint scan;
    public uint time;
    public IntPtr dwExtraInfo;
    public IntPtr u;
    public IntPtr v;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MSG
{
    public IntPtr hwnd;
    public uint message;
    public IntPtr wParam;
    public IntPtr lParam;
    public DateTime time;
    public POINT pt;
}

// ---------------------------------------------------------------------------
// Main program
// ---------------------------------------------------------------------------
internal static class Program
{
    private const int WH_MOUSE_LL = 13;
    private const int WH_KEYBOARD_LL = 14;

    private const int WM_MOUSEMOVE = 0x0200;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const int WM_XBUTTONDOWN = 0x020B;
    private const int WM_XBUTTONUP = 0x020C;

    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;

    private const int SW_MINIMIZE = 6;

    private const uint VK_LWIN = 0x5B;
    private const uint VK_D = 0x44;
    private const uint VK_CAPSLOCK = 0x14;
    private const uint VK_VOLUME_MUTE = 0xAD;
    private const uint VK_VOLUME_UP = 0xE2;
    private const uint VK_VOLUME_DOWN = 0xE3;

    private const uint KEYEVENTF_KEYDOWN = 0x0002;
    private const uint KEYEVENTF_KEYUP = 0x0004;

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
    private static readonly HookProc MouseHookCallback = MouseHookProc;
    private delegate IntPtr KeyboardHookDelegate(int nCode, IntPtr wParam, IntPtr lParam);
    private static readonly KeyboardHookDelegate KeyboardHookCallback = KeyboardHookProc;

    // P/Invoke declarations
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc ph, IntPtr hMod, IntPtr lpThreadId);

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern IntPtr SetWindowsHookExKeyboard(int idHook, KeyboardHookDelegate ph, IntPtr hMod, IntPtr lpThreadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool GetMessage(ref MSG lpMsg, IntPtr hWnd, int wMsgFilterMin, int wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG lpMsg);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern bool LockWorkStation();

    // -----------------------------------------------------------------------
    // State
    // -----------------------------------------------------------------------
    private static IntPtr s_mouseHook = IntPtr.Zero;
    private static IntPtr s_keyboardHook = IntPtr.Zero;
    private static GestureEngine s_engine;
    private static bool s_winDown;

    // gesture name -> action name
    private static readonly Dictionary<string, string> GestureActions = new Dictionary<string, string>
    {
        { "Shake", "Minimize" },
        { "DoubleClick", "ShowDesktop" },
        { "TripleClick", "Minimize" },
        { "Drag", "VolumeUp" },
        { "Hover", "Lock" },
        { "Win+D", "Minimize" },
    };

    private static int Main()
    {
        s_engine = new GestureEngine();
        s_engine.Gesture += OnGestureDetected;

        // Install the low-level mouse hook (global hook: threadId 0).
        s_mouseHook = SetWindowsHookEx(WH_MOUSE_LL, MouseHookCallback, IntPtr.Zero, IntPtr.Zero);
        if (s_mouseHook == IntPtr.Zero)
        {
            Console.WriteLine("Failed to install the low-level mouse hook.");
            return 1;
        }

        // Install the low-level keyboard hook (used to detect Win+D).
        s_keyboardHook = SetWindowsHookExKeyboard(WH_KEYBOARD_LL, KeyboardHookCallback, IntPtr.Zero, IntPtr.Zero);
        if (s_keyboardHook == IntPtr.Zero)
        {
            Console.WriteLine("Failed to install the low-level keyboard hook.");
            UnhookWindowsHookEx(s_mouseHook);
            return 1;
        }

        Console.WriteLine("Mouse gesture engine running. Press Ctrl+C to stop.");

        Console.CancelKeyPress += (s, e) =>
        {
            e.Cancel = true;
            UnhookWindowsHookEx(s_mouseHook);
            UnhookWindowsHookEx(s_keyboardHook);
            Environment.Exit(0);
        };

        // Periodically check for the "Hover" gesture (mouse idle for 4s).
        using (var hoverTimer = new Timer(_ => s_engine.CheckHover(), null, 500, 500))
        {
            // Message pump for the thread (required for hooks/hotkeys).
            MSG msg = new MSG();
            while (GetMessage(ref msg, IntPtr.Zero, 0, 0))
            {
                TranslateMessage(ref msg);
                DispatchMessage(ref msg);
            }
        }

        return 0;
    }

    // -----------------------------------------------------------------------
    // Low-level mouse hook
    // -----------------------------------------------------------------------
    private static IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        int msg = wParam.ToInt32();
        bool isMouseMsg =
            msg == WM_MOUSEMOVE ||
            msg == WM_LBUTTONDOWN || msg == WM_LBUTTONUP ||
            msg == WM_RBUTTONDOWN || msg == WM_RBUTTONUP ||
            msg == WM_MBUTTONDOWN || msg == WM_MBUTTONUP ||
            msg == WM_XBUTTONDOWN || msg == WM_XBUTTONUP;

        if (isMouseMsg)
        {
            POINT pt;
            GetCursorPos(out pt);
            switch (msg)
            {
                case WM_MOUSEMOVE: s_engine.MouseMove(pt.x, pt.y); break;
                case WM_LBUTTONDOWN: s_engine.MouseDown((int)Button.Left, pt.x, pt.y); break;
                case WM_LBUTTONUP: s_engine.MouseUp(); break;
                case WM_RBUTTONDOWN: s_engine.MouseDown((int)Button.Right, pt.x, pt.y); break;
                case WM_RBUTTONUP: s_engine.MouseUp(); break;
                case WM_MBUTTONDOWN: s_engine.MouseDown((int)Button.Middle, pt.x, pt.y); break;
                case WM_MBUTTONUP: s_engine.MouseUp(); break;
                case WM_XBUTTONDOWN: s_engine.MouseDown((int)Button.X1, pt.x, pt.y); break;
                case WM_XBUTTONUP: s_engine.MouseUp(); break;
            }
        }

        return CallNextHookEx(s_mouseHook, nCode, wParam, lParam);
    }

    // -----------------------------------------------------------------------
    // Low-level keyboard hook (detects Win+D)
    // -----------------------------------------------------------------------
    private static IntPtr KeyboardHookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        int msg = wParam.ToInt32();
        if (msg == WM_KEYDOWN || msg == WM_KEYUP)
        {
            KBDLLHOOKSTRUCT k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
            if (k.vk == VK_LWIN)
            {
                if (msg == WM_KEYDOWN) s_winDown = true;
                else s_winDown = false;
            }
            if (s_winDown && msg == WM_KEYDOWN && k.vk == VK_D)
            {
                OnGestureDetected("Win+D");
            }
        }
        return CallNextHookEx(s_keyboardHook, nCode, wParam, lParam);
    }

    // -----------------------------------------------------------------------
    // Gesture -> action dispatch
    // -----------------------------------------------------------------------
    private static void OnGestureDetected(string gesture)
    {
        if (!GestureActions.TryGetValue(gesture, out string action))
        {
            Console.WriteLine($"[gesture] {gesture} (no action configured)");
            return;
        }
        Console.WriteLine($"[gesture] {gesture} -> action '{action}'");
        switch (action)
        {
            case "Minimize":
                ShowWindow(GetForegroundWindow(), SW_MINIMIZE);
                break;
            case "ShowDesktop":
                ShowDesktopViaShell();
                break;
            case "VolumeUp":
                KeyPress(VK_VOLUME_UP);
                break;
            case "VolumeDown":
                KeyPress(VK_VOLUME_DOWN);
                break;
            case "CapsLock":
                KeyPress(VK_CAPSLOCK);
                break;
            case "Lock":
                LockWorkStation();
                break;
        }
    }

    private static void KeyPress(uint vk)
    {
        byte b = (byte)vk;
        keybd_event(b, 0, KEYEVENTF_KEYDOWN, UIntPtr.Zero);
        keybd_event(b, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

    // Windows has no ShowDesktop() Win32 API; use the Shell COM automation
    // object which exposes ToggleDesktop().
    private static void ShowDesktopViaShell()
    {
        Type shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType == null) return;
        object shell = Activator.CreateInstance(shellType);
        shellType.InvokeMember("ToggleDesktop", System.Reflection.BindingFlags.InvokeMethod, null, shell, null);
        Marshal.ReleaseComObject(shell);
    }
}

// ---------------------------------------------------------------------------
// Gesture engine: tracks mouse events and fires gesture names
// ---------------------------------------------------------------------------
internal sealed class GestureEngine
{
    public event Action<string> Gesture;

    private readonly List<(int x, int y, DateTime)> _moves = new List<(int x, int y, DateTime)>();
    private DateTime _lastActivity = DateTime.MinValue;
    private int _lastClickButton = -1;
    private int _lastClickX;
    private int _lastClickY;
    private DateTime _lastClickTime;
    private int _consecutiveClicks;
    private bool _dragging;
    private int _dragStartX;
    private int _dragStartY;
    private DateTime _lastFire = DateTime.MinValue;
    private string _lastFireName;
    private bool _hoverFired;

    // MouseMove
    public void MouseMove(int x, int y)
    {
        var now = DateTime.UtcNow;
        _moves.Add((x, y, now));
        if (_moves.Count > 80) _moves.RemoveAt(0);
        _lastActivity = now;
        _hoverFired = false;

        // Drag: press and move more than 12px before release
        if (_dragging && (Math.Abs(x - _dragStartX) > 12 || Math.Abs(y - _dragStartY) > 12))
        {
            _dragging = false;
            Fire("Drag");
        }

        // Shake: rapid oscillation (several moves inside a short window with
        // direction changes and a decent amount of travel)
        if (IsShake()) Fire("Shake");
    }

    // MouseDown
    public void MouseDown(int btn, int x, int y)
    {
        var now = DateTime.UtcNow;
        if (_lastClickButton == btn &&
            (now - _lastClickTime).TotalMilliseconds <= 500 &&
            Math.Abs(x - _lastClickX) <= 30 &&
            Math.Abs(y - _lastClickY) <= 30)
        {
            _consecutiveClicks++;
            if (_consecutiveClicks == 2) Fire("DoubleClick");
            if (_consecutiveClicks >= 3) Fire("TripleClick");
        }
        else
        {
            _consecutiveClicks = 1;
        }

        _lastClickButton = btn;
        _lastClickTime = now;
        _lastClickX = x;
        _lastClickY = y;
        _lastActivity = now;
        _hoverFired = false;

        // start tracking a potential drag
        _dragging = true;
        _dragStartX = x;
        _dragStartY = y;
    }

    // MouseUp
    public void MouseUp()
    {
        _dragging = false;
    }

    // Hover: called periodically; fires if the mouse has been idle for 4s
    public void CheckHover()
    {
        if (IsIdle() && !_hoverFired)
        {
            Fire("Hover");
            _hoverFired = true;
        }
    }

    private bool IsIdle()
    {
        return _lastActivity != DateTime.MinValue &&
               (DateTime.UtcNow - _lastActivity).TotalMilliseconds > 4000;
    }

    // Shake detection over the recent move history
    private bool IsShake()
    {
        var cutoff = DateTime.UtcNow.AddMilliseconds(-1500);
        var pts = new List<(int x, int y)>();
        foreach (var m in _moves)
        {
            if (m.Item3 >= cutoff) pts.Add((m.x, m.y));
        }
        if (pts.Count < 5) return false;

        double total = 0;
        bool altX = false, altY = false;
        int prevX = 0, prevY = 0;
        for (int i = 1; i < pts.Count; i++)
        {
            int dx = pts[i].x - pts[i - 1].x;
            int dy = pts[i].y - pts[i - 1].y;
            total += Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (dx != 0)
            {
                int s = Math.Sign(dx);
                if (prevX != 0 && s != prevX) altX = true;
                if (dx > 0) prevX = 1; else if (dx < 0) prevX = -1;
            }
            if (dy != 0)
            {
                int s = Math.Sign(dy);
                if (prevY != 0 && s != prevY) altY = true;
                if (dy > 0) prevY = 1; else if (dy < 0) prevY = -1;
            }
        }
        return total > 60 && (altX || altY);
    }

    // Fire a gesture (debounced so the same gesture doesn't spam)
    private void Fire(string name)
    {
        var now = DateTime.UtcNow;
        if (_lastFireName != null && name == _lastFireName &&
            (now - _lastFire).TotalMilliseconds < 1500)
        {
            return;
        }
        _lastFire = now;
        _lastFireName = name;
        var h = Gesture;
        if (h != null) h(name);
    }
}
