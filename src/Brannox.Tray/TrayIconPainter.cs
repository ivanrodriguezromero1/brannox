using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Drawing2D;
using Brannox.Core.Ports;

namespace Brannox.Tray;

public static class TrayIconPainter
{
    private static readonly ConcurrentDictionary<AssistantStatus, Icon> Icons = new();

    public static Icon For(AssistantStatus status) => Icons.GetOrAdd(status, Paint);

    private static Icon Paint(AssistantStatus status)
    {
        using var bitmap = new Bitmap(32, 32);
        using (var canvas = Graphics.FromImage(bitmap))
        {
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            canvas.Clear(Color.Transparent);
            using var fill = new SolidBrush(ColorFor(status));
            canvas.FillEllipse(fill, 1, 1, 30, 30);
            using var letter = new Font("Segoe UI", 18, FontStyle.Bold, GraphicsUnit.Pixel);
            var size = canvas.MeasureString("B", letter);
            canvas.DrawString("B", letter, Brushes.White, (32 - size.Width) / 2, (32 - size.Height) / 2);
        }
        return Icon.FromHandle(bitmap.GetHicon());
    }

    private static Color ColorFor(AssistantStatus status) => status switch
    {
        AssistantStatus.Listening => Color.FromArgb(34, 160, 90),
        AssistantStatus.Thinking => Color.FromArgb(224, 150, 20),
        AssistantStatus.Speaking => Color.FromArgb(40, 110, 220),
        AssistantStatus.Error => Color.FromArgb(200, 50, 50),
        _ => Color.FromArgb(110, 110, 110),
    };
}
