using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Wrench.UI;

internal static class Theme
{
    private static readonly PrivateFontCollection FontCollection = new();
    private static readonly FontFamily? OpenRundeFamily = LoadOpenRunde();

    private static FontFamily? LoadOpenRunde()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Wrench.assets.fonts.OpenRunde-Medium.ttf");
        if (stream is null)
        {
            return null;
        }

        byte[] data = new byte[stream.Length];
        stream.ReadExactly(data);
        IntPtr ptr = Marshal.AllocCoTaskMem(data.Length);
        Marshal.Copy(data, 0, ptr, data.Length);
        FontCollection.AddMemoryFont(ptr, data.Length);
        Marshal.FreeCoTaskMem(ptr);

        return FontCollection.Families.Length > 0 ? FontCollection.Families[0] : null;
    }

    public static Font CreateFont(float size, FontStyle style = FontStyle.Regular) =>
        OpenRundeFamily is not null
            ? new Font(OpenRundeFamily, size, style)
            : new Font("Segoe UI", size, style);

    public static readonly Color Background = ColorTranslator.FromHtml("#062629");
    public static readonly Color Hover = ColorTranslator.FromHtml("#1F3C3F");
    public static readonly Color Border = ColorTranslator.FromHtml("#1E3538");
    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#FFFFFF");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#A0C4C7");
    public static readonly Color BadgeBackground = ColorTranslator.FromHtml("#153336");
    public static readonly Color BadgeBorder = ColorTranslator.FromHtml("#135056");

    public const int PopupWidth = 300;
    public const int ItemHeight = 52;
    public const int FooterItemHeight = 32;
    public const int Padding = 8;
    public const int SeparatorHeight = 9;
    public const int ScreenMargin = 8;
    public const int BadgeSize = 20;
    public const int CornerRadius = 12;
}
