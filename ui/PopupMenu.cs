using System.Drawing.Drawing2D;
using System.Reflection;
using Svg;
using Wrench.Models;

namespace Wrench.UI;

public sealed class PopupMenuForm : Form
{
    private const int SwipeActionWidth = 56;
    private const int SwipeThreshold = 6;
    private const int SnapThreshold = 28;

    private readonly List<PresetItem> _presets;
    private readonly List<MenuRow> _rows = [];
    private readonly Font _labelFont = Theme.CreateFont(9.5f);
    private readonly Font _badgeFont = Theme.CreateFont(8.5f);
    private readonly Font _footerFont = Theme.CreateFont(8.5f);

    private int _hoveredIndex = -1;
    private int _swipedRowIndex = -1;
    private int _dragRowIndex = -1;
    private Point _dragStart;
    private int _dragOffsetX;
    private bool _isDragging;

    private Panel? _editPanel;
    private PresetItem? _editingPreset;
    private TextBox? _labelBox;
    private TextBox? _textsBox;
    private Rectangle _settingsIconRect;
    private Rectangle _exitIconRect;
    private int _hoveredFooterIcon = -1;

    public event Action<PresetItem>? PresetSelected;
    public event Action? PresetEdited;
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
        using var path = CreateRoundedPath(new Rectangle(0, 0, Width, Height), Theme.CornerRadius);
        Region = new Region(path);
        PositionAtBottomRight();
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

    private void EnterEditMode(PresetItem preset)
    {
        _editingPreset = preset;
        _swipedRowIndex = -1;
        _dragOffsetX = 0;

        _editPanel?.Dispose();
        _editPanel = new Panel
        {
            BackColor = Theme.Background,
            Location = new Point(1, 1),
            Size = new Size(Theme.PopupWidth - 2, 226)
        };

        var title = new Label
        {
            Text = "Edit Preset",
            ForeColor = Theme.TextPrimary,
            Font = Theme.CreateFont(9.5f, FontStyle.Bold),
            Location = new Point(12, 10),
            AutoSize = true
        };

        var labelCaption = new Label
        {
            Text = "Label",
            ForeColor = Theme.TextMuted,
            Font = _footerFont,
            Location = new Point(12, 34),
            AutoSize = true
        };

        _labelBox = new TextBox
        {
            Text = preset.Label,
            BackColor = Theme.BadgeBackground,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = _labelFont,
            Location = new Point(12, 52),
            Width = Theme.PopupWidth - 26
        };

        var textsCaption = new Label
        {
            Text = "Texts (one per line)",
            ForeColor = Theme.TextMuted,
            Font = _footerFont,
            Location = new Point(12, 82),
            AutoSize = true
        };

        var lines = preset.Texts.Count > 0 ? preset.Texts : (string.IsNullOrEmpty(preset.Text) ? [] : [preset.Text]);
        _textsBox = new TextBox
        {
            Text = string.Join(Environment.NewLine, lines),
            BackColor = Theme.BadgeBackground,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = _footerFont,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Location = new Point(12, 100),
            Size = new Size(Theme.PopupWidth - 26, 80)
        };

        var saveBtn = new Button
        {
            Text = "Save",
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Hover,
            ForeColor = Theme.TextPrimary,
            Font = _footerFont,
            Location = new Point(12, 190),
            Size = new Size(112, 26),
            Cursor = Cursors.Hand
        };
        saveBtn.FlatAppearance.BorderColor = Theme.Border;
        saveBtn.Click += (_, _) => SaveEdit();

        var cancelBtn = new Button
        {
            Text = "Cancel",
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Background,
            ForeColor = Theme.TextMuted,
            Font = _footerFont,
            Location = new Point(132, 190),
            Size = new Size(118, 26),
            Cursor = Cursors.Hand
        };
        cancelBtn.FlatAppearance.BorderColor = Theme.Border;
        cancelBtn.Click += (_, _) => ExitEditMode();

        _editPanel.Controls.AddRange([title, labelCaption, _labelBox, textsCaption, _textsBox, saveBtn, cancelBtn]);
        Controls.Add(_editPanel);
        ApplySize(Theme.PopupWidth, 228);
        _labelBox.Focus();
    }

    private void SaveEdit()
    {
        if (_editingPreset is null || _labelBox is null || _textsBox is null)
        {
            return;
        }

        string newLabel = _labelBox.Text.Trim();
        if (!string.IsNullOrEmpty(newLabel))
        {
            _editingPreset.Label = newLabel;
        }

        _editingPreset.Texts = _textsBox.Text
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();

        PresetEdited?.Invoke();
        ExitEditMode();
    }

    private void ExitEditMode()
    {
        _editingPreset = null;
        if (_editPanel is not null)
        {
            Controls.Remove(_editPanel);
            _editPanel.Dispose();
            _editPanel = null;
        }
        BuildLayout();
        Invalidate();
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
        if (_editingPreset is not null)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                ExitEditMode();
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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || _editingPreset is not null)
        {
            return;
        }

        int hit = HitTest(e.Location);
        if (hit >= 0 && _rows[hit].Preset is not null)
        {
            _dragRowIndex = hit;
            _dragStart = e.Location;
            _isDragging = false;
            _dragOffsetX = _swipedRowIndex == hit ? SwipeActionWidth : 0;
        }
        else
        {
            _dragRowIndex = -1;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_editingPreset is not null)
        {
            return;
        }

        if (e.Button == MouseButtons.Left && _dragRowIndex >= 0)
        {
            int dx = e.X - _dragStart.X;
            if (Math.Abs(dx) > SwipeThreshold)
            {
                _isDragging = true;
            }

            if (_isDragging)
            {
                int baseOffset = _swipedRowIndex == _dragRowIndex ? SwipeActionWidth : 0;
                _dragOffsetX = Math.Clamp(baseOffset + dx, 0, SwipeActionWidth);
                Invalidate();
                return;
            }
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

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _editingPreset is not null)
        {
            return;
        }

        if (_isDragging && _dragRowIndex >= 0)
        {
            _swipedRowIndex = _dragOffsetX >= SnapThreshold ? _dragRowIndex : -1;
            _dragOffsetX = 0;
            _dragRowIndex = -1;
            _isDragging = false;
            Invalidate();
            return;
        }

        _dragRowIndex = -1;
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
            if (_swipedRowIndex == hit && e.X <= row.Bounds.Left + SwipeActionWidth)
            {
                EnterEditMode(row.Preset);
                return;
            }

            if (_swipedRowIndex != -1)
            {
                _swipedRowIndex = -1;
                Invalidate();
                return;
            }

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

        if (_editingPreset is null)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                int offset = 0;
                if (_isDragging && _dragRowIndex == i)
                {
                    offset = _dragOffsetX;
                }
                else if (_swipedRowIndex == i)
                {
                    offset = SwipeActionWidth;
                }

                DrawRow(g, _rows[i], i == _hoveredIndex, offset);
            }

            DrawFooterIcons(g);
        }

        using var borderPen = new Pen(Theme.Border, 1);
        using var borderPath = CreateRoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), Theme.CornerRadius);
        g.DrawPath(borderPen, borderPath);
    }

    private void DrawRow(Graphics g, MenuRow row, bool isHovered, int offsetX)
    {
        if (row.IsSeparator)
        {
            int lineY = row.Bounds.Top + row.Bounds.Height / 2;
            using var sepPen = new Pen(Theme.Border, 1);
            g.DrawLine(sepPen, row.Bounds.Left + 4, lineY, row.Bounds.Right - 4, lineY);
            return;
        }

        if (offsetX > 0 && row.Preset is not null)
        {
            var actionRect = new Rectangle(row.Bounds.Left, row.Bounds.Top, offsetX, row.Bounds.Height);
            using var actionBrush = new SolidBrush(Theme.BadgeBackground);
            g.FillRectangle(actionBrush, actionRect);

            if (offsetX >= 36)
            {
                using var textBrush = new SolidBrush(Theme.TextPrimary);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Edit", _footerFont, textBrush, actionRect, sf);
            }
        }

        var shiftedBounds = new Rectangle(row.Bounds.X + offsetX, row.Bounds.Y, row.Bounds.Width - offsetX, row.Bounds.Height);

        if (isHovered && row.IsInteractive && offsetX == 0)
        {
            using var hoverBrush = new SolidBrush(Theme.Hover);
            using var hoverPath = CreateRoundedPath(shiftedBounds, 8);
            g.FillPath(hoverBrush, hoverPath);
        }

        if (row.KeyNumber.HasValue)
        {
            DrawPresetRow(g, row, shiftedBounds);
        }
        else
        {
            DrawFooterRow(g, row, shiftedBounds);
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

        g.DrawString(row.KeyNumber!.Value.ToString(), _badgeFont, mutedBrush, badgeRect, centerSf);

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
        DrawIconButton(g, _settingsIconRect, _hoveredFooterIcon == 0, (gr, rect, color) =>
        {
            var bmp = _hoveredFooterIcon == 0 ? CogIconHover : CogIconMuted;
            if (bmp is not null)
            {
                gr.DrawImage(bmp, rect.X + (rect.Width - bmp.Width) / 2, rect.Y + (rect.Height - bmp.Height) / 2);
            }
            else
            {
                DrawCogIcon(gr, rect, color);
            }
        });
        DrawIconButton(g, _exitIconRect, _hoveredFooterIcon == 1, (gr, rect, color) =>
        {
            var bmp = _hoveredFooterIcon == 1 ? CancelIconHover : CancelIconMuted;
            if (bmp is not null)
            {
                gr.DrawImage(bmp, rect.X + (rect.Width - bmp.Width) / 2, rect.Y + (rect.Height - bmp.Height) / 2);
            }
            else
            {
                DrawCloseIcon(gr, rect, color);
            }
        });
    }

    private static void DrawIconButton(Graphics g, Rectangle rect, bool hovered, Action<Graphics, Rectangle, Color> drawGlyph)
    {
        if (hovered)
        {
            using var hoverBrush = new SolidBrush(Theme.Hover);
            using var hoverPath = CreateRoundedPath(rect, 6);
            g.FillPath(hoverBrush, hoverPath);
        }

        drawGlyph(g, rect, hovered ? Theme.TextPrimary : Theme.TextMuted);
    }

    private static void DrawCogIcon(Graphics g, Rectangle rect, Color color)
    {
        float cx = rect.X + rect.Width / 2f;
        float cy = rect.Y + rect.Height / 2f;
        using var pen = new Pen(color, 1.5f);
        g.DrawEllipse(pen, cx - 3f, cy - 3f, 6f, 6f);
        for (int i = 0; i < 8; i++)
        {
            double angle = i * Math.PI / 4.0;
            float x1 = cx + (float)(Math.Cos(angle) * 4.5);
            float y1 = cy + (float)(Math.Sin(angle) * 4.5);
            float x2 = cx + (float)(Math.Cos(angle) * 6.5);
            float y2 = cy + (float)(Math.Sin(angle) * 6.5);
            g.DrawLine(pen, x1, y1, x2, y2);
        }
    }

    private static void DrawCloseIcon(Graphics g, Rectangle rect, Color color)
    {
        float cx = rect.X + rect.Width / 2f;
        float cy = rect.Y + rect.Height / 2f;
        using var pen = new Pen(color, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, cx - 4f, cy - 4f, cx + 4f, cy + 4f);
        g.DrawLine(pen, cx + 4f, cy - 4f, cx - 4f, cy + 4f);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editPanel?.Dispose();
            _labelFont.Dispose();
            _badgeFont.Dispose();
            _footerFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
