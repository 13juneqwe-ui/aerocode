using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Aerocode
{
    /// <summary>
    /// Modal model picker: loads the provider's /models list and lets the user search and choose.
    /// </summary>
    public class ModelPickerForm : AeroForm
    {
        private readonly ProviderConfig _provider;
        private readonly Font _titleFont;
        private readonly Font _searchFont;
        private readonly Font _listFont;
        private readonly Font _statusFont;

        private readonly Label _titleLabel;
        private readonly CueTextBox _searchBox;
        private readonly ListBox _listBox;
        private readonly Label _statusLabel;
        private readonly AeroButton _refreshButton;
        private readonly AeroButton _selectButton;
        private readonly AeroButton _cancelButton;
        private readonly ToolTip _tip;

        private List<string> _models = new List<string>();
        private CancellationTokenSource _fetchCts;
        private bool _loading;
        private bool _suppressFilter;

        public string SelectedModel { get; private set; }

        protected override bool Resizable { get { return true; } }
        protected override IconKind TitleIcon { get { return IconKind.Search; } }

        public ModelPickerForm(ProviderConfig provider)
        {
            _provider = provider;
            SelectedModel = provider != null ? (provider.Model ?? "") : "";

            Text = "Aerocode — Выбор модели";
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            BackColor = ExplorerPalette.ContentBack;
            SetContentSize(620, 500);

            _titleFont = new Font("Segoe UI", 10F, FontStyle.Bold);
            _searchFont = new Font("Segoe UI", 9.5F);
            _listFont = new Font("Consolas", 9.5F);
            _statusFont = new Font("Segoe UI", 8.75F);
            _tip = new ToolTip { AutoPopDelay = 12000, InitialDelay = 400, ReshowDelay = 100 };

            string providerName = provider != null && !string.IsNullOrWhiteSpace(provider.Name)
                ? provider.Name.Trim()
                : "провайдера";

            _titleLabel = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                BackColor = ExplorerPalette.ContentBack,
                ForeColor = ExplorerPalette.HeaderInk,
                Font = _titleFont,
                Text = "Модели провайдера «" + providerName + "»"
            };

            _searchBox = new CueTextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = ExplorerPalette.FieldBack,
                ForeColor = ExplorerPalette.Ink,
                Font = _searchFont,
                Cue = "Поиск по названию модели…"
            };
            _searchBox.TextChanged += (s, e) =>
            {
                if (!_suppressFilter) PopulateList(false);
            };
            _searchBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Down && _listBox.Items.Count > 0)
                {
                    _listBox.Focus();
                    e.Handled = true;
                }
            };

            _listBox = new ListBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = ExplorerPalette.FieldBack,
                ForeColor = ExplorerPalette.Ink,
                Font = _listFont,
                IntegralHeight = false,
                HorizontalScrollbar = true
            };
            _listBox.SelectedIndexChanged += (s, e) => UpdateSelectEnabled();
            _listBox.DoubleClick += (s, e) => SelectCurrent();
            _listBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    SelectCurrent();
                }
            };

            _statusLabel = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                BackColor = ExplorerPalette.ContentBack,
                ForeColor = ExplorerPalette.Muted,
                Font = _statusFont,
                Text = ""
            };

            _refreshButton = new AeroButton { Text = "Обновить" };
            _refreshButton.Click += (s, e) => StartFetch();

            _selectButton = new AeroButton { Text = "Выбрать", IsPrimary = true, Enabled = false };
            _selectButton.Click += (s, e) => SelectCurrent();

            _cancelButton = new AeroButton { Text = "Отмена", DialogResult = DialogResult.Cancel };
            AcceptButton = _selectButton;
            CancelButton = _cancelButton;

            ContentHost.Controls.Add(_titleLabel);
            ContentHost.Controls.Add(_searchBox);
            ContentHost.Controls.Add(_listBox);
            ContentHost.Controls.Add(_statusLabel);
            ContentHost.Controls.Add(_refreshButton);
            ContentHost.Controls.Add(_selectButton);
            ContentHost.Controls.Add(_cancelButton);

            ContentHost.Resize += (s, e) => LayoutControls();
            ApplyTheme();
            Shown += (s, e) =>
            {
                LayoutControls();
                StartFetch();
            };
            FormClosing += (s, e) => CancelFetch();
            FormClosed += (s, e) =>
            {
                CancelFetch();
                try { _tip.Dispose(); } catch { }
                try { _titleFont.Dispose(); } catch { }
                try { _searchFont.Dispose(); } catch { }
                try { _listFont.Dispose(); } catch { }
                try { _statusFont.Dispose(); } catch { }
            };
        }

        public override void ApplyTheme()
        {
            base.ApplyTheme();
            if (_titleLabel != null)
            {
                _titleLabel.BackColor = ExplorerPalette.ContentBack;
                _titleLabel.ForeColor = ExplorerPalette.HeaderInk;
            }
            if (_searchBox != null)
            {
                _searchBox.BackColor = ExplorerPalette.FieldBack;
                _searchBox.ForeColor = ExplorerPalette.Ink;
            }
            if (_listBox != null)
            {
                _listBox.BackColor = ExplorerPalette.FieldBack;
                _listBox.ForeColor = ExplorerPalette.Ink;
            }
            if (_statusLabel != null)
            {
                _statusLabel.BackColor = ExplorerPalette.ContentBack;
                _statusLabel.ForeColor = ExplorerPalette.Muted;
            }
            if (ContentHost != null) ContentHost.Invalidate(true);
        }

        private void LayoutControls()
        {
            if (_searchBox == null || ContentHost == null) return;
            int w = ContentHost.ClientSize.Width;
            int h = ContentHost.ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            int pad = Ui.S(this, 14);
            int btnH = Ui.S(this, 30);
            int btnY = h - pad - btnH;
            int statusH = Ui.S(this, 34);
            int statusY = btnY - Ui.S(this, 6) - statusH;
            int searchY = pad + Ui.S(this, 27);
            int searchH = Ui.S(this, 24);
            int listY = searchY + searchH + Ui.S(this, 8);
            int listH = Math.Max(Ui.S(this, 60), statusY - Ui.S(this, 6) - listY);
            int contentW = Math.Max(Ui.S(this, 120), w - pad * 2);

            _titleLabel.SetBounds(pad, pad, contentW, Ui.S(this, 21));
            _searchBox.SetBounds(pad, searchY, contentW, searchH);
            _listBox.SetBounds(pad, listY, contentW, listH);
            _statusLabel.SetBounds(pad, statusY, contentW, statusH);

            int selectW = Ui.S(this, 96);
            int cancelW = Ui.S(this, 88);
            int gap = Ui.S(this, 8);
            int cancelX = w - pad - cancelW;
            int selectX = cancelX - gap - selectW;
            _selectButton.SetBounds(selectX, btnY, selectW, btnH);
            _cancelButton.SetBounds(cancelX, btnY, cancelW, btnH);
            _refreshButton.SetBounds(pad, btnY, Ui.S(this, 104), btnH);
        }

        private void CancelFetch()
        {
            var cts = _fetchCts;
            if (cts == null) return;
            try { cts.Cancel(); } catch { }
        }

        private async void StartFetch()
        {
            if (IsDisposed) return;
            CancelFetch();

            var cts = new CancellationTokenSource();
            _fetchCts = cts;
            _loading = true;
            _models.Clear();
            _listBox.Items.Clear();
            _refreshButton.Enabled = false;
            _selectButton.Enabled = false;
            SetStatus("Загрузка списка моделей…", false);

            try
            {
                var models = await LlmClient.FetchModelsAsync(_provider, cts.Token);
                if (IsDisposed || cts.IsCancellationRequested || !ReferenceEquals(_fetchCts, cts)) return;

                _loading = false;
                _models = models ?? new List<string>();
                _suppressFilter = true;
                _searchBox.Text = "";
                _suppressFilter = false;
                PopulateList(true);

                if (_models.Count == 0)
                    SetStatus("Провайдер вернул пустой список моделей. Можно вписать модель вручную.", true);
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed && !cts.IsCancellationRequested && ReferenceEquals(_fetchCts, cts))
                    SetStatus("Получение списка моделей отменено.", true);
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !cts.IsCancellationRequested && ReferenceEquals(_fetchCts, cts))
                {
                    _loading = false;
                    SetStatus(ex.Message, true);
                }
            }
            finally
            {
                if (ReferenceEquals(_fetchCts, cts))
                {
                    _fetchCts = null;
                    _loading = false;
                    if (!IsDisposed)
                    {
                        _refreshButton.Enabled = true;
                        UpdateSelectEnabled();
                    }
                }
                cts.Dispose();
            }
        }

        private void PopulateList(bool selectCurrent)
        {
            if (_listBox == null) return;
            string filter = (_searchBox.Text ?? "").Trim();
            string desired = null;
            if (selectCurrent)
                desired = _provider != null ? (_provider.Model ?? "") : "";
            else
                desired = _listBox.SelectedItem as string;

            var visible = new List<string>();
            foreach (var model in _models)
            {
                if (model == null) continue;
                if (filter.Length == 0 || model.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    visible.Add(model);
            }

            _listBox.BeginUpdate();
            try
            {
                _listBox.Items.Clear();
                foreach (var model in visible)
                    _listBox.Items.Add(model);
            }
            finally
            {
                _listBox.EndUpdate();
            }

            int index = -1;
            if (!string.IsNullOrWhiteSpace(desired))
            {
                string wanted = desired.Trim();
                for (int i = 0; i < visible.Count; i++)
                {
                    if (string.Equals(visible[i], wanted, StringComparison.OrdinalIgnoreCase))
                    {
                        index = i;
                        break;
                    }
                }
            }
            if (index < 0 && visible.Count > 0) index = 0;
            if (index >= 0)
            {
                _listBox.SelectedIndex = index;
                _listBox.TopIndex = Math.Max(0, index - 4);
            }

            UpdateSelectEnabled();
            if (!_loading && _models.Count > 0)
            {
                if (filter.Length > 0)
                    SetStatus("Показано " + visible.Count + " из " + _models.Count + " моделей.", false);
                else
                    SetStatus("Доступно моделей: " + _models.Count + ".", false);
            }
            else if (!_loading && _models.Count == 0 && !string.IsNullOrEmpty(_statusLabel.Text) &&
                     !_statusLabel.Text.StartsWith("Ошибка", StringComparison.OrdinalIgnoreCase) &&
                     _statusLabel.Text != "Провайдер вернул пустой список моделей. Можно вписать модель вручную.")
            {
                SetStatus("Ничего не найдено.", false);
            }
        }

        private void UpdateSelectEnabled()
        {
            if (_selectButton == null) return;
            _selectButton.Enabled = !_loading && _listBox != null && _listBox.SelectedItem != null;
        }

        private void SetStatus(string text, bool error)
        {
            _statusLabel.Text = text ?? "";
            _statusLabel.ForeColor = error ? ExplorerPalette.Error : ExplorerPalette.Muted;
            _tip.SetToolTip(_statusLabel, text ?? "");
        }

        private void SelectCurrent()
        {
            if (_loading) return;
            string model = _listBox.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(model)) return;
            SelectedModel = model;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
