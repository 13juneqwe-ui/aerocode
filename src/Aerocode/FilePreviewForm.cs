using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Aerocode
{
    public class FilePreviewForm : AeroForm
    {
        private const long MaxEditableBytes = 2 * 1024 * 1024;

        private readonly string _fullPath;
        private readonly string _fileName;
        private Panel _host;
        private Panel _toolbar;
        private Panel _boxHost;
        private RichTextBox _box;
        private AeroButton _saveButton;
        private Label _statusLabel;
        private Encoding _encoding = new UTF8Encoding(false);
        private byte[] _preamble = new byte[0];
        private string _newline = "\r\n";
        private bool _editable;
        private bool _dirty;
        private bool _loading;

        protected override bool Resizable { get { return true; } }

        public bool IsModified { get { return _dirty; } }
        public bool CanEdit { get { return _editable; } }

        public FilePreviewForm(string fullPath)
        {
            _fullPath = fullPath ?? "";
            try { _fileName = Path.GetFileName(_fullPath); }
            catch { _fileName = _fullPath; }
            if (string.IsNullOrEmpty(_fileName)) _fileName = "Файл";

            Text = "Aerocode — " + _fileName;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = true;
            MaximizeBox = true;
            KeyPreview = true;
            SetContentSize(900, 610);

            _host = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ExplorerPalette.ContentBack
            };

            _toolbar = new Panel
            {
                BackColor = ExplorerPalette.ContentBack
            };
            _saveButton = new AeroButton
            {
                Text = "Сохранить",
                IsPrimary = true,
                TabStop = true
            };
            _saveButton.Click += (s, e) => SaveFile();
            _statusLabel = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                BackColor = ExplorerPalette.ContentBack,
                ForeColor = ExplorerPalette.Muted,
                Font = new Font("Segoe UI", 9F),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            _toolbar.Controls.Add(_saveButton);
            _toolbar.Controls.Add(_statusLabel);

            _boxHost = new Panel
            {
                BackColor = ExplorerPalette.FieldBack,
                Padding = new Padding(1)
            };
            _boxHost.Paint += (s, e) =>
            {
                using (var pen = new Pen(ExplorerPalette.Line, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0,
                        Math.Max(0, _boxHost.Width - 1), Math.Max(0, _boxHost.Height - 1));
            };

            _box = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = ExplorerPalette.FieldBack,
                ForeColor = ExplorerPalette.Ink,
                Font = new Font("Consolas", 10F),
                WordWrap = false,
                DetectUrls = false,
                HideSelection = false,
                AcceptsTab = true,
                ShortcutsEnabled = true,
                ScrollBars = RichTextBoxScrollBars.Both
            };
            _box.TextChanged += (s, e) =>
            {
                if (_loading || !_editable) return;
                if (!_dirty)
                {
                    _dirty = true;
                    UpdateEditorState();
                }
            };
            _boxHost.Controls.Add(_box);

            _host.Controls.Add(_toolbar);
            _host.Controls.Add(_boxHost);
            _host.Resize += (s, e) => LayoutEditor();

            LoadFile();

            ContentHost.Padding = new Padding(0);
            ContentHost.Controls.Add(_host);
            LayoutEditor();
            UpdateEditorState();
            ApplyTheme();
            Shown += (s, e) =>
            {
                if (_box != null) _box.Focus();
            };
        }

        private void LoadFile()
        {
            bool binary = false;
            try
            {
                var info = new FileInfo(_fullPath);
                if (!info.Exists)
                {
                    SetReadOnlyMessage("Файл не найден.");
                    return;
                }
                if (info.Length > MaxEditableBytes)
                {
                    SetReadOnlyMessage("Файл слишком большой для редактирования (>2 МБ).");
                    return;
                }
                var bytes = File.ReadAllBytes(_fullPath);
                int limit = Math.Min(bytes.Length, 4096);
                for (int i = 0; i < limit; i++)
                {
                    if (bytes[i] == 0) { binary = true; break; }
                }
                if (binary)
                {
                    SetReadOnlyMessage("Двоичный файл — редактирование недоступно.");
                    return;
                }

                int preambleLength;
                _encoding = DetectEncoding(bytes, out preambleLength, out _preamble);
                string text = _encoding.GetString(bytes, preambleLength, bytes.Length - preambleLength);
                _newline = DetectNewline(text);
                _loading = true;
                _box.Text = text;
                _loading = false;
                _editable = true;
                _dirty = false;
            }
            catch (Exception ex)
            {
                SetReadOnlyMessage("Не удалось прочитать файл: " + ex.Message);
            }
        }

        private void SetReadOnlyMessage(string message)
        {
            _editable = false;
            _dirty = false;
            _loading = true;
            _box.Text = message;
            _loading = false;
        }

        private static Encoding DetectEncoding(byte[] bytes, out int preambleLength, out byte[] preamble)
        {
            preambleLength = 0;
            preamble = new byte[0];
            if (bytes == null) return new UTF8Encoding(false);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                preambleLength = 3;
                preamble = new byte[] { 0xEF, 0xBB, 0xBF };
                return new UTF8Encoding(false);
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                preambleLength = 2;
                preamble = new byte[] { 0xFF, 0xFE };
                return Encoding.Unicode;
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                preambleLength = 2;
                preamble = new byte[] { 0xFE, 0xFF };
                return Encoding.BigEndianUnicode;
            }
            try
            {
                var strict = new UTF8Encoding(false, true);
                strict.GetString(bytes);
                return new UTF8Encoding(false);
            }
            catch
            {
                return Encoding.Default;
            }
        }

        private static string DetectNewline(string text)
        {
            if (string.IsNullOrEmpty(text)) return "\r\n";
            int crlf = text.IndexOf("\r\n", StringComparison.Ordinal);
            int lf = text.IndexOf('\n');
            int cr = text.IndexOf('\r');
            if (crlf >= 0 && (lf < 0 || crlf <= lf) && (cr < 0 || crlf <= cr)) return "\r\n";
            if (lf >= 0) return "\n";
            if (cr >= 0) return "\r";
            return "\r\n";
        }

        private void LayoutEditor()
        {
            if (_host == null || _toolbar == null || _boxHost == null) return;
            int left = Ui.S(this, 10);
            int right = Ui.S(this, 8);
            int top = Ui.S(this, 6);
            int bottom = Ui.S(this, 8);
            int toolbarH = Ui.S(this, 34);
            int w = Math.Max(20, _host.ClientSize.Width - left - right);
            _toolbar.SetBounds(left, top, w, toolbarH);

            int btnW = Ui.S(this, 112);
            int btnH = Ui.S(this, 28);
            _saveButton.SetBounds(0, Math.Max(0, (toolbarH - btnH) / 2), btnW, btnH);
            _statusLabel.SetBounds(btnW + Ui.S(this, 10), 0,
                Math.Max(10, w - btnW - Ui.S(this, 10)), toolbarH);

            int editorTop = top + toolbarH;
            _boxHost.SetBounds(left, editorTop, w,
                Math.Max(10, _host.ClientSize.Height - editorTop - bottom));
        }

        private void UpdateEditorState()
        {
            if (_box != null) _box.ReadOnly = !_editable;
            _saveButton.Visible = _editable;
            _saveButton.Enabled = _editable && _dirty;
            _saveButton.Invalidate();
            if (!_editable)
                _statusLabel.Text = "Только просмотр";
            else if (_dirty)
                _statusLabel.Text = "Есть несохранённые изменения · Ctrl+S — сохранить";
            else
                _statusLabel.Text = _fullPath;
            Text = "Aerocode — " + _fileName + (_dirty ? " *" : "");
            if (_statusLabel != null) _statusLabel.Invalidate();
        }

        private bool SaveFile()
        {
            if (!_editable) return false;
            try
            {
                string text = _box.Text ?? "";
                string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
                if (_newline == "\r\n") normalized = normalized.Replace("\n", "\r\n");
                else if (_newline == "\r") normalized = normalized.Replace("\n", "\r");
                byte[] body = _encoding.GetBytes(normalized);
                using (var stream = new FileStream(_fullPath, FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    if (_preamble != null && _preamble.Length > 0)
                        stream.Write(_preamble, 0, _preamble.Length);
                    stream.Write(body, 0, body.Length);
                }
                _dirty = false;
                UpdateEditorState();
                _statusLabel.Text = "Сохранено: " + _fullPath;
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось сохранить файл: " + ex.Message, "Aerocode",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.S))
            {
                if (_editable && _dirty) SaveFile();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_editable && _dirty)
            {
                var result = MessageBox.Show(this,
                    "Сохранить изменения в файле «" + _fileName + "»?",
                    "Aerocode", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (result == DialogResult.Cancel)
                {
                    e.Cancel = true;
                    return;
                }
                if (result == DialogResult.Yes && !SaveFile())
                {
                    e.Cancel = true;
                    return;
                }
            }
            base.OnFormClosing(e);
        }

        public override void ApplyTheme()
        {
            base.ApplyTheme();
            if (_host != null) _host.BackColor = ExplorerPalette.ContentBack;
            if (_toolbar != null) _toolbar.BackColor = ExplorerPalette.ContentBack;
            if (_statusLabel != null)
            {
                _statusLabel.BackColor = ExplorerPalette.ContentBack;
                _statusLabel.ForeColor = ExplorerPalette.Muted;
            }
            if (_boxHost != null) _boxHost.BackColor = ExplorerPalette.FieldBack;
            if (_box != null)
            {
                _box.BackColor = ExplorerPalette.FieldBack;
                _box.ForeColor = ExplorerPalette.Ink;
            }
            if (_saveButton != null) _saveButton.Invalidate();
            if (ContentHost != null) ContentHost.Invalidate(true);
        }
    }
}
