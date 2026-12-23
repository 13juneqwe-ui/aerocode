using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Aerocode
{
    /// <summary>
    /// Borderless Windows 7 Aero style window frame with custom glass title bar,
    /// caption buttons, native dragging, resizing and Aero Snap support.
    /// </summary>
    public class AeroForm : Form
    {
        private const int WM_NCHITTEST = 0x0084;
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int WM_GETMINMAXINFO = 0x0024;
        private const int HTCAPTION = 2;
        private const int HTCLIENT = 1;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;

        private readonly Font _titleFont;
        private readonly Icon _windowIcon;
        private int _hoverCaption = -1;
        private int _pressedCaption = -1;

        protected Panel ContentHost { get; private set; }

        protected virtual bool Resizable { get { return true; } }
        protected virtual IconKind TitleIcon { get { return IconKind.App; } }
        protected virtual bool ShowTitleIcon { get { return true; } }

        private int BorderPx { get { return IsMaximized ? 0 : Ui.S(this, 1); } }
        protected int TitleBarHeight { get { return Ui.S(this, 30); } }

        private bool IsMaximized
        {
            get { return WindowState == FormWindowState.Maximized; }
        }

        public AeroForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            Font = new Font("Segoe UI", 9F);
            BackColor = ExplorerPalette.ContentBack;
            _titleFont = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            try
            {
                using (var iconStream = typeof(AeroForm).Assembly.GetManifestResourceStream("Aerocode.app.ico"))
                {
                    if (iconStream != null)
                    {
                        _windowIcon = new Icon(iconStream);
                        Icon = _windowIcon;
                    }
                }
            }
            catch { }

            ContentHost = new Panel
            {
                BackColor = ExplorerPalette.ContentBack,
                Location = new Point(0, 0),
                Size = new Size(10, 10)
            };
            Controls.Add(ContentHost);

            Load += (s, e) =>
            {
                UpdateWindowRegion();
                LayoutContentHost();
            };
            Resize += (s, e) =>
            {
                UpdateWindowRegion();
                LayoutContentHost();
                Invalidate();
            };
            FormClosed += (s, e) =>
            {
                try { _titleFont.Dispose(); } catch { }
                try { if (_windowIcon != null) _windowIcon.Dispose(); } catch { }
            };
        }

        public virtual void ApplyTheme()
        {
            BackColor = ExplorerPalette.ContentBack;
            if (ContentHost != null) ContentHost.BackColor = ExplorerPalette.ContentBack;
            Invalidate(true);
        }

        protected void SetContentSize(int width, int height)
        {
            int border = Ui.S(this, 1);
            ClientSize = new Size(
                width + border * 2,
                height + TitleBarHeight + border);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutContentHost();
        }

        private void LayoutContentHost()
        {
            if (ContentHost == null) return;
            int b = BorderPx;
            int top = TitleBarHeight;
            int w = Math.Max(0, ClientSize.Width - b * 2);
            int h = Math.Max(0, ClientSize.Height - top - b);
            if (ContentHost.Bounds != new Rectangle(b, top, w, h))
                ContentHost.SetBounds(b, top, w, h);
        }

        private void UpdateWindowRegion()
        {
            if (!IsHandleCreated || IsDisposed) return;
            // Keep a crisp square window region. A rounded Region clips the frame
            // and caption buttons with jagged, chewed-off corners.
            if (Region != null)
            {
                try { Region = null; } catch { }
            }
        }

        private RectangleF TitleBarRect
        {
            get { return new RectangleF(0, 0, ClientSize.Width, TitleBarHeight); }
        }

        private Color GlassTop { get { return ExplorerPalette.GlassTop; } }
        private Color GlassMiddle { get { return ExplorerPalette.GlassMid; } }
        private Color GlassBottom { get { return ExplorerPalette.GlassBottom; } }
        private Color FrameBorder { get { return ExplorerPalette.FrameBorder; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Default;

            int titleH = TitleBarHeight;
            using (var back = new SolidBrush(ExplorerPalette.ContentBack))
                g.FillRectangle(back, ClientRectangle);

            // Clean solid/gradient title panel without decorative glass stripes.
            Ui.FillVertical3(g, new RectangleF(0, 0, w, titleH), GlassTop, GlassMiddle, GlassBottom);
            using (var sep = new Pen(ExplorerPalette.Line, 1f))
                g.DrawLine(sep, 0, titleH - 1, w, titleH - 1);

            int borderPx = BorderPx;
            int iconSize = Ui.S(this, 16);
            int x = borderPx + Ui.S(this, 10);
            if (ShowTitleIcon)
            {
                var icon = Win7Icons.Get(TitleIcon, iconSize);
                g.DrawImage(icon, x, (titleH - iconSize) / 2, iconSize, iconSize);
                x += iconSize + Ui.S(this, 7);
            }

            var captionButtons = GetCaptionButtons();
            float titleRight = captionButtons.Count > 0 ? captionButtons[0].Rect.Left - Ui.S(this, 8) : w - Ui.S(this, 10);
            var titleRect = new Rectangle(x, 0, Math.Max(0, (int)titleRight - x), titleH);
            if (titleRect.Width > 10)
            {
                string title = Text ?? "Aerocode";
                Ui.DrawText(g, title, _titleFont, titleRect, ExplorerPalette.TitleText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            foreach (var button in captionButtons)
                DrawCaptionButton(g, button);

            // Single crisp outer outline; no inner highlight bands.
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Default;
            using (var border = new Pen(FrameBorder, 1f))
                g.DrawRectangle(border, 0, 0, w - 1, h - 1);
        }

        private struct CaptionButton
        {
            public int Index;
            public RectangleF Rect;
        }

        private System.Collections.Generic.List<CaptionButton> GetCaptionButtons()
        {
            var list = new System.Collections.Generic.List<CaptionButton>();
            int h = Ui.S(this, 20);
            int top = Ui.S(this, 5);
            int gap = Ui.S(this, 1);
            int minW = Ui.S(this, 28);
            int maxW = Ui.S(this, 28);
            int closeW = Ui.S(this, 45);
            int rightMargin = Ui.S(this, 5);
            float x = ClientSize.Width - rightMargin;

            x -= closeW;
            list.Add(new CaptionButton { Index = 2, Rect = new RectangleF(x, top, closeW, h) });
            if (MaximizeBox)
            {
                x -= gap + maxW;
                list.Add(new CaptionButton { Index = 1, Rect = new RectangleF(x, top, maxW, h) });
            }
            if (MinimizeBox)
            {
                x -= gap + minW;
                list.Add(new CaptionButton { Index = 0, Rect = new RectangleF(x, top, minW, h) });
            }
            // Keep deterministic hit order: minimize, maximize, close.
            list.Sort((a, b) => a.Rect.X.CompareTo(b.Rect.X));
            return list;
        }

        private void DrawCaptionButton(Graphics g, CaptionButton button)
        {
            var r = button.Rect;
            bool hover = _hoverCaption == button.Index;
            bool pressed = _pressedCaption == button.Index && hover;
            float radius = Ui.SF(this, 4f);

            Color top, middle, bottom, borderColor;
            if (button.Index == 2)
            {
                if (hover)
                {
                    top = pressed ? Color.FromArgb(222, 112, 96) : Color.FromArgb(244, 160, 146);
                    middle = pressed ? Color.FromArgb(196, 68, 52) : Color.FromArgb(224, 102, 86);
                    bottom = pressed ? Color.FromArgb(164, 46, 34) : Color.FromArgb(196, 68, 54);
                    borderColor = Color.FromArgb(130, 42, 34);
                }
                else
                {
                    top = Color.FromArgb(120, 255, 255, 255);
                    middle = Color.FromArgb(70, 255, 255, 255);
                    bottom = Color.FromArgb(45, 255, 255, 255);
                    borderColor = Color.FromArgb(110, 58, 82, 108);
                }
            }
            else if (hover)
            {
                top = pressed ? ExplorerPalette.ButtonPressedTop : ExplorerPalette.ButtonHoverTop;
                middle = pressed ? ExplorerPalette.ButtonPressedMid : ExplorerPalette.ButtonHoverMid;
                bottom = pressed ? ExplorerPalette.ButtonPressedBottom : ExplorerPalette.ButtonHoverBottom;
                borderColor = pressed ? ExplorerPalette.ButtonPressedBorder : ExplorerPalette.ButtonHoverBorder;
            }
            else
            {
                top = Color.FromArgb(112, 255, 255, 255);
                middle = Color.FromArgb(58, 255, 255, 255);
                bottom = Color.FromArgb(38, 255, 255, 255);
                borderColor = Color.FromArgb(150, ExplorerPalette.FrameBorder);
            }

            Ui.FillRoundVertical3(g, r, radius, top, middle, bottom);
            Ui.DrawRound(g, r, radius, borderColor, 1f);
            using (var hi = new Pen(Color.FromArgb(90, 255, 255, 255), 1f))
                g.DrawLine(hi, r.X + radius + 1f, r.Y + 1f, r.Right - radius - 1f, r.Y + 1f);

            Color glyph = button.Index == 2
                ? (hover ? Color.White : ExplorerPalette.TitleText)
                : (hover ? ExplorerPalette.ButtonText : ExplorerPalette.TitleText);
            if (!Enabled)
                glyph = ExplorerPalette.DisabledText;

            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float gs = Ui.SF(this, 4.5f);
            if (button.Index == 2)
            {
                using (var pen = new Pen(glyph, Ui.SF(this, 1.6f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - gs, cy - gs, cx + gs, cy + gs);
                    g.DrawLine(pen, cx + gs, cy - gs, cx - gs, cy + gs);
                }
            }
            else if (button.Index == 0)
            {
                using (var pen = new Pen(glyph, Ui.SF(this, 1.6f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - gs - 1f, cy + gs, cx + gs + 1f, cy + gs);
                }
            }
            else
            {
                using (var pen = new Pen(glyph, Ui.SF(this, 1.4f)))
                {
                    if (IsMaximized)
                    {
                        g.DrawRectangle(pen, cx - gs, cy - gs + 1.5f, gs * 2 - 1.5f, gs * 2 - 1.5f);
                        g.DrawLines(pen, new[]
                        {
                            new PointF(cx - gs + 2f, cy - gs),
                            new PointF(cx - gs + 2f, cy - gs - 1.5f),
                            new PointF(cx + gs, cy - gs - 1.5f),
                            new PointF(cx + gs, cy + gs - 2.5f),
                            new PointF(cx + gs - 2f, cy + gs - 2.5f)
                        });
                    }
                    else
                    {
                        g.DrawRectangle(pen, cx - gs, cy - gs, gs * 2, gs * 2);
                    }
                }
            }
        }

        private int HitTestCaption(Point p)
        {
            foreach (var b in GetCaptionButtons())
            {
                if (b.Rect.Contains(p.X, p.Y)) return b.Index;
            }
            return -1;
        }

        private void InvalidateTitleBar()
        {
            if (!IsHandleCreated) return;
            Invalidate(new Rectangle(0, 0, ClientSize.Width, TitleBarHeight + 2), false);
            Update();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_pressedCaption >= 0) return;
            int hit = e.Y < TitleBarHeight ? HitTestCaption(e.Location) : -1;
            if (hit != _hoverCaption)
            {
                _hoverCaption = hit;
                InvalidateTitleBar();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_pressedCaption < 0 && _hoverCaption != -1)
            {
                _hoverCaption = -1;
                InvalidateTitleBar();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (e.Y < TitleBarHeight)
            {
                int hit = HitTestCaption(e.Location);
                if (hit >= 0)
                {
                    _pressedCaption = hit;
                    _hoverCaption = hit;
                    InvalidateTitleBar();
                    Capture = true;
                    return;
                }
                if (e.Clicks >= 2)
                {
                    ToggleMaximize();
                }
                else
                {
                    BeginNativeDrag();
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || _pressedCaption < 0) return;
            int pressed = _pressedCaption;
            _pressedCaption = -1;
            Capture = false;
            int hit = e.Y < TitleBarHeight ? HitTestCaption(e.Location) : -1;
            _hoverCaption = hit;
            InvalidateTitleBar();
            if (hit == pressed)
            {
                if (pressed == 0) WindowState = FormWindowState.Minimized;
                else if (pressed == 1) ToggleMaximize();
                else if (pressed == 2) Close();
            }
        }

        private void ToggleMaximize()
        {
            if (!MaximizeBox && WindowState != FormWindowState.Maximized) return;
            WindowState = IsMaximized ? FormWindowState.Normal : FormWindowState.Maximized;
            UpdateWindowRegion();
            LayoutContentHost();
            Invalidate();
        }

        private void BeginNativeDrag()
        {
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Alt | Keys.F4))
            {
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_GETMINMAXINFO && IsHandleCreated)
            {
                try
                {
                    IntPtr monitor = MonitorFromWindow(Handle, 2);
                    var info = new MONITORINFO();
                    info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                    if (GetMonitorInfo(monitor, ref info))
                    {
                        var mmi = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                        mmi.ptMaxPosition.X = info.rcWork.Left - info.rcMonitor.Left;
                        mmi.ptMaxPosition.Y = info.rcWork.Top - info.rcMonitor.Top;
                        mmi.ptMaxSize.X = info.rcWork.Right - info.rcWork.Left;
                        mmi.ptMaxSize.Y = info.rcWork.Bottom - info.rcWork.Top;
                        Marshal.StructureToPtr(mmi, m.LParam, false);
                        m.Result = IntPtr.Zero;
                        return;
                    }
                }
                catch { }
            }
            if (m.Msg == WM_NCHITTEST && Resizable && !IsMaximized)
            {
                long lp = m.LParam.ToInt64();
                int sx = (short)(lp & 0xFFFF);
                int sy = (short)((lp >> 16) & 0xFFFF);
                var p = PointToClient(new Point(sx, sy));
                int edge = Ui.S(this, 5);
                bool left = p.X <= edge;
                bool right = p.X >= ClientSize.Width - edge;
                bool top = p.Y <= edge;
                bool bottom = p.Y >= ClientSize.Height - edge;
                if (left || right || top || bottom)
                {
                    if (left && top) m.Result = (IntPtr)HTTOPLEFT;
                    else if (right && top) m.Result = (IntPtr)HTTOPRIGHT;
                    else if (left && bottom) m.Result = (IntPtr)HTBOTTOMLEFT;
                    else if (right && bottom) m.Result = (IntPtr)HTBOTTOMRIGHT;
                    else if (left) m.Result = (IntPtr)HTLEFT;
                    else if (right) m.Result = (IntPtr)HTRIGHT;
                    else if (top) m.Result = (IntPtr)HTTOP;
                    else m.Result = (IntPtr)HTBOTTOM;
                    return;
                }
                m.Result = (IntPtr)HTCLIENT;
                return;
            }
            base.WndProc(ref m);
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public int dwFlags;
        }
    }
}
