using System.Drawing.Drawing2D;
using System.Reflection;
using Svg;
using Wrench.Models;
using Wrench.Native;

namespace Wrench.UI;

public sealed class PopupMenuForm : Form
{
    private readonly List<PresetItem> _presets;
    private readonly List<MenuRow> _rows = [];
    private readonly Font _labelFont = Theme.CreateFont(10.5f);
    private readonly Font _badgeFont = Theme.CreateFont(9f);
    private readonly Font _footerFont = Theme.CreateFont(9f);

    private int _hoveredIndex = -1;
    private Rectangle _settingsIconRect;
    private Rectangle _exitIconRect;
    private int _hoveredFooterIcon = -1;

    private string _currentHotkey;
    private string _pendingHotkey;
    private Panel? _settingsPanel;
    private Label? _hotkeyBox;
    private bool _capturingKey;

    public event Action<PresetItem>? PresetSelected;
    public event Action<string>? HotkeyChanged;
    public event Action? ExitRequested;

    public PopupMenuForm(IReadOnlyList<PresetItem> presets, string currentHotkey)
    {
        _presets = presets.Take(9).ToList();
        _currentHotkey = currentHotkey;
        _pendingHotkey = currentHotkey;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Theme.Background;
        KeyPreview = true;

        BuildLayout();
        PositionAtBottomRight();
    }

    private void BuildLayout()
    {
        _rows.Clear();
        int y = Theme.Padding;
        int rowWidth = Theme.PopupWidth - Theme.Padding * 2;

        for (int i = 0; i < _presets.Count; i++)
        {
            _rows.Add(new MenuRow
            {
                Bounds = new Rectangle(Theme.Padding, y, rowWidth, Theme.ItemHeight),
                KeyNumber = i + 1,
                Preset = _presets[i],
                Label = _presets[i].Label
            });
            y += Theme.ItemHeight;
        }

        if (_presets.Count == 0)
        {
            _rows.Add(new MenuRow
            {
                Bounds = new Rectangle(Theme.Padding, y, rowWidth, Theme.ItemHeight),
                Label = "No presets in config.json"
            });
            y += Theme.ItemHeight;
        }

        _rows.Add(new MenuRow
        {
            Bounds = new Rectangle(Theme.Padding, y, rowWidth, Theme.SeparatorHeight),
            IsSeparator = true
        });
        y += Theme.SeparatorHeight;

        const int iconSize = 28;
        int rightX = Theme.PopupWidth - Theme.Padding - 4;
        _exitIconRect = new Rectangle(rightX - iconSize, y + 2, iconSize, iconSize);
        _settingsIconRect = new Rectangle(_exitIconRect.Left - iconSize - 6, y + 2, iconSize, iconSize);
        y += iconSize + 6 + Theme.Padding;

        ApplySize(Theme.PopupWidth, y);
    }

    private void ApplySize(int width, int height)
    {
        ClientSize = new Size(width, height);
        PositionAtBottomRight();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int cornerPref = 2;
        User32.DwmSetWindowAttribute(Handle, 33, ref cornerPref, sizeof(int));
        int borderColor = 0x002C2A2A;
        User32.DwmSetWindowAttribute(Handle, 34, ref borderColor, sizeof(int));
    }

    private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void PositionAtBottomRight()
    {
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(
            area.Right - Width - Theme.ScreenMargin,
            area.Bottom - Height - Theme.ScreenMargin
        );
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
        Focus();
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (!IsDisposed)
        {
            Close();
        }
    }

    private void EnterSettingsMode()
    {
        _pendingHotkey = _currentHotkey;
        _capturingKey = true;

        const int cardW = 256;
        const int cardH = 156;
        int activeTab = 0;

        _settingsPanel?.Dispose();
        _settingsPanel = new Panel
        {
            BackColor = Theme.Background,
            Size = new Size((int)(cardW * 0.84), (int)(cardH * 0.84))
        };
        _settingsPanel.Location = new Point((Width - _settingsPanel.Width) / 2, (Height - _settingsPanel.Height) / 2);

        var tabBar = new Panel
        {
            BackColor = ColorTranslator.FromHtml("#121214"),
            Location = new Point(12, 10),
            Size = new Size(cardW - 24, 32)
        };
        ApplyRoundedRegion(tabBar, 10);

        var tab0 = new Label
        {
            Text = "Hotkey",
            BackColor = Theme.Hover,
            ForeColor = Theme.TextPrimary,
            Font = _footerFont,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(4, 4),
            Size = new Size(140, 24),
            Cursor = Cursors.Hand
        };
        ApplyRoundedRegion(tab0, 8);

        var tab1 = new Label
        {
            Text = "?",
            BackColor = Color.Transparent,
            ForeColor = Theme.TextMuted,
            Font = _footerFont,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(148, 4),
            Size = new Size(80, 24),
            Cursor = Cursors.Hand
        };
        ApplyRoundedRegion(tab1, 8);

        _hotkeyBox = new Label
        {
            Text = _pendingHotkey,
            BackColor = Theme.Hover,
            ForeColor = Theme.TextPrimary,
            Font = _labelFont,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(12, 54),
            Size = new Size(cardW - 24, 38),
            Cursor = Cursors.Hand
        };
        ApplyRoundedRegion(_hotkeyBox, 8);
        _hotkeyBox.Click += (_, _) =>
        {
            _capturingKey = true;
            _hotkeyBox.Text = "Press a key...";
        };

        var aboutLabel = new Label
        {
            Text = "Wrench · Offline\nTarget: Growtopia",
            ForeColor = Theme.TextMuted,
            Font = _footerFont,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(12, 54),
            Size = new Size(cardW - 24, 48),
            Visible = false
        };

        var saveBtn = new Button
        {
            Text = "Save",
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Hover,
            ForeColor = Theme.TextPrimary,
            Font = _footerFont,
            Location = new Point(12, 106),
            Size = new Size(112, 30),
            Cursor = Cursors.Hand
        };
        saveBtn.FlatAppearance.BorderSize = 0;
        ApplyRoundedRegion(saveBtn, 8);
        saveBtn.Click += (_, _) =>
        {
            _currentHotkey = _pendingHotkey;
            HotkeyChanged?.Invoke(_currentHotkey);
            ExitSettingsMode();
        };

        var cancelBtn = new Button
        {
            Text = "Cancel",
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.BadgeBorder,
            ForeColor = Theme.TextPrimary,
            Font = _footerFont,
            Location = new Point(132, 106),
            Size = new Size(112, 30),
            Cursor = Cursors.Hand
        };
        cancelBtn.FlatAppearance.BorderSize = 0;
        ApplyRoundedRegion(cancelBtn, 8);
        cancelBtn.Click += (_, _) => ExitSettingsMode();

        void SwitchTab(int index)
        {
            activeTab = index;
            bool isHotkey = index == 0;
            _capturingKey = isHotkey;

            tab0.Text = isHotkey ? "Hotkey" : "Key";
            tab0.Size = new Size(isHotkey ? 140 : 80, 24);
            tab0.BackColor = isHotkey ? Theme.Hover : Color.Transparent;
            tab0.ForeColor = isHotkey ? Theme.TextPrimary : Theme.TextMuted;
            ApplyRoundedRegion(tab0, 8);

            tab1.Text = isHotkey ? "?" : "About";
            tab1.Location = new Point(tab0.Right + 4, 4);
            tab1.Size = new Size(isHotkey ? 80 : 140, 24);
            tab1.BackColor = !isHotkey ? Theme.Hover : Color.Transparent;
            tab1.ForeColor = !isHotkey ? Theme.TextPrimary : Theme.TextMuted;
            ApplyRoundedRegion(tab1, 8);

            _hotkeyBox.Visible = isHotkey;
            saveBtn.Visible = isHotkey;
            aboutLabel.Visible = !isHotkey;
        }

        tab0.Click += (_, _) => SwitchTab(0);
        tab1.Click += (_, _) => SwitchTab(1);

        tabBar.Controls.AddRange([tab0, tab1]);
        _settingsPanel.Controls.AddRange([tabBar, _hotkeyBox, aboutLabel, saveBtn, cancelBtn]);
        Controls.Add(_settingsPanel);
        ApplyRoundedRegion(_settingsPanel, Theme.CornerRadius);

        int step = 0;
        const int totalSteps = 8;
        var animTimer = new System.Windows.Forms.Timer { Interval = 16 };
        animTimer.Tick += (_, _) =>
        {
            if (_settingsPanel is null || IsDisposed)
            {
                animTimer.Stop();
                animTimer.Dispose();
                return;
            }

            step++;
            double t = (double)step / totalSteps;
            double ease = 1.0 - Math.Pow(1.0 - t, 3);
            double scale = 0.84 + 0.16 * ease;

            int w = (int)Math.Round(cardW * scale);
            int h = (int)Math.Round(cardH * scale);
            _settingsPanel.Size = new Size(w, h);
            _settingsPanel.Location = new Point((Width - w) / 2, (Height - h) / 2);
            ApplyRoundedRegion(_settingsPanel, Theme.CornerRadius);
            _settingsPanel.Invalidate();

            if (step >= totalSteps)
            {
                animTimer.Stop();
                animTimer.Dispose();
            }
        };
        animTimer.Start();

        Invalidate();
        Focus();
    }

    private static void ApplyRoundedRegion(Control control, int radius)
    {
        using var path = CreateRoundedPath(new Rectangle(0, 0, control.Width, control.Height), radius);
        control.Region = new Region(path);
    }

    private void ExitSettingsMode()
    {
        _capturingKey = false;
        if (_settingsPanel is not null)
        {
            Controls.Remove(_settingsPanel);
            _settingsPanel.Dispose();
            _settingsPanel = null;
        }
        BuildLayout();
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_settingsPanel is not null)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                ExitSettingsMode();
                return;
            }

            if (_capturingKey && e.KeyCode is not (Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin))
            {
                e.SuppressKeyPress = true;
                var parts = new List<string>();
                if (e.Control) parts.Add("Ctrl");
                if (e.Alt) parts.Add("Alt");
                if (e.Shift) parts.Add("Shift");
                parts.Add(e.KeyCode.ToString());
                _pendingHotkey = string.Join("+", parts);
                if (_hotkeyBox is not null)
                {
                    _hotkeyBox.Text = _pendingHotkey;
                }
            }
            return;
        }

        if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            Close();
            return;
        }

        int index = MapKeyToPresetIndex(e.KeyCode);
        if (index >= 0 && index < _presets.Count)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            var selected = _presets[index];
            Close();
            PresetSelected?.Invoke(selected);
            return;
        }

        base.OnKeyDown(e);
    }

    private static int MapKeyToPresetIndex(Keys key) => key switch
    {
        >= Keys.D1 and <= Keys.D9 => key - Keys.D1,
        >= Keys.NumPad1 and <= Keys.NumPad9 => key - Keys.NumPad1,
        _ => -1
    };

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_settingsPanel is not null)
        {
            return;
        }
        int footerHit = _settingsIconRect.Contains(e.Location) ? 0 : (_exitIconRect.Contains(e.Location) ? 1 : -1);
        int hit = footerHit >= 0 ? -1 : HitTest(e.Location);
        if (hit == _hoveredIndex && footerHit == _hoveredFooterIcon)
        {
            return;
        }

        _hoveredIndex = hit;
        _hoveredFooterIcon = footerHit;
        Cursor = (hit >= 0 && _rows[hit].IsInteractive) || footerHit >= 0 ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left || _settingsPanel is not null)
        {
            return;
        }

        if (_settingsIconRect.Contains(e.Location))
        {
            EnterSettingsMode();
            return;
        }

        if (_exitIconRect.Contains(e.Location))
        {
            Close();
            ExitRequested?.Invoke();
            return;
        }

        int hit = HitTest(e.Location);
        if (hit < 0)
        {
            return;
        }

        var row = _rows[hit];
        if (row.Preset is not null)
        {
            var selected = row.Preset;
            Close();
            PresetSelected?.Invoke(selected);
        }
        else
        {
            row.Action?.Invoke();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredIndex == -1)
        {
            return;
        }

        _hoveredIndex = -1;
        Cursor = Cursors.Default;
        Invalidate();
    }

    private int HitTest(Point pt)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            if (!_rows[i].IsSeparator && _rows[i].Bounds.Contains(pt))
            {
                return i;
            }
        }
        return -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        for (int i = 0; i < _rows.Count; i++)
        {
            DrawRow(g, _rows[i], i == _hoveredIndex);
        }

        DrawFooterIcons(g);

        if (_settingsPanel is not null)
        {
            using var dimBrush = new SolidBrush(Color.FromArgb(242, 10, 10, 12));
            g.FillRectangle(dimBrush, ClientRectangle);
        }
    }

    private void DrawRow(Graphics g, MenuRow row, bool isHovered)
    {
        if (row.IsSeparator)
        {
            int lineY = row.Bounds.Top + row.Bounds.Height / 2;
            using var sepPen = new Pen(Theme.Border, 1);
            g.DrawLine(sepPen, row.Bounds.Left + 4, lineY, row.Bounds.Right - 4, lineY);
            return;
        }

        if (isHovered && row.IsInteractive)
        {
            using var hoverBrush = new SolidBrush(Theme.Hover);
            using var hoverPath = CreateRoundedPath(row.Bounds, 8);
            g.FillPath(hoverBrush, hoverPath);
        }

        if (row.KeyNumber.HasValue)
        {
            DrawPresetRow(g, row, row.Bounds);
        }
        else
        {
            DrawFooterRow(g, row, row.Bounds);
        }
    }

    private void DrawPresetRow(Graphics g, MenuRow row, Rectangle bounds)
    {
        if (bounds.Width <= Theme.BadgeSize + 12)
        {
            return;
        }

        var badgeRect = new Rectangle(
            bounds.Left + 8,
            bounds.Top + (bounds.Height - Theme.BadgeSize) / 2,
            Theme.BadgeSize,
            Theme.BadgeSize
        );

        using var badgeBrush = new SolidBrush(Theme.BadgeBackground);
        using var badgePath = CreateRoundedPath(badgeRect, 6);
        g.FillPath(badgeBrush, badgePath);

        using var badgeTextBrush = new SolidBrush(Theme.Background);
        using var mutedBrush = new SolidBrush(Theme.TextMuted);
        using var primaryBrush = new SolidBrush(Theme.TextPrimary);
        using var centerSf = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        using var leftSf = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        g.DrawString(row.KeyNumber!.Value.ToString(), _badgeFont, primaryBrush, badgeRect, centerSf);

        var titleRect = new RectangleF(
            badgeRect.Right + 10,
            bounds.Top + 7,
            bounds.Right - (badgeRect.Right + 14),
            20
        );

        g.DrawString(row.Label, _labelFont, primaryBrush, titleRect, leftSf);

        string preview = row.Preset?.Texts.Count > 0
            ? row.Preset.Texts[0]
            : (row.Preset?.Text ?? string.Empty);

        if (!string.IsNullOrEmpty(preview))
        {
            var subRect = new RectangleF(
                badgeRect.Right + 10,
                bounds.Top + 27,
                bounds.Right - (badgeRect.Right + 14),
                18
            );

            g.DrawString(preview, _footerFont, mutedBrush, subRect, leftSf);
        }
    }

    private void DrawFooterRow(Graphics g, MenuRow row, Rectangle bounds)
    {
        var textRect = new RectangleF(
            bounds.Left + 8,
            bounds.Top,
            bounds.Width - 16,
            bounds.Height
        );

        using var brush = new SolidBrush(row.Action is not null ? Theme.TextPrimary : Theme.TextMuted);
        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        g.DrawString(row.Label, _footerFont, brush, textRect, sf);
    }

    private static readonly Bitmap? CogIconMuted = LoadSvgIcon("Wrench.assets.cog.svg", 18, Theme.TextMuted);
    private static readonly Bitmap? CogIconHover = LoadSvgIcon("Wrench.assets.cog.svg", 18, Theme.TextPrimary);
    private static readonly Bitmap? CancelIconMuted = LoadSvgIcon("Wrench.assets.cancel.svg", 18, Theme.TextMuted);
    private static readonly Bitmap? CancelIconHover = LoadSvgIcon("Wrench.assets.cancel.svg", 18, Theme.TextPrimary);

    private static Bitmap? LoadSvgIcon(string resourceName, int size, Color color)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return null;
        }

        var doc = SvgDocument.Open<SvgDocument>(stream);
        var paint = new SvgColourServer(color);
        doc.Color = paint;
        foreach (var el in doc.Descendants())
        {
            if (el.Stroke is not null && el.Stroke != SvgPaintServer.None)
            {
                el.Stroke = paint;
            }
            if (el.Fill is not null && el.Fill != SvgPaintServer.None)
            {
                el.Fill = paint;
            }
        }
        return doc.Draw(size, size);
    }

    private void DrawFooterIcons(Graphics g)
    {
        DrawIconButton(g, _settingsIconRect, _hoveredFooterIcon == 0, _hoveredFooterIcon == 0 ? CogIconHover : CogIconMuted);
        DrawIconButton(g, _exitIconRect, _hoveredFooterIcon == 1, _hoveredFooterIcon == 1 ? CancelIconHover : CancelIconMuted);

        if (_hoveredFooterIcon == 0)
        {
            DrawTooltip(g, _settingsIconRect, "Settings");
        }
        else if (_hoveredFooterIcon == 1)
        {
            DrawTooltip(g, _exitIconRect, "Exit");
        }
    }

    private void DrawTooltip(Graphics g, Rectangle anchorRect, string text)
    {
        var textSize = g.MeasureString(text, _footerFont, 200, StringFormat.GenericTypographic);
        int w = (int)Math.Ceiling(textSize.Width) + 14;
        int h = (int)Math.Ceiling(textSize.Height) + 8;

        int x = Math.Clamp(anchorRect.X + (anchorRect.Width - w) / 2, 6, Width - w - 6);
        int y = anchorRect.Top - h - 12;

        var tipRect = new Rectangle(x, y, w, h);
        using var bgBrush = new SolidBrush(Theme.BadgeBackground);
        using var borderPen = new Pen(Theme.Border, 1);
        using var path = CreateRoundedPath(tipRect, 6);
        g.FillPath(bgBrush, path);
        g.DrawPath(borderPen, path);

        using var textBrush = new SolidBrush(Theme.TextPrimary);
        using var sf = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString(text, _footerFont, textBrush, tipRect, sf);
    }

    private static void DrawIconButton(Graphics g, Rectangle rect, bool hovered, Bitmap? icon)
    {
        if (hovered)
        {
            using var hoverBrush = new SolidBrush(Theme.Hover);
            using var hoverPath = CreateRoundedPath(rect, 6);
            g.FillPath(hoverBrush, hoverPath);
        }

        if (icon is not null)
        {
            g.DrawImage(icon, rect.X + (rect.Width - icon.Width) / 2, rect.Y + (rect.Height - icon.Height) / 2);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _settingsPanel?.Dispose();
            _labelFont.Dispose();
            _badgeFont.Dispose();
            _footerFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
