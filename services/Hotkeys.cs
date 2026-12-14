using Wrench.Native;

namespace Wrench.Services;

public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private const int HotkeyId = 0x5752;
    private bool _registered;

    public event EventHandler? HotkeyPressed;

    public HotkeyManager()
    {
        CreateHandle(new CreateParams());
    }

    public bool Register(string hotkeyString)
    {
        Unregister();

        if (!TryParseHotkey(hotkeyString, out uint modifiers, out uint vk))
        {
            return false;
        }

        _registered = User32.RegisterHotKey(Handle, HotkeyId, modifiers | User32.ModNoRepeat, vk);
        return _registered;
    }

    public void Unregister()
    {
        if (_registered && Handle != IntPtr.Zero)
        {
            User32.UnregisterHotKey(Handle, HotkeyId);
            _registered = false;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == User32.WmHotkey && m.WParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
        }

        base.WndProc(ref m);
    }

    private static bool TryParseHotkey(string input, out uint modifiers, out uint vk)
    {
        modifiers = 0;
        vk = 0;

        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        string[] parts = input.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < parts.Length - 1; i++)
        {
            switch (parts[i].ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= User32.ModControl;
                    break;
                case "alt":
                    modifiers |= User32.ModAlt;
                    break;
                case "shift":
                    modifiers |= User32.ModShift;
                    break;
                case "win":
                case "windows":
                    modifiers |= User32.ModWin;
                    break;
                default:
                    return false;
            }
        }

        string keyPart = parts[^1];
        if (Enum.TryParse<Keys>(keyPart, true, out Keys key))
        {
            vk = (uint)key;
            return vk != 0;
        }

        if (keyPart.Length == 1 && char.IsDigit(keyPart[0]))
        {
            vk = (uint)(Keys.D0 + (keyPart[0] - '0'));
            return true;
        }

        return false;
    }

    public void Dispose()
    {
        Unregister();
        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }
    }
}
