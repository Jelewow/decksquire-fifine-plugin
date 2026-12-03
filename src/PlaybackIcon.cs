using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace FifineMicMute
{
    internal static class PlaybackIcon
    {
        internal static byte[] Render(string endpointName)
        {
            int details = endpointName.IndexOf(" (", StringComparison.Ordinal);
            string label = details >= 0 && endpointName.EndsWith(")", StringComparison.Ordinal)
                ? endpointName.Substring(details + 2, endpointName.Length - details - 3) : endpointName;
            Color ink = ColorTranslator.FromHtml("#C4CEDD");
            using (var bitmap = new Bitmap(128, 128))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var border = new Pen(ColorTranslator.FromHtml("#535F70"), 2))
            using (var speaker = new Pen(ink, 4))
            using (var brush = new SolidBrush(ink))
            using (var font = new Font("Segoe UI", 19, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.LineLimit
            })
            using (var bytes = new MemoryStream())
            {
                graphics.Clear(ColorTranslator.FromHtml("#161D28"));
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.DrawRectangle(border, 4, 4, 120, 120);
                speaker.LineJoin = LineJoin.Round;
                graphics.DrawPolygon(speaker, new[]
                {
                    new Point(43, 26), new Point(54, 26), new Point(68, 16),
                    new Point(68, 50), new Point(54, 40), new Point(43, 40)
                });
                graphics.DrawArc(speaker, 65, 20, 23, 26, -55, 110);
                graphics.DrawString(label, font, brush, new RectangleF(9, 57, 110, 63), format);
                bitmap.Save(bytes, ImageFormat.Png);
                return bytes.ToArray();
            }
        }
    }
}
