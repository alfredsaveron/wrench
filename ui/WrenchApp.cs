using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Reflection;
using Wrench.Models;
using Wrench.Native;
using Wrench.Services;

namespace Wrench.UI;

public sealed class TrayAppContext : ApplicationContext
{
    private readonly ConfigManager _configManager;
    private readonly HotkeyManager _hotkeyManager;
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _trayIcon;

    private PopupMenuForm? _activePopup;
    private IntPtr _lastForegroundHwnd;
    private DateTime _lastTypedUtc = DateTime.MinValue;

    public TrayAppContext()
    {
        _configManager = new ConfigManager();
        _hotkeyManager = new HotkeyManager();
        _hotkeyManager.HotkeyPressed += (_, _) => ShowPopupMenu();
        _hotkeyManager.Register(_configManager.Config.Hotkey);

        _trayIcon = CreateTrayIcon();

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "Wrench",
            Visible = true
        };

        _notifyIcon.MouseClick += (_, _) => ShowPopupMenu();
    }

    private void ShowPopupMenu()
    {
        if (_activePopup is { IsDisposed: false })
        {
            _activePopup.Close();
            return;
        }

        _lastForegroundHwnd = InputSimulator.CaptureForegroundWindow();

        var popup = new PopupMenuForm(_configManager.Presets, _configManager.Config.Hotkey);
        popup.PresetSelected += OnPresetSelected;
        popup.HotkeyChanged += newHotkey =>
        {
            _configManager.Config.Hotkey = newHotkey;
            _configManager.Save();
            _hotkeyManager.Register(newHotkey);
        };
        popup.ExitRequested += ExitApp;
        popup.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_activePopup, popup))
            {
                _activePopup = null;
            }
            popup.Dispose();
            TrimMemory();
        };

        _activePopup = popup;
        popup.Show();
    }

    private async void OnPresetSelected(PresetItem preset)
    {
        if ((DateTime.UtcNow - _lastTypedUtc).TotalSeconds < 25)
        {
            return;
        }

        if (!InputSimulator.MatchesTargetProcess(_lastForegroundHwnd, "Growtopia"))
        {
            return;
        }

        _lastTypedUtc = DateTime.UtcNow;
        await InputSimulator.TypeTextAsync(_lastForegroundHwnd, preset.GetRandomText(), 35);
    }

    private void OpenConfigFile()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _configManager.ConfigPath,
                UseShellExecute = true
            });
        }
        catch
        {
            try
            {
                Process.Start("notepad.exe", _configManager.ConfigPath);
            }
            catch
            {
            }
        }
    }

    private void ReloadConfig()
    {
        var config = _configManager.Reload();
        _hotkeyManager.Register(config.Hotkey);
    }

    private void ExitApp()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _hotkeyManager.Dispose();
        Application.Exit();
        Environment.Exit(0);
    }

    private static Icon CreateTrayIcon()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Wrench.assets.wrench.png");
        if (stream is not null)
        {
            using var source = new Bitmap(stream);
            using var resized = new Bitmap(32, 32);
            using var g = Graphics.FromImage(resized);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(source, 0, 0, 32, 32);
            return Icon.FromHandle(resized.GetHicon());
        }

        using var bmp = new Bitmap(16, 16);
        using var fallbackG = Graphics.FromImage(bmp);
        fallbackG.SmoothingMode = SmoothingMode.AntiAlias;
        fallbackG.Clear(Color.Transparent);

        using var bgBrush = new SolidBrush(Theme.Background);
        using var borderPen = new Pen(Theme.BadgeBorder, 1);
        using var glyphPen = new Pen(Theme.TextPrimary, 1.6f);

        fallbackG.FillRectangle(bgBrush, 1, 1, 14, 14);
        fallbackG.DrawRectangle(borderPen, 1, 1, 13, 13);
        fallbackG.DrawLine(glyphPen, 5, 11, 11, 5);
        fallbackG.DrawArc(glyphPen, 9, 3, 4, 4, 30, 240);

        return Icon.FromHandle(bmp.GetHicon());
    }

    private static void TrimMemory()
    {
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
        GC.WaitForPendingFinalizers();
        using var proc = Process.GetCurrentProcess();
        User32.SetProcessWorkingSetSize(proc.Handle, (IntPtr)(-1), (IntPtr)(-1));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _activePopup?.Dispose();
            _hotkeyManager.Dispose();
            _notifyIcon.Dispose();
            _trayIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
