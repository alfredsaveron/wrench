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

    public event Action<PresetItem>? PresetSelected;
    public event Action? OpenConfigRequested;
    public event Action? ExitRequested;

    public PopupMenuForm(IReadOnlyList<PresetItem> presets)
    {
        _presets = presets.Take(9).ToList();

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

    protected override void OnKeyDown(KeyEventArgs e)
    {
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
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_settingsIconRect.Contains(e.Location))
        {
            Close();
            OpenConfigRequested?.Invoke();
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
            _labelFont.Dispose();
            _badgeFont.Dispose();
            _footerFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
