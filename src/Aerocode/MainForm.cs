using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Aerocode
{
    public class MainForm : AeroForm
    {
        private readonly AppConfig _config;
        private readonly ToolRegistry _tools = new ToolRegistry();
        private readonly HashSet<string> _sessionAllowedTools = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _projectHistory = new List<string>();
        private int _projectHistoryIndex = -1;
        private float _navWidth = 236f;

        private string _projectDir = "";
        private string _searchQuery = "";
        private string _stateText = "Готов";
        private SessionData _session;
        private bool _running;
        private bool _planMode;
        private CancellationTokenSource _cts;
        private readonly StringBuilder _streamBuffer = new StringBuilder();
        private bool _streamBufferReasoning;
        private System.Windows.Forms.Timer _streamTimer;

        private ExplorerNavigationBar _navBar;
        private ExplorerCommandBar _commandBar;
        private ExplorerNavPane _navPane;
        private VerticalSplitter _splitter;
        private ExplorerStatusBar _statusBar;
        private Panel _rightPane;
        private ChatView _chat;
        private InputPanel _inputPanel;
        private CommandBarItem _stopItem;
        private CommandBarItem _modeItem;
        private System.Windows.Forms.Timer _searchTimer;

        public MainForm()
        {
            _config = ConfigStore.Load();
            _planMode = AppConfig.NormalizeAgentMode(_config.AgentMode) == "plan";
            ThemeManager.Apply(_config.Theme);
            Text = "Aerocode";
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = true;
            MaximizeBox = true;
            MinimumSize = new Size(900, 620);
            SetContentSize(1170, 730);

            BuildUi();
            ApplyTheme();
            UpdateAgentModeUi();

            Load += MainForm_Load;
            Shown += MainForm_Shown;
            FormClosing += MainForm_FormClosing;
            FormClosed += (s, e) =>
            {
                try { if (_streamTimer != null) _streamTimer.Dispose(); } catch { }
            };
        }

        private void BuildUi()
        {
            // ---- Explorer navigation bar ----
            _navBar = new ExplorerNavigationBar();
            _navBar.BackClicked += (s, e) => NavigateHistory(-1);
            _navBar.ForwardClicked += (s, e) => NavigateHistory(1);
            _navBar.RefreshClicked += (s, e) => RefreshProjectView();
            _navBar.SearchTextChanged += (s, e) => OnSearchTextChanged();

            // ---- Explorer command bar ----
            _commandBar = new ExplorerCommandBar();
            var organizeMenu = new List<CommandBarMenuItem>
            {
                new CommandBarMenuItem { Text = "Открыть папку проекта...", Shortcut = "Ctrl+O", Click = ChooseProject },
                new CommandBarMenuItem { Text = "Новый чат", Shortcut = "Ctrl+N", Click = NewChat },
                new CommandBarMenuItem { IsSeparator = true },
                new CommandBarMenuItem { Text = "Настройки...", Shortcut = "Ctrl+,", Click = OpenSettings },
                new CommandBarMenuItem { IsSeparator = true },
                new CommandBarMenuItem { Text = "О программе", Click = ShowAbout },
                new CommandBarMenuItem { Text = "Выход", Click = Close }
            };
            _commandBar.AddMenuButton("Организовать", organizeMenu);
            _commandBar.AddButton("Новый чат", NewChat);
            _commandBar.AddButton("Настройки", OpenSettings);
            _modeItem = _commandBar.AddButton("Режим: Build", ToggleAgentMode);
            _stopItem = _commandBar.AddButton("Остановить", StopGeneration);
            _stopItem.Enabled = false;

            // ---- Left navigation pane ----
            _navPane = new ExplorerNavPane();
            _navPane.SessionActivated += OnSessionActivated;
            _navPane.SessionCloneRequested += OnSessionCloneRequested;
            _navPane.SessionDeleteRequested += OnSessionDeleteRequested;
            _navPane.FileActivated += OnFileActivated;

            _splitter = new VerticalSplitter();
            _splitter.Delta += OnSplitterDelta;

            // ---- Right content area: chat feed + composer ----
            _rightPane = new Panel { BackColor = ChatColors.ChatBack };
            _chat = new ChatView();
            _chat.ShowReasoning = _config.ShowReasoning;
            _chat.SmoothStreaming = _config.SmoothStreaming;
            _inputPanel = new InputPanel();
            _inputPanel.Input.KeyDown += Input_KeyDown;
            _inputPanel.SendClicked += (s, e) => SendMessage();
            _inputPanel.StopClicked += (s, e) => StopGeneration();
            _inputPanel.PreferredHeightChanged += (s, e) => LayoutRightPane();
            _rightPane.Controls.Add(_chat);
            _rightPane.Controls.Add(_inputPanel);

            // ---- Status bar ----
            _statusBar = new ExplorerStatusBar();

            ContentHost.Controls.Add(_navBar);
            ContentHost.Controls.Add(_commandBar);
            ContentHost.Controls.Add(_navPane);
            ContentHost.Controls.Add(_splitter);
            ContentHost.Controls.Add(_rightPane);
            ContentHost.Controls.Add(_statusBar);
            ContentHost.Resize += (s, e) => LayoutContent();

            _searchTimer = new System.Windows.Forms.Timer { Interval = 260 };
            _searchTimer.Tick += (s, e) =>
            {
                _searchTimer.Stop();
                ApplySearchFilter();
            };

            _streamTimer = new System.Windows.Forms.Timer { Interval = 50 };
            _streamTimer.Tick += (s, e) =>
            {
                _streamTimer.Stop();
                FlushStreamBuffer();
            };
        }

        private void LayoutContent()
        {
            if (ContentHost == null || _navBar == null) return;
            int w = ContentHost.ClientSize.Width;
            int h = ContentHost.ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            int navH = Ui.S(this, 36);
            int cmdH = Ui.S(this, 30);
            int statusH = Ui.S(this, 26);
            _navBar.SetBounds(0, 0, w, navH);
            _commandBar.SetBounds(0, navH, w, cmdH);
            _statusBar.SetBounds(0, h - statusH, w, statusH);

            int top = navH + cmdH;
            int midH = Math.Max(0, h - top - statusH);
            float scale = Ui.Scale(this);
            int leftW = (int)Math.Round(_navWidth * scale);
            int splitW = Math.Max(4, Ui.S(this, 5));
            int minRight = Ui.S(this, 400);
            leftW = Math.Max(Ui.S(this, 160), Math.Min(leftW, Math.Max(Ui.S(this, 160), w - splitW - minRight)));
            _navPane.SetBounds(0, top, leftW, midH);
            _splitter.SetBounds(leftW, top, splitW, midH);
            int rightX = leftW + splitW;
            int rightW = Math.Max(0, w - rightX);
            _rightPane.SetBounds(rightX, top, rightW, midH);
            LayoutRightPane();
        }

        private void LayoutRightPane()
        {
            if (_rightPane == null || _chat == null || _inputPanel == null) return;
            int w = _rightPane.ClientSize.Width;
            int h = _rightPane.ClientSize.Height;
            if (w <= 0 || h <= 0) return;
            int inputH = Math.Min(h, Math.Max(0, _inputPanel.MeasurePreferredHeight(w)));
            int chatH = Math.Max(0, h - inputH);
            _chat.SetBounds(0, 0, w, chatH);
            _inputPanel.SetBounds(0, chatH, w, inputH);
        }

        private void OnSplitterDelta(int dx)
        {
            float scale = Ui.Scale(this);
            if (scale <= 0) scale = 1f;
            _navWidth += dx / scale;
            _navWidth = Math.Max(170f, Math.Min(360f, _navWidth));
            LayoutContent();
        }

        // ------------------------------------------------------------------
        // Startup / project / providers
        // ------------------------------------------------------------------

        private void MainForm_Load(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_config.ProjectPath) && Directory.Exists(_config.ProjectPath))
            {
                _projectDir = _config.ProjectPath;
            }
            else
            {
                _projectDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!Directory.Exists(_projectDir)) _projectDir = Environment.CurrentDirectory;
                _config.ProjectPath = _projectDir;
                ConfigStore.Save(_config);
            }

            _projectHistory.Clear();
            _projectHistory.Add(_projectDir);
            _projectHistoryIndex = 0;

            RefreshProviderCombo();
            InitNavProject();

            var existing = SessionStore.List();
            if (existing.Count > 0)
                _session = existing[0];
            else
                _session = SessionStore.CreateNew();

            RefreshSessionList();
            RenderConversation();
            UpdateTitle();
            UpdateStatus();
            UpdateAgentModeUi();
            UpdateState("Готов", false);
            LayoutContent();
            if (_inputPanel != null) _inputPanel.FocusInput();
        }

        private void MainForm_Shown(object sender, EventArgs e)
        {
            LayoutContent();
        }

        private ProviderConfig ActiveProvider
        {
            get { return _config.GetActiveProvider(); }
        }

        private void RefreshProviderCombo()
        {
            int select = 0;
            for (int i = 0; i < _config.Providers.Count; i++)
            {
                var p = _config.Providers[i];
                if (string.Equals(p.Name, _config.ActiveProvider, StringComparison.OrdinalIgnoreCase))
                    select = i;
            }
            if (_config.Providers.Count > 0)
                _config.ActiveProvider = _config.Providers[select].Name;

            UpdateStatus();
        }

        private void InitNavProject()
        {
            _navBar.AddressPath = _projectDir;
            UpdateNavButtons();
            _navPane.SetProject(_projectDir, _searchQuery);
            if (_session != null) _navPane.SelectSession(_session.Id);
        }

        private void ApplyNavProject()
        {
            _navBar.AddressPath = _projectDir;
            UpdateNavButtons();
            _navPane.SetProject(_projectDir, _searchQuery);
            if (_session != null) _navPane.SelectSession(_session.Id);
        }

        private void UpdateNavButtons()
        {
            _navBar.CanGoBack = _projectHistoryIndex > 0;
            _navBar.CanGoForward = _projectHistoryIndex >= 0 && _projectHistoryIndex < _projectHistory.Count - 1;
            _navBar.Invalidate();
        }

        private void NavigateHistory(int direction)
        {
            if (_running) return;
            int next = _projectHistoryIndex + direction;
            if (next < 0 || next >= _projectHistory.Count) return;
            string path = _projectHistory[next];
            if (!Directory.Exists(path))
            {
                MessageBox.Show(this, "Папка больше не существует: " + path, "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _projectHistoryIndex = next;
            NavigateProject(path, false);
        }

        private void NavigateProject(string path, bool addToHistory)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
            _projectDir = path;
            _config.ProjectPath = _projectDir;
            ConfigStore.Save(_config);
            if (addToHistory)
            {
                if (_projectHistoryIndex >= 0 && _projectHistoryIndex < _projectHistory.Count - 1)
                    _projectHistory.RemoveRange(_projectHistoryIndex + 1, _projectHistory.Count - _projectHistoryIndex - 1);
                if (_projectHistory.Count == 0 || !string.Equals(_projectHistory[_projectHistory.Count - 1], path, StringComparison.OrdinalIgnoreCase))
                    _projectHistory.Add(path);
                _projectHistoryIndex = _projectHistory.Count - 1;
            }
            _searchQuery = "";
            if (_navBar.SearchText.Length > 0)
            {
                _searchTimer.Stop();
                _navBar.ClearSearch();
            }
            ApplyNavProject();
            UpdateTitle();
            UpdateStatus();
        }

        private void ChooseProject()
        {
            if (_running)
            {
                MessageBox.Show(this, "Дождитесь завершения текущего ответа.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Выберите папку проекта, с которой будет работать Aerocode";
                dialog.ShowNewFolderButton = false;
                if (Directory.Exists(_projectDir)) dialog.SelectedPath = _projectDir;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                NavigateProject(dialog.SelectedPath, true);
            }
        }

        private void OpenSettings()
        {
            if (_running)
            {
                MessageBox.Show(this, "Дождитесь завершения текущего ответа.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var form = new SettingsForm(_config))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                string oldTheme = ThemeManager.NormalizeKey(_config.Theme);
                _config.Providers = form.ResultProviders;
                _config.ActiveProvider = form.ResultActiveProvider;
                _config.Theme = ThemeManager.NormalizeKey(form.ResultTheme);
                _config.CommandPermission = AppConfig.NormalizeCommandPermission(form.ResultCommandPermission);
                _config.ModeToggleKey = AppConfig.NormalizeModeToggleKey(form.ResultModeToggleKey);
                _config.ShowReasoning = form.ResultShowReasoning;
                _config.SmoothStreaming = form.ResultSmoothStreaming;
                _config.AutoCompact = form.ResultAutoCompact;
                _config.MaxTokens = form.ResultMaxTokens;
                _config.ContextWindowTokens = form.ResultContextWindowTokens;
                _config.EmbeddedPrompt = form.ResultEmbeddedPrompt ?? "";
                ConfigStore.Save(_config);
                ThemeManager.Apply(_config.Theme);
                if (!string.Equals(oldTheme, _config.Theme, StringComparison.OrdinalIgnoreCase))
                    ApplyTheme();
                if (_chat != null)
                {
                    _chat.ShowReasoning = _config.ShowReasoning;
                    _chat.SmoothStreaming = _config.SmoothStreaming;
                }
                RefreshProviderCombo();
                UpdateStatus();
                UpdateAgentModeUi();
            }
        }

        public override void ApplyTheme()
        {
            base.ApplyTheme();
            if (_navBar != null) _navBar.ApplyTheme();
            if (_commandBar != null) _commandBar.ApplyTheme();
            if (_navPane != null) _navPane.ApplyTheme();
            if (_splitter != null) _splitter.ApplyTheme();
            if (_statusBar != null) _statusBar.ApplyTheme();
            if (_rightPane != null) _rightPane.BackColor = ChatColors.ChatBack;
            if (_chat != null) _chat.ApplyTheme();
            if (_inputPanel != null) _inputPanel.ApplyTheme();
            Invalidate(true);
        }

        private void ToggleAgentMode()
        {
            if (_running) return;
            _planMode = !_planMode;
            _config.AgentMode = _planMode ? "plan" : "build";
            ConfigStore.Save(_config);
            UpdateAgentModeUi();
        }

        private void UpdateAgentModeUi()
        {
            if (_modeItem != null)
            {
                _modeItem.Text = _planMode ? "Режим: Plan" : "Режим: Build";
                if (_commandBar != null) _commandBar.UpdateLayoutNow();
            }
            if (_statusBar != null) _statusBar.SetMode(_planMode ? "Plan" : "Build");
            if (_inputPanel != null) _inputPanel.SetAgentMode(_planMode);
            if (_modeItem != null) _modeItem.Enabled = !_running;
            if (_commandBar != null) _commandBar.Invalidate();
        }

        private void OnSearchTextChanged()
        {
            _searchTimer.Stop();
            if (_navBar.SearchText.Length == 0)
            {
                ApplySearchFilter();
            }
            else
            {
                _searchTimer.Start();
            }
        }

        private void ApplySearchFilter()
        {
            _searchQuery = (_navBar.SearchText ?? "").Trim();
            _navPane.SetProject(_projectDir, _searchQuery);
            if (_session != null) _navPane.SelectSession(_session.Id);
        }

        private void RefreshProjectView()
        {
            _navPane.RefreshTree();
        }

        private void UpdateTitle()
        {
            var title = "Aerocode";
            if (_session != null && !string.IsNullOrWhiteSpace(_session.Title) && _session.Title != "Новый чат")
                title += " — " + _session.Title;
            Text = title;
            Invalidate(new Rectangle(0, 0, ClientSize.Width, TitleBarHeight + 2), false);
        }

        private void UpdateStatus()
        {
            var provider = ActiveProvider;
            if (provider == null)
            {
                _statusBar.SetModel("Модель: не настроена");
            }
            else
            {
                var keyNote = string.IsNullOrWhiteSpace(provider.ApiKey) ? " (нет ключа)" : "";
                _statusBar.SetModel("Модель: " + provider.DisplayName + keyNote);
            }
            _statusBar.SetProject("Проект: " + (_projectDir ?? "—"));
            if (_session != null && (_session.PromptTokens > 0 || _session.CompletionTokens > 0))
                _statusBar.SetTokens("Токены: " + _session.PromptTokens + " / " + _session.CompletionTokens);
            else
                _statusBar.SetTokens("");
        }

        private void UpdateState(string text, bool busy)
        {
            _stateText = text ?? "";
            _statusBar.SetState(_stateText, busy);
        }

        // ------------------------------------------------------------------
        // Sessions / navigation events
        // ------------------------------------------------------------------

        private void OnSessionActivated(SessionData selected)
        {
            if (_running)
            {
                _navPane.SelectSession(_session != null ? _session.Id : null);
                return;
            }
            if (selected == null) return;
            if (_session != null && selected.Id == _session.Id) return;
            _session = selected;
            _sessionAllowedTools.Clear();
            RenderConversation();
            UpdateTitle();
            UpdateStatus();
        }

        private void OnSessionDeleteRequested(SessionData session)
        {
            if (_running)
            {
                MessageBox.Show(this, "Дождитесь завершения текущего ответа.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (session == null) return;
            string title = string.IsNullOrWhiteSpace(session.Title) ? "Новый чат" : session.Title;
            if (MessageBox.Show(this, "Удалить сессию «" + title + "»?\nЭто действие нельзя отменить.", "Aerocode",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            bool active = _session != null && _session.Id == session.Id;
            if (!SessionStore.Delete(session.Id))
            {
                MessageBox.Show(this, "Не удалось удалить сессию.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (active)
            {
                _sessionAllowedTools.Clear();
                var remaining = SessionStore.List();
                _session = remaining.Count > 0 ? remaining[0] : SessionStore.CreateNew();
                RenderConversation();
                UpdateStatus();
            }
            UpdateTitle();
            RefreshSessionList();
            _navPane.SelectSession(_session != null ? _session.Id : null);
            if (active && _inputPanel != null) _inputPanel.FocusInput();
        }

        private void OnSessionCloneRequested(SessionData source)
        {
            if (_running)
            {
                MessageBox.Show(this, "Дождитесь завершения текущего ответа.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (source == null) return;
            var clone = SessionStore.Clone(source);
            if (clone == null)
            {
                MessageBox.Show(this, "Не удалось клонировать сессию.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _session = clone;
            _sessionAllowedTools.Clear();
            RenderConversation();
            UpdateTitle();
            UpdateStatus();
            RefreshSessionList();
            _navPane.SelectSession(clone.Id);
            if (_inputPanel != null) _inputPanel.FocusInput();
        }

        private void OnFileActivated(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            using (var preview = new FilePreviewForm(path))
                preview.ShowDialog(this);
        }

        private void RefreshSessionList()
        {
            var sessions = SessionStore.List();
            _navPane.SetSessions(sessions, _session != null ? _session.Id : null);
        }

        private void NewChat()
        {
            if (_running)
            {
                MessageBox.Show(this, "Дождитесь завершения текущего ответа.", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _session = SessionStore.CreateNew();
            _sessionAllowedTools.Clear();
            _navPane.SelectSession(null);
            RenderConversation();
            UpdateTitle();
            UpdateStatus();
            if (_inputPanel != null) _inputPanel.FocusInput();
        }

        private void SaveCurrentSession()
        {
            if (_session == null || _session.Messages.Count == 0) return;
            if (string.IsNullOrWhiteSpace(_session.Title) || _session.Title == "Новый чат")
            {
                var first = _session.Messages.FirstOrDefault(m => m.Role == "user" && !m.IsCompactionSummary && !string.IsNullOrWhiteSpace(m.Content));
                if (first != null)
                {
                    var title = first.Content.Trim().Replace("\r", " ").Replace("\n", " ");
                    if (title.Length > 48) title = title.Substring(0, 48) + "…";
                    _session.Title = title;
                }
            }
            SessionStore.Save(_session);
            RefreshSessionList();
            UpdateTitle();
        }

        // ------------------------------------------------------------------
        // Sending a message / agent callbacks
        // ------------------------------------------------------------------

        private void Input_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                SendMessage();
            }
        }

        private async void SendMessage()
        {
            if (_running || _inputPanel == null) return;
            var text = _inputPanel.InputText.Trim();
            var attachmentPaths = _inputPanel.GetAttachmentPaths();
            if (text.Length == 0 && attachmentPaths.Count == 0) return;

            var provider = ActiveProvider;
            if (provider == null)
            {
                MessageBox.Show(this, "Сначала настройте провайдера в «Настройках».", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenSettings();
                provider = ActiveProvider;
                if (provider == null) return;
            }
            if (string.IsNullOrWhiteSpace(provider.ApiKey))
            {
                MessageBox.Show(this, "Для выбранного провайдера не указан API-ключ. Откройте «Настройки».", "Aerocode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenSettings();
                provider = ActiveProvider;
                if (provider == null || string.IsNullOrWhiteSpace(provider.ApiKey)) return;
            }
            if (string.IsNullOrWhiteSpace(_projectDir) || !Directory.Exists(_projectDir))
            {
                ChooseProject();
                if (string.IsNullOrWhiteSpace(_projectDir) || !Directory.Exists(_projectDir)) return;
            }
            List<LlmAttachment> attachments = null;
            if (attachmentPaths.Count > 0)
            {
                try
                {
                    var loaded = AttachmentLoader.Load(attachmentPaths);
                    if (loaded.Count > 0) attachments = loaded;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Не удалось прикрепить файл: " + ex.Message, "Aerocode",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            if (_session == null) _session = SessionStore.CreateNew();

            _inputPanel.ClearInput();
            _streamBuffer.Length = 0;
            if (_streamTimer != null) _streamTimer.Stop();
            ShowUserMessageWithAttachments(text, attachments);
            _cts = new CancellationTokenSource();
            SetRunning(true);
            UpdateState("Думаю...", true);

            var turnTimer = Stopwatch.StartNew();
            long turnCompletionTokens = 0;
            string turnAgentMode = _planMode ? "Plan" : "Build";
            string turnModel = ModelInfo.PrettyName(provider.Model);
            var token = _cts.Token;
            var callbacks = new AgentCallbacks
            {
                ConversationChanged = () => OnUi(() =>
                {
                    SaveCurrentSession();
                    if (!_running)
                    {
                        RenderConversation();
                        return;
                    }
                    // The first agent notification only confirms the user message that
                    // is already on screen; keep the live streaming entry intact.
                    if (_session != null && _session.Messages.Count > 0)
                    {
                        var last = _session.Messages[_session.Messages.Count - 1];
                        if (last != null && last.Role == "user") return;
                    }
                    // A completed step or tool result is now in the session: replace
                    // the live partial entry with the authoritative transcript.
                    if (_streamTimer != null) _streamTimer.Stop();
                    _streamBuffer.Length = 0;
                    _chat.FinishStreaming();
                    RenderConversation();
                }),
                ContextCompacted = () => OnUi(() =>
                {
                    SaveCurrentSession();
                    if (_streamTimer != null) _streamTimer.Stop();
                    _streamBuffer.Length = 0;
                    if (_chat != null) _chat.FinishStreaming();
                    RenderConversation();
                    UpdateStatus();
                }),
                TextDelta = piece => OnUi(() => QueueStreamDelta(piece, false)),
                ReasoningDelta = piece => OnUi(() => QueueStreamDelta(piece, true)),
                ToolStarted = tool => OnUi(() => UpdateState("Инструмент: " + ClipSingleLine(tool, 70), true)),
                StatusChanged = status => OnUi(() => UpdateState(status, true)),
                UsageUpdated = usage =>
                {
                    if (usage == null) return;
                    Interlocked.Add(ref turnCompletionTokens, usage.CompletionTokens);
                    OnUi(() =>
                    {
                        if (_session == null) return;
                        _session.PromptTokens += usage.PromptTokens;
                        _session.CompletionTokens += usage.CompletionTokens;
                        UpdateStatus();
                    });
                },
                RequestApproval = call => AskApprovalThreadSafe(call)
            };

            var agent = new Agent(_config, provider, _projectDir, _session.Messages, _tools, callbacks, _planMode);
            string notice = null;
            bool noticeIsError = false;
            string noticeState = "Остановлено";

            try
            {
                AgentTurnResult turnResult = await Task.Run(() => agent.RunTurnAsync(text, token, attachments));
                turnTimer.Stop();
                long completion = Interlocked.CompareExchange(ref turnCompletionTokens, 0, 0);
                ApplyAssistantFooter(turnAgentMode, turnModel, turnTimer.ElapsedMilliseconds, completion);
                if (turnResult != null && turnResult.Incomplete)
                {
                    notice = string.IsNullOrWhiteSpace(turnResult.Warning) ? "Ответ оборван." : turnResult.Warning;
                    noticeState = "Ответ оборван";
                }
                else
                {
                    UpdateState("Готов", false);
                }
            }
            catch (OperationCanceledException)
            {
                notice = "Генерация остановлена.";
                noticeState = "Остановлено";
            }
            catch (Exception ex)
            {
                notice = ex.Message;
                noticeIsError = true;
                noticeState = "Ошибка";
            }
            finally
            {
                if (_streamTimer != null) _streamTimer.Stop();
                _streamBuffer.Length = 0;
                if (_chat != null) _chat.FinishStreaming();
                SetRunning(false);
                SaveCurrentSession();
                RenderConversation();
                if (notice != null)
                {
                    if (noticeIsError) AppendError(notice);
                    else AppendNotice(notice);
                    UpdateState(noticeState, false);
                }
                _cts.Dispose();
                _cts = null;
                UpdateStatus();
                if (_inputPanel != null) _inputPanel.FocusInput();
            }
        }

        private void StopGeneration()
        {
            try
            {
                if (_cts != null)
                {
                    UpdateState("Остановка...", true);
                    _cts.Cancel();
                }
            }
            catch { }
        }

        private void SetRunning(bool running)
        {
            _running = running;
            if (_stopItem != null)
            {
                _stopItem.Enabled = running;
                if (_commandBar != null) _commandBar.Invalidate();
            }
            if (_inputPanel != null) _inputPanel.SetRunning(running);
            UpdateAgentModeUi();
        }

        private void OnUi(Action action)
        {
            if (IsDisposed || Disposing) return;
            try
            {
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch
            {
                // Form is closing.
            }
        }

        private ApprovalDecision AskApprovalThreadSafe(ToolCall call)
        {
            if (IsDisposed || Disposing) return ApprovalDecision.Deny;
            try
            {
                if (InvokeRequired)
                    return (ApprovalDecision)Invoke(new Func<ToolCall, ApprovalDecision>(AskApproval), call);
                return AskApproval(call);
            }
            catch
            {
                return ApprovalDecision.Deny;
            }
        }

        private ApprovalDecision AskApproval(ToolCall call)
        {
            if (IsDisposed || Disposing) return ApprovalDecision.Deny;
            if (_sessionAllowedTools.Contains(call.Name)) return ApprovalDecision.AllowOnce;
            var summary = ToolRegistry.SummarizeCall(call.Name, call.Arguments);
            using (var dialog = new ApprovalForm(call, summary))
            {
                dialog.ShowDialog(this);
                var decision = dialog.Decision;
                if (decision == ApprovalDecision.AllowSession)
                {
                    _sessionAllowedTools.Add(call.Name);
                    return ApprovalDecision.AllowOnce;
                }
                return decision;
            }
        }

        private bool IsModeToggleKey(Keys keyData)
        {
            string binding = AppConfig.NormalizeModeToggleKey(_config.ModeToggleKey);
            if (binding == "tab" && keyData == Keys.Tab) return true;
            if (binding == "shift+tab" && keyData == (Keys.Shift | Keys.Tab)) return true;
            return false;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!_running && IsModeToggleKey(keyData))
            {
                ToggleAgentMode();
                return true;
            }
            if (keyData == (Keys.Control | Keys.N)) { NewChat(); return true; }
            if (keyData == (Keys.Control | Keys.O)) { ChooseProject(); return true; }
            if (keyData == (Keys.Control | Keys.Oemcomma)) { OpenSettings(); return true; }
            if (keyData == (Keys.Control | Keys.E) || keyData == (Keys.Control | Keys.F)) { _navBar.FocusSearch(); return true; }
            if (keyData == Keys.F5) { RefreshProjectView(); return true; }
            if (keyData == Keys.Escape && _running) { StopGeneration(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ------------------------------------------------------------------
        // Chat rendering
        // ------------------------------------------------------------------

        private void RenderConversation()
        {
            if (_chat == null || _chat.IsDisposed) return;
            try
            {
                _chat.SetMessages(_session == null ? null : _session.Messages);
            }
            catch { }
        }

        private void ApplyAssistantFooter(string agentMode, string modelName, long durationMs, long completionTokens)
        {
            if (_session == null || _session.Messages == null) return;
            LlmMessage last = null;
            for (int i = _session.Messages.Count - 1; i >= 0; i--)
            {
                var m = _session.Messages[i];
                if (m != null && m.Role == "assistant" && (m.ToolCalls == null || m.ToolCalls.Count == 0))
                {
                    last = m;
                    break;
                }
            }
            if (last == null) return;
            long tokens = completionTokens;
            if (tokens <= 0)
            {
                int chars = ((last.Content ?? "").Length) + ((last.Reasoning ?? "").Length);
                if (chars > 0) tokens = Math.Max(1L, (long)Math.Round(chars / 4.0));
            }
            double tps = durationMs > 0 && tokens > 0 ? tokens / (durationMs / 1000.0) : 0;
            last.AgentMode = agentMode ?? "";
            last.ModelName = modelName ?? "";
            last.DurationMs = Math.Max(1, durationMs);
            last.TokensPerSecond = tps;
        }

        private void ShowUserMessageImmediately(string text)
        {
            ShowUserMessageWithAttachments(text, null);
        }

        private void ShowUserMessageWithAttachments(string text, List<LlmAttachment> attachments)
        {
            if (_chat == null || _chat.IsDisposed) return;
            _chat.StartUserTurn(text, attachments);
        }

        private void QueueStreamDelta(string text, bool reasoning)
        {
            if (string.IsNullOrEmpty(text) || !_running) return;
            if (_streamBuffer.Length > 0 && _streamBufferReasoning != reasoning)
                FlushStreamBuffer();
            _streamBufferReasoning = reasoning;
            _streamBuffer.Append(text);
            if (_streamTimer != null && !_streamTimer.Enabled) _streamTimer.Start();
        }

        private void FlushStreamBuffer()
        {
            if (_streamBuffer.Length == 0) return;
            string text = _streamBuffer.ToString();
            bool reasoning = _streamBufferReasoning;
            _streamBuffer.Length = 0;
            AppendStreamDelta(text, reasoning);
        }

        private void AppendStreamDelta(string text, bool reasoning)
        {
            if (string.IsNullOrEmpty(text) || _chat == null || _chat.IsDisposed) return;
            try
            {
                _chat.AppendStreamDelta(text, reasoning);
            }
            catch { }
        }

        private void AppendNotice(string text)
        {
            if (_chat == null || _chat.IsDisposed) return;
            try { _chat.AddNotice(text, false); } catch { }
        }

        private void AppendError(string text)
        {
            if (_chat == null || _chat.IsDisposed) return;
            try { _chat.AddNotice("Ошибка: " + (text ?? ""), true); } catch { }
        }

        private void ScrollChatToEnd()
        {
            if (_chat == null || _chat.IsDisposed) return;
            try { _chat.ScrollToEnd(); } catch { }
        }

        private static string ClipSingleLine(string text, int max)
        {
            if (text == null) return "";
            text = text.Replace("\r", " ").Replace("\n", " ");
            if (text.Length <= max) return text;
            return text.Substring(0, max) + "…";
        }

        // ------------------------------------------------------------------
        // Misc
        // ------------------------------------------------------------------

        private void ShowAbout()
        {
            MessageBox.Show(
                this,
                "Aerocode 1.1.0\n\n" +
                "Лёгкий ИИ-ассистент для разработки с минималистичным интерфейсом.\n" +
                "Работает на Windows 7 SP1, Windows 8, Windows 10 и Windows 11.\n\n" +
                "Провайдеры: OpenAI-совместимый API и Anthropic Messages API.\n" +
                "Настройки и сессии хранятся в %APPDATA%\\Aerocode.\n\n" +
                "Лицензия: MIT",
                "О программе Aerocode",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_running)
            {
                if (MessageBox.Show(this, "Агент ещё работает. Остановить и выйти?", "Aerocode",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                try { if (_cts != null) _cts.Cancel(); } catch { }
                _running = false;
            }
            SaveCurrentSession();
            ConfigStore.Save(_config);
        }
    }
}
