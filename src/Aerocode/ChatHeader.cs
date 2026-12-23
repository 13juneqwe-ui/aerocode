using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Aerocode
{
    public class ChatHeaderLink
    {
        public string Text;
        public Action Click;
        internal RectangleF Bounds;
    }

    /// <summary>
    /// Explorer library style content header: big title on the left, blue action links on the right.
    /// </summary>
    public class ChatHeader : Control
    {
        private readonly List<ChatHeaderLink> _links = new List<ChatHeaderLink>();
        private ChatHeaderLink _hover;
        private string _title = "";

        public string Title
        {
            get { return _title; }
            set { _title = value ?? ""; Invalidate(); }
        }

        public ChatHeader()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = ExplorerPalette.ContentBack;
        }

        public void ApplyTheme()
        {
            BackColor = ExplorerPalette.ContentBack;
            Invalidate();
        }

        public ChatHeaderLink SetLink(string text, Action click)
        {
            var link = new ChatHeaderLink { Text = text ?? "", Click = click };
            _links.Add(link);
            Invalidate();
            return link;
        }

        public void SetLinkText(ChatHeaderLink link, string text)
        {
            if (link == null) return;
            if (link.Text == text) return;
            link.Text = text ?? "";
            Invalidate();
        }

        public void ClearLinks()
        {
            _links.Clear();
            _hover = null;
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            Invalidate();
        }

        private void LayoutLinks(Graphics g)
        {
            var font = new Font("Segoe UI", 9F);
            try
            {
                float right = ClientSize.Width - Ui.SF(this, 14f);
                float y = (ClientSize.Height - Ui.SF(this, 18f)) / 2f;
                for (int i = _links.Count - 1; i >= 0; i--)
                {
                    var link = _links[i];
                    int w = Ui.MeasureText(g, link.Text, font).Width;
                    float lw = w + Ui.SF(this, 4f);
                    link.Bounds = new RectangleF(right - lw, y, lw, Ui.SF(this, 18f));
                    right -= lw + Ui.SF(this, 16f);
                }
            }
            finally
            {
                font.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            using (var b = new SolidBrush(ExplorerPalette.ContentBack))
                g.FillRectangle(b, 0, 0, w, h);
            if (w <= 0 || h <= 0) return;

            LayoutLinks(g);

            float linksLeft = w - Ui.SF(this, 14f);
            foreach (var link in _links)
                if (link.Bounds.Width > 0) linksLeft = Math.Min(linksLeft, link.Bounds.X);

            var titleFont = new Font("Segoe UI", 12.5F, FontStyle.Regular);
            try
            {
                var tr = new Rectangle(Ui.S(this, 14), 0, Math.Max(0, (int)linksLeft - Ui.S(this, 24)), h);
                Ui.DrawText(g, _title, titleFont, tr, ExplorerPalette.HeaderInk);
            }
            finally
            {
                titleFont.Dispose();
            }

            var linkFont = new Font("Segoe UI", 9F);
            try
            {
                foreach (var link in _links)
                {
                    bool hover = ReferenceEquals(link, _hover);
                    Color c = hover ? ExplorerPalette.LinkHover : ExplorerPalette.Link;
                    var tr = Rectangle.Round(link.Bounds);
                    Ui.DrawText(g, link.Text, linkFont, tr, c);
                    if (hover)
                    {
                        int tw = Ui.MeasureText(g, link.Text, linkFont).Width;
                        using (var p = new Pen(c, 1f))
                            g.DrawLine(p, link.Bounds.X + 2f, link.Bounds.Bottom - 2f,
                                link.Bounds.X + 2f + tw, link.Bounds.Bottom - 2f);
                    }
                }
            }
            finally
            {
                linkFont.Dispose();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ChatHeaderLink hit = null;
            foreach (var link in _links)
                if (link.Bounds.Contains(e.Location)) { hit = link; break; }
            if (!ReferenceEquals(hit, _hover))
            {
                _hover = hit;
                Cursor = hit != null ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != null)
            {
                _hover = null;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            foreach (var link in _links)
            {
                if (link.Bounds.Contains(e.Location))
                {
                    if (link.Click != null) link.Click();
                    return;
                }
            }
        }
    }
}
