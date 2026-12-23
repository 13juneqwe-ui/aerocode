using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Aerocode
{
    /// <summary>
    /// DPI helpers and GDI+ primitives shared by the Windows 7 Explorer style controls.
    /// </summary>
    internal static class Ui
    {
        public static float Scale(Control c)
        {
            try
            {
                if (c != null)
                {
                    float s;
                    if (c.IsHandleCreated)
                    {
                        s = c.DeviceDpi / 96f;
                    }
                    else
                    {
                        using (var g = Graphics.FromHwnd(IntPtr.Zero))
                            s = g.DpiX / 96f;
                    }
                    if (s > 0.5f && s < 4f) return s;
                }
            }
            catch { }
            return 1f;
        }

        public static int S(Control c, double value)
        {
            return (int)Math.Round(value * Scale(c));
        }

        public static float SF(Control c, float value)
        {
            return value * Scale(c);
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            float a = d / 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color Blend(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static void FillVertical(Graphics g, RectangleF rect, Color top, Color bottom)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            using (var brush = new LinearGradientBrush(rect, top, bottom, LinearGradientMode.Vertical))
                g.FillRectangle(brush, rect);
        }

        public static void FillVertical3(Graphics g, RectangleF rect, Color top, Color middle, Color bottom)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            using (var brush = new LinearGradientBrush(rect, top, bottom, LinearGradientMode.Vertical))
            {
                var blend = new ColorBlend(3);
                blend.Colors = new[] { top, middle, bottom };
                blend.Positions = new[] { 0f, 0.5f, 1f };
                brush.InterpolationColors = blend;
                g.FillRectangle(brush, rect);
            }
        }

        public static void FillRound(Graphics g, RectangleF rect, float radius, Brush brush)
        {
            using (var path = RoundRect(rect, radius))
                g.FillPath(brush, path);
        }

        public static void FillRoundVertical(Graphics g, RectangleF rect, float radius, Color top, Color bottom)
        {
            using (var path = RoundRect(rect, radius))
            using (var brush = new LinearGradientBrush(rect, top, bottom, LinearGradientMode.Vertical))
                g.FillPath(brush, path);
        }

        public static void FillRoundVertical3(Graphics g, RectangleF rect, float radius, Color top, Color middle, Color bottom)
        {
            using (var path = RoundRect(rect, radius))
            using (var brush = new LinearGradientBrush(rect, top, bottom, LinearGradientMode.Vertical))
            {
                var blend = new ColorBlend(3);
                blend.Colors = new[] { top, middle, bottom };
                blend.Positions = new[] { 0f, 0.5f, 1f };
                brush.InterpolationColors = blend;
                g.FillPath(brush, path);
            }
        }

        public static void DrawRound(Graphics g, RectangleF rect, float radius, Color color, float width)
        {
            using (var path = RoundRect(rect, radius))
            using (var pen = new Pen(color, width))
                g.DrawPath(pen, path);
        }

        public static void DrawText(Graphics g, string text, Font font, Rectangle bounds, Color color, TextFormatFlags flags)
        {
            if (text == null) text = "";
            TextRenderer.DrawText(g, text, font, bounds, color, flags | TextFormatFlags.NoPrefix);
        }

        public static void DrawText(Graphics g, string text, Font font, Rectangle bounds, Color color)
        {
            DrawText(g, text, font, bounds, color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }

        public static Size MeasureText(Graphics g, string text, Font font)
        {
            return TextRenderer.MeasureText(g, text ?? "", font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        public static void DrawChevron(Graphics g, RectangleF rect, Color color, bool pointRight, float width, bool filled)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            float r = Math.Min(rect.Width, rect.Height) / 2f;
            PointF[] pts;
            if (pointRight)
            {
                pts = new[]
                {
                    new PointF(cx - r * 0.35f, cy - r),
                    new PointF(cx + r * 0.55f, cy),
                    new PointF(cx - r * 0.35f, cy + r)
                };
            }
            else
            {
                pts = new[]
                {
                    new PointF(cx - r * 0.55f, cy - r),
                    new PointF(cx + r * 0.35f, cy),
                    new PointF(cx - r * 0.55f, cy + r)
                };
            }
            if (filled)
            {
                using (var brush = new SolidBrush(color))
                    g.FillPolygon(brush, pts);
            }
            else
            {
                using (var pen = new Pen(color, width))
                {
                    pen.LineJoin = LineJoin.Round;
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, pts);
                }
            }
            g.Restore(state);
        }

        public static void DrawStringGlow(Graphics g, string text, Font font, RectangleF bounds, Color color, Color glow, StringAlignment align = StringAlignment.Near)
        {
            var state = g.Save();
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (var sf = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip))
            {
                sf.Alignment = align;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                using (var glowBrush = new SolidBrush(Color.FromArgb(190, glow)))
                {
                    float o = Math.Max(1f, bounds.Height / 22f);
                    g.DrawString(text ?? "", font, glowBrush, new RectangleF(bounds.X - o, bounds.Y, bounds.Width, bounds.Height), sf);
                    g.DrawString(text ?? "", font, glowBrush, new RectangleF(bounds.X + o, bounds.Y, bounds.Width, bounds.Height), sf);
                    g.DrawString(text ?? "", font, glowBrush, new RectangleF(bounds.X, bounds.Y - o, bounds.Width, bounds.Height), sf);
                    g.DrawString(text ?? "", font, glowBrush, new RectangleF(bounds.X, bounds.Y + o, bounds.Width, bounds.Height), sf);
                }
                using (var brush = new SolidBrush(color))
                    g.DrawString(text ?? "", font, brush, bounds, sf);
            }
            g.Restore(state);
        }
    }

}
