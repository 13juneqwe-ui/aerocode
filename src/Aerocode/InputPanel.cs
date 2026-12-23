using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Aerocode
{
    /// <summary>
    /// Borderless multiline text box with a native cue banner (placeholder).
    /// </summary>
    public class CueTextBox : TextBox
    {
        private const int EM_SETCUEBANNER = 0x1501;
        private string _cue = "";

        public string Cue
        {
            get { return _cue; }
            set
            {
                _cue = value ?? "";
                ApplyCue();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyCue();
        }

        private void ApplyCue()
        {
            if (!IsHandleCreated) return;
            try
            {
                SendMessage(Handle, EM_SETCUEBANNER, (IntPtr)1, _cue);
            }
            catch { }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
    }

    /// <summary>
    /// Compact round "+" action button used in the composer to attach files.
    /// </summary>
    public class PlusButton : Control
    {
        private bool _hover;
        private bool _pressed;

        public PlusButton()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable |
                     ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, false);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(28, 28);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) { _hover = false; _pressed = false; }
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
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float size = Math.Max(12f, Math.Min(Width, Height) - Ui.SF(this, 4f));
            var circle = new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size);
            Color back = ChatColors.ComposerFieldBack;
            Color border = ChatColors.ComposerFieldBorder;
            Color glyph = ChatColors.Muted;
            if (Enabled)
            {
                if (_pressed)
                {
                    back = Ui.Blend(ChatColors.ComposerFieldBack, ExplorerPalette.Link, 0.24f);
                    border = ExplorerPalette.Link;
                    glyph = ExplorerPalette.LinkHover;
                }
                else if (_hover || Focused)
                {
                    back = Ui.Blend(ChatColors.ComposerFieldBack, ExplorerPalette.Link, 0.14f);
                    border = ExplorerPalette.Link;
                    glyph = ExplorerPalette.Link;
                }
            }
            else
            {
                border = Ui.Blend(ChatColors.ComposerFieldBorder, ChatColors.ComposerFieldBack, 0.45f);
                glyph = ChatColors.ComposerPlaceholder;
            }
            using (var b = new SolidBrush(back))
                g.FillEllipse(b, circle);
            using (var p = new Pen(border, Math.Max(1f, Ui.SF(this, 1f))))
                g.DrawEllipse(p, circle.X + 0.5f, circle.Y + 0.5f, circle.Width - 1f, circle.Height - 1f);
            float cx = Width / 2f;
            float cy = Height / 2f;
            float arm = Ui.SF(this, 4.6f);
            using (var p = new Pen(glyph, Math.Max(1.6f, Ui.SF(this, 1.6f))))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, cx - arm, cy, cx + arm, cy);
                g.DrawLine(p, cx, cy - arm, cx, cy + arm);
            }
        }
    }

    /// <summary>
    /// Single-button auto-growing composer aligned with the centered chat column.
    /// </summary>
    public class InputPanel : Panel
    {
        public const string PlaceholderText = "Напишите задачу для ИИ-ассистента...";
        public const string HintText = "Enter — отправить · Shift+Enter — новая строка";

        private const float MinFieldHeight = 46f;
        private const float MaxFieldHeight = 150f;
        private const float FieldPadX = 12f;
        private const float FieldPadY = 10f;
        private const float ButtonWidth = 108f;
        private const float ButtonHeight = 32f;
        private const float ButtonGap = 10f;
        private const float TopPad = 12f;
        private const float HintGap = 6f;
        private const float BottomPad = 8f;
        private const float AttachButtonSize = 28f;
        private const float AttachButtonGap = 2f;
        private const float ChipHeight = 24f;
        private const float ChipGap = 6f;
        private const float ChipPadX = 8f;
        private const float ChipRemoveSize = 16f;
        private const float ChipTrailingGap = 6f;
        private const int MaxAttachments = 8;

        private class ChipHit
        {
            public string Path;
            public string Name;
            public RectangleF Rect;
            public RectangleF TextRect;
            public RectangleF RemoveRect;
        }

        private class ChipLayout
        {
            public readonly List<ChipHit> Chips = new List<ChipHit>();
            public float Height;
        }

        public readonly CueTextBox Input;
        public readonly AeroButton SendButton;
        public readonly PlusButton AttachButton;
        private readonly Panel _field;
        private readonly Label _placeholder;
        private readonly Label _hint;
        private readonly ToolTip _tip = new ToolTip();
        private readonly Font _chipFont = new Font("Segoe UI", 8.25F);
        private readonly List<string> _attachments = new List<string>();
        private ChipLayout _chipLayout;
        private string _lastDir = "";
        private int _hoverRemoveChip = -1;
        private bool _running;
        private bool _scrollbarShown;
        private int _lastPreferredHeight = -1;

        public string InputText
        {
            get { return Input.Text; }
            set { Input.Text = value ?? ""; }
        }

        public int AttachmentCount
        {
            get { return _attachments.Count; }
        }

        public List<string> GetAttachmentPaths()
        {
            return new List<string>(_attachments);
        }

        public int PreferredHeight
        {
            get { return MeasurePreferredHeight(GetLayoutWidth()); }
        }

        public event EventHandler SendClicked;
        public event EventHandler StopClicked;
        public event EventHandler PreferredHeightChanged;
        public event EventHandler AttachmentsChanged;

        public InputPanel()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = ChatColors.ComposerBack;

            Input = new CueTextBox
            {
                Multiline = true,
                BorderStyle = BorderStyle.None,
                BackColor = ChatColors.ComposerFieldBack,
                ForeColor = ChatColors.Text,
                Font = new Font("Segoe UI", 9.5F),
                ScrollBars = ScrollBars.None,
                AcceptsReturn = true,
                AcceptsTab = false,
                WordWrap = true,
                TabStop = true
            };

            _field = new Panel
            {
                BackColor = ChatColors.ComposerBack
            };
            _field.Paint += Field_Paint;
            _field.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && TryRemoveChipAt(e.Location)) return;
                Input.Focus();
                Input.SelectionStart = Input.TextLength;
            };
            _field.MouseMove += (s, e) =>
            {
                int hit = ChipRemoveIndexAt(e.Location);
                if (hit != _hoverRemoveChip)
                {
                    _hoverRemoveChip = hit;
                    _field.Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                    _field.Invalidate();
                }
            };
            _field.MouseLeave += (s, e) =>
            {
                if (_hoverRemoveChip >= 0)
                {
                    _hoverRemoveChip = -1;
                    _field.Cursor = Cursors.Default;
                    _field.Invalidate();
                }
            };

            Input.Enter += (s, e) => _field.Invalidate();
            Input.Leave += (s, e) => _field.Invalidate();
            _field.Controls.Add(Input);

            _placeholder = new Label
            {
                AutoSize = false,
                BackColor = ChatColors.ComposerFieldBack,
                ForeColor = ChatColors.ComposerPlaceholder,
                Font = Input.Font,
                Text = PlaceholderText,
                UseMnemonic = false,
                TabStop = false
            };
            _placeholder.MouseDown += (s, e) =>
            {
                Input.Focus();
                Input.SelectionStart = Input.TextLength;
            };
            _field.Controls.Add(_placeholder);
            _placeholder.BringToFront();

            AttachButton = new PlusButton
            {
                Name = "AttachButton",
                AccessibleName = "Прикрепить файл",
                TabStop = true
            };
            AttachButton.Click += (s, e) => ChooseAttachments();
            _tip.SetToolTip(AttachButton, "Прикрепить файл");
            _field.Controls.Add(AttachButton);
            AttachButton.BringToFront();

            WireDrop(this);
            WireDrop(_field);
            WireDrop(Input);

            SendButton = new AeroButton
            {
                Text = "Отправить",
                IsPrimary = true,
                TabStop = true
            };
            SendButton.Click += (s, e) =>
            {
                if (_running)
                {
                    if (StopClicked != null) StopClicked(this, EventArgs.Empty);
                }
                else
                {
                    if (SendClicked != null) SendClicked(this, EventArgs.Empty);
                }
            };

            _hint = new Label
            {
                AutoSize = true,
                BackColor = Color.Transparent,
                ForeColor = ChatColors.ComposerHint,
                Font = new Font("Segoe UI", 8.25F),
                Text = HintText,
                UseMnemonic = false,
                TabStop = false
            };

            Input.TextChanged += (s, e) =>
            {
                UpdatePlaceholder();
                PerformLayout();
                UpdatePreferredHeight();
            };

            Controls.Add(_field);
            Controls.Add(_hint);
            Controls.Add(SendButton);
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            BackColor = ChatColors.ComposerBack;
            Input.BackColor = ChatColors.ComposerFieldBack;
            Input.ForeColor = ChatColors.Text;
            _field.BackColor = ChatColors.ComposerBack;
            _placeholder.BackColor = ChatColors.ComposerFieldBack;
            _placeholder.ForeColor = ChatColors.ComposerPlaceholder;
            _hint.ForeColor = ChatColors.ComposerHint;
            _field.Invalidate();
            AttachButton.Invalidate();
            SendButton.Invalidate();
            Invalidate(true);
        }

        public void SetAgentMode(bool planMode)
        {
            // Placeholder and hint stay identical in both modes; the mode is shown
            // in the command bar and status bar.
        }

        public void SetRunning(bool running)
        {
            _running = running;
            SendButton.Text = running ? "Стоп" : "Отправить";
            SendButton.IsPrimary = !running;
            SendButton.Enabled = true;
            SendButton.Invalidate();
        }

        public void FocusInput()
        {
            Input.Focus();
        }

        public void ClearInput()
        {
            Input.Text = "";
            ClearAttachments();
            UpdatePlaceholder();
            PerformLayout();
            UpdatePreferredHeight();
        }

        public void AddAttachments(IEnumerable<string> paths)
        {
            if (paths == null) return;
            bool changed = false;
            foreach (var raw in paths)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string path;
                try { path = Path.GetFullPath(raw.Trim()); }
                catch { path = raw.Trim(); }
                if (!File.Exists(path)) continue;
                if (_attachments.Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase))) continue;
                if (_attachments.Count >= MaxAttachments) break;
                _attachments.Add(path);
                changed = true;
            }
            if (changed) OnAttachmentsChanged();
        }

        public void ClearAttachments()
        {
            if (_attachments.Count == 0) return;
            _attachments.Clear();
            OnAttachmentsChanged();
        }

        private void OnAttachmentsChanged()
        {
            _hoverRemoveChip = -1;
            if (_field != null) _field.Cursor = Cursors.Default;
            _chipLayout = null;
            PerformLayout();
            UpdatePreferredHeight();
            if (_field != null) _field.Invalidate();
            var handler = AttachmentsChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private void ChooseAttachments()
        {
            int remaining = MaxAttachments - _attachments.Count;
            if (remaining <= 0)
            {
                MessageBox.Show(FindForm(), "Можно прикрепить не больше " + MaxAttachments + " файлов.",
                    "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Прикрепить файлы";
                dialog.Multiselect = true;
                dialog.CheckFileExists = true;
                dialog.Filter = "Все файлы (*.*)|*.*|" +
                                "Изображения (*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp|" +
                                "Текстовые файлы (*.txt;*.md;*.cs;*.js;*.ts;*.py;*.json;*.xml;*.html;*.css;*.sql;*.log)|" +
                                "*.txt;*.md;*.cs;*.js;*.ts;*.py;*.json;*.xml;*.html;*.css;*.sql;*.log";
                try
                {
                    if (!string.IsNullOrEmpty(_lastDir) && Directory.Exists(_lastDir))
                        dialog.InitialDirectory = _lastDir;
                }
                catch { }
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                try { _lastDir = Path.GetDirectoryName(dialog.FileNames[0]); } catch { }
                var accepted = new List<string>();
                foreach (var name in dialog.FileNames)
                {
                    if (accepted.Count >= remaining) break;
                    accepted.Add(name);
                }
                AddAttachments(accepted);
                if (accepted.Count == dialog.FileNames.Length && dialog.FileNames.Length > remaining)
                {
                    MessageBox.Show(FindForm(), "Можно прикрепить не больше " + MaxAttachments + " файлов.",
                        "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                if (Input.CanFocus) Input.Focus();
            }
        }

        private void WireDrop(Control control)
        {
            if (control == null) return;
            control.AllowDrop = true;
            control.DragEnter += (s, e) =>
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effect = DragDropEffects.Copy;
                else
                    e.Effect = DragDropEffects.None;
            };
            control.DragDrop += (s, e) =>
            {
                var files = e.Data == null ? null : e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0)
                {
                    AddAttachments(files);
                    if (Input.CanFocus) Input.Focus();
                }
            };
        }

        private ChipLayout BuildChipLayout(int fieldWidth)
        {
            var layout = new ChipLayout();
            if (_attachments.Count == 0) return layout;
            float padX = Ui.SF(this, FieldPadX);
            float padY = Ui.SF(this, FieldPadY);
            float chipH = Ui.SF(this, ChipHeight);
            float gap = Ui.SF(this, ChipGap);
            float chipPadX = Ui.SF(this, ChipPadX);
            float removeW = Ui.SF(this, ChipRemoveSize);
            float trailingGap = Ui.SF(this, ChipTrailingGap);
            float avail = Math.Max(40f, fieldWidth - padX * 2f);
            float maxTextW = Ui.SF(this, 190f);
            const TextFormatFlags measureFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                                                 TextFormatFlags.NoPrefix;
            float x = padX;
            float y = padY;
            int row = 0;
            foreach (var path in _attachments)
            {
                string name = Path.GetFileName(path);
                if (string.IsNullOrEmpty(name)) name = path;
                float rawTextW = TextRenderer.MeasureText(name, _chipFont, new Size(10000, 100), measureFlags).Width;
                float textW = Math.Min(rawTextW, maxTextW);
                float chipW = Math.Min(avail, chipPadX + textW + Ui.SF(this, 4f) + removeW + Ui.SF(this, 4f));
                if (row > 0 && x + chipW > padX + avail + 0.5f)
                {
                    row++;
                    x = padX;
                    y += chipH + gap;
                }
                var rect = new RectangleF(x, y, chipW, chipH);
                var removeRect = new RectangleF(
                    rect.Right - removeW - Ui.SF(this, 2f),
                    rect.Y + (chipH - removeW) / 2f,
                    removeW, removeW);
                var textRect = new RectangleF(
                    rect.X + chipPadX,
                    rect.Y,
                    Math.Max(4f, removeRect.X - Ui.SF(this, 4f) - (rect.X + chipPadX)),
                    chipH);
                layout.Chips.Add(new ChipHit
                {
                    Path = path,
                    Name = name,
                    Rect = rect,
                    TextRect = textRect,
                    RemoveRect = removeRect
                });
                x += chipW + gap;
            }
            layout.Height = row * (chipH + gap) + chipH + trailingGap;
            return layout;
        }

        private int ChipRemoveIndexAt(Point point)
        {
            var layout = _chipLayout;
            if (layout == null)
            {
                if (_field == null || _field.ClientSize.Width <= 0) return -1;
                layout = BuildChipLayout(_field.ClientSize.Width);
                _chipLayout = layout;
            }
            for (int i = 0; i < layout.Chips.Count; i++)
                if (layout.Chips[i].RemoveRect.Contains(point)) return i;
            return -1;
        }

        private bool TryRemoveChipAt(Point point)
        {
            int index = ChipRemoveIndexAt(point);
            if (index < 0 || index >= _attachments.Count) return false;
            _attachments.RemoveAt(index);
            OnAttachmentsChanged();
            return true;
        }

        public int MeasurePreferredHeight(int width)
        {
            if (width <= 0) width = 640;
            bool needScroll;
            int fieldH = ComputeFieldHeight(width, out needScroll);
            int hintH = HintLineHeight();
            return Ui.S(this, TopPad) + fieldH + Ui.S(this, HintGap) + hintH + Ui.S(this, BottomPad);
        }

        public void NotifyWidthChanged()
        {
            PerformLayout();
            UpdatePreferredHeight();
        }

        private int GetLayoutWidth()
        {
            if (ClientSize.Width > 0) return ClientSize.Width;
            if (Parent != null && Parent.ClientSize.Width > 0) return Parent.ClientSize.Width;
            return 640;
        }

        private int ComputeFieldHeight(int panelWidth, out bool needScroll)
        {
            float left, columnWidth;
            ChatMetrics.GetColumn(this, panelWidth, out left, out columnWidth);
            int fieldW = Math.Max(40, (int)Math.Round(columnWidth) - Ui.S(this, ButtonWidth) - Ui.S(this, ButtonGap));
            int padX = Ui.S(this, FieldPadX);
            int padY = Ui.S(this, FieldPadY);
            int iconAreaW = Ui.S(this, AttachButtonSize + AttachButtonGap);
            int innerW = Math.Max(20, fieldW - padX * 2 - iconAreaW);
            int chipH = (int)Math.Ceiling(BuildChipLayout(fieldW).Height);
            int fullContentH = MeasureInputContentHeight(innerW);
            int minH = Ui.S(this, MinFieldHeight);
            int maxH = Ui.S(this, MaxFieldHeight);
            int maxTextH = Math.Max(1, maxH - padY * 2 - chipH);
            needScroll = fullContentH > maxTextH;
            int fieldH = Math.Max(minH, Math.Min(maxH, chipH + fullContentH + padY * 2));
            return fieldH;
        }

        private int MeasureInputContentHeight(int textWidth)
        {
            int lineH = TextRenderer.MeasureText("Ag", Input.Font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height;
            string text = Input.TextLength == 0 ? " " : Input.Text;
            var size = TextRenderer.MeasureText(text, Input.Font,
                new Size(Math.Max(10, textWidth), int.MaxValue),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak |
                TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
            return Math.Max(lineH, size.Height);
        }

        private int HintLineHeight()
        {
            return TextRenderer.MeasureText(HintText, _hint.Font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height;
        }

        private void UpdatePlaceholder()
        {
            if (_placeholder == null) return;
            _placeholder.Visible = Input.TextLength == 0;
            _placeholder.Invalidate();
        }

        private void UpdatePreferredHeight()
        {
            if (_field == null) return;
            int preferred = MeasurePreferredHeight(GetLayoutWidth());
            if (preferred == _lastPreferredHeight) return;
            _lastPreferredHeight = preferred;
            var handler = PreferredHeightChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_field == null || Input == null || SendButton == null || _hint == null) return;
            int w = ClientSize.Width;
            if (w <= 0) return;

            float left, columnWidth;
            ChatMetrics.GetColumn(this, w, out left, out columnWidth);
            int colLeft = (int)Math.Round(left);
            int colW = Math.Max(0, (int)Math.Round(columnWidth));
            int btnW = Ui.S(this, ButtonWidth);
            int btnGap = Ui.S(this, ButtonGap);
            int btnH = Ui.S(this, ButtonHeight);
            int fieldW = Math.Max(40, colW - btnW - btnGap);
            bool needScroll;
            int fieldH = ComputeFieldHeight(w, out needScroll);
            int top = Ui.S(this, TopPad);

            _field.SetBounds(colLeft, top, fieldW, fieldH);
            int padX = Ui.S(this, FieldPadX);
            int padY = Ui.S(this, FieldPadY);
            var chipLayout = BuildChipLayout(fieldW);
            _chipLayout = chipLayout;
            int chipH = (int)Math.Ceiling(chipLayout.Height);
            int iconAreaW = Ui.S(this, AttachButtonSize + AttachButtonGap);
            int inputLeft = padX + iconAreaW;
            int inputW = Math.Max(10, fieldW - padX - inputLeft);
            int inputTop = padY + chipH;
            int inputH = Math.Max(10, fieldH - padY * 2 - chipH);
            Input.SetBounds(inputLeft, inputTop, inputW, inputH);

            int lineH = TextRenderer.MeasureText("Ag", Input.Font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height;
            _placeholder.SetBounds(inputLeft + 1, inputTop, Math.Max(10, inputW - 2), lineH + 2);
            int attachSize = Ui.S(this, AttachButtonSize);
            int attachX = Math.Max(0, padX - Ui.S(this, 2));
            int attachY = inputTop + (lineH - attachSize) / 2;
            AttachButton.SetBounds(attachX, attachY, attachSize, attachSize);
            UpdatePlaceholder();

            if (_scrollbarShown != needScroll)
            {
                _scrollbarShown = needScroll;
                Input.ScrollBars = needScroll ? ScrollBars.Vertical : ScrollBars.None;
            }

            int btnX = colLeft + fieldW + btnGap;
            int btnY = top + (fieldH - btnH) / 2;
            SendButton.SetBounds(btnX, btnY, btnW, btnH);

            int hintY = top + fieldH + Ui.S(this, HintGap);
            _hint.Location = new Point(colLeft, hintY);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PerformLayout();
            UpdatePreferredHeight();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;
            using (var b = new SolidBrush(ChatColors.ComposerBack))
                g.FillRectangle(b, 0, 0, w, h);
            using (var b = new SolidBrush(ChatColors.ComposerDivider))
                g.FillRectangle(b, 0, 0, w, Math.Max(1, Ui.S(this, 1)));
        }

        private void Field_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            int w = _field.ClientSize.Width;
            int h = _field.ClientSize.Height;
            if (w <= 0 || h <= 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var rect = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
            using (var path = Ui.RoundRect(rect, Ui.SF(this, 6f)))
            using (var brush = new SolidBrush(ChatColors.ComposerFieldBack))
            {
                g.FillPath(brush, path);
                bool focused = Input.Focused;
                using (var pen = new Pen(focused ? ChatColors.ComposerFieldFocus : ChatColors.ComposerFieldBorder, 1f))
                    g.DrawPath(pen, path);
            }

            var layout = _chipLayout;
            if (layout == null || _attachments.Count > 0 && layout.Chips.Count != _attachments.Count)
            {
                layout = BuildChipLayout(w);
                _chipLayout = layout;
            }
            if (layout.Chips.Count == 0) return;
            foreach (var chip in layout.Chips)
            {
                int chipIndex = layout.Chips.IndexOf(chip);
                using (var chipPath = Ui.RoundRect(chip.Rect, Ui.SF(this, 4f)))
                {
                    using (var chipBrush = new SolidBrush(ChatColors.InlineCodeBack))
                        g.FillPath(chipBrush, chipPath);
                    using (var chipPen = new Pen(ChatColors.NoticeBorder, 1f))
                        g.DrawPath(chipPen, chipPath);
                }
                var tr = new Rectangle((int)Math.Round(chip.TextRect.X), (int)Math.Round(chip.TextRect.Y),
                    Math.Max(4, (int)Math.Round(chip.TextRect.Width)), Math.Max(4, (int)Math.Round(chip.TextRect.Height)));
                TextRenderer.DrawText(g, chip.Name, _chipFont, tr, ChatColors.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                Color glyph = chipIndex == _hoverRemoveChip ? ChatColors.Error : ChatColors.Muted;
                float cx = chip.RemoveRect.X + chip.RemoveRect.Width / 2f;
                float cy = chip.RemoveRect.Y + chip.RemoveRect.Height / 2f;
                float r = Ui.SF(this, 3.4f);
                using (var pen = new Pen(glyph, Math.Max(1.2f, Ui.SF(this, 1.4f))))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - r, cy - r, cx + r, cy + r);
                    g.DrawLine(pen, cx + r, cy - r, cx - r, cy + r);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { _tip.Dispose(); } catch { }
                try { _chipFont.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Thin Explorer-style splitter between the navigation pane and the content area.
    /// </summary>
    public class VerticalSplitter : Control
    {
        private bool _dragging;
        private int _lastScreenX;
        private bool _hover;

        public event Action<int> Delta;

        public VerticalSplitter()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = ExplorerPalette.ContentBack;
            Cursor = Cursors.VSplit;
        }

        public void ApplyTheme()
        {
            BackColor = ExplorerPalette.ContentBack;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var b = new SolidBrush(ExplorerPalette.ContentBack))
                g.FillRectangle(b, ClientRectangle);
            int x = Width / 2;
            Color lc = (_hover || _dragging) ? ExplorerPalette.HoverBorder : ExplorerPalette.LineSoft;
            using (var p = new Pen(lc, 1f))
                g.DrawLine(p, x, 0, x, Height);
            using (var p = new Pen(Color.FromArgb(ExplorerPalette.IsDark ? 40 : 190, 255, 255, 255), 1f))
                g.DrawLine(p, x + 1, 0, x + 1, Height);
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
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            _lastScreenX = Cursor.Position.X;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging) return;
            int x = Cursor.Position.X;
            int dx = x - _lastScreenX;
            if (dx != 0)
            {
                _lastScreenX = x;
                if (Delta != null) Delta(dx);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            _dragging = false;
            Capture = false;
        }
    }
}
