using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace Aerocode
{
    public enum IconKind
    {
        App,
        Folder,
        FolderOpen,
        File,
        FileText,
        FileCode,
        FileImage,
        FileConfig,
        Star,
        Library,
        Chat,
        Computer,
        Search,
        Refresh,
        Gear,
        Info
    }

    /// <summary>
    /// Small Windows 7 style icons drawn with GDI+ so the application looks the same on
    /// Windows 7, 10 and 11 regardless of the current shell icon theme.
    /// </summary>
    internal static class Win7Icons
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();

        public static Bitmap Get(IconKind kind, int pixelSize)
        {
            if (pixelSize < 8) pixelSize = 8;
            string key = kind + ":" + pixelSize;
            lock (Cache)
            {
                Bitmap bmp;
                if (Cache.TryGetValue(key, out bmp)) return bmp;
                bmp = new Bitmap(pixelSize, pixelSize, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    float s = pixelSize / 16f;
                    g.ScaleTransform(s, s);
                    Draw(g, kind);
                }
                Cache[key] = bmp;
                return bmp;
            }
        }

        public static IconKind ForFile(string path)
        {
            var ext = (Path.GetExtension(path) ?? "").ToLowerInvariant();
            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".gif" || ext == ".bmp" || ext == ".ico" || ext == ".webp" || ext == ".svg")
                return IconKind.FileImage;
            if (ext == ".json" || ext == ".xml" || ext == ".yml" || ext == ".yaml" || ext == ".config" || ext == ".csproj" || ext == ".sln" || ext == ".manifest" || ext == ".props" || ext == ".targets" || ext == ".ini" || ext == ".toml")
                return IconKind.FileConfig;
            if (ext == ".cs" || ext == ".js" || ext == ".ts" || ext == ".tsx" || ext == ".jsx" || ext == ".py" || ext == ".java" || ext == ".c" || ext == ".cpp" || ext == ".h" || ext == ".hpp" || ext == ".go" || ext == ".rs" || ext == ".rb" || ext == ".php" || ext == ".sh" || ext == ".ps1" || ext == ".bat" || ext == ".cmd" || ext == ".html" || ext == ".css" || ext == ".sql")
                return IconKind.FileCode;
            if (ext == ".txt" || ext == ".md" || ext == ".rst" || ext == ".log" || ext == ".csv")
                return IconKind.FileText;
            return IconKind.File;
        }

        private static void Draw(Graphics g, IconKind kind)
        {
            switch (kind)
            {
                case IconKind.App: DrawApp(g); break;
                case IconKind.Folder: DrawFolder(g, false); break;
                case IconKind.FolderOpen: DrawFolder(g, true); break;
                case IconKind.FileText: DrawFile(g, "text"); break;
                case IconKind.FileCode: DrawFile(g, "code"); break;
                case IconKind.FileImage: DrawFile(g, "image"); break;
                case IconKind.FileConfig: DrawFile(g, "config"); break;
                case IconKind.File: DrawFile(g, "plain"); break;
                case IconKind.Star: DrawStar(g); break;
                case IconKind.Library: DrawLibrary(g); break;
                case IconKind.Chat: DrawChat(g); break;
                case IconKind.Computer: DrawComputer(g); break;
                case IconKind.Search: DrawSearch(g); break;
                case IconKind.Refresh: DrawRefresh(g); break;
                case IconKind.Gear: DrawGear(g); break;
                case IconKind.Info: DrawInfo(g); break;
            }
        }

        private static void DrawFolder(Graphics g, bool open)
        {
            // back tab
            using (var tab = Ui.RoundRect(new RectangleF(1.2f, 2.4f, 6.4f, 4f), 1.1f))
            using (var b = new LinearGradientBrush(new RectangleF(1.2f, 2.4f, 6.4f, 4f),
                       Color.FromArgb(255, 241, 178), Color.FromArgb(236, 190, 74), LinearGradientMode.Vertical))
                g.FillPath(b, tab);
            using (var tab = Ui.RoundRect(new RectangleF(1.2f, 2.4f, 6.4f, 4f), 1.1f))
            using (var p = new Pen(Color.FromArgb(184, 139, 36), 0.7f))
                g.DrawPath(p, tab);

            // main body
            var body = new RectangleF(1.1f, 4.4f, 13.8f, 9.8f);
            using (var path = Ui.RoundRect(body, 1.4f))
            using (var b = new LinearGradientBrush(body,
                       Color.FromArgb(255, 235, 158), Color.FromArgb(245, 196, 66), LinearGradientMode.Vertical))
                g.FillPath(b, path);
            using (var path = Ui.RoundRect(body, 1.4f))
            using (var p = new Pen(Color.FromArgb(184, 139, 36), 0.85f))
                g.DrawPath(p, path);

            // glossy top highlight
            using (var hl = Ui.RoundRect(new RectangleF(1.8f, 4.8f, 12.4f, 3.2f), 1f))
            using (var b = new SolidBrush(Color.FromArgb(105, 255, 255, 255)))
                g.FillPath(b, hl);

            if (open)
            {
                var front = new RectangleF(2.2f, 6.8f, 13.2f, 7f);
                using (var path = Ui.RoundRect(front, 1f))
                using (var b = new LinearGradientBrush(front,
                           Color.FromArgb(255, 247, 205), Color.FromArgb(250, 207, 91), LinearGradientMode.Vertical))
                    g.FillPath(b, path);
                using (var path = Ui.RoundRect(front, 1f))
                using (var p = new Pen(Color.FromArgb(190, 144, 40), 0.7f))
                    g.DrawPath(p, path);
            }
            else
            {
                using (var p = new Pen(Color.FromArgb(120, 190, 140, 35), 0.8f))
                    g.DrawLine(p, 2.2f, 7.6f, 13.8f, 7.6f);
            }
        }

        private static void DrawApp(Graphics g)
        {
            // folder slightly shifted left, chat bubble in front
            var state = g.Save();
            g.TranslateTransform(-0.6f, 0.6f);
            g.ScaleTransform(0.92f, 0.92f);
            DrawFolder(g, false);
            g.Restore(state);

            var bubble = new RectangleF(6.3f, 5.7f, 9f, 7.1f);
            using (var path = Ui.RoundRect(bubble, 2.1f))
            using (var b = new LinearGradientBrush(bubble,
                       Color.FromArgb(132, 204, 255), Color.FromArgb(28, 117, 209), LinearGradientMode.Vertical))
                g.FillPath(b, path);
            using (var path = Ui.RoundRect(bubble, 2.1f))
            using (var p = new Pen(Color.FromArgb(18, 82, 154), 0.85f))
                g.DrawPath(p, path);
            using (var tail = new SolidBrush(Color.FromArgb(56, 146, 226)))
                g.FillPolygon(tail, new[]
                {
                    new PointF(8.2f, 12.2f), new PointF(8.6f, 14.8f), new PointF(10.8f, 12.5f)
                });
            using (var dot = new SolidBrush(Color.White))
            {
                g.FillEllipse(dot, 8.1f, 8.7f, 1.5f, 1.5f);
                g.FillEllipse(dot, 10.6f, 8.7f, 1.5f, 1.5f);
                g.FillEllipse(dot, 13.1f, 8.7f, 1.4f, 1.5f);
            }
        }

        private static void DrawFile(Graphics g, string variant)
        {
            // page with folded corner
            var page = new[]
            {
                new PointF(2.6f, 1.1f), new PointF(9.7f, 1.1f), new PointF(13.4f, 4.8f),
                new PointF(13.4f, 14.9f), new PointF(2.6f, 14.9f)
            };
            using (var b = new LinearGradientBrush(new RectangleF(2.6f, 1.1f, 10.8f, 13.8f),
                       Color.FromArgb(255, 255, 255), Color.FromArgb(232, 238, 244), LinearGradientMode.Vertical))
                g.FillPolygon(b, page);
            using (var p = new Pen(Color.FromArgb(132, 151, 171), 0.85f))
                g.DrawPolygon(p, page);
            // fold
            using (var b = new SolidBrush(Color.FromArgb(211, 223, 235)))
                g.FillPolygon(b, new[]
                {
                    new PointF(9.7f, 1.1f), new PointF(9.7f, 4.8f), new PointF(13.4f, 4.8f)
                });
            using (var p = new Pen(Color.FromArgb(132, 151, 171), 0.8f))
            {
                g.DrawLine(p, 9.7f, 1.1f, 9.7f, 4.8f);
                g.DrawLine(p, 9.7f, 4.8f, 13.4f, 4.8f);
            }

            if (variant == "code")
            {
                using (var b = new SolidBrush(Color.FromArgb(48, 115, 190)))
                {
                    g.FillRectangle(b, 4.2f, 6.2f, 4.7f, 1.1f);
                    g.FillRectangle(b, 4.2f, 8.4f, 7.2f, 1.1f);
                }
                using (var b = new SolidBrush(Color.FromArgb(46, 151, 101)))
                    g.FillRectangle(b, 4.2f, 10.6f, 5.9f, 1.1f);
                using (var b = new SolidBrush(Color.FromArgb(212, 132, 46)))
                    g.FillRectangle(b, 4.2f, 12.8f, 3.4f, 1.1f);
            }
            else if (variant == "image")
            {
                var img = new RectangleF(4.1f, 6.1f, 7.6f, 7.4f);
                using (var b = new LinearGradientBrush(img, Color.FromArgb(125, 196, 243), Color.FromArgb(220, 240, 255), LinearGradientMode.Vertical))
                    g.FillRectangle(b, img);
                using (var b = new SolidBrush(Color.FromArgb(249, 200, 63)))
                    g.FillEllipse(b, 8.8f, 7.2f, 2f, 2f);
                using (var b = new SolidBrush(Color.FromArgb(77, 158, 75)))
                {
                    g.FillPolygon(b, new[]
                    {
                        new PointF(4.1f, 13.5f), new PointF(7.3f, 9.8f), new PointF(10.4f, 13.5f)
                    });
                    g.FillPolygon(b, new[]
                    {
                        new PointF(8.7f, 13.5f), new PointF(10.8f, 11.1f), new PointF(11.7f, 13.5f)
                    });
                }
                using (var p = new Pen(Color.FromArgb(120, 143, 165), 0.6f))
                    g.DrawRectangle(p, img.X, img.Y, img.Width, img.Height);
            }
            else if (variant == "config")
            {
                using (var b = new SolidBrush(Color.FromArgb(120, 138, 158)))
                {
                    g.FillRectangle(b, 4.2f, 6.6f, 7.5f, 1f);
                    g.FillRectangle(b, 4.2f, 8.7f, 5.6f, 1f);
                    g.FillRectangle(b, 4.2f, 10.8f, 7.1f, 1f);
                    g.FillRectangle(b, 4.2f, 12.9f, 4.2f, 1f);
                }
                using (var b = new SolidBrush(Color.FromArgb(54, 126, 201)))
                {
                    g.FillRectangle(b, 4.2f, 8.7f, 1.7f, 1f);
                }
            }
            else
            {
                using (var b = new SolidBrush(Color.FromArgb(137, 152, 168)))
                {
                    float y = 6.5f;
                    float[] widths = variant == "text" ? new[] { 7.2f, 7.2f, 5.8f, 7.2f, 4.2f } : new[] { 5.2f, 7.2f, 6.4f };
                    foreach (var w in widths)
                    {
                        g.FillRectangle(b, 4.2f, y, w, 1.05f);
                        y += 2.1f;
                    }
                }
            }
        }

        private static void DrawStar(Graphics g)
        {
            var pts = new PointF[10];
            float cx = 8f, cy = 8.2f, outer = 7.2f, inner = 3.15f;
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5;
                float r = (i % 2 == 0) ? outer : inner;
                pts[i] = new PointF(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
            }
            using (var b = new LinearGradientBrush(new RectangleF(1, 1, 14, 14),
                       Color.FromArgb(255, 247, 190), Color.FromArgb(245, 186, 42), 65f))
                g.FillPolygon(b, pts);
            using (var p = new Pen(Color.FromArgb(189, 133, 24), 0.8f))
            {
                p.LineJoin = LineJoin.Round;
                g.DrawPolygon(p, pts);
            }
            using (var b = new SolidBrush(Color.FromArgb(135, 255, 255, 255)))
            {
                g.FillPolygon(b, new[]
                {
                    new PointF(8f, 2.5f), new PointF(9.5f, 6.8f), new PointF(7.0f, 5.6f)
                });
            }
        }

        private static void DrawLibrary(Graphics g)
        {
            // three books like the Windows 7 Libraries icon
            DrawBook(g, 1.8f, 3.2f, 3.2f, 10.6f, Color.FromArgb(100, 195, 110), Color.FromArgb(45, 133, 63));
            DrawBook(g, 5.6f, 2.4f, 3.4f, 11.4f, Color.FromArgb(107, 181, 240), Color.FromArgb(31, 105, 183));
            var state = g.Save();
            g.TranslateTransform(11.6f, 13.2f);
            g.RotateTransform(-13f);
            DrawBook(g, -1.4f, -9.8f, 3.2f, 10.4f, Color.FromArgb(250, 203, 93), Color.FromArgb(205, 132, 29));
            g.Restore(state);
            using (var sh = new SolidBrush(Color.FromArgb(42, 60, 84)))
            {
                g.FillEllipse(sh, 2.2f, 13.2f, 11.6f, 1.4f);
            }
        }

        private static void DrawBook(Graphics g, float x, float y, float w, float h, Color top, Color bottom)
        {
            var r = new RectangleF(x, y, w, h);
            using (var path = Ui.RoundRect(r, 0.7f))
            using (var b = new LinearGradientBrush(r, top, bottom, LinearGradientMode.Vertical))
                g.FillPath(b, path);
            using (var path = Ui.RoundRect(r, 0.7f))
            using (var p = new Pen(Color.FromArgb(70, 70, 70, 70), 0.65f))
                g.DrawPath(p, path);
            using (var b = new SolidBrush(Color.FromArgb(115, 255, 255, 255)))
                g.FillRectangle(b, x + 0.7f, y + 0.9f, w - 1.4f, 0.9f);
            using (var b = new SolidBrush(Color.FromArgb(95, 255, 255, 255)))
                g.FillRectangle(b, x + w * 0.35f, y + h * 0.28f, w * 0.3f, h * 0.32f);
        }

        private static void DrawChat(Graphics g)
        {
            var bubble = new RectangleF(1.5f, 2.2f, 13f, 9.2f);
            using (var path = Ui.RoundRect(bubble, 2.4f))
            using (var b = new LinearGradientBrush(bubble,
                       Color.FromArgb(132, 204, 255), Color.FromArgb(37, 126, 214), LinearGradientMode.Vertical))
                g.FillPath(b, path);
            using (var path = Ui.RoundRect(bubble, 2.4f))
            using (var p = new Pen(Color.FromArgb(22, 89, 160), 0.85f))
                g.DrawPath(p, path);
            using (var tail = new SolidBrush(Color.FromArgb(70, 158, 232)))
                g.FillPolygon(tail, new[]
                {
                    new PointF(4.2f, 10.8f), new PointF(3.4f, 14.3f), new PointF(7.2f, 11.4f)
                });
            using (var hl = Ui.RoundRect(new RectangleF(2.2f, 2.8f, 11.6f, 3.1f), 1.6f))
            using (var b = new SolidBrush(Color.FromArgb(95, 255, 255, 255)))
                g.FillPath(b, hl);
            using (var dot = new SolidBrush(Color.White))
            {
                g.FillEllipse(dot, 4.2f, 7.0f, 1.8f, 1.8f);
                g.FillEllipse(dot, 7.1f, 7.0f, 1.8f, 1.8f);
                g.FillEllipse(dot, 10.0f, 7.0f, 1.8f, 1.8f);
            }
        }

        private static void DrawComputer(Graphics g)
        {
            var screen = new RectangleF(1.1f, 1.8f, 13.8f, 9.3f);
            using (var path = Ui.RoundRect(screen, 1.3f))
            using (var b = new LinearGradientBrush(screen,
                       Color.FromArgb(218, 239, 255), Color.FromArgb(120, 176, 221), LinearGradientMode.Vertical))
                g.FillPath(b, path);
            using (var path = Ui.RoundRect(screen, 1.3f))
            using (var p = new Pen(Color.FromArgb(89, 124, 158), 0.9f))
                g.DrawPath(p, path);
            var inner = new RectangleF(2.2f, 2.8f, 11.6f, 6.9f);
            using (var path = Ui.RoundRect(inner, 0.7f))
            using (var b = new LinearGradientBrush(inner,
                       Color.FromArgb(80, 157, 224), Color.FromArgb(26, 91, 165), LinearGradientMode.Vertical))
                g.FillPath(b, path);
            using (var hl = new SolidBrush(Color.FromArgb(80, 255, 255, 255)))
                g.FillPolygon(hl, new[]
                {
                    new PointF(2.6f, 3.1f), new PointF(8.2f, 3.1f), new PointF(5.2f, 9.2f), new PointF(2.6f, 9.2f)
                });
            using (var b = new SolidBrush(Color.FromArgb(128, 148, 168)))
            {
                g.FillPolygon(b, new[]
                {
                    new PointF(6.6f, 11.0f), new PointF(9.4f, 11.0f), new PointF(10.0f, 13.4f), new PointF(6.0f, 13.4f)
                });
                g.FillRectangle(b, 4.2f, 13.2f, 7.6f, 1.5f);
            }
            using (var p = new Pen(Color.FromArgb(85, 104, 124), 0.65f))
                g.DrawRectangle(p, 4.2f, 13.2f, 7.6f, 1.5f);
        }

        private static void DrawSearch(Graphics g)
        {
            using (var lens = new LinearGradientBrush(new RectangleF(2, 2, 9, 9),
                       Color.FromArgb(244, 252, 255), Color.FromArgb(176, 219, 246), LinearGradientMode.Vertical))
                g.FillEllipse(lens, 2.2f, 2.0f, 8.4f, 8.4f);
            using (var p = new Pen(Color.FromArgb(63, 99, 137), 1.35f))
                g.DrawEllipse(p, 2.2f, 2.0f, 8.4f, 8.4f);
            using (var p = new Pen(Color.FromArgb(255, 255, 255), 1.0f))
                g.DrawArc(p, 3.4f, 3.1f, 5.8f, 5.8f, 190, 85);
            using (var b = new SolidBrush(Color.FromArgb(72, 103, 136)))
            {
                var pts = new[]
                {
                    new PointF(9.5f, 9.3f), new PointF(11.1f, 7.9f), new PointF(14.1f, 12.0f),
                    new PointF(13.9f, 13.9f), new PointF(12.1f, 13.6f)
                };
                g.FillPolygon(b, pts);
            }
            using (var p = new Pen(Color.FromArgb(50, 74, 100), 0.7f))
                g.DrawLine(p, 10.4f, 10.1f, 13.2f, 13.0f);
        }

        private static void DrawRefresh(Graphics g)
        {
            using (var p = new Pen(Color.FromArgb(58, 98, 139), 1.7f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawArc(p, 2.7f, 2.7f, 10.6f, 10.6f, -55, 290);
            }
            using (var b = new SolidBrush(Color.FromArgb(58, 98, 139)))
            {
                g.FillPolygon(b, new[]
                {
                    new PointF(10.2f, 1.5f), new PointF(13.6f, 4.2f), new PointF(9.5f, 5.2f)
                });
            }
            using (var p = new Pen(Color.FromArgb(200, 255, 255, 255), 0.7f))
                g.DrawArc(p, 3.6f, 3.6f, 8.8f, 8.8f, -45, 130);
        }

        private static void DrawGear(Graphics g)
        {
            using (var b = new SolidBrush(Color.FromArgb(100, 124, 150)))
            {
                for (int i = 0; i < 8; i++)
                {
                    var state = g.Save();
                    g.TranslateTransform(8f, 8f);
                    g.RotateTransform(i * 45f);
                    g.FillRectangle(b, -1.4f, -7.2f, 2.8f, 3.4f);
                    g.Restore(state);
                }
                g.FillEllipse(b, 2.7f, 2.7f, 10.6f, 10.6f);
            }
            using (var b = new SolidBrush(Color.FromArgb(232, 240, 247)))
                g.FillEllipse(b, 5.3f, 5.3f, 5.4f, 5.4f);
            using (var p = new Pen(Color.FromArgb(68, 92, 118), 0.9f))
            {
                g.DrawEllipse(p, 2.7f, 2.7f, 10.6f, 10.6f);
                g.DrawEllipse(p, 5.3f, 5.3f, 5.4f, 5.4f);
            }
        }

        private static void DrawInfo(Graphics g)
        {
            using (var b = new LinearGradientBrush(new RectangleF(1.2f, 1.2f, 13.6f, 13.6f),
                       Color.FromArgb(120, 190, 245), Color.FromArgb(36, 116, 198), LinearGradientMode.Vertical))
                g.FillEllipse(b, 1.2f, 1.2f, 13.6f, 13.6f);
            using (var p = new Pen(Color.FromArgb(24, 86, 153), 0.8f))
                g.DrawEllipse(p, 1.2f, 1.2f, 13.6f, 13.6f);
            using (var b = new SolidBrush(Color.White))
            {
                g.FillEllipse(b, 7.1f, 3.8f, 1.9f, 1.9f);
                g.FillRectangle(b, 7.0f, 6.8f, 2.0f, 5.3f);
            }
        }
    }
}
