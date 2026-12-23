using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Aerocode
{
    public class CommandBarMenuItem
    {
        public string Text;
        public string Shortcut;
        public Action Click;
        public bool IsSeparator;
        public bool Checked;
        public bool Enabled = true;
    }

    public class CommandBarItem
    {
        public string Text;
        public bool Enabled = true;
        public bool DropDown;
        public bool AlignRight;
        public bool IsSeparator;
        public List<CommandBarMenuItem> Menu;
        public Action Click;
        internal RectangleF Bounds;
    }

    /// <summary>
    /// Windows 7 Explorer style command bar (Organize / New folder / ...).
    /// </summary>
    public class ExplorerCommandBar : Control
    {
        private readonly List<CommandBarItem> _items = new List<CommandBarItem>();
        private CommandBarItem _hover;
        private CommandBarItem _pressed;

        public ExplorerCommandBar()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = ExplorerPalette.CommandMid;
            Font = new Font("Segoe UI", 9F);
        }

        public void ApplyTheme()
        {
            BackColor = ExplorerPalette.CommandMid;
            Invalidate();
        }

        public CommandBarItem AddButton(string text, Action click, bool dropDown = false)
        {
            var item = new CommandBarItem { Text = text, Click = click, DropDown = dropDown };
            _items.Add(item);
            Invalidate();
            return item;
        }

        public CommandBarItem AddMenuButton(string text, List<CommandBarMenuItem> menu)
        {
            var item = new CommandBarItem { Text = text, Menu = menu, DropDown = true };
            _items.Add(item);
            Invalidate();
            return item;
        }

        public CommandBarItem AddRightButton(string text, Action click, bool dropDown = false)
        {
            var item = new CommandBarItem { Text = text, Click = click, DropDown = dropDown, AlignRight = true };
            _items.Add(item);
            Invalidate();
            return item;
        }

        public CommandBarItem AddRightMenuButton(string text, List<CommandBarMenuItem> menu)
        {
            var item = new CommandBarItem { Text = text, Menu = menu, DropDown = true, AlignRight = true };
            _items.Add(item);
            Invalidate();
            return item;
        }

        public void AddSeparator(bool alignRight = false)
        {
            _items.Add(new CommandBarItem { IsSeparator = true, AlignRight = alignRight });
            Invalidate();
        }

        public void RemoveItem(CommandBarItem item)
        {
            if (item != null) _items.Remove(item);
            Invalidate();
        }

        public void UpdateLayoutNow()
        {
            LayoutItems();
            Invalidate();
        }

        private float MeasureItemWidth(Graphics g, CommandBarItem item)
        {
            if (item.IsSeparator) return Ui.SF(this, 11f);
            int textW = Ui.MeasureText(g, item.Text ?? "", Font).Width;
            float w = textW + Ui.SF(this, 20f);
            if (item.DropDown) w += Ui.SF(this, 11f);
            return w;
        }

        private void LayoutItems()
        {
            if (ClientSize.Width <= 0) return;
            using (var g = CreateGraphics())
            {
                float x = Ui.SF(this, 5f);
                float right = ClientSize.Width - Ui.SF(this, 6f);
                float h = ClientSize.Height;
                float itemH = Math.Max(1f, h - Ui.SF(this, 4f));
                float y = (h - itemH) / 2f;

                foreach (var item in _items)
                {
                    if (item.AlignRight) continue;
                    float w = MeasureItemWidth(g, item);
                    item.Bounds = new RectangleF(x, y, w, itemH);
                    x += w;
                }
                for (int i = _items.Count - 1; i >= 0; i--)
                {
                    var item = _items[i];
                    if (!item.AlignRight) continue;
                    float w = MeasureItemWidth(g, item);
                    right -= w;
                    item.Bounds = new RectangleF(right, y, w, itemH);
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutItems();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            LayoutItems();
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            Ui.FillVertical3(g, new RectangleF(0, 0, w, h),
                ExplorerPalette.CommandTop, ExplorerPalette.CommandMid, ExplorerPalette.CommandBottom);
            using (var p = new Pen(Color.FromArgb(170, ExplorerPalette.Line), 1f))
                g.DrawLine(p, 0, h - 0.5f, w, h - 0.5f);

            foreach (var item in _items)
            {
                if (item.IsSeparator)
                {
                    float sx = item.Bounds.X + item.Bounds.Width / 2f;
                    using (var p = new Pen(ExplorerPalette.LineSoft, 1f))
                        g.DrawLine(p, sx, item.Bounds.Y + Ui.SF(this, 4f), sx, item.Bounds.Bottom - Ui.SF(this, 4f));
                    continue;
                }
                bool hover = ReferenceEquals(item, _hover) && item.Enabled;
                bool pressed = ReferenceEquals(item, _pressed) && hover;
                var r = item.Bounds;
                if (hover)
                {
                    Color top = pressed ? ExplorerPalette.PressedTop : ExplorerPalette.HoverTop;
                    Color mid = pressed ? ExplorerPalette.PressedBottom : ExplorerPalette.HoverBottom;
                    Color bot = pressed ? ExplorerPalette.PressedBottom : ExplorerPalette.HoverBottom;
                    Ui.FillRoundVertical3(g, r, Ui.SF(this, 3f), top, mid, bot);
                    Ui.DrawRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f),
                        Ui.SF(this, 3f), ExplorerPalette.HoverBorder, 1f);
                }
                Color textColor = item.Enabled ? ExplorerPalette.HeaderInk : ExplorerPalette.DisabledText;
                var textRect = new Rectangle((int)Math.Round(r.X + Ui.SF(this, 8f)),
                    (int)Math.Round(r.Y), (int)Math.Round(r.Width - Ui.SF(this, 12f)), (int)Math.Round(r.Height));
                if (item.DropDown)
                    textRect.Width -= Ui.S(this, 6);
                Ui.DrawText(g, item.Text, Font, textRect, textColor);
                if (item.DropDown)
                {
                    float ax = r.Right - Ui.SF(this, 11f);
                    float cy = r.Y + r.Height / 2f;
                    float s = Ui.SF(this, 3f);
                    using (var b = new SolidBrush(item.Enabled ? ExplorerPalette.HeaderInk : ExplorerPalette.DisabledText))
                        g.FillPolygon(b, new[]
                        {
                            new PointF(ax - s, cy - s * 0.7f),
                            new PointF(ax + s, cy - s * 0.7f),
                            new PointF(ax, cy + s * 0.9f)
                        });
                }
            }
        }

        private CommandBarItem HitItem(Point p)
        {
            foreach (var item in _items)
            {
                if (item.IsSeparator) continue;
                if (item.Bounds.Contains(p)) return item;
            }
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_pressed != null) return;
            var hit = HitItem(e.Location);
            if (!ReferenceEquals(hit, _hover))
            {
                _hover = hit;
                Cursor = hit != null && hit.Enabled ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_pressed == null && _hover != null)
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
            var hit = HitItem(e.Location);
            if (hit != null && hit.Enabled)
            {
                _pressed = hit;
                _hover = hit;
                Capture = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || _pressed == null) return;
            var pressed = _pressed;
            _pressed = null;
            Capture = false;
            var hit = HitItem(e.Location);
            _hover = hit;
            Invalidate();
            if (ReferenceEquals(hit, pressed) && pressed.Enabled)
                Execute(pressed);
        }

        private void Execute(CommandBarItem item)
        {
            if (item.Menu != null)
            {
                ShowMenu(item);
            }
            else if (item.Click != null)
            {
                item.Click();
            }
        }

        private void ShowMenu(CommandBarItem item)
        {
            var menu = Win7Menu.Create();
            foreach (var mi in item.Menu)
            {
                if (mi.IsSeparator)
                {
                    menu.Items.Add(Win7Menu.Separator());
                    continue;
                }
                string text = (mi.Checked ? "✓  " : "") + mi.Text;
                var ts = Win7Menu.Item(text, mi.Click, mi.Shortcut, mi.Enabled);
                menu.Items.Add(ts);
            }
            Win7Menu.DisposeAfterClose(menu, this);
            menu.Show(this, new Point((int)Math.Round(item.Bounds.X), Height - Ui.S(this, 2)));
        }
    }
}
