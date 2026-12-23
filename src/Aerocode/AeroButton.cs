using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Aerocode
{
    /// <summary>
    /// Windows 7 Aero style push button (normal glass and blue default variants).
    /// </summary>
    public class AeroButton : Control, IButtonControl
    {
        private bool _hover;
        private bool _pressed;
        private bool _isDefault;

        public DialogResult DialogResult { get; set; }
        public bool IsPrimary { get; set; }

        public AeroButton()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable |
                     ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            TabStop = true;
            Font = new Font("Segoe UI", 9F);
            Size = new Size(88, 28);
            Cursor = Cursors.Default;
            BackColor = Color.Transparent;
        }

        public void NotifyDefault(bool value)
        {
            _isDefault = value;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            var form = FindForm();
            if (form != null && !form.IsDisposed && DialogResult != DialogResult.None)
                form.DialogResult = DialogResult;
        }

        public void PerformClick()
        {
            if (Enabled) OnClick(EventArgs.Empty);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                _hover = false;
                _pressed = false;
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            _pressed = true;
            Focus();
            Capture = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            bool click = _pressed && ClientRectangle.Contains(e.Location);
            _pressed = false;
            Capture = false;
            Invalidate();
            if (click) OnClick(EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space && Enabled)
            {
                _pressed = true;
                Invalidate();
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.Space && _pressed)
            {
                _pressed = false;
                Invalidate();
                if (Enabled) OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            float radius = Ui.SF(this, 4f);
            var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);

            bool primary = IsPrimary || _isDefault;
            Color top, middle, bottom, border, textColor;

            if (!Enabled)
            {
                top = ExplorerPalette.ButtonDisabledTop;
                middle = ExplorerPalette.ButtonDisabledMid;
                bottom = ExplorerPalette.ButtonDisabledBottom;
                border = ExplorerPalette.ButtonDisabledBorder;
                textColor = ExplorerPalette.ButtonDisabledText;
            }
            else if (primary)
            {
                if (_pressed)
                {
                    top = ExplorerPalette.PrimaryPressedTop;
                    middle = ExplorerPalette.PrimaryPressedMid;
                    bottom = ExplorerPalette.PrimaryPressedBottom;
                    border = ExplorerPalette.PrimaryPressedBorder;
                }
                else if (_hover)
                {
                    top = ExplorerPalette.PrimaryHoverTop;
                    middle = ExplorerPalette.PrimaryHoverMid;
                    bottom = ExplorerPalette.PrimaryHoverBottom;
                    border = ExplorerPalette.PrimaryHoverBorder;
                }
                else
                {
                    top = ExplorerPalette.PrimaryTop;
                    middle = ExplorerPalette.PrimaryMid;
                    bottom = ExplorerPalette.PrimaryBottom;
                    border = ExplorerPalette.PrimaryBorder;
                }
                textColor = ExplorerPalette.PrimaryText;
            }
            else
            {
                if (_pressed)
                {
                    top = ExplorerPalette.ButtonPressedTop;
                    middle = ExplorerPalette.ButtonPressedMid;
                    bottom = ExplorerPalette.ButtonPressedBottom;
                    border = ExplorerPalette.ButtonPressedBorder;
                }
                else if (_hover)
                {
                    top = ExplorerPalette.ButtonHoverTop;
                    middle = ExplorerPalette.ButtonHoverMid;
                    bottom = ExplorerPalette.ButtonHoverBottom;
                    border = ExplorerPalette.ButtonHoverBorder;
                }
                else
                {
                    top = ExplorerPalette.ButtonTop;
                    middle = ExplorerPalette.ButtonMid;
                    bottom = ExplorerPalette.ButtonBottom;
                    border = ExplorerPalette.ButtonBorder;
                }
                textColor = ExplorerPalette.ButtonText;
            }

            Ui.FillRoundVertical3(g, r, radius, top, middle, bottom);
            Ui.DrawRound(g, r, radius, border, 1f);
            Color highlight = ExplorerPalette.IsDark ? Color.FromArgb(55, 255, 255, 255) : Color.FromArgb(165, 255, 255, 255);
            using (var hi = new Pen(highlight, 1f))
                g.DrawLine(hi, r.X + radius + 1f, r.Y + 1f, r.Right - radius - 1f, r.Y + 1f);

            if (!Enabled)
            {
                // No focus cue for disabled buttons.
            }
            else if (Focused)
            {
                var fr = new RectangleF(2.5f, 2.5f, Math.Max(1f, Width - 5f), Math.Max(1f, Height - 5f));
                Ui.DrawRound(g, fr, Math.Max(1f, radius - 1f), Color.FromArgb(150, ExplorerPalette.FieldFocus), 1f);
            }

            var textRect = new Rectangle(0, 0, Width, Height);
            Ui.DrawText(g, Text, Font, textRect, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
    }
}
