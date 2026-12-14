using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Wrench.Native;

namespace Wrench.Services;

public static class InputSimulator
{
    public static IntPtr CaptureForegroundWindow() => User32.GetForegroundWindow();

    public static bool MatchesTargetProcess(IntPtr hwnd, string targetFilter)
    {
        if (string.IsNullOrWhiteSpace(targetFilter))
        {
            return true;
        }

        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        string filter = targetFilter.Trim();

        User32.GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid != 0)
        {
            try
            {
                using var proc = Process.GetProcessById((int)pid);
                if (proc.ProcessName.Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch
            {
            }
        }

        var sb = new StringBuilder(256);
        if (User32.GetWindowText(hwnd, sb, sb.Capacity) > 0)
        {
            if (sb.ToString().Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static async Task TypeTextAsync(IntPtr targetHwnd, string text, int delayMs)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (targetHwnd != IntPtr.Zero)
        {
            User32.SetForegroundWindow(targetHwnd);
            await Task.Delay(50);
        }

        int inputSize = Marshal.SizeOf<User32.INPUT>();

        foreach (char ch in text)
        {
            if (ch == '\r' || ch == '\n')
            {
                continue;
            }

            SendUnicodeChar(ch, inputSize);

            if (delayMs > 0)
            {
                await Task.Delay(delayMs);
            }
        }
    }

    private static void SendUnicodeChar(char ch, int inputSize)
    {
        var inputs = new User32.INPUT[2];
        inputs[0] = CreateUnicodeKey(ch, keyUp: false);
        inputs[1] = CreateUnicodeKey(ch, keyUp: true);
        User32.SendInput((uint)inputs.Length, inputs, inputSize);
    }

    private static User32.INPUT CreateUnicodeKey(char ch, bool keyUp) => new()
    {
        type = User32.InputKeyboard,
        U = new User32.InputUnion
        {
            ki = new User32.KEYBDINPUT
            {
                wVk = 0,
                wScan = ch,
                dwFlags = keyUp ? User32.KeyeventfUnicode | User32.KeyeventfKeyup : User32.KeyeventfUnicode,
                time = 0,
                dwExtraInfo = IntPtr.Zero
            }
        }
    };
}
