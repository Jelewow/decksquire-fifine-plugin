using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;

namespace FifineTools.Battery
{
    internal static class BatteryIcon
    {
        internal static byte[] Render(BatteryDevice device, BatteryDisplay display)
        {
            Color accent = Accent(display);
            string level = display.Percent.HasValue
                ? display.Percent.Value.ToString(CultureInfo.InvariantCulture) + "%"
                : LevelText(display.Level);
            using (var bitmap = new Bitmap(128, 128))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var border = new Pen(Color.FromArgb(115, accent), 2))
            using (var brush = new SolidBrush(accent))
            using (var valueFont = new Font("Segoe UI", level.Length > 4 ? 21 : 34, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var labelFont = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var centered = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            })
            using (var frame = new GraphicsPath())
            using (var bytes = new MemoryStream())
            {
                graphics.Clear(ColorTranslator.FromHtml("#161D28"));
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                frame.AddArc(4, 4, 28, 28, 180, 90);
                frame.AddArc(96, 4, 28, 28, 270, 90);
                frame.AddArc(96, 96, 28, 28, 0, 90);
                frame.AddArc(4, 96, 28, 28, 90, 90);
                frame.CloseFigure();
                graphics.DrawPath(border, frame);

                DrawDevice(graphics, device, accent);
                graphics.DrawString(level, valueFont, brush, new RectangleF(5, 51, 118, 43), centered);

                string label = display.LastKnown ? "CACHED" :
                    display.Charging ? "CHARGING" :
                    (display.Percent.HasValue || display.Level.HasValue) ? string.Empty : "NO DATA";
                graphics.DrawString(label, labelFont, brush, new RectangleF(5, 96, 118, 21), centered);
                bitmap.Save(bytes, ImageFormat.Png);
                return bytes.ToArray();
            }
        }

        private static string LevelText(BatteryLevel? level)
        {
            switch (level)
            {
                case BatteryLevel.OneBar: return "1/4";
                case BatteryLevel.TwoBars: return "2/4";
                case BatteryLevel.ThreeBars: return "3/4";
                case BatteryLevel.FourBars: return "4/4";
                case null: return "—";
                default: return level.Value.ToString().ToUpperInvariant();
            }
        }

        internal static void DrawDevice(Graphics graphics, BatteryDevice device, Color color)
        {
            using (var line = new Pen(color, 3.5f))
            using (var fill = new SolidBrush(color))
            {
                line.StartCap = LineCap.Round;
                line.EndCap = LineCap.Round;
                if (device == BatteryDevice.Mouse)
                {
                    graphics.DrawEllipse(line, 51, 13, 26, 34);
                    graphics.DrawLine(line, 64, 19, 64, 28);
                    return;
                }
                if (device == BatteryDevice.Gamepad)
                {
                    DrawGamepad(graphics, line, fill);
                    return;
                }

                graphics.DrawRectangle(line, 42, 17, 44, 27);
                for (int column = 0; column < 4; column++)
                {
                    graphics.FillRectangle(fill, 49 + column * 8, 24, 4, 4);
                }
                graphics.FillRectangle(fill, 51, 34, 26, 3);
            }
        }

        private static void DrawGamepad(Graphics graphics, Pen line, Brush fill)
        {
            using (var outline = new GraphicsPath())
            {
                outline.AddLine(52, 18, 76, 18);
                outline.AddBezier(76, 18, 86, 17, 88, 24, 91, 39);
                outline.AddBezier(91, 39, 93, 49, 85, 50, 80, 42);
                outline.AddBezier(80, 42, 78, 39, 77, 38, 73, 38);
                outline.AddLine(73, 38, 55, 38);
                outline.AddBezier(55, 38, 51, 38, 50, 39, 48, 42);
                outline.AddBezier(48, 42, 43, 50, 35, 49, 37, 39);
                outline.AddBezier(37, 39, 40, 24, 42, 17, 52, 18);
                outline.CloseFigure();
                graphics.DrawPath(line, outline);
            }
            graphics.DrawLine(line, 47, 28, 57, 28);
            graphics.DrawLine(line, 52, 23, 52, 33);
            graphics.FillEllipse(fill, 73, 24, 5, 5);
            graphics.FillEllipse(fill, 80, 29, 5, 5);
        }

        private static Color Accent(BatteryDisplay display)
        {
            if ((!display.Percent.HasValue && !display.Level.HasValue) || display.LastKnown)
            {
                return ColorTranslator.FromHtml("#C4CEDD");
            }
            if (display.Percent <= 15 || display.Level == BatteryLevel.Critical || display.Level == BatteryLevel.Empty)
            {
                return ColorTranslator.FromHtml("#FF9CA6");
            }
            return ColorTranslator.FromHtml(display.Percent <= 30 || display.Level == BatteryLevel.Low ||
                display.Level == BatteryLevel.OneBar ? "#FFDC9E" : "#A3F7C5");
        }
    }
}
