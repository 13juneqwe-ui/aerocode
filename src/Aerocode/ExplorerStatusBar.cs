using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Aerocode
{
    /// <summary>
    /// Windows 7 Explorer style status bar with segmented project/model/token information.
    /// </summary>
    public class ExplorerStatusBar : Control
    {
        private string _stateText = "Готов";
        private string _modelText = "";
        private string _projectText = "";
        private string _tokensText = "";
        private string _modeText = "";
        private bool _busy;

        public ExplorerStatusBar()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = ExplorerPalette.StatusMid;
            Font = new Font("Segoe UI", 8.25F);
        }

        public void ApplyTheme()
        {
            BackColor = ExplorerPalette.StatusMid;
            Invalidate();
        }

        public void SetMode(string text)
        {
            if (_modeText == text) return;
            _modeText = text ?? "";
            Invalidate();
        }

        public void SetState(string text, bool busy)
        {
            if (_stateText == text && _busy == busy) return;
            _stateText = text ?? "";
            _busy = busy;
            Invalidate();
        }

        public void SetModel(string text)
        {
            if (_modelText == text) return;
            _modelText = text ?? "";
            Invalidate();
        }

        public void SetProject(string text)
        {
            if (_projectText == text) return;
            _projectText = text ?? "";
            Invalidate();
        }

        public void SetTokens(string text)
        {
            if (_tokensText == text) return;
            _tokensText = text ?? "";
            Invalidate();
        }

        private static int MeasureWidth(Graphics g, string text, Font font)
        {
            return Ui.MeasureText(g, text ?? "", font).Width;
        }

        private void DrawSegment(Graphics g, string text, int x, int width, Color color)
        {
            if (string.IsNullOrEmpty(text) || width <= 0) return;
            int textH = Ui.MeasureText(g, text, Font).Height;
            int top = Math.Max(0, (ClientSize.Height - textH) / 2);
            var rect = new Rectangle(x, top, width, textH);
            Ui.DrawText(g, text, Font, rect, color,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Default;

            Ui.FillVertical3(g, new RectangleF(0, 0, w, h),
                ExplorerPalette.StatusTop, ExplorerPalette.StatusMid, ExplorerPalette.StatusBottom);
            using (var p = new Pen(ExplorerPalette.StatusLine, 1f))
                g.DrawLine(p, 0, 0, w, 0);

            // Small resize grip in the bottom-right corner, like Explorer.
            using (var p = new Pen(Color.FromArgb(120, ExplorerPalette.Muted), 1f))
            {
                for (int i = 0; i < 3; i++)
                {
                    float o = Ui.SF(this, 4f) + i * Ui.SF(this, 3f);
                    g.DrawLine(p, w - o, h - 3f, w - 3f, h - o);
                }
            }

            int pad = Ui.S(this, 10);
            int sepH = Math.Max(1, Ui.S(this, 8));
            int sepTop = (h - sepH) / 2;
            int x = pad;
            int rightLimit = w - pad - Ui.S(this, 10);

            string tokens = _tokensText ?? "";
            if (tokens.Length > 0)
            {
                int tw = MeasureWidth(g, tokens, Font);
                DrawSegment(g, tokens, rightLimit - tw, tw + 4, ExplorerPalette.StatusMuted);
                rightLimit -= tw + Ui.S(this, 10);
                using (var p = new Pen(ExplorerPalette.LineSoft, 1f))
                    g.DrawLine(p, rightLimit + Ui.S(this, 4), sepTop, rightLimit + Ui.S(this, 4), h - sepTop);
            }

            Color stateColor = _busy ? ExplorerPalette.StatusAccent : ExplorerPalette.StatusText;
            string state = _stateText ?? "";
            int stateW = MeasureWidth(g, state, Font);
            DrawSegment(g, state, x, stateW + 4, stateColor);
            x += stateW + Ui.S(this, 10);
            if (x < rightLimit)
            {
                using (var p = new Pen(ExplorerPalette.LineSoft, 1f))
                    g.DrawLine(p, x, sepTop, x, h - sepTop);
                x += Ui.S(this, 10);
            }

            string mode = _modeText ?? "";
            if (mode.Length > 0 && x < rightLimit)
            {
                int mw = MeasureWidth(g, mode, Font);
                int maxW = (int)Math.Max(10, Math.Min(rightLimit - x, (float)mw + 4));
                DrawSegment(g, mode, x, maxW,
                    string.Equals(mode, "Plan", StringComparison.OrdinalIgnoreCase) ? ExplorerPalette.Link : ExplorerPalette.StatusMuted);
                x += maxW + Ui.S(this, 10);
                if (x < rightLimit)
                {
                    using (var p = new Pen(ExplorerPalette.LineSoft, 1f))
                        g.DrawLine(p, x, sepTop, x, h - sepTop);
                    x += Ui.S(this, 10);
                }
            }

            string model = _modelText ?? "";
            if (model.Length > 0 && x < rightLimit)
            {
                int maxW = (int)Math.Max(10, Math.Min(rightLimit - x, Ui.S(this, 260)));
                DrawSegment(g, model, x, maxW, ExplorerPalette.StatusText);
                int mw = Math.Min(maxW, MeasureWidth(g, model, Font));
                x += mw + Ui.S(this, 10);
                if (x < rightLimit)
                {
                    using (var p = new Pen(ExplorerPalette.LineSoft, 1f))
                        g.DrawLine(p, x, sepTop, x, h - sepTop);
                    x += Ui.S(this, 10);
                }
            }

            string project = _projectText ?? "";
            if (project.Length > 0 && x < rightLimit)
                DrawSegment(g, project, x, (int)Math.Max(10, rightLimit - x), ExplorerPalette.StatusMuted);
        }
    }
}
