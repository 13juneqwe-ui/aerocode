using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Aerocode
{
    /// <summary>
    /// Windows 7 Explorer navigation bar: glossy Back/Forward orbs, breadcrumb address bar,
    /// refresh button and search box.
    /// </summary>
    public class ExplorerNavigationBar : Control
    {
        private const int EM_SETCUEBANNER = 0x1501;

        private readonly TextBox _search;
        private RectangleF _backRect;
        private RectangleF _forwardRect;
        private RectangleF _addressRect;
        private RectangleF _refreshRect;
        private RectangleF _searchRect;
        private RectangleF _clearRect;
        private bool _hoverBack;
        private bool _hoverForward;
        private bool _hoverRefresh;
        private bool _hoverClear;
        private string _addressPath = "";
        private string _placeholder = "Поиск в проекте";

        public event EventHandler BackClicked;
        public event EventHandler ForwardClicked;
        public event EventHandler RefreshClicked;
        public event EventHandler SearchTextChanged;

        public bool CanGoBack { get; set; }
        public bool CanGoForward { get; set; }

        public string AddressPath
        {
            get { return _addressPath; }
            set
            {
                _addressPath = value ?? "";
                Invalidate();
            }
        }

        public string SearchText
        {
            get { return _search.Text; }
        }

        public ExplorerNavigationBar()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = ExplorerPalette.NavMid;
            Font = new Font("Segoe UI", 9F);

            _search = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = ExplorerPalette.FieldBack,
                ForeColor = ExplorerPalette.Ink,
                Font = new Font("Segoe UI", 9F),
                AutoSize = false
            };
            _search.HandleCreated += (s, e) => ApplyCueBanner();
            _search.TextChanged += (s, e) =>
            {
                if (SearchTextChanged != null) SearchTextChanged(this, EventArgs.Empty);
                Invalidate();
            };
            _search.GotFocus += (s, e) => Invalidate();
            _search.LostFocus += (s, e) => Invalidate();
            Controls.Add(_search);
        }

        public void ApplyTheme()
        {
            BackColor = ExplorerPalette.NavMid;
            _search.BackColor = ExplorerPalette.FieldBack;
            _search.ForeColor = ExplorerPalette.Ink;
            Invalidate(true);
        }

        public void SetPlaceholder(string text)
        {
            _placeholder = text ?? "";
            ApplyCueBanner();
        }

        private void ApplyCueBanner()
        {
            if (!_search.IsHandleCreated) return;
            try
            {
                SendMessage(_search.Handle, EM_SETCUEBANNER, (IntPtr)1, _placeholder);
            }
            catch { }
        }

        public void ClearSearch()
        {
            if (_search.Text.Length > 0) _search.Text = "";
        }

        public void FocusSearch()
        {
            _search.Focus();
            _search.SelectAll();
        }

        private void LayoutRects()
        {
            if (_search == null) return;
            float w = ClientSize.Width;
            float h = ClientSize.Height;
            float margin = Ui.SF(this, 8f);
            float d = Ui.SF(this, 28f);
            float gap = Ui.SF(this, 4f);
            float midY = (h - d) / 2f;
            _backRect = new RectangleF(margin, midY, d, d);
            _forwardRect = new RectangleF(margin + d + gap, midY, d, d);

            float searchW = Ui.SF(this, 198f);
            float boxH = Ui.SF(this, 24f);
            float boxY = (h - boxH) / 2f;
            float rightMargin = Ui.SF(this, 10f);
            _searchRect = new RectangleF(Math.Max(margin, w - rightMargin - searchW), boxY, searchW, boxH);

            float addrX = _forwardRect.Right + Ui.SF(this, 8f);
            float addrRight = _searchRect.Left - Ui.SF(this, 8f);
            _addressRect = new RectangleF(addrX, boxY, Math.Max(40f, addrRight - addrX), boxH);
            _refreshRect = new RectangleF(_addressRect.Right - Ui.SF(this, 27f), _addressRect.Y + Ui.SF(this, 1f),
                Ui.SF(this, 25f), Math.Max(1f, _addressRect.Height - Ui.SF(this, 2f)));
            _clearRect = new RectangleF(_searchRect.Right - Ui.SF(this, 21f), _searchRect.Y, Ui.SF(this, 19f), _searchRect.Height);

            float textX = _searchRect.X + Ui.SF(this, 23f);
            float textW = Math.Max(10f, _searchRect.Width - Ui.SF(this, 23f) - Ui.SF(this, 22f));
            int tbH = Math.Max(Ui.S(this, 15), _search.PreferredHeight);
            int tbY = (int)Math.Round(_searchRect.Y + (_searchRect.Height - tbH) / 2f);
            int tbX = (int)Math.Round(textX);
            int tbW = (int)Math.Round(textW);
            if (_search.Bounds != new Rectangle(tbX, tbY, tbW, tbH))
                _search.SetBounds(tbX, tbY, tbW, tbH);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutRects();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutRects();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            LayoutRects();
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            Ui.FillVertical3(g, new RectangleF(0, 0, w, h),
                ExplorerPalette.NavTop, ExplorerPalette.NavMid, ExplorerPalette.NavBottom);
            using (var p = new Pen(ExplorerPalette.Line, 1f))
                g.DrawLine(p, 0, h - 0.5f, w, h - 0.5f);

            DrawOrb(g, _backRect, true, CanGoBack, _hoverBack);
            DrawOrb(g, _forwardRect, false, CanGoForward, _hoverForward);
            DrawAddressBar(g);
            DrawSearchBox(g);
        }

        private void DrawOrb(Graphics g, RectangleF r, bool back, bool enabled, bool hover)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var shadow = new SolidBrush(Color.FromArgb(38, 20, 45, 80)))
                g.FillEllipse(shadow, r.X + 0.5f, r.Y + 1.5f, r.Width, r.Height);

            Color top, mid, bottom, border;
            if (!enabled)
            {
                top = ExplorerPalette.ButtonDisabledTop;
                mid = ExplorerPalette.ButtonDisabledMid;
                bottom = ExplorerPalette.ButtonDisabledBottom;
                border = ExplorerPalette.ButtonDisabledBorder;
            }
            else if (hover)
            {
                top = ExplorerPalette.PrimaryHoverTop;
                mid = ExplorerPalette.PrimaryHoverMid;
                bottom = ExplorerPalette.PrimaryHoverBottom;
                border = ExplorerPalette.PrimaryHoverBorder;
            }
            else
            {
                top = ExplorerPalette.OrbTop;
                mid = ExplorerPalette.OrbMid;
                bottom = ExplorerPalette.OrbBottom;
                border = ExplorerPalette.OrbBorder;
            }

            var inner = new RectangleF(r.X + 0.7f, r.Y + 0.7f, r.Width - 1.4f, r.Height - 1.4f);
            using (var b = new LinearGradientBrush(inner, top, bottom, LinearGradientMode.Vertical))
            {
                var blend = new ColorBlend(3);
                blend.Colors = new[] { top, mid, bottom };
                blend.Positions = new[] { 0f, 0.48f, 1f };
                b.InterpolationColors = blend;
                g.FillEllipse(b, inner);
            }
            using (var p = new Pen(border, Math.Max(1f, Ui.SF(this, 1f))))
                g.DrawEllipse(p, inner);
            if (enabled)
            {
                using (var hl = new SolidBrush(Color.FromArgb(112, 255, 255, 255)))
                    g.FillEllipse(hl, inner.X + inner.Width * 0.14f, inner.Y + inner.Height * 0.08f,
                        inner.Width * 0.72f, inner.Height * 0.43f);
            }

            Color glyph = enabled ? Color.White : ExplorerPalette.DisabledText;
            Color glyphShadow = enabled ? ExplorerPalette.OrbGlyphShadow : ExplorerPalette.ContentBack;
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float dx = r.Width * 0.17f;
            float dy = r.Height * 0.20f;
            PointF[] pts;
            if (back)
            {
                pts = new[]
                {
                    new PointF(cx + dx, cy - dy), new PointF(cx - dx, cy), new PointF(cx + dx, cy + dy)
                };
            }
            else
            {
                pts = new[]
                {
                    new PointF(cx - dx, cy - dy), new PointF(cx + dx, cy), new PointF(cx - dx, cy + dy)
                };
            }
            using (var p = new Pen(glyphShadow, Math.Max(2f, r.Width * 0.105f)))
            {
                p.LineJoin = LineJoin.Round;
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLines(p, pts);
            }
            using (var p = new Pen(glyph, Math.Max(1.3f, r.Width * 0.062f)))
            {
                p.LineJoin = LineJoin.Round;
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLines(p, pts);
            }
            g.Restore(state);
        }

        private void DrawAddressBar(Graphics g)
        {
            var r = _addressRect;
            float radius = Ui.SF(this, 2f);
            Ui.FillRoundVertical(g, r, radius, ExplorerPalette.FieldBack, Ui.Blend(ExplorerPalette.FieldBack, ExplorerPalette.ContentBack, 0.5f));
            Ui.DrawRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), radius,
                ExplorerPalette.Line, 1f);

            var area = new RectangleF(r.X + Ui.SF(this, 7f), r.Y + 1f,
                Math.Max(4f, _refreshRect.X - r.X - Ui.SF(this, 10f)), r.Height - 2f);
            var state = g.Save();
            g.SetClip(area);
            DrawBreadcrumbs(g, area);
            g.Restore(state);

            if (_hoverRefresh)
            {
                var hr = new RectangleF(_refreshRect.X + 1f, _refreshRect.Y + 1f, _refreshRect.Width - 2f, _refreshRect.Height - 2f);
                Ui.FillRoundVertical3(g, hr, Ui.SF(this, 3f),
                    ExplorerPalette.HoverTop, ExplorerPalette.HoverBottom, ExplorerPalette.HoverBottom);
                Ui.DrawRound(g, hr, Ui.SF(this, 3f), ExplorerPalette.HoverBorder, 1f);
            }
            if (_addressRect.Width > Ui.SF(this, 240f))
            {
                using (var sep = new Pen(ExplorerPalette.LineSoft, 1f))
                    g.DrawLine(sep, _refreshRect.X - 1f, r.Y + 4f, _refreshRect.X - 1f, r.Bottom - 4f);
            }
            int iconSize = Ui.S(this, 14);
            var refreshIcon = Win7Icons.Get(IconKind.Refresh, iconSize);
            g.DrawImage(refreshIcon,
                _refreshRect.X + (_refreshRect.Width - iconSize) / 2f,
                _refreshRect.Y + (_refreshRect.Height - iconSize) / 2f,
                iconSize, iconSize);
        }

        private void DrawBreadcrumbs(Graphics g, RectangleF area)
        {
            var segments = BuildBreadcrumb(_addressPath);
            if (segments.Count == 0) return;

            var font = Font;
            float sepW = Ui.SF(this, 15f);
            float pad = Ui.SF(this, 2f);

            var widths = new List<float>();
            float total = 0f;
            foreach (var s in segments)
            {
                float sw = Ui.MeasureText(g, s, font).Width + pad * 2f;
                widths.Add(sw);
                total += sw;
            }
            total += sepW * Math.Max(0, segments.Count - 1);

            int start = 0;
            while (total > area.Width && segments.Count - start > 1)
            {
                total -= widths[start] + sepW;
                start++;
            }
            bool truncated = start > 0;
            if (truncated)
            {
                total += sepW + Ui.SF(this, 16f);
                while (total > area.Width && segments.Count - start > 1)
                {
                    total -= widths[start] + sepW;
                    start++;
                }
            }

            float x = area.X;
            float sepSize = Ui.SF(this, 6f);
            if (truncated)
                x += Ui.SF(this, 17f);

            for (int i = start; i < segments.Count; i++)
            {
                if (i > start || truncated)
                {
                    float cy = area.Y + area.Height / 2f;
                    using (var b = new SolidBrush(ExplorerPalette.Muted))
                        g.FillPolygon(b, new[]
                        {
                            new PointF(x + sepW * 0.30f, cy - sepSize * 0.5f),
                            new PointF(x + sepW * 0.30f + sepSize * 0.8f, cy),
                            new PointF(x + sepW * 0.30f, cy + sepSize * 0.5f)
                        });
                    x += sepW;
                }
                var tr = new RectangleF(x, area.Y, widths[i], area.Height);
                Ui.DrawText(g, segments[i], font, Rectangle.Round(tr), ExplorerPalette.HeaderInk);
                x += widths[i];
            }
        }

        private static List<string> BuildBreadcrumb(string path)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(path)) return list;
            list.Add("Компьютер");
            string p = path.TrimEnd('\\', '/');
            if (p.Length == 2 && p[1] == ':')
            {
                list.Add(p);
                return list;
            }
            string root = System.IO.Path.GetPathRoot(path);
            if (!string.IsNullOrEmpty(root) && root.Length >= 2 && root[1] == ':')
            {
                list.Add(root.Substring(0, 2));
                p = path.Substring(root.Length).TrimEnd('\\', '/');
            }
            foreach (var part in p.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries))
                list.Add(part);
            return list;
        }

        private void DrawSearchBox(Graphics g)
        {
            var r = _searchRect;
            float radius = Ui.SF(this, 2f);
            bool focused = _search.Focused;
            Ui.FillRoundVertical(g, r, radius, ExplorerPalette.FieldBack, ExplorerPalette.FieldBack);
            Ui.DrawRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), radius,
                focused ? ExplorerPalette.FieldFocus : ExplorerPalette.Line, focused ? 1.4f : 1f);
            int iconSize = Ui.S(this, 14);
            var icon = Win7Icons.Get(IconKind.Search, iconSize);
            g.DrawImage(icon, r.X + Ui.SF(this, 5f), r.Y + (r.Height - iconSize) / 2f, iconSize, iconSize);

            if (!string.IsNullOrEmpty(_search.Text))
            {
                float cs = Ui.SF(this, 10f);
                float cx = _clearRect.X + _clearRect.Width / 2f;
                float cy = _clearRect.Y + _clearRect.Height / 2f;
                if (_hoverClear)
                {
                    using (var b = new SolidBrush(ExplorerPalette.HoverFill))
                        g.FillEllipse(b, cx - cs, cy - cs, cs * 2f, cs * 2f);
                }
                using (var pen = new Pen(ExplorerPalette.Muted, Ui.SF(this, 1.3f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - cs * 0.45f, cy - cs * 0.45f, cx + cs * 0.45f, cy + cs * 0.45f);
                    g.DrawLine(pen, cx + cs * 0.45f, cy - cs * 0.45f, cx - cs * 0.45f, cy + cs * 0.45f);
                }
            }
        }

        private bool Hit(RectangleF r, Point p)
        {
            return r.Width > 0 && r.Height > 0 && r.Contains(p);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hb = CanGoBack && Hit(_backRect, e.Location);
            bool hf = CanGoForward && Hit(_forwardRect, e.Location);
            bool hr = Hit(_refreshRect, e.Location);
            bool hc = !string.IsNullOrEmpty(_search.Text) && Hit(_clearRect, e.Location);
            if (hb != _hoverBack || hf != _hoverForward || hr != _hoverRefresh || hc != _hoverClear)
            {
                _hoverBack = hb;
                _hoverForward = hf;
                _hoverRefresh = hr;
                _hoverClear = hc;
                Invalidate();
            }
            Cursor = (hb || hf || hr || hc) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverBack || _hoverForward || _hoverRefresh || _hoverClear)
            {
                _hoverBack = _hoverForward = _hoverRefresh = _hoverClear = false;
                Invalidate();
            }
            Cursor = Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (CanGoBack && Hit(_backRect, e.Location))
            {
                if (BackClicked != null) BackClicked(this, EventArgs.Empty);
            }
            else if (CanGoForward && Hit(_forwardRect, e.Location))
            {
                if (ForwardClicked != null) ForwardClicked(this, EventArgs.Empty);
            }
            else if (Hit(_refreshRect, e.Location))
            {
                if (RefreshClicked != null) RefreshClicked(this, EventArgs.Empty);
            }
            else if (!string.IsNullOrEmpty(_search.Text) && Hit(_clearRect, e.Location))
            {
                ClearSearch();
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
    }
}
