using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Aerocode
{
    public class SettingsForm : AeroForm
    {
        private static readonly string[] ModeKeyKeys = { "shift+tab", "tab" };
        private static readonly string[] ModeKeyNames = { "Shift+Tab", "Tab" };
        private static readonly string[] ReasoningNames = { "Вкл", "Выкл" };

        private readonly List<ProviderConfig> _providers;
        private bool _loading;
        private int _currentIndex = -1;

        private Panel _leftPanel;
        private Panel _rightPanel;
        private Panel _generalPanel;
        private Panel _listButtons;
        private Panel _listHost;
        private ListBox _list;
        private TextBox _nameBox;
        private ComboBox _typeBox;
        private TextBox _baseUrlBox;
        private TextBox _apiKeyBox;
        private TextBox _modelBox;
        private AeroButton _fetchModelsButton;
        private CheckBox _showKeyCheck;
        private ComboBox _themeBox;
        private ComboBox _commandsBox;
        private ComboBox _modeKeyBox;
        private ComboBox _reasoningBox;
        private ComboBox _smoothBox;
        private ComboBox _autoCompactBox;
        private TextBox _maxTokensBox;
        private TextBox _contextWindowBox;
        private TextBox _embeddedPromptBox;
        private AeroButton _addButton;
        private AeroButton _deleteButton;
        private AeroButton _okButton;
        private AeroButton _cancelButton;

        protected override bool Resizable { get { return false; } }
        protected override IconKind TitleIcon { get { return IconKind.Gear; } }

        public List<ProviderConfig> ResultProviders { get; private set; }
        public string ResultActiveProvider { get; private set; }
        public string ResultTheme { get; private set; }
        public string ResultCommandPermission { get; private set; }
        public string ResultModeToggleKey { get; private set; }
        public bool ResultShowReasoning { get; private set; }
        public bool ResultSmoothStreaming { get; private set; }
        public bool ResultAutoCompact { get; private set; }
        public int ResultMaxTokens { get; private set; }
        public int ResultContextWindowTokens { get; private set; }
        public string ResultEmbeddedPrompt { get; private set; }

        public SettingsForm(AppConfig config)
        {
            _providers = config.Providers.Select(p => p.Clone()).ToList();
            _currentIndex = -1;
            ResultTheme = ThemeManager.NormalizeKey(config.Theme);
            ResultCommandPermission = AppConfig.NormalizeCommandPermission(config.CommandPermission);
            ResultModeToggleKey = AppConfig.NormalizeModeToggleKey(config.ModeToggleKey);
            ResultShowReasoning = config.ShowReasoning;
            ResultSmoothStreaming = config.SmoothStreaming;
            ResultAutoCompact = config.AutoCompact;
            ResultMaxTokens = AppConfig.NormalizeMaxTokens(config.MaxTokens);
            ResultContextWindowTokens = AppConfig.NormalizeContextWindowTokens(config.ContextWindowTokens);
            ResultEmbeddedPrompt = config.EmbeddedPrompt ?? "";
            ThemeManager.Apply(ResultTheme);

            Text = "Aerocode — Настройки";
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            SetContentSize(720, 728);

            BuildUi();

            int initial = 0;
            for (int i = 0; i < _providers.Count; i++)
            {
                if (string.Equals(_providers[i].Name, config.ActiveProvider, StringComparison.OrdinalIgnoreCase))
                {
                    initial = i;
                    break;
                }
            }
            if (_providers.Count > 0)
                _list.SelectedIndex = initial;
            UpdateButtons();
            ApplyTheme();
        }

        private void BuildUi()
        {
            _leftPanel = new Panel
            {
                Location = new Point(12, 12),
                Size = new Size(200, 310),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,
                BackColor = ExplorerPalette.ContentBack
            };
            var listLabel = new Label
            {
                Text = "Провайдеры",
                Location = new Point(0, 0),
                AutoSize = true,
                ForeColor = ExplorerPalette.HeaderInk,
                Tag = "header"
            };
            _listHost = new Panel
            {
                Location = new Point(0, 22),
                Size = new Size(200, 240),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = ExplorerPalette.FieldBack,
                Padding = new Padding(1),
                Tag = "field"
            };
            _listHost.Paint += (s, e) =>
            {
                using (var p = new Pen(ExplorerPalette.Line, 1f))
                    e.Graphics.DrawRectangle(p, 0, 0, _listHost.Width - 1, _listHost.Height - 1);
            };
            _list = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                IntegralHeight = false,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 20,
                Font = new Font("Segoe UI", 9F),
                BackColor = ExplorerPalette.FieldBack,
                ForeColor = ExplorerPalette.Ink
            };
            _list.DrawItem += List_DrawItem;
            _list.SelectedIndexChanged += (s, e) => OnSelectionChanged();
            _listHost.Controls.Add(_list);

            _listButtons = new Panel
            {
                Location = new Point(0, 268),
                Size = new Size(200, 42),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = ExplorerPalette.ContentBack
            };
            _addButton = new AeroButton { Text = "Добавить", Location = new Point(0, 2), Size = new Size(96, 28) };
            _addButton.Click += (s, e) => AddProvider();
            _deleteButton = new AeroButton { Text = "Удалить", Location = new Point(104, 2), Size = new Size(96, 28) };
            _deleteButton.Click += (s, e) => DeleteProvider();
            _listButtons.Controls.Add(_addButton);
            _listButtons.Controls.Add(_deleteButton);
            _leftPanel.Controls.Add(listLabel);
            _leftPanel.Controls.Add(_listHost);
            _leftPanel.Controls.Add(_listButtons);

            _rightPanel = new Panel
            {
                Location = new Point(228, 12),
                Size = new Size(480, 310),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = ExplorerPalette.ContentBack
            };

            int y = 0;
            _rightPanel.Controls.Add(new Label { Text = "Название", Location = new Point(0, y), AutoSize = true });
            _nameBox = new TextBox { Location = new Point(130, y - 3), Size = new Size(340, 23), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _rightPanel.Controls.Add(_nameBox);
            y += 38;

            _rightPanel.Controls.Add(new Label { Text = "Тип API", Location = new Point(0, y), AutoSize = true });
            _typeBox = new ComboBox { Location = new Point(130, y - 3), Size = new Size(180, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            _typeBox.Items.Add("openai");
            _typeBox.Items.Add("anthropic");
            _rightPanel.Controls.Add(_typeBox);
            y += 38;

            _rightPanel.Controls.Add(new Label { Text = "Base URL", Location = new Point(0, y), AutoSize = true });
            _baseUrlBox = new TextBox { Location = new Point(130, y - 3), Size = new Size(340, 23), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _rightPanel.Controls.Add(_baseUrlBox);
            y += 38;

            _rightPanel.Controls.Add(new Label { Text = "API-ключ", Location = new Point(0, y), AutoSize = true });
            _apiKeyBox = new TextBox { Location = new Point(130, y - 3), Size = new Size(340, 23), UseSystemPasswordChar = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _rightPanel.Controls.Add(_apiKeyBox);
            y += 28;
            _showKeyCheck = new CheckBox { Text = "Показать ключ", Location = new Point(130, y), AutoSize = true };
            _showKeyCheck.CheckedChanged += (s, e) => _apiKeyBox.UseSystemPasswordChar = !_showKeyCheck.Checked;
            _rightPanel.Controls.Add(_showKeyCheck);
            y += 34;

            _rightPanel.Controls.Add(new Label { Text = "Модель", Location = new Point(0, y), AutoSize = true });
            _modelBox = new TextBox { Location = new Point(130, y - 3), Size = new Size(238, 23) };
            _rightPanel.Controls.Add(_modelBox);
            _fetchModelsButton = new AeroButton { Text = "Выбрать...", Location = new Point(376, y - 4), Size = new Size(104, 26) };
            _fetchModelsButton.Click += (s, e) => OpenModelPicker();
            _rightPanel.Controls.Add(_fetchModelsButton);

            _generalPanel = new Panel
            {
                Location = new Point(12, 332),
                Size = new Size(696, 344),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = ExplorerPalette.ContentBack
            };
            var generalTitle = new Label
            {
                Text = "Оформление, лимиты и разрешения",
                Location = new Point(0, 8),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Tag = "header"
            };
            var themeLabel = new Label { Text = "Тема", Location = new Point(0, 37), AutoSize = true };
            _themeBox = new ComboBox { Location = new Point(130, 33), Size = new Size(200, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            _themeBox.Items.AddRange(ThemeManager.DisplayNames);
            _themeBox.SelectedIndex = ThemeManager.IndexOfKey(ResultTheme);
            var commandsLabel = new Label { Text = "Доступ к ПК", Location = new Point(0, 69), AutoSize = true };
            _commandsBox = new ComboBox { Location = new Point(190, 65), Size = new Size(240, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            _commandsBox.Items.Add("Полный (весь ПК и shell)");
            _commandsBox.SelectedIndex = 0;
            var modeKeyLabel = new Label { Text = "Клавиша режима", Location = new Point(0, 101), AutoSize = true };
            _modeKeyBox = new ComboBox { Location = new Point(190, 97), Size = new Size(140, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            _modeKeyBox.Items.AddRange(ModeKeyNames);
            _modeKeyBox.SelectedIndex = ModeKeyIndexOf(ResultModeToggleKey);
            var reasoningLabel = new Label { Text = "Размышление", Location = new Point(0, 133), AutoSize = true };
            _reasoningBox = new ComboBox { Location = new Point(190, 129), Size = new Size(140, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            _reasoningBox.Items.AddRange(ReasoningNames);
            _reasoningBox.SelectedIndex = ResultShowReasoning ? 0 : 1;
            var smoothLabel = new Label { Text = "Плавная печать ответа", Location = new Point(0, 165), AutoSize = true };
            _smoothBox = new ComboBox { Location = new Point(190, 161), Size = new Size(110, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            _smoothBox.Items.AddRange(ReasoningNames);
            _smoothBox.SelectedIndex = ResultSmoothStreaming ? 0 : 1;
            var autoCompactLabel = new Label { Text = "Авто-компакт", Location = new Point(350, 165), AutoSize = true };
            _autoCompactBox = new ComboBox { Location = new Point(485, 161), Size = new Size(100, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            _autoCompactBox.Items.AddRange(ReasoningNames);
            _autoCompactBox.SelectedIndex = ResultAutoCompact ? 0 : 1;
            var autoCompactHint = new Label { Text = "до лимита", Location = new Point(592, 165), AutoSize = true, Tag = "muted" };
            var maxTokensLabel = new Label { Text = "Макс. токенов ответа", Location = new Point(0, 197), AutoSize = true };
            _maxTokensBox = new TextBox { Location = new Point(153, 193), Size = new Size(70, 23), MaxLength = 7, Text = ResultMaxTokens.ToString() };
            var maxTokensHint = new Label { Text = "DeepSeek: 8192", Location = new Point(229, 197), AutoSize = true, Tag = "muted" };
            var contextLabel = new Label { Text = "Контекст, токенов", Location = new Point(360, 197), AutoSize = true };
            _contextWindowBox = new TextBox { Location = new Point(480, 193), Size = new Size(75, 23), MaxLength = 9, Text = ResultContextWindowTokens.ToString() };
            var contextHint = new Label { Text = "до 100 млн", Location = new Point(561, 197), AutoSize = true, Tag = "muted" };
            var promptLabel = new Label { Text = "Встроенный промпт", Location = new Point(0, 230), AutoSize = true };
            _embeddedPromptBox = new TextBox
            {
                Location = new Point(0, 253),
                Size = new Size(680, 78),
                Multiline = true,
                AcceptsReturn = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                MaxLength = 16000,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                Text = ResultEmbeddedPrompt
            };
            _generalPanel.Controls.Add(generalTitle);
            _generalPanel.Controls.Add(themeLabel);
            _generalPanel.Controls.Add(_themeBox);
            _generalPanel.Controls.Add(commandsLabel);
            _generalPanel.Controls.Add(_commandsBox);
            _generalPanel.Controls.Add(modeKeyLabel);
            _generalPanel.Controls.Add(_modeKeyBox);
            _generalPanel.Controls.Add(reasoningLabel);
            _generalPanel.Controls.Add(_reasoningBox);
            _generalPanel.Controls.Add(smoothLabel);
            _generalPanel.Controls.Add(_smoothBox);
            _generalPanel.Controls.Add(autoCompactLabel);
            _generalPanel.Controls.Add(_autoCompactBox);
            _generalPanel.Controls.Add(autoCompactHint);
            _generalPanel.Controls.Add(maxTokensLabel);
            _generalPanel.Controls.Add(_maxTokensBox);
            _generalPanel.Controls.Add(maxTokensHint);
            _generalPanel.Controls.Add(contextLabel);
            _generalPanel.Controls.Add(_contextWindowBox);
            _generalPanel.Controls.Add(contextHint);
            _generalPanel.Controls.Add(promptLabel);
            _generalPanel.Controls.Add(_embeddedPromptBox);

            _okButton = new AeroButton
            {
                Text = "Сохранить",
                Location = new Point(512, 688),
                Size = new Size(100, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                IsPrimary = true
            };
            _okButton.Click += (s, e) => SaveAndClose();
            _cancelButton = new AeroButton
            {
                Text = "Отмена",
                Location = new Point(620, 688),
                Size = new Size(84, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                DialogResult = DialogResult.Cancel
            };
            AcceptButton = _okButton;
            CancelButton = _cancelButton;

            ContentHost.Controls.Add(_leftPanel);
            ContentHost.Controls.Add(_rightPanel);
            ContentHost.Controls.Add(_generalPanel);
            ContentHost.Controls.Add(_okButton);
            ContentHost.Controls.Add(_cancelButton);

            RefreshList();
        }

        private void List_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var g = e.Graphics;
            var r = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (var b = new SolidBrush(selected ? ExplorerPalette.SelectionMid : ExplorerPalette.FieldBack))
                g.FillRectangle(b, r);
            string text = Convert.ToString(_list.Items[e.Index]) ?? "";
            var tr = new Rectangle(r.X + 6, r.Y, Math.Max(4, r.Width - 12), r.Height);
            TextRenderer.DrawText(g, text, _list.Font, tr,
                selected ? ExplorerPalette.HeaderInk : ExplorerPalette.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static int ModeKeyIndexOf(string key)
        {
            string normalized = AppConfig.NormalizeModeToggleKey(key);
            for (int i = 0; i < ModeKeyKeys.Length; i++)
                if (ModeKeyKeys[i] == normalized) return i;
            return 0;
        }

        public override void ApplyTheme()
        {
            base.ApplyTheme();
            ThemeManager.ApplyToStandardControls(ContentHost);
            if (_listHost != null) _listHost.BackColor = ExplorerPalette.FieldBack;
            ContentHost.Invalidate(true);
        }

        private void RefreshList()
        {
            _loading = true;
            _list.Items.Clear();
            foreach (var p in _providers)
                _list.Items.Add(p.Name);
            _loading = false;
        }

        private void OnSelectionChanged()
        {
            if (_loading) return;
            if (_currentIndex >= 0 && _currentIndex < _providers.Count)
                SaveCurrentFields();
            _currentIndex = _list.SelectedIndex;
            LoadFields(_currentIndex);
            UpdateButtons();
        }

        private void LoadFields(int index)
        {
            _loading = true;
            if (index < 0 || index >= _providers.Count)
            {
                _nameBox.Text = "";
                _typeBox.SelectedIndex = 0;
                _baseUrlBox.Text = "";
                _apiKeyBox.Text = "";
                _modelBox.Text = "";
                _nameBox.Enabled = _typeBox.Enabled = _baseUrlBox.Enabled = _apiKeyBox.Enabled = _modelBox.Enabled = _showKeyCheck.Enabled = _fetchModelsButton.Enabled = false;
            }
            else
            {
                var p = _providers[index];
                _nameBox.Text = p.Name ?? "";
                _typeBox.SelectedItem = (p.Type ?? "openai").ToLowerInvariant() == "anthropic" ? "anthropic" : "openai";
                if (_typeBox.SelectedIndex < 0) _typeBox.SelectedIndex = 0;
                _baseUrlBox.Text = p.BaseUrl ?? "";
                _apiKeyBox.Text = p.ApiKey ?? "";
                _modelBox.Text = p.Model ?? "";
                _showKeyCheck.Checked = false;
                _apiKeyBox.UseSystemPasswordChar = true;
                _nameBox.Enabled = _typeBox.Enabled = _baseUrlBox.Enabled = _apiKeyBox.Enabled = _modelBox.Enabled = _showKeyCheck.Enabled = _fetchModelsButton.Enabled = true;
            }
            _loading = false;
        }

        private void SaveCurrentFields()
        {
            if (_currentIndex < 0 || _currentIndex >= _providers.Count) return;
            var p = _providers[_currentIndex];
            p.Name = _nameBox.Text.Trim();
            p.Type = _typeBox.SelectedItem != null ? _typeBox.SelectedItem.ToString() : "openai";
            p.BaseUrl = _baseUrlBox.Text.Trim();
            p.ApiKey = _apiKeyBox.Text.Trim();
            p.Model = _modelBox.Text.Trim();
            bool listChanged = _list.Items[_currentIndex].ToString() != p.Name;
            if (listChanged)
            {
                _loading = true;
                _list.Items[_currentIndex] = p.Name;
                _loading = false;
            }
        }

        private void AddProvider()
        {
            if (_currentIndex >= 0 && _currentIndex < _providers.Count) SaveCurrentFields();
            string baseName = "Provider";
            int n = 1;
            while (_providers.Any(p => string.Equals(p.Name, baseName + n, StringComparison.OrdinalIgnoreCase))) n++;
            var provider = new ProviderConfig
            {
                Name = baseName + n,
                Type = "openai",
                BaseUrl = "https://api.openai.com/v1",
                ApiKey = "",
                Model = "gpt-4o-mini"
            };
            _providers.Add(provider);
            RefreshList();
            _list.SelectedIndex = _providers.Count - 1;
            _nameBox.Focus();
            _nameBox.SelectAll();
        }

        private void DeleteProvider()
        {
            if (_currentIndex < 0 || _currentIndex >= _providers.Count) return;
            if (_providers.Count <= 1)
            {
                MessageBox.Show(this, "Должен остаться хотя бы один провайдер.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, "Удалить провайдера «" + _providers[_currentIndex].Name + "»?", "Aerocode",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int remove = _currentIndex;
            _currentIndex = -1;
            _providers.RemoveAt(remove);
            _loading = true;
            _list.Items.RemoveAt(remove);
            _loading = false;
            _list.SelectedIndex = Math.Min(remove, _providers.Count - 1);
            UpdateButtons();
        }

        private void OpenModelPicker()
        {
            string baseUrl = (_baseUrlBox.Text ?? "").Trim();
            if (baseUrl.Length == 0)
            {
                MessageBox.Show(this, "Сначала укажите Base URL провайдера.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _baseUrlBox.Focus();
                return;
            }
            if (!baseUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "Base URL должен начинаться с http:// или https://.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _baseUrlBox.Focus();
                return;
            }

            var snapshot = new ProviderConfig
            {
                Name = (_nameBox.Text ?? "").Trim(),
                Type = _typeBox.SelectedItem != null ? _typeBox.SelectedItem.ToString() : "openai",
                BaseUrl = baseUrl,
                ApiKey = (_apiKeyBox.Text ?? "").Trim(),
                Model = (_modelBox.Text ?? "").Trim()
            };
            using (var picker = new ModelPickerForm(snapshot))
            {
                if (picker.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(picker.SelectedModel))
                {
                    _modelBox.Text = picker.SelectedModel;
                    _modelBox.Focus();
                }
            }
        }

        private void UpdateButtons()
        {
            bool has = _currentIndex >= 0 && _currentIndex < _providers.Count;
            _deleteButton.Enabled = has && _providers.Count > 1;
            if (_fetchModelsButton != null) _fetchModelsButton.Enabled = has;
        }

        private void SaveAndClose()
        {
            if (_currentIndex >= 0 && _currentIndex < _providers.Count) SaveCurrentFields();
            if (_providers.Count == 0)
            {
                MessageBox.Show(this, "Добавьте хотя бы одного провайдера.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            foreach (var p in _providers)
            {
                if (string.IsNullOrWhiteSpace(p.Name))
                {
                    MessageBox.Show(this, "У каждого провайдера должно быть название.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (string.IsNullOrWhiteSpace(p.BaseUrl))
                {
                    MessageBox.Show(this, "Укажите Base URL для «" + p.Name + "».", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (string.IsNullOrWhiteSpace(p.Model))
                {
                    MessageBox.Show(this, "Укажите модель для «" + p.Name + "».", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            var duplicate = _providers.GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
            if (duplicate != null)
            {
                MessageBox.Show(this, "Названия провайдеров не должны повторяться: «" + duplicate.Key + "».", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int maxTokens;
            if (!int.TryParse((_maxTokensBox.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out maxTokens)
                || maxTokens < AppConfig.MinMaxTokens || maxTokens > AppConfig.MaxMaxTokens)
            {
                MessageBox.Show(this,
                    "Укажите «Максимум токенов ответа» целым числом от " + AppConfig.MinMaxTokens + " до " + AppConfig.MaxMaxTokens + ".",
                    "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _maxTokensBox.Focus();
                _maxTokensBox.SelectAll();
                return;
            }
            ResultMaxTokens = maxTokens;

            int contextWindowTokens;
            if (!int.TryParse((_contextWindowBox.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out contextWindowTokens)
                || contextWindowTokens < AppConfig.MinContextWindowTokens || contextWindowTokens > AppConfig.MaxContextWindowTokens)
            {
                MessageBox.Show(this,
                    "Укажите «Контекст, токенов» целым числом от " + AppConfig.MinContextWindowTokens + " до " + AppConfig.MaxContextWindowTokens + ".",
                    "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _contextWindowBox.Focus();
                _contextWindowBox.SelectAll();
                return;
            }
            ResultContextWindowTokens = contextWindowTokens;

            ResultProviders = _providers;
            ResultActiveProvider = _currentIndex >= 0 && _currentIndex < _providers.Count
                ? _providers[_currentIndex].Name
                : _providers[0].Name;
            int themeIndex = _themeBox.SelectedIndex;
            if (themeIndex < 0 || themeIndex >= ThemeManager.Keys.Length) themeIndex = 1;
            ResultTheme = ThemeManager.Keys[themeIndex];
            ResultCommandPermission = "all";
            int modeKeyIndex = _modeKeyBox.SelectedIndex;
            if (modeKeyIndex < 0 || modeKeyIndex >= ModeKeyKeys.Length) modeKeyIndex = 0;
            ResultModeToggleKey = ModeKeyKeys[modeKeyIndex];
            ResultShowReasoning = _reasoningBox == null || _reasoningBox.SelectedIndex != 1;
            ResultSmoothStreaming = _smoothBox == null || _smoothBox.SelectedIndex != 1;
            ResultAutoCompact = _autoCompactBox == null || _autoCompactBox.SelectedIndex != 1;
            ResultEmbeddedPrompt = _embeddedPromptBox == null ? "" : (_embeddedPromptBox.Text ?? "").Trim();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
