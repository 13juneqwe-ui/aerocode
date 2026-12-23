using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Aerocode
{
    internal class Win7ColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return ExplorerPalette.MenuBorder; } }
        public override Color MenuItemBorder { get { return ExplorerPalette.MenuSelectedBorder; } }
        public override Color MenuItemSelected { get { return ExplorerPalette.HoverTop; } }
        public override Color MenuItemSelectedGradientBegin { get { return ExplorerPalette.MenuSelectedTop; } }
        public override Color MenuItemSelectedGradientEnd { get { return ExplorerPalette.MenuSelectedBottom; } }
        public override Color ToolStripDropDownBackground { get { return ExplorerPalette.MenuBack; } }
        public override Color ImageMarginGradientBegin { get { return ExplorerPalette.MenuImageMargin; } }
        public override Color ImageMarginGradientMiddle { get { return ExplorerPalette.MenuImageMargin; } }
        public override Color ImageMarginGradientEnd { get { return ExplorerPalette.MenuImageMargin; } }
        public override Color SeparatorDark { get { return ExplorerPalette.MenuSeparator; } }
        public override Color SeparatorLight { get { return ExplorerPalette.MenuSeparatorLight; } }
        public override Color MenuStripGradientBegin { get { return ExplorerPalette.MenuBack; } }
        public override Color MenuStripGradientEnd { get { return ExplorerPalette.MenuBack; } }
        public override Color ToolStripGradientBegin { get { return ExplorerPalette.MenuBack; } }
        public override Color ToolStripGradientMiddle { get { return ExplorerPalette.MenuBack; } }
        public override Color ToolStripGradientEnd { get { return ExplorerPalette.MenuBack; } }
        public override Color ToolStripBorder { get { return ExplorerPalette.MenuBorder; } }
    }

    internal class Win7MenuRenderer : ToolStripProfessionalRenderer
    {
        public Win7MenuRenderer() : base(new Win7ColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.None;
                using (var b = new SolidBrush(ExplorerPalette.MenuBack))
                    g.FillRectangle(b, 0, 0, e.ToolStrip.Width, e.ToolStrip.Height);
                return;
            }
            base.OnRenderToolStripBackground(e);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown)
            {
                var g = e.Graphics;
                using (var p = new Pen(ExplorerPalette.MenuBorder))
                    g.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
                using (var p = new Pen(ExplorerPalette.MenuSeparatorLight))
                    g.DrawRectangle(p, 1, 1, e.ToolStrip.Width - 3, e.ToolStrip.Height - 3);
                return;
            }
            base.OnRenderToolStripBorder(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = e.Item;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (item is ToolStripMenuItem && item.Selected && item.Enabled)
            {
                var r = new RectangleF(2f, 1f, item.Width - 4f, item.Height - 2f);
                using (var path = Ui.RoundRect(r, 3f))
                using (var b = new LinearGradientBrush(r,
                           ExplorerPalette.MenuSelectedTop, ExplorerPalette.MenuSelectedBottom, LinearGradientMode.Vertical))
                    g.FillPath(b, path);
                using (var path = Ui.RoundRect(r, 3f))
                using (var p = new Pen(ExplorerPalette.MenuSelectedBorder))
                    g.DrawPath(p, path);
                return;
            }
            if (item is ToolStripMenuItem && item.Pressed && item.Enabled)
            {
                var r = new RectangleF(2f, 1f, item.Width - 4f, item.Height - 2f);
                using (var path = Ui.RoundRect(r, 3f))
                using (var b = new SolidBrush(ExplorerPalette.PressedBottom))
                    g.FillPath(b, path);
                return;
            }
            if (item is ToolStripSeparator)
            {
                base.OnRenderMenuItemBackground(e);
                return;
            }
            using (var b = new SolidBrush(ExplorerPalette.MenuBack))
                g.FillRectangle(b, new Rectangle(0, 0, item.Width, item.Height));
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown)
            {
                using (var b = new SolidBrush(ExplorerPalette.MenuImageMargin))
                    e.Graphics.FillRectangle(b, e.AffectedBounds);
                return;
            }
            base.OnRenderImageMargin(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var g = e.Graphics;
            int y = e.Item.Height / 2;
            using (var p = new Pen(ExplorerPalette.MenuSeparator))
                g.DrawLine(p, 6, y, e.Item.Width - 6, y);
            using (var p = new Pen(ExplorerPalette.MenuSeparatorLight))
                g.DrawLine(p, 6, y + 1, e.Item.Width - 6, y + 1);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled
                ? ExplorerPalette.MenuText
                : ExplorerPalette.MenuDisabledText;
            base.OnRenderItemText(e);
        }
    }

    internal static class Win7Menu
    {
        public static ContextMenuStrip Create()
        {
            var menu = new ContextMenuStrip
            {
                Renderer = new Win7MenuRenderer(),
                BackColor = ExplorerPalette.MenuBack,
                ForeColor = ExplorerPalette.MenuText,
                ShowImageMargin = false,
                ShowCheckMargin = false,
                Font = new Font("Segoe UI", 9F),
                Padding = new Padding(2, 3, 2, 3)
            };
            return menu;
        }

        public static ToolStripMenuItem Item(string text, Action onClick, string shortcut = null, bool enabled = true)
        {
            var item = new ToolStripMenuItem(text)
            {
                Enabled = enabled,
                ForeColor = enabled ? ExplorerPalette.MenuText : ExplorerPalette.MenuDisabledText,
                Padding = new Padding(2, 2, 2, 2)
            };
            if (!string.IsNullOrEmpty(shortcut))
                item.ShortcutKeyDisplayString = shortcut;
            if (onClick != null)
                item.Click += (s, e) => onClick();
            return item;
        }

        public static ToolStripSeparator Separator()
        {
            return new ToolStripSeparator();
        }

        /// <summary>
        /// Disposes a drop-down menu after it has fully finished closing.
        /// Disposing it synchronously in Closed makes ToolStripDropDown access a dead handle.
        /// </summary>
        public static void DisposeAfterClose(ContextMenuStrip menu, Control owner)
        {
            if (menu == null) return;
            menu.Closed += (s, e) =>
            {
                if (menu.IsDisposed) return;
                Action dispose = () =>
                {
                    try { if (!menu.IsDisposed) menu.Dispose(); } catch { }
                };
                try
                {
                    if (owner != null && owner.IsHandleCreated && !owner.IsDisposed)
                    {
                        owner.BeginInvoke((MethodInvoker)(() => dispose()));
                        return;
                    }
                }
                catch { }
                try
                {
                    var timer = new Timer { Interval = 10 };
                    timer.Tick += (ts, te) =>
                    {
                        timer.Stop();
                        timer.Dispose();
                        dispose();
                    };
                    timer.Start();
                }
                catch { }
            };
        }
    }
}
