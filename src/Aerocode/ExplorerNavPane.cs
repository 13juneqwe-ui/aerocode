using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Aerocode
{
    /// <summary>
    /// Windows 7 Explorer style navigation pane with section headers, project file tree,
    /// session history and a lightweight custom scrollbar.
    /// </summary>
    public class ExplorerNavPane : Control
    {
        private static readonly HashSet<string> Skipped = new HashSet<string>(
            new[] { ".git", "bin", "obj", "node_modules", ".vs", ".idea", "dist", "target", "packages" },
            StringComparer.OrdinalIgnoreCase);

        private class NavNode
        {
            public string Text;
            public string ToolTip;
            public object Tag;
            public IconKind Icon;
            public bool IsSection;
            public bool IsFolder;
            public bool Expanded;
            public bool ChildrenLoaded;
            public bool Enabled = true;
            public List<NavNode> Children = new List<NavNode>();
        }

        private class Row
        {
            public NavNode Node;
            public float Y;
            public float Height;
            public int Depth;
            public float IconX;
            public float TextX;
            public RectangleF ChevronRect;
            public bool IsSection;
        }

        private readonly List<NavNode> _sections = new List<NavNode>();
        private readonly List<Row> _rows = new List<Row>();
        private readonly NavNode _projectSection;
        private readonly NavNode _sessionsSection;
        private readonly Font _sectionFont;
        private readonly ToolTip _tip = new ToolTip();

        private string _rootPath = "";
        private string _filter = "";
        private string _selectedSessionId = "";
        private NavNode _selectedNode;
        private NavNode _hoverNode;
        private float _scroll;
        private float _totalHeight;
        private bool _rowsDirty = true;
        private bool _draggingThumb;
        private float _thumbDragOffset;
        private RectangleF _thumbRect;
        private RectangleF _trackRect;

        public event Action<SessionData> SessionActivated;
        public event Action<SessionData> SessionCloneRequested;
        public event Action<SessionData> SessionDeleteRequested;
        public event Action<string> FileActivated;

        public ExplorerNavPane()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            TabStop = true;
            BackColor = ExplorerPalette.NavPaneTop;
            Font = new Font("Segoe UI", 9F);
            _sectionFont = new Font("Segoe UI", 9F, FontStyle.Bold);

            _projectSection = new NavNode
            {
                Text = "Проект",
                Icon = IconKind.Star,
                IsSection = true,
                Expanded = true
            };
            _sessionsSection = new NavNode
            {
                Text = "Сессии",
                Icon = IconKind.Library,
                IsSection = true,
                Expanded = true
            };
            _sections.Add(_projectSection);
            _sections.Add(_sessionsSection);
        }

        public void ApplyTheme()
        {
            BackColor = ExplorerPalette.NavPaneTop;
            Invalidate();
        }

        public void SetProject(string rootPath, string filter)
        {
            bool rootChanged = !string.Equals(_rootPath, rootPath, StringComparison.OrdinalIgnoreCase);
            _rootPath = rootPath ?? "";
            _filter = filter ?? "";
            _projectSection.Expanded = true;
            _projectSection.Children.Clear();
            _selectedNode = null;

            string root = _rootPath;
            if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
            {
                if (!string.IsNullOrWhiteSpace(_filter))
                {
                    BuildFilteredNodes(root);
                }
                else
                {
                    var rootNode = new NavNode
                    {
                        Text = GetFolderDisplayName(root),
                        ToolTip = root,
                        Tag = root,
                        Icon = IconKind.FolderOpen,
                        IsFolder = true,
                        Expanded = true
                    };
                    LoadChildren(rootNode);
                    _projectSection.Children.Add(rootNode);
                }
            }
            else if (!string.IsNullOrEmpty(root))
            {
                _projectSection.Children.Add(new NavNode
                {
                    Text = "Папка не найдена",
                    ToolTip = root,
                    Icon = IconKind.Info,
                    Enabled = false
                });
            }

            if (rootChanged) _scroll = 0f;
            _rowsDirty = true;
            ClampScroll();
            Invalidate();
        }

        public void SetSessions(IEnumerable<SessionData> sessions, string selectedSessionId)
        {
            _sessionsSection.Children.Clear();
            _sessionsSection.Expanded = true;
            if (sessions != null)
            {
                foreach (var s in sessions)
                {
                    _sessionsSection.Children.Add(new NavNode
                    {
                        Text = string.IsNullOrWhiteSpace(s.Title) ? "(без названия)" : s.Title,
                        ToolTip = s.Title + "\r\n" + s.Updated.ToString("g"),
                        Tag = s,
                        Icon = IconKind.Chat
                    });
                }
            }
            if (_sessionsSection.Children.Count == 0)
            {
                _sessionsSection.Children.Add(new NavNode
                {
                    Text = "Нет сессий",
                    Icon = IconKind.Info,
                    Enabled = false
                });
            }
            _selectedSessionId = selectedSessionId ?? "";
            if (!string.IsNullOrEmpty(_selectedSessionId))
            {
                _selectedNode = FindSessionNode(_selectedSessionId);
            }
            _rowsDirty = true;
            ClampScroll();
            Invalidate();
        }

        public void SelectSession(string sessionId)
        {
            _selectedSessionId = sessionId ?? "";
            _selectedNode = string.IsNullOrEmpty(_selectedSessionId) ? null : FindSessionNode(_selectedSessionId);
            Invalidate();
        }

        public void RefreshTree()
        {
            string root = _rootPath;
            string filter = _filter;
            SetProject(root, filter);
        }

        private NavNode FindSessionNode(string id)
        {
            foreach (var child in _sessionsSection.Children)
            {
                var s = child.Tag as SessionData;
                if (s != null && s.Id == id) return child;
            }
            return null;
        }

        private static string GetFolderDisplayName(string path)
        {
            try
            {
                string trimmed = path.TrimEnd('\\', '/');
                string name = Path.GetFileName(trimmed);
                if (!string.IsNullOrEmpty(name)) return name;
                return path;
            }
            catch { return path; }
        }

        private void LoadChildren(NavNode folderNode)
        {
            folderNode.ChildrenLoaded = true;
            folderNode.Children.Clear();
            string dir = folderNode.Tag as string;
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            int count = 0;
            try
            {
                foreach (var sub in Directory.EnumerateDirectories(dir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    string name = Path.GetFileName(sub);
                    if (string.IsNullOrEmpty(name) || Skipped.Contains(name) || name.StartsWith(".", StringComparison.Ordinal)) continue;
                    try
                    {
                        var info = new DirectoryInfo(sub);
                        if ((info.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                    }
                    catch { continue; }
                    folderNode.Children.Add(new NavNode
                    {
                        Text = name,
                        ToolTip = sub,
                        Tag = sub,
                        Icon = IconKind.Folder,
                        IsFolder = true
                    });
                    count++;
                    if (count >= 300) return;
                }
                foreach (var file in Directory.EnumerateFiles(dir).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    string name = Path.GetFileName(file);
                    if (string.IsNullOrEmpty(name)) continue;
                    try
                    {
                        var info = new FileInfo(file);
                        if ((info.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                    }
                    catch { continue; }
                    folderNode.Children.Add(new NavNode
                    {
                        Text = name,
                        ToolTip = file,
                        Tag = file,
                        Icon = Win7Icons.ForFile(file)
                    });
                    count++;
                    if (count >= 400) return;
                }
            }
            catch { }
        }

        private void BuildFilteredNodes(string root)
        {
            string query = _filter.Trim();
            int found = 0;
            try
            {
                var stack = new Stack<string>();
                stack.Push(root);
                while (stack.Count > 0 && found < 250)
                {
                    string dir = stack.Pop();
                    string[] files = null;
                    try { files = Directory.GetFiles(dir); } catch { }
                    if (files != null)
                    {
                        foreach (var file in files)
                        {
                            string name = Path.GetFileName(file);
                            if (name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                            string rel = file;
                            try
                            {
                                if (file.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                                    rel = file.Substring(root.Length).TrimStart('\\', '/');
                            }
                            catch { }
                            _projectSection.Children.Add(new NavNode
                            {
                                Text = rel,
                                ToolTip = file,
                                Tag = file,
                                Icon = Win7Icons.ForFile(file)
                            });
                            found++;
                            if (found >= 250) break;
                        }
                    }
                    string[] dirs = null;
                    try { dirs = Directory.GetDirectories(dir); } catch { }
                    if (dirs != null)
                    {
                        foreach (var sub in dirs)
                        {
                            string name = Path.GetFileName(sub);
                            if (string.IsNullOrEmpty(name) || Skipped.Contains(name) || name.StartsWith(".", StringComparison.Ordinal)) continue;
                            stack.Push(sub);
                        }
                    }
                }
            }
            catch { }
            if (found == 0)
            {
                _projectSection.Children.Add(new NavNode
                {
                    Text = "Ничего не найдено",
                    Icon = IconKind.Info,
                    Enabled = false
                });
            }
        }

        private void RebuildRows()
        {
            _rows.Clear();
            _rowsDirty = false;
            float y = Ui.SF(this, 4f);
            foreach (var section in _sections)
            {
                float sh = Ui.SF(this, 24f);
                _rows.Add(new Row
                {
                    Node = section,
                    Y = y,
                    Height = sh,
                    Depth = 0,
                    IsSection = true,
                    IconX = Ui.SF(this, 8f),
                    TextX = Ui.SF(this, 27f)
                });
                y += sh;
                if (!section.Expanded) continue;
                foreach (var child in section.Children)
                    AddRows(child, 1, ref y);
            }
            _totalHeight = y + Ui.SF(this, 6f);
        }

        private void AddRows(NavNode node, int depth, ref float y)
        {
            float h = Ui.SF(this, 22f);
            float iconX = Ui.SF(this, 27f) + (depth - 1) * Ui.SF(this, 16f);
            float textX = iconX + Ui.SF(this, 19f);
            var row = new Row
            {
                Node = node,
                Y = y,
                Height = h,
                Depth = depth,
                IconX = iconX,
                TextX = textX,
                ChevronRect = new RectangleF(iconX - Ui.SF(this, 16f), y + Ui.SF(this, 3f), Ui.SF(this, 14f), h - Ui.SF(this, 6f))
            };
            _rows.Add(row);
            y += h;
            if (node.IsFolder && node.Expanded)
            {
                if (!node.ChildrenLoaded) LoadChildren(node);
                foreach (var child in node.Children)
                    AddRows(child, depth + 1, ref y);
            }
        }

        private bool HasScrollbar
        {
            get { return _totalHeight > ClientSize.Height + 0.5f; }
        }

        private float MaxScroll
        {
            get { return Math.Max(0f, _totalHeight - ClientSize.Height); }
        }

        private void ClampScroll()
        {
            if (_scroll < 0) _scroll = 0;
            float max = MaxScroll;
            if (_scroll > max) _scroll = max;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _rowsDirty = true;
            ClampScroll();
            Invalidate();
        }

        private void EnsureRows()
        {
            if (!_rowsDirty) return;
            RebuildRows();
            ClampScroll();
            UpdateThumb();
        }

        private void UpdateThumb()
        {
            float w = ClientSize.Width;
            float h = ClientSize.Height;
            if (!HasScrollbar || h <= 0)
            {
                _trackRect = RectangleF.Empty;
                _thumbRect = RectangleF.Empty;
                return;
            }
            float sbW = Ui.SF(this, 13f);
            _trackRect = new RectangleF(w - sbW, 0, sbW, h);
            float thumbH = Math.Max(Ui.SF(this, 24f), h * (h / _totalHeight));
            float max = MaxScroll;
            float t = max <= 0 ? 0f : _scroll / max;
            float ty = t * (h - thumbH);
            _thumbRect = new RectangleF(w - sbW + Ui.SF(this, 2f), ty + Ui.SF(this, 2f), sbW - Ui.SF(this, 4f), Math.Max(4f, thumbH - Ui.SF(this, 4f)));
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            EnsureRows();
            int steps = e.Delta / 120;
            if (steps == 0) steps = e.Delta > 0 ? 1 : -1;
            _scroll -= steps * Ui.SF(this, 64f);
            ClampScroll();
            UpdateThumb();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            EnsureRows();
            UpdateThumb();
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            Ui.FillVertical(g, new RectangleF(0, 0, w, h), ExplorerPalette.NavPaneTop, ExplorerPalette.NavPaneBottom);
            using (var p = new Pen(ExplorerPalette.Line, 1f))
                g.DrawLine(p, w - 0.5f, 0, w - 0.5f, h);

            float rowWidth = w - (HasScrollbar ? Ui.SF(this, 13f) : 0f);
            var state = g.Save();
            g.SetClip(new RectangleF(0, 0, rowWidth, h));

            foreach (var row in _rows)
            {
                float y = row.Y - _scroll;
                if (y + row.Height < 0) continue;
                if (y > h) break;
                var node = row.Node;
                bool isSelected = !row.IsSection && ReferenceEquals(node, _selectedNode);
                bool isHover = ReferenceEquals(node, _hoverNode);

                if (row.IsSection)
                {
                    var iconSize = Ui.S(this, 16);
                    var icon = Win7Icons.Get(node.Icon, iconSize);
                    g.DrawImage(icon, Ui.SF(this, 8f), y + (row.Height - iconSize) / 2f, iconSize, iconSize);
                    var tr = new Rectangle((int)row.TextX, (int)y, (int)Math.Max(10, rowWidth - Ui.SF(this, 28f)), (int)row.Height);
                    Ui.DrawText(g, node.Text, _sectionFont, tr, ExplorerPalette.HeaderInk);
                    var cr = new RectangleF(rowWidth - Ui.SF(this, 20f), y + (row.Height - Ui.SF(this, 10f)) / 2f,
                        Ui.SF(this, 10f), Ui.SF(this, 10f));
                    Ui.DrawChevron(g, cr, ExplorerPalette.Muted, !node.Expanded, 1.5f, true);
                    continue;
                }

                if (isSelected)
                {
                    var sr = new RectangleF(Ui.SF(this, 4f), y + Ui.SF(this, 1f), Math.Max(4f, rowWidth - Ui.SF(this, 8f)), row.Height - Ui.SF(this, 2f));
                    Ui.FillRoundVertical3(g, sr, Ui.SF(this, 3f),
                        ExplorerPalette.SelectionTop, ExplorerPalette.SelectionMid, ExplorerPalette.SelectionBottom);
                    Ui.DrawRound(g, sr, Ui.SF(this, 3f), ExplorerPalette.SelectionBorder, 1f);
                }
                else if (isHover)
                {
                    var hr = new RectangleF(Ui.SF(this, 4f), y + Ui.SF(this, 1f), Math.Max(4f, rowWidth - Ui.SF(this, 8f)), row.Height - Ui.SF(this, 2f));
                    using (var hb = new SolidBrush(ExplorerPalette.HoverFill))
                        Ui.FillRound(g, hr, Ui.SF(this, 3f), hb);
                    Ui.DrawRound(g, hr, Ui.SF(this, 3f), Ui.Blend(ExplorerPalette.Line, ExplorerPalette.HoverBorder, 0.6f), 1f);
                }

                if (node.IsFolder)
                {
                    var cr = new RectangleF(row.ChevronRect.X, y + row.ChevronRect.Y - row.Y, row.ChevronRect.Width, row.ChevronRect.Height);
                    bool expanded = node.Expanded;
                    // Draw a tiny outlined box + arrow like Explorer's navigation tree.
                    float bx = cr.X + Ui.SF(this, 3f);
                    float by = cr.Y + (cr.Height - Ui.SF(this, 9f)) / 2f;
                    var box = new RectangleF(bx, by, Ui.SF(this, 9f), Ui.SF(this, 9f));
                    using (var b = new SolidBrush(ExplorerPalette.FieldBack))
                        g.FillRectangle(b, box);
                    using (var p = new Pen(ExplorerPalette.Line, 1f))
                        g.DrawRectangle(p, box.X + 0.5f, box.Y + 0.5f, box.Width - 1f, box.Height - 1f);
                    using (var p = new Pen(ExplorerPalette.HeaderInk, Math.Max(1.3f, Ui.SF(this, 1.2f))))
                    {
                        float cx = box.X + box.Width / 2f;
                        float cy = box.Y + box.Height / 2f;
                        g.DrawLine(p, box.X + 2f, cy, box.Right - 2f, cy);
                        if (!expanded) g.DrawLine(p, cx, box.Y + 2f, cx, box.Bottom - 2f);
                    }
                }

                int iconPx = Ui.S(this, 16);
                var itemIcon = Win7Icons.Get(node.Icon, iconPx);
                g.DrawImage(itemIcon, row.IconX, y + (row.Height - iconPx) / 2f, iconPx, iconPx);

                var textRect = new Rectangle((int)row.TextX, (int)y, (int)Math.Max(10, rowWidth - row.TextX - Ui.SF(this, 4f)), (int)row.Height);
                Color textColor = node.Enabled
                    ? (isSelected ? ExplorerPalette.HeaderInk : ExplorerPalette.Ink)
                    : ExplorerPalette.DisabledText;
                Ui.DrawText(g, node.Text, Font, textRect, textColor);
            }
            g.Restore(state);

            if (HasScrollbar)
            {
                using (var b = new SolidBrush(ExplorerPalette.ScrollTrack))
                    g.FillRectangle(b, _trackRect);
                if (_thumbRect.Height > 2)
                {
                    Ui.FillRoundVertical3(g, _thumbRect, Ui.SF(this, 3f),
                        ExplorerPalette.ScrollThumbTop, ExplorerPalette.ScrollThumbMid, ExplorerPalette.ScrollThumbBottom);
                    Ui.DrawRound(g, _thumbRect, Ui.SF(this, 3f), ExplorerPalette.ScrollThumbBorder, 1f);
                    if (_thumbRect.Height > Ui.SF(this, 16f))
                    {
                        float cx = _thumbRect.X + _thumbRect.Width / 2f;
                        float cy = _thumbRect.Y + _thumbRect.Height / 2f;
                        using (var p = new Pen(ExplorerPalette.ScrollGlyph, 1f))
                        {
                            g.DrawLine(p, cx - Ui.SF(this, 2f), cy - Ui.SF(this, 2f), cx + Ui.SF(this, 2f), cy - Ui.SF(this, 2f));
                            g.DrawLine(p, cx - Ui.SF(this, 2f), cy + Ui.SF(this, 2f), cx + Ui.SF(this, 2f), cy + Ui.SF(this, 2f));
                        }
                    }
                }
            }
        }

        private Row HitRow(Point p)
        {
            EnsureRows();
            if (HasScrollbar && _trackRect.Contains(p)) return null;
            float y = p.Y + _scroll;
            foreach (var row in _rows)
            {
                if (y >= row.Y && y < row.Y + row.Height) return row;
            }
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            EnsureRows();
            if (_draggingThumb)
            {
                float h = ClientSize.Height;
                float thumbH = _thumbRect.Height;
                float max = MaxScroll;
                float usable = Math.Max(1f, h - thumbH - Ui.SF(this, 4f));
                float top = e.Y - _thumbDragOffset - Ui.SF(this, 2f);
                float t = Math.Max(0f, Math.Min(1f, top / usable));
                _scroll = t * max;
                UpdateThumb();
                Invalidate();
                return;
            }
            var row = HitRow(e.Location);
            if (!ReferenceEquals(row == null ? null : row.Node, _hoverNode))
            {
                _hoverNode = row == null ? null : row.Node;
                Cursor = _hoverNode != null && _hoverNode.Enabled ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            if (_hoverNode != null)
            {
                string tip = _hoverNode.ToolTip ?? _hoverNode.Text;
                if (!string.IsNullOrEmpty(tip)) _tip.SetToolTip(this, tip);
            }
            else
            {
                _tip.SetToolTip(this, "");
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverNode != null)
            {
                _hoverNode = null;
                Cursor = Cursors.Default;
                Invalidate();
            }
            _tip.SetToolTip(this, "");
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                EnsureRows();
                UpdateThumb();
                Focus();
                var contextRow = HitRow(e.Location);
                var sessionNode = contextRow == null ? null : contextRow.Node.Tag as SessionData;
                if (sessionNode != null)
                {
                    Invalidate();
                    _tip.SetToolTip(this, "");
                    var menu = Win7Menu.Create();
                    menu.Items.Add(Win7Menu.Item("Клонировать", () =>
                    {
                        var handler = SessionCloneRequested;
                        if (handler != null) handler(sessionNode);
                    }));
                    menu.Items.Add(Win7Menu.Item("Удалить", () =>
                    {
                        var handler = SessionDeleteRequested;
                        if (handler != null) handler(sessionNode);
                    }));
                    Win7Menu.DisposeAfterClose(menu, this);
                    menu.Show(this, e.Location);
                }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            EnsureRows();
            UpdateThumb();
            Focus();

            if (HasScrollbar && _trackRect.Contains(e.Location))
            {
                if (_thumbRect.Contains(e.Location))
                {
                    _draggingThumb = true;
                    _thumbDragOffset = e.Y - _thumbRect.Y;
                    Capture = true;
                }
                else
                {
                    // Page up/down on track click.
                    bool below = e.Y > _thumbRect.Bottom;
                    _scroll += below ? ClientSize.Height * 0.8f : -ClientSize.Height * 0.8f;
                    ClampScroll();
                    UpdateThumb();
                    Invalidate();
                }
                return;
            }

            var row = HitRow(e.Location);
            if (row == null) return;
            var node = row.Node;
            if (node.IsSection)
            {
                node.Expanded = !node.Expanded;
                _rowsDirty = true;
                ClampScroll();
                UpdateThumb();
                Invalidate();
                return;
            }
            if (!node.Enabled) return;

            if (node.IsFolder)
            {
                var cr = new RectangleF(row.ChevronRect.X, row.ChevronRect.Y - _scroll, row.ChevronRect.Width, row.ChevronRect.Height);
                if (cr.Contains(e.Location) || e.Clicks >= 2)
                {
                    if (!node.ChildrenLoaded) LoadChildren(node);
                    node.Expanded = !node.Expanded;
                    _rowsDirty = true;
                    ClampScroll();
                    UpdateThumb();
                    Invalidate();
                    return;
                }
                _selectedNode = node;
                Invalidate();
                return;
            }

            var session = node.Tag as SessionData;
            if (session != null)
            {
                bool changed = !ReferenceEquals(_selectedNode, node);
                _selectedNode = node;
                _selectedSessionId = session.Id;
                Invalidate();
                if (changed && e.Clicks == 1 && SessionActivated != null)
                    SessionActivated(session);
                return;
            }

            string path = node.Tag as string;
            if (path != null)
            {
                _selectedNode = node;
                Invalidate();
                if (e.Clicks >= 2 && FileActivated != null)
                    FileActivated(path);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_draggingThumb)
            {
                _draggingThumb = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
            {
                EnsureRows();
                int idx = _rows.FindIndex(r => ReferenceEquals(r.Node, _selectedNode));
                int step = e.KeyCode == Keys.Down ? 1 : -1;
                int next = idx + step;
                if (idx < 0) next = 0;
                while (next >= 0 && next < _rows.Count && _rows[next].IsSection) next += step;
                if (next >= 0 && next < _rows.Count)
                {
                    _selectedNode = _rows[next].Node;
                    float rowY = _rows[next].Y;
                    if (rowY - _scroll < 0) _scroll = rowY;
                    if (rowY + _rows[next].Height - _scroll > ClientSize.Height)
                        _scroll = rowY + _rows[next].Height - ClientSize.Height;
                    ClampScroll();
                    UpdateThumb();
                    Invalidate();
                }
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter && _selectedNode != null)
            {
                var session = _selectedNode.Tag as SessionData;
                if (session != null && SessionActivated != null)
                    SessionActivated(session);
                else
                {
                    string path = _selectedNode.Tag as string;
                    if (path != null && !_selectedNode.IsFolder && FileActivated != null)
                        FileActivated(path);
                }
                e.Handled = true;
            }
        }
    }
}
