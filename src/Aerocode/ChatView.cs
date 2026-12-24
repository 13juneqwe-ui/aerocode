using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Aerocode
{
    internal static class ChatMetrics
    {
        public const float MaxColumnWidth = 820f;
        public const float SidePadding = 24f;

        public static void GetColumn(Control control, float availableWidth, out float left, out float width)
        {
            float scale = Ui.Scale(control);
            float pad = SidePadding * scale;
            float maxW = MaxColumnWidth * scale;
            float avail = Math.Max(0f, availableWidth - pad * 2f);
            float colW = Math.Min(maxW, avail);
            left = Math.Max(pad, (availableWidth - colW) / 2f);
            width = colW;
        }
    }

    internal static class ChatColors
    {
        private static readonly Color FixedCodeBack = Color.FromArgb(244, 246, 248);
        private static readonly Color FixedCodeBorder = Color.FromArgb(208, 215, 222);
        private static readonly Color FixedCodeText = Color.FromArgb(31, 35, 40);
        private static readonly Color FixedCodeMuted = Color.FromArgb(87, 96, 106);
        private static readonly Color FixedCodeButtonBack = Color.FromArgb(255, 255, 255);
        private static readonly Color FixedCodeButtonHover = Color.FromArgb(246, 248, 250);
        private static readonly Color FixedCodeButtonBorder = Color.FromArgb(201, 209, 217);
        private static readonly Color FixedCodeKeyword = Color.FromArgb(5, 80, 174);
        private static readonly Color FixedCodeString = Color.FromArgb(17, 99, 41);
        private static readonly Color FixedCodeComment = Color.FromArgb(110, 119, 129);
        private static readonly Color FixedCodeNumber = Color.FromArgb(149, 56, 0);
        private static readonly Color FixedCodeFunction = Color.FromArgb(130, 80, 223);
        private static readonly Color FixedCodeScrollTrack = Color.FromArgb(230, 234, 238);
        private static readonly Color FixedCodeScrollThumb = Color.FromArgb(178, 189, 200);

        private static readonly Color DarkCodeBack = Color.FromArgb(22, 27, 34);
        private static readonly Color DarkCodeBorder = Color.FromArgb(48, 54, 61);
        private static readonly Color DarkCodeText = Color.FromArgb(230, 237, 243);
        private static readonly Color DarkCodeMuted = Color.FromArgb(139, 148, 158);
        private static readonly Color DarkCodeButtonBack = Color.FromArgb(33, 38, 45);
        private static readonly Color DarkCodeButtonHover = Color.FromArgb(48, 54, 61);
        private static readonly Color DarkCodeButtonBorder = Color.FromArgb(61, 68, 77);
        private static readonly Color DarkCodeKeyword = Color.FromArgb(121, 192, 255);
        private static readonly Color DarkCodeString = Color.FromArgb(126, 231, 135);
        private static readonly Color DarkCodeComment = Color.FromArgb(139, 148, 158);
        private static readonly Color DarkCodeNumber = Color.FromArgb(255, 166, 87);
        private static readonly Color DarkCodeFunction = Color.FromArgb(210, 168, 255);
        private static readonly Color DarkCodeScrollTrack = Color.FromArgb(33, 38, 45);
        private static readonly Color DarkCodeScrollThumb = Color.FromArgb(72, 79, 88);

        private static bool IsWhite
        {
            get { return ThemeManager.Current.Key == "white"; }
        }

        public static Color ChatBack
        {
            get { return ExplorerPalette.ChatBack; }
        }

        public static Color Text
        {
            get { return ExplorerPalette.ChatText; }
        }

        public static Color Muted
        {
            get { return ExplorerPalette.ChatMuted; }
        }

        public static Color Error
        {
            get { return ExplorerPalette.ChatError; }
        }

        public static Color UserBubbleBack
        {
            get
            {
                if (IsWhite) return Color.FromArgb(238, 244, 251);
                return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Link,
                    ExplorerPalette.IsDark ? 0.14f : 0.10f);
            }
        }

        public static Color UserBubbleBorder
        {
            get
            {
                if (IsWhite) return Color.FromArgb(200, 216, 236);
                return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Link,
                    ExplorerPalette.IsDark ? 0.30f : 0.30f);
            }
        }

        public static Color InlineCodeBack
        {
            get
            {
                if (IsWhite) return Color.FromArgb(239, 242, 245);
                if (ExplorerPalette.IsDark)
                    return Ui.Blend(ExplorerPalette.ContentBack, Color.White, 0.11f);
                return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Link, 0.07f);
            }
        }

        public static Color InlineCodeText
        {
            get { return ExplorerPalette.ChatText; }
        }

        public static Color NoticeBack
        {
            get
            {
                if (IsWhite) return Color.FromArgb(247, 249, 251);
                if (ExplorerPalette.IsDark)
                    return Ui.Blend(ExplorerPalette.ContentBack, Color.White, 0.05f);
                return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Link, 0.04f);
            }
        }

        public static Color NoticeBorder
        {
            get
            {
                if (IsWhite) return Color.FromArgb(224, 230, 236);
                if (ExplorerPalette.IsDark)
                    return Ui.Blend(ExplorerPalette.ContentBack, Color.White, 0.12f);
                return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Link, 0.18f);
            }
        }

        public static Color ErrorBack
        {
            get
            {
                if (IsWhite) return Color.FromArgb(253, 240, 240);
                if (ExplorerPalette.IsDark)
                    return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Error, 0.13f);
                return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Error, 0.08f);
            }
        }

        public static Color ErrorBorder
        {
            get
            {
                if (IsWhite) return Color.FromArgb(236, 197, 197);
                if (ExplorerPalette.IsDark)
                    return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Error, 0.35f);
                return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Error, 0.28f);
            }
        }

        public static Color ComposerBack { get { return ExplorerPalette.ChatBack; } }

        public static Color ComposerDivider
        {
            get
            {
                return Ui.Blend(ExplorerPalette.ChatBack, ExplorerPalette.Line,
                    ExplorerPalette.IsDark ? 0.75f : 0.35f);
            }
        }

        public static Color ComposerFieldBack { get { return ExplorerPalette.FieldBack; } }

        public static Color ComposerFieldBorder
        {
            get
            {
                if (IsWhite) return Color.FromArgb(200, 216, 236);
                return Ui.Blend(ExplorerPalette.ContentBack, ExplorerPalette.Link, 0.28f);
            }
        }

        public static Color ComposerFieldFocus { get { return ExplorerPalette.FieldFocus; } }

        public static Color ComposerPlaceholder
        {
            get { return Ui.Blend(ExplorerPalette.ChatMuted, ExplorerPalette.ChatBack, 0.18f); }
        }

        public static Color ComposerHint { get { return ExplorerPalette.ChatMuted; } }
        public static Color ComposerScrollTrack { get { return ExplorerPalette.ScrollTrack; } }

        // Code blocks use a neutral light palette in light themes and a dedicated
        // dark palette in the dark theme, so cards never glare on a dark chat.
        public static Color CodeBack { get { return ExplorerPalette.IsDark ? DarkCodeBack : FixedCodeBack; } }
        public static Color CodeBorder { get { return ExplorerPalette.IsDark ? DarkCodeBorder : FixedCodeBorder; } }
        public static Color CodeText { get { return ExplorerPalette.IsDark ? DarkCodeText : FixedCodeText; } }
        public static Color CodeMuted { get { return ExplorerPalette.IsDark ? DarkCodeMuted : FixedCodeMuted; } }
        public static Color CodeButtonBack { get { return ExplorerPalette.IsDark ? DarkCodeButtonBack : FixedCodeButtonBack; } }
        public static Color CodeButtonHover { get { return ExplorerPalette.IsDark ? DarkCodeButtonHover : FixedCodeButtonHover; } }
        public static Color CodeButtonBorder { get { return ExplorerPalette.IsDark ? DarkCodeButtonBorder : FixedCodeButtonBorder; } }
        public static Color CodeKeyword { get { return ExplorerPalette.IsDark ? DarkCodeKeyword : FixedCodeKeyword; } }
        public static Color CodeString { get { return ExplorerPalette.IsDark ? DarkCodeString : FixedCodeString; } }
        public static Color CodeComment { get { return ExplorerPalette.IsDark ? DarkCodeComment : FixedCodeComment; } }
        public static Color CodeNumber { get { return ExplorerPalette.IsDark ? DarkCodeNumber : FixedCodeNumber; } }
        public static Color CodeFunction { get { return ExplorerPalette.IsDark ? DarkCodeFunction : FixedCodeFunction; } }
        public static Color CodeScrollTrack { get { return ExplorerPalette.IsDark ? DarkCodeScrollTrack : FixedCodeScrollTrack; } }
        public static Color CodeScrollThumb { get { return ExplorerPalette.IsDark ? DarkCodeScrollThumb : FixedCodeScrollThumb; } }

        public static Color SelectionBack
        {
            get { return Color.FromArgb(86, ExplorerPalette.SelectionMid); }
        }

        public static Color CodeSelectionBack
        {
            get
            {
                if (ExplorerPalette.IsDark) return Color.FromArgb(96, 56, 139, 253);
                return Color.FromArgb(74, 9, 105, 218);
            }
        }

        internal static Color GetCodeColor(ChatView.CodeTokenStyle style)
        {
            switch (style)
            {
                case ChatView.CodeTokenStyle.Keyword: return CodeKeyword;
                case ChatView.CodeTokenStyle.String: return CodeString;
                case ChatView.CodeTokenStyle.Comment: return CodeComment;
                case ChatView.CodeTokenStyle.Number: return CodeNumber;
                case ChatView.CodeTokenStyle.Function: return CodeFunction;
                default: return CodeText;
            }
        }
    }

    /// <summary>
    /// Double-buffered transcript view: right aligned user bubbles, left aligned assistant markdown,
    /// code cards with a copy button and a lightweight vertical scrollbar.
    /// </summary>
    public class ChatView : Control, IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;
        private const TextFormatFlags GdiMeasureFlags =
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.NoClipping;
        private const TextFormatFlags GdiDrawFlags =
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.NoClipping;
        private const TextFormatFlags GdiCenteredFlags =
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.NoClipping;
        private const string WelcomeText =
            "Лёгкий ИИ-ассистент для разработки под Windows 7+.\n\n" +
            "Как начать:\n" +
            "1. Выберите папку проекта: «Организовать → Открыть папку проекта...» или Ctrl+O.\n" +
            "2. Настройте провайдера и API-ключ: «Настройки» или Ctrl+,.\n" +
            "3. Напишите задачу в поле внизу и нажмите Enter.\n\n" +
            "Режим Plan — агент только изучает проект и составляет план; Build — редактирует файлы и запускает команды с учётом настроек разрешений.";

        private class ChatEntry
        {
            public string Role;
            public string Content = "";
            public string Reasoning = "";
            public List<ToolCall> ToolCalls;
            public string ToolName = "";
            public bool IsError;
            public bool IsStreaming;
            public bool ReasoningExpanded;
            public List<LlmAttachment> Attachments;
            public string AgentMode = "";
            public string ModelName = "";
            public long DurationMs;
            public double TokensPerSecond;
        }

        private class InlineRunSpec
        {
            public string Text;
            public Font Font;
            public bool IsCode;
        }

        private class FlowToken
        {
            public string Text;
            public Font Font;
            public float Width;
            public float TextWidth;
            public bool IsCode;
            public bool IsSpace;
            public bool NewLine;
        }

        private class FlowRun
        {
            public string Text;
            public Font Font;
            public float X;
            public float Width;
            public float TextWidth;
            public bool IsCode;
            public bool IsSpace;
        }

        private class FlowLine
        {
            public readonly List<FlowRun> Runs = new List<FlowRun>();
            public float Width;
            public int SelectionStart = -1;
            public string PlainText = "";
        }

        private class TextFlow
        {
            public readonly List<FlowLine> Lines = new List<FlowLine>();
            public float MaxLineWidth;
            public int LineHeight;
            public float Height { get { return Lines.Count * LineHeight; } }
        }

        internal enum CodeTokenStyle { Plain, Keyword, String, Comment, Number, Function }

        private class CodeSegment
        {
            public string Text;
            public CodeTokenStyle Style;
        }

        private class CodeRun
        {
            public string Text;
            public float X;
            public float Width;
            public CodeTokenStyle Style;
        }

        private class CodeLine
        {
            public readonly List<CodeRun> Runs = new List<CodeRun>();
            public string Text = "";
            public int SelectionStart = -1;
        }

        private abstract class ChatBlock
        {
            public float Top;
            public float Height;
            public float MarginTop;
            public float MarginBottom;
            public TextFlow SelectableFlow;
            public float SelectableX;
            public float SelectableY;

            public abstract void Draw(Graphics g, float x, float y, float width, ChatView view);
        }

        private class UserBubbleBlock : ChatBlock
        {
            public TextFlow Flow;
            public float BubbleWidth;
            public float PadX;
            public float PadY;

            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                var rect = new RectangleF(x + width - BubbleWidth, y, BubbleWidth, Height);
                using (var path = Ui.RoundRect(rect, Ui.SF(view, 5f)))
                using (var brush = new SolidBrush(ChatColors.UserBubbleBack))
                {
                    g.FillPath(brush, path);
                    using (var pen = new Pen(ChatColors.UserBubbleBorder, 1f))
                        g.DrawPath(pen, path);
                }
                view.DrawFlowSelection(g, this, x, y);
                view.DrawFlow(g, Flow, rect.X + PadX, rect.Y + PadY, ChatColors.Text, ChatColors.InlineCodeBack, ChatColors.InlineCodeText);
            }
        }

        private class AssistantLabelBlock : ChatBlock
        {
            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                float iconSize = Ui.SF(view, 14f);
                var icon = Win7Icons.Get(IconKind.Chat, Math.Max(8, (int)Math.Round(iconSize)));
                g.DrawImage(icon, x, y + (Height - iconSize) / 2f, iconSize, iconSize);
                var tr = new Rectangle((int)Math.Round(x + iconSize + Ui.SF(view, 6f)),
                    (int)Math.Round(y), (int)Math.Round(Math.Max(10f, width - iconSize)), (int)Math.Round(Height));
                TextRenderer.DrawText(g, "Aerocode", view._fontSmallBold, tr, ExplorerPalette.AssistantColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }

        private class AssistantInfoBlock : ChatBlock
        {
            public string Info = "";

            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                if (string.IsNullOrEmpty(Info)) return;
                var tr = new Rectangle((int)Math.Round(x), (int)Math.Round(y),
                    (int)Math.Round(Math.Max(10f, width)), (int)Math.Round(Height));
                TextRenderer.DrawText(g, Info, view._fontSmall, tr, ChatColors.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }

        private class FlowBlock : ChatBlock
        {
            public TextFlow Flow;
            public int ColorMode; // 0 normal, 1 muted, 2 heading, 3 error

            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                Color color;
                switch (ColorMode)
                {
                    case 2: color = ExplorerPalette.HeaderInk; break;
                    case 1: color = ChatColors.Muted; break;
                    case 3: color = ChatColors.Error; break;
                    default: color = ChatColors.Text; break;
                }
                view.DrawFlowSelection(g, this, x, y);
                view.DrawFlow(g, Flow, x, y, color, ChatColors.InlineCodeBack, ChatColors.InlineCodeText);
            }
        }

        private class NoticeBlock : ChatBlock
        {
            public TextFlow Flow;
            public bool IsError;
            public float PadX;
            public float PadY;

            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                var rect = new RectangleF(x, y, width, Height);
                Color back = IsError ? ChatColors.ErrorBack : ChatColors.NoticeBack;
                Color border = IsError ? ChatColors.ErrorBorder : ChatColors.NoticeBorder;
                using (var path = Ui.RoundRect(rect, Ui.SF(view, 4f)))
                using (var brush = new SolidBrush(back))
                {
                    g.FillPath(brush, path);
                    using (var pen = new Pen(border, 1f))
                        g.DrawPath(pen, path);
                }
                view.DrawFlowSelection(g, this, x, y);
                view.DrawFlow(g, Flow, x + PadX, y + PadY,
                    IsError ? ChatColors.Error : ChatColors.Muted,
                    ChatColors.InlineCodeBack, ChatColors.InlineCodeText);
            }
        }

        private class ReasoningBlock : ChatBlock
        {
            public TextFlow Flow;
            public ChatEntry Entry;
            public bool Expanded;
            public bool Truncated;
            public bool Hover;
            public float PadX;
            public float PadY;
            public float HeaderHeight;

            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                if (Hover)
                {
                    var hoverRect = new RectangleF(x, y, width, HeaderHeight);
                    using (var path = Ui.RoundRect(hoverRect, Ui.SF(view, 3f)))
                    using (var brush = new SolidBrush(ChatColors.NoticeBack))
                        g.FillPath(brush, path);
                }
                using (var pen = new Pen(ChatColors.Muted, Math.Max(1.2f, Ui.SF(view, 1.2f))))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    float cx = x + Ui.SF(view, 7f);
                    float cy = y + HeaderHeight / 2f;
                    float s = Ui.SF(view, 3.6f);
                    if (Expanded)
                    {
                        g.DrawLines(pen, new[]
                        {
                            new PointF(cx - s, cy - s * 0.45f),
                            new PointF(cx, cy + s * 0.55f),
                            new PointF(cx + s, cy - s * 0.45f)
                        });
                    }
                    else
                    {
                        g.DrawLines(pen, new[]
                        {
                            new PointF(cx - s * 0.45f, cy - s),
                            new PointF(cx + s * 0.55f, cy),
                            new PointF(cx - s * 0.45f, cy + s)
                        });
                    }
                }
                string label = Expanded ? "Размышления (свернуть)" : "Размышления (развернуть)";
                var tr = new Rectangle((int)Math.Round(x + Ui.SF(view, 18f)), (int)Math.Round(y),
                    (int)Math.Round(Math.Max(10f, width - Ui.SF(view, 18f))), (int)Math.Round(HeaderHeight));
                TextRenderer.DrawText(g, label, view._fontSmall, tr, ChatColors.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

                if (!Expanded || Flow == null) return;
                var box = new RectangleF(x, y + HeaderHeight, width, Height - HeaderHeight);
                using (var path = Ui.RoundRect(box, Ui.SF(view, 4f)))
                using (var brush = new SolidBrush(ChatColors.NoticeBack))
                {
                    g.FillPath(brush, path);
                    using (var borderPen = new Pen(ChatColors.NoticeBorder, 1f))
                        g.DrawPath(borderPen, path);
                }
                var state = g.Save();
                g.SetClip(box, CombineMode.Intersect);
                view.DrawFlowSelection(g, this, x, y);
                view.DrawFlow(g, Flow, x + PadX, y + HeaderHeight + PadY, ChatColors.Muted,
                    ChatColors.InlineCodeBack, ChatColors.InlineCodeText);
                if (Truncated)
                {
                    var more = new Rectangle((int)Math.Round(x + PadX), (int)Math.Round(y + HeaderHeight),
                        (int)Math.Round(Math.Max(10f, width - PadX * 2f)), (int)Math.Round(Flow.Height));
                    TextRenderer.DrawText(g, "…", view._fontCodeSmall, more, ChatColors.Muted,
                        TextFormatFlags.Right | TextFormatFlags.Bottom | TextFormatFlags.SingleLine |
                        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.NoClipping);
                }
                g.Restore(state);
            }
        }

        private class ToolCallBlock : ChatBlock
        {
            public TextFlow Flow;
            public float PadX;
            public float PadY;

            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                var rect = new RectangleF(x, y, width, Height);
                using (var path = Ui.RoundRect(rect, Ui.SF(view, 5f)))
                using (var brush = new SolidBrush(ChatColors.NoticeBack))
                {
                    g.FillPath(brush, path);
                    using (var pen = new Pen(ChatColors.NoticeBorder, 1f))
                        g.DrawPath(pen, path);
                }
                view.DrawFlowSelection(g, this, x, y);
                view.DrawFlow(g, Flow, x + PadX, y + PadY, ChatColors.Muted,
                    ChatColors.InlineCodeBack, ChatColors.InlineCodeText);
            }
        }

        private class ToolResultBlock : ChatBlock
        {
            public string Header = "";
            public TextFlow Flow;
            public bool IsError;
            public float PadX;
            public float PadY;
            public float HeaderHeight;
            public float BodyGap;

            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                var rect = new RectangleF(x, y, width, Height);
                Color back = IsError ? ChatColors.ErrorBack : ChatColors.NoticeBack;
                Color border = IsError ? ChatColors.ErrorBorder : ChatColors.NoticeBorder;
                using (var path = Ui.RoundRect(rect, Ui.SF(view, 5f)))
                using (var brush = new SolidBrush(back))
                {
                    g.FillPath(brush, path);
                    using (var pen = new Pen(border, 1f))
                        g.DrawPath(pen, path);
                }

                float iconSize = Ui.SF(view, 13f);
                float iconX = x + PadX;
                float headerTop = y + PadY;
                float iconY = headerTop + (HeaderHeight - iconSize) / 2f;
                using (var b = new SolidBrush(IsError ? ChatColors.Error : ExplorerPalette.Link))
                    g.FillEllipse(b, iconX, iconY, iconSize, iconSize);
                using (var p = new Pen(Color.White, Math.Max(1.4f, Ui.SF(view, 1.4f))))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    float cx = iconX + iconSize / 2f;
                    float cy = iconY + iconSize / 2f;
                    float r = iconSize * 0.24f;
                    if (IsError)
                    {
                        g.DrawLine(p, cx - r, cy - r, cx + r, cy + r);
                        g.DrawLine(p, cx + r, cy - r, cx - r, cy + r);
                    }
                    else
                    {
                        g.DrawLines(p, new[]
                        {
                            new PointF(cx - r, cy + r * 0.05f),
                            new PointF(cx - r * 0.2f, cy + r * 0.8f),
                            new PointF(cx + r, cy - r * 0.75f)
                        });
                    }
                }
                float textX = iconX + iconSize + Ui.SF(view, 6f);
                var tr = new Rectangle((int)Math.Round(textX), (int)Math.Round(headerTop),
                    (int)Math.Round(Math.Max(10f, x + width - PadX - textX)), (int)Math.Round(HeaderHeight));
                TextRenderer.DrawText(g, Header, view._fontSmallBold, tr,
                    IsError ? ChatColors.Error : ChatColors.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

                if (Flow != null)
                {
                    view.DrawFlowSelection(g, this, x, y);
                    view.DrawFlow(g, Flow, x + PadX, headerTop + HeaderHeight + BodyGap, ChatColors.Muted,
                        ChatColors.InlineCodeBack, ChatColors.InlineCodeText);
                }
            }
        }

        private class CodeBlock : ChatBlock
        {
            public string Code = "";
            public string Language = "";
            public List<CodeLine> Lines = new List<CodeLine>();
            public int LineHeight;
            public int MaxVisibleLines = 36;
            public int ScrollLine;
            public float PadX;
            public float HeaderHeight;
            public float ButtonWidth;
            public float ButtonHeight;
            public float ButtonMarginRight;
            public float ButtonMarginTop;
            public float ButtonPadLeft;
            public float ButtonIconSize;
            public float ButtonIconGap;
            public float BottomPad;
            public int Index;
            public bool Hover;
            public bool Copied;

            public bool HasOverflow { get { return Lines.Count > MaxVisibleLines; } }
            public int VisibleLineCount { get { return Math.Min(Lines.Count, MaxVisibleLines); } }

            public override void Draw(Graphics g, float x, float y, float width, ChatView view)
            {
                var rect = new RectangleF(x, y, width, Height);
                using (var path = Ui.RoundRect(rect, Ui.SF(view, 4f)))
                using (var brush = new SolidBrush(ChatColors.CodeBack))
                {
                    g.FillPath(brush, path);
                    using (var pen = new Pen(ChatColors.CodeBorder, 1f))
                        g.DrawPath(pen, path);
                }

                float btnX = x + width - ButtonMarginRight - ButtonWidth;
                float btnY = y + ButtonMarginTop;
                if (!string.IsNullOrEmpty(Language))
                {
                    var langRect = new Rectangle((int)Math.Round(x + PadX), (int)Math.Round(y),
                        (int)Math.Round(Math.Max(10f, btnX - x - PadX - Ui.SF(view, 8f))), (int)Math.Round(HeaderHeight));
                    TextRenderer.DrawText(g, Language, view._fontCodeSmall, langRect, ChatColors.CodeMuted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }

                var br = new RectangleF(btnX, btnY, ButtonWidth, ButtonHeight);
                using (var path = Ui.RoundRect(br, Ui.SF(view, 3f)))
                using (var brush = new SolidBrush(Hover ? ChatColors.CodeButtonHover : ChatColors.CodeButtonBack))
                {
                    g.FillPath(brush, path);
                    using (var pen = new Pen(ChatColors.CodeButtonBorder, 1f))
                        g.DrawPath(pen, path);
                }

                string btnText = Copied ? "Скопировано" : "Копировать";
                float textWidth = view.MeasureString(btnText, view._fontSmall);
                float groupW = ButtonIconSize + ButtonIconGap + textWidth;
                float groupX = btnX + (ButtonWidth - groupW) / 2f;
                view.DrawCopyGlyph(g, groupX, btnY + (ButtonHeight - ButtonIconSize) / 2f, ButtonIconSize);
                var btnTextRect = new Rectangle((int)Math.Round(groupX + ButtonIconSize + ButtonIconGap),
                    (int)Math.Round(btnY), (int)Math.Ceiling(textWidth) + 2, (int)Math.Round(ButtonHeight));
                view.DrawGdiTextCentered(g, btnText, view._fontSmall, btnTextRect, ChatColors.CodeText);

                float codeY = y + HeaderHeight;
                float codeH = VisibleLineCount * LineHeight;
                var codeClip = new RectangleF(x + 1f, codeY - 1f, Math.Max(0f, width - 2f), codeH + 2f);
                var state = g.Save();
                g.SetClip(codeClip, CombineMode.Intersect);
                view.DrawCodeSelection(g, this, x, y);

                for (int i = 0; i < VisibleLineCount; i++)
                {
                    int idx = ScrollLine + i;
                    if (idx < 0 || idx >= Lines.Count) continue;
                    float ly = codeY + i * LineHeight;
                    var line = Lines[idx];
                    foreach (var run in line.Runs)
                    {
                        if (string.IsNullOrEmpty(run.Text)) continue;
                        view.DrawGdiText(g, run.Text, view._fontCode, x + PadX + run.X, ly,
                            ChatColors.GetCodeColor(run.Style));
                    }
                }
                g.Restore(state);

                if (HasOverflow)
                {
                    RectangleF track, thumb;
                    view.GetCodeScrollRects(this, x, y, width, out track, out thumb);
                    if (track.Height > 2f)
                    {
                        using (var path = Ui.RoundRect(track, Ui.SF(view, 2.5f)))
                        using (var brush = new SolidBrush(ChatColors.CodeScrollTrack))
                            g.FillPath(brush, path);
                        if (!thumb.IsEmpty && thumb.Height > 2f)
                        {
                            using (var path = Ui.RoundRect(thumb, Ui.SF(view, 2.5f)))
                            using (var brush = new SolidBrush(ChatColors.CodeScrollThumb))
                                g.FillPath(brush, path);
                        }
                    }
                }
            }
        }

        private readonly List<ChatEntry> _entries = new List<ChatEntry>();
        private readonly List<ChatBlock> _blocks = new List<ChatBlock>();
        private readonly List<CodeBlock> _codeBlocks = new List<CodeBlock>();
        private readonly Font _fontBody = new Font("Segoe UI", 10F);
        private readonly Font _fontBold = new Font("Segoe UI", 10F, FontStyle.Bold);
        private readonly Font _fontItalic = new Font("Segoe UI", 9.5F, FontStyle.Italic);
        private readonly Font _fontSmall = new Font("Segoe UI", 8.25F);
        private readonly Font _fontSmallBold = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        private readonly Font _fontHeading = new Font("Segoe UI", 12F, FontStyle.Bold);
        private readonly Font _fontSubHeading = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        private readonly Font _fontCode = new Font("Consolas", 9.75F);
        private readonly Font _fontCodeSmall = new Font("Consolas", 9F);
        private readonly Dictionary<Font, float> _spaceWidths = new Dictionary<Font, float>();
        private readonly Dictionary<Font, float> _measurePads = new Dictionary<Font, float>();
        private readonly Timer _copyTimer;
        private readonly Timer _streamAnimTimer;
        private readonly StringBuilder _pendingAnswer = new StringBuilder();
        private readonly StringBuilder _pendingReasoning = new StringBuilder();
        private readonly Bitmap _measureBitmap;
        private readonly Graphics _measureGraphics;
        private static readonly HashSet<string> CodeKeywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "as","async","await","base","bool","break","byte","case","catch","char","checked","class","const","continue",
            "decimal","def","default","del","delegate","do","double","elif","else","enum","event","except","explicit","export",
            "extern","false","finally","fixed","float","for","foreach","from","func","function","get","global","goto","if",
            "implicit","import","in","instanceof","int","interface","internal","is","lambda","let","lock","long","namespace",
            "new","new","nil","None","nonlocal","not","null","nullptr","object","operator","or","out","override","package",
            "params","pass","private","protected","public","raise","readonly","ref","return","sbyte","sealed","set","short",
            "sizeof","stackalloc","static","string","struct","switch","this","throw","true","True","False","try","typeof",
            "uint","ulong","unchecked","undefined","unsafe","ushort","using","var","virtual","void","volatile","while","with",
            "yield","assert","then","end","true","false","const","let","elseif","select","case","when"
        };

        private ChatEntry _streamingEntry;
        private int _copiedIndex = -1;
        private int _hoverCopyIndex = -1;
        private float _scrollY;
        private float _contentHeight;
        private int _lastClientHeight = -1;
        private bool _draggingThumb;
        private float _thumbDragOffset;
        private RectangleF _thumbRect;
        private RectangleF _trackRect;
        private bool _hoverThumb;
        private bool _filterInstalled;
        private bool _showReasoning = true;
        private bool _smoothStreaming;
        private ReasoningBlock _hoverReasoningBlock;
        private CodeBlock _draggingCodeScroll;
        private float _codeScrollDragOffset;
        private string _selectionPlain = "";
        private int _selAnchor = -1;
        private int _selFocus = -1;
        private bool _selecting;

        public bool ShowReasoning
        {
            get { return _showReasoning; }
            set
            {
                if (_showReasoning == value) return;
                _showReasoning = value;
                bool follow = IsAtBottom();
                RebuildLayout(follow);
            }
        }

        public bool SmoothStreaming
        {
            get { return _smoothStreaming; }
            set
            {
                if (_smoothStreaming == value) return;
                _smoothStreaming = value;
                if (!_smoothStreaming) FlushPendingStream();
            }
        }

        public string TranscriptText
        {
            get
            {
                var sb = new StringBuilder();
                foreach (var e in _entries)
                {
                    if (e.Role == "welcome") sb.AppendLine("Aerocode");
                    if (!string.IsNullOrEmpty(e.Content)) sb.AppendLine(e.Content);
                    if (!string.IsNullOrEmpty(e.Reasoning)) sb.AppendLine(e.Reasoning);
                    if (e.ToolCalls != null)
                    {
                        foreach (var call in e.ToolCalls)
                            sb.AppendLine((call.Name ?? "") + " " + (call.Arguments ?? ""));
                    }
                }
                return sb.ToString();
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point point);

        public ChatView()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable |
                     ControlStyles.Opaque, true);
            _measureBitmap = new Bitmap(1, 1);
            _measureGraphics = Graphics.FromImage(_measureBitmap);
            DoubleBuffered = true;
            TabStop = false;
            BackColor = ExplorerPalette.ChatBack;
            Font = _fontBody;
            _copyTimer = new Timer { Interval = 1400 };
            _copyTimer.Tick += (s, e) =>
            {
                _copyTimer.Stop();
                _copiedIndex = -1;
                Invalidate();
            };
            _streamAnimTimer = new Timer { Interval = 15 };
            _streamAnimTimer.Tick += (s, e) => OnStreamAnimTick();
            _entries.Add(new ChatEntry { Role = "welcome", Content = WelcomeText });
            RebuildLayout(false);
        }

        private void ResetStreamAnimation()
        {
            if (_streamAnimTimer != null) _streamAnimTimer.Stop();
            _pendingAnswer.Length = 0;
            _pendingReasoning.Length = 0;
        }

        private void FlushPendingStream()
        {
            if (_streamAnimTimer != null) _streamAnimTimer.Stop();
            if (_streamingEntry == null)
            {
                _pendingAnswer.Length = 0;
                _pendingReasoning.Length = 0;
                return;
            }
            if (_pendingReasoning.Length > 0)
            {
                string pending = _pendingReasoning.ToString();
                _pendingReasoning.Length = 0;
                AppendVisibleStream(pending, true);
            }
            if (_pendingAnswer.Length > 0)
            {
                string pending = _pendingAnswer.ToString();
                _pendingAnswer.Length = 0;
                AppendVisibleStream(pending, false);
            }
        }

        private void OnStreamAnimTick()
        {
            if (_streamingEntry == null)
            {
                ResetStreamAnimation();
                return;
            }
            int reasoningLen = _pendingReasoning.Length;
            int answerLen = _pendingAnswer.Length;
            int backlog = reasoningLen + answerLen;
            if (backlog <= 0)
            {
                _streamAnimTimer.Stop();
                return;
            }
            bool takeReasoning = reasoningLen > 0;
            int available = takeReasoning ? reasoningLen : answerLen;
            // Reveal a small adaptive batch every frame so output flows smoothly
            // like typing, while still catching up when the model sends big bursts.
            int batch = Math.Max(1, Math.Min(18, (int)Math.Ceiling(backlog / 9.0)));
            int take = Math.Min(batch, available);
            var source = takeReasoning ? _pendingReasoning : _pendingAnswer;
            string chunk = source.ToString(0, take);
            source.Remove(0, take);
            AppendVisibleStream(chunk, takeReasoning);
            if (_pendingAnswer.Length == 0 && _pendingReasoning.Length == 0)
                _streamAnimTimer.Stop();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!_filterInstalled)
            {
                Application.AddMessageFilter(this);
                _filterInstalled = true;
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_filterInstalled)
            {
                Application.RemoveMessageFilter(this);
                _filterInstalled = false;
            }
            base.OnHandleDestroyed(e);
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL || !Visible || !IsHandleCreated || IsDisposed) return false;
            try
            {
                long lp = m.LParam.ToInt64();
                int sx = unchecked((short)(lp & 0xFFFF));
                int sy = unchecked((short)((lp >> 16) & 0xFFFF));
                // Never steal wheel events from a dialog (for example the file editor)
                // shown above the chat: only handle them when ChatView is really on top.
                if (WindowFromPoint(new Point(sx, sy)) != Handle) return false;
                if (RectangleToScreen(ClientRectangle).Contains(new Point(sx, sy)))
                {
                    int delta = unchecked((short)((m.WParam.ToInt64() >> 16) & 0xFFFF));
                    HandleMouseWheel(delta, PointToClient(new Point(sx, sy)));
                    return true;
                }
            }
            catch { }
            return false;
        }

        public void ApplyTheme()
        {
            BackColor = ExplorerPalette.ChatBack;
            Invalidate();
        }

        public void SetMessages(IList<LlmMessage> messages)
        {
            bool follow = IsAtBottom();
            ResetStreamAnimation();
            _entries.Clear();
            _streamingEntry = null;
            _copiedIndex = -1;
            _hoverCopyIndex = -1;
            if (messages != null)
            {
                foreach (var m in messages)
                {
                    if (m == null) continue;
                    if (m.IsCompactionSummary)
                    {
                        _entries.Add(new ChatEntry
                        {
                            Role = "assistant",
                            Content = m.Content ?? ""
                        });
                    }
                    else if (m.Role == "user")
                    {
                        _entries.Add(new ChatEntry
                        {
                            Role = "user",
                            Content = m.Content ?? "",
                            Attachments = m.Attachments
                        });
                    }
                    else if (m.Role == "assistant")
                    {
                        _entries.Add(new ChatEntry
                        {
                            Role = "assistant",
                            Content = m.Content ?? "",
                            Reasoning = m.Reasoning ?? "",
                            ToolCalls = m.ToolCalls,
                            AgentMode = m.AgentMode ?? "",
                            ModelName = m.ModelName ?? "",
                            DurationMs = m.DurationMs,
                            TokensPerSecond = m.TokensPerSecond
                        });
                    }
                    else if (m.Role == "tool")
                    {
                        _entries.Add(new ChatEntry
                        {
                            Role = "tool",
                            Content = m.Content ?? "",
                            ToolName = m.ToolName ?? "",
                            IsError = IsToolError(m.Content)
                        });
                    }
                }
            }
            if (_entries.Count == 0)
                _entries.Add(new ChatEntry { Role = "welcome", Content = WelcomeText });
            RebuildLayout(follow);
            if (follow) ScrollToEnd();
        }

        public void StartUserTurn(string text)
        {
            StartUserTurn(text, null);
        }

        public void StartUserTurn(string text, IList<LlmAttachment> attachments)
        {
            ResetStreamAnimation();
            if (_entries.Count == 1 && _entries[0].Role == "welcome")
                _entries.Clear();
            var list = new List<LlmAttachment>();
            if (attachments != null)
            {
                foreach (var item in attachments)
                    if (item != null) list.Add(item);
            }
            if (!string.IsNullOrEmpty(text) || list.Count > 0)
                _entries.Add(new ChatEntry { Role = "user", Content = text ?? "", Attachments = list.Count > 0 ? list : null });
            _streamingEntry = new ChatEntry { Role = "assistant", IsStreaming = true };
            _entries.Add(_streamingEntry);
            _copiedIndex = -1;
            RebuildLayout(true);
            ScrollToEnd();
        }

        public void AppendStreamDelta(string text, bool reasoning)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_streamingEntry == null)
            {
                _streamingEntry = new ChatEntry { Role = "assistant", IsStreaming = true };
                _entries.Add(_streamingEntry);
            }
            if (reasoning && !_showReasoning)
            {
                _streamingEntry.Reasoning += text;
                return;
            }
            if (_smoothStreaming)
            {
                if (reasoning) _pendingReasoning.Append(text);
                else _pendingAnswer.Append(text);
                if (_streamAnimTimer != null && !_streamAnimTimer.Enabled) _streamAnimTimer.Start();
                return;
            }
            AppendVisibleStream(text, reasoning);
        }

        private void AppendVisibleStream(string text, bool reasoning)
        {
            if (_streamingEntry == null)
            {
                _streamingEntry = new ChatEntry { Role = "assistant", IsStreaming = true };
                _entries.Add(_streamingEntry);
            }
            bool follow = IsAtBottom();
            if (reasoning) _streamingEntry.Reasoning += text;
            else _streamingEntry.Content += text;
            RebuildLayout(false);
            if (follow) ScrollToEnd();
            else { ClampScroll(); Invalidate(); }
        }

        public void AddNotice(string text, bool isError)
        {
            if (text == null) return;
            _entries.Add(new ChatEntry { Role = "notice", Content = text, IsError = isError });
            RebuildLayout(true);
            ScrollToEnd();
        }

        public void FinishStreaming()
        {
            ResetStreamAnimation();
            _streamingEntry = null;
        }

        public void ScrollToEnd()
        {
            _scrollY = MaxScroll;
            UpdateThumb();
            Invalidate();
        }

        public void ScrollToTop()
        {
            _scrollY = 0;
            UpdateThumb();
            Invalidate();
        }

        public void HandleMouseWheel(int delta)
        {
            HandleMouseWheel(delta, new Point(-1, -1));
        }

        private void HandleMouseWheel(int delta, Point clientPoint)
        {
            if (clientPoint.X >= 0 && clientPoint.Y >= 0)
            {
                CodeBlock cb = FindCodeBlockAt(clientPoint);
                if (cb != null && cb.HasOverflow && ScrollCodeBlock(cb, delta)) return;
            }
            int steps = delta / 120;
            if (steps == 0) steps = delta > 0 ? 1 : -1;
            _scrollY -= steps * Ui.SF(this, 64f);
            ClampScroll();
            UpdateThumb();
            Invalidate();
        }

        private static bool IsToolError(string content)
        {
            if (string.IsNullOrEmpty(content)) return false;
            return content.StartsWith("Ошибка", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Неизвестный инструмент", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Действие отклонено", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Фрагмент old_string не найден", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Фрагмент встречается", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Некорректное регулярное выражение", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Файл слишком большой", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Файл выглядит как двоичный", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Это папка, а не файл", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Путь выходит за пределы", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("HTTP ", StringComparison.OrdinalIgnoreCase) ||
                   content.StartsWith("Не удалось", StringComparison.OrdinalIgnoreCase);
        }

        private float MaxScroll
        {
            get { return Math.Max(0f, _contentHeight - ClientSize.Height); }
        }

        private bool HasScrollbar
        {
            get { return _contentHeight > ClientSize.Height + 0.5f; }
        }

        private bool IsAtBottom()
        {
            return _scrollY >= MaxScroll - Ui.SF(this, 6f);
        }

        private void ClampScroll()
        {
            float max = MaxScroll;
            if (_scrollY < 0f) _scrollY = 0f;
            if (_scrollY > max) _scrollY = max;
        }

        private void UpdateThumb()
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!HasScrollbar || w <= 0 || h <= 0)
            {
                _trackRect = RectangleF.Empty;
                _thumbRect = RectangleF.Empty;
                return;
            }
            float sbW = Ui.SF(this, 12f);
            float rightPad = Ui.SF(this, 6f);
            float trackX = w - rightPad - sbW;
            _trackRect = new RectangleF(trackX, 0, sbW, h);
            float thumbH = Math.Max(Ui.SF(this, 30f), h * (h / Math.Max(1f, _contentHeight)));
            float t = MaxScroll <= 0f ? 0f : _scrollY / MaxScroll;
            float ty = t * (h - thumbH);
            _thumbRect = new RectangleF(trackX + Ui.SF(this, 2f), ty + Ui.SF(this, 2f),
                sbW - Ui.SF(this, 4f), Math.Max(6f, thumbH - Ui.SF(this, 4f)));
        }

        private void RebuildLayout(bool scrollToBottom)
        {
            _blocks.Clear();
            _codeBlocks.Clear();
            float left, width;
            ChatMetrics.GetColumn(this, ClientSize.Width, out left, out width);
            float bottomPad = Ui.SF(this, 20f);
            float y = Ui.SF(this, 18f);
            if (width > 20f)
            {
                bool firstBlock = true;
                foreach (var entry in _entries)
                {
                    var entryBlocks = BuildBlocks(entry, width, firstBlock);
                    foreach (var block in entryBlocks)
                    {
                        y += block.MarginTop;
                        block.Top = y;
                        y += block.Height + block.MarginBottom;
                        _blocks.Add(block);
                        firstBlock = false;
                    }
                }
            }
            _contentHeight = y + bottomPad;
            _lastClientHeight = ClientSize.Height;
            ClearSelection();
            _hoverReasoningBlock = null;
            _draggingCodeScroll = null;
            BuildSelectionIndex();
            if (scrollToBottom) _scrollY = MaxScroll;
            else ClampScroll();
            UpdateThumb();
            Invalidate();
        }

        private void ClearSelection()
        {
            _selAnchor = -1;
            _selFocus = -1;
            _selecting = false;
        }

        private void BuildSelectionIndex()
        {
            var sb = new StringBuilder();
            foreach (var block in _blocks)
            {
                if (block.SelectableFlow != null)
                {
                    var flow = block.SelectableFlow;
                    for (int i = 0; i < flow.Lines.Count; i++)
                    {
                        var line = flow.Lines[i];
                        string text = FlowLineText(line);
                        line.PlainText = text;
                        line.SelectionStart = sb.Length;
                        sb.Append(text).Append('\n');
                    }
                }
                else
                {
                    var cb = block as CodeBlock;
                    if (cb != null)
                    {
                        for (int i = 0; i < cb.Lines.Count; i++)
                        {
                            var line = cb.Lines[i];
                            if (line.Text == null) line.Text = "";
                            line.SelectionStart = sb.Length;
                            sb.Append(line.Text).Append('\n');
                        }
                    }
                }
            }
            _selectionPlain = sb.ToString();
        }

        private static string FlowLineText(FlowLine line)
        {
            var sb = new StringBuilder();
            foreach (var run in line.Runs)
                sb.Append(run.Text);
            return sb.ToString();
        }

        private List<ChatBlock> BuildBlocks(ChatEntry entry, float width, bool firstBlock)
        {
            var result = new List<ChatBlock>();

            if (entry.Role == "user")
            {
                float padX = Ui.SF(this, 14f);
                float padY = Ui.SF(this, 10f);
                float maxBubble = Math.Min(width * 0.80f, Ui.SF(this, 640f));
                string userText = entry.Content ?? "";
                if (entry.Attachments != null && entry.Attachments.Count > 0)
                {
                    var names = new List<string>();
                    foreach (var att in entry.Attachments)
                    {
                        if (att == null || string.IsNullOrWhiteSpace(att.Name)) continue;
                        string safe = att.Name.Replace("`", "'").Replace("\r", " ").Replace("\n", " ");
                        names.Add("`" + safe + "`");
                    }
                    if (names.Count > 0)
                    {
                        if (userText.Length > 0) userText = userText.TrimEnd() + "\n";
                        userText += "Файлы: " + string.Join(" ", names.ToArray());
                    }
                }
                var flow = BuildFlow(userText, Math.Max(30f, maxBubble - padX * 2f),
                    _fontBody, _fontBold, _fontCode, true);
                float bubbleW = Math.Min(maxBubble, Math.Max(Ui.SF(this, 56f), flow.MaxLineWidth + padX * 2f));
                result.Add(new UserBubbleBlock
                {
                    Flow = flow,
                    BubbleWidth = bubbleW,
                    PadX = padX,
                    PadY = padY,
                    Height = flow.Height + padY * 2f,
                    MarginTop = firstBlock ? 0f : Ui.SF(this, 14f),
                    MarginBottom = Ui.SF(this, 8f),
                    SelectableFlow = flow,
                    SelectableX = width - bubbleW + padX,
                    SelectableY = padY
                });
                return result;
            }

            if (entry.Role == "assistant")
            {
                bool hasVisibleReasoning = _showReasoning && !string.IsNullOrWhiteSpace(entry.Reasoning);
                bool hasToolCalls = entry.ToolCalls != null && entry.ToolCalls.Count > 0;
                bool hasAny = entry.IsStreaming || !string.IsNullOrEmpty(entry.Content) ||
                              hasVisibleReasoning || hasToolCalls;
                if (!hasAny) return result;

                if (hasVisibleReasoning)
                    AddReasoningBlock(entry, width, result);

                if (!string.IsNullOrEmpty(entry.Content))
                    AddMarkdownBlocks(entry.Content, width, result);

                if (hasToolCalls)
                {
                    var sb = new StringBuilder();
                    foreach (var call in entry.ToolCalls)
                    {
                        if (call == null) continue;
                        string summary = ToolRegistry.SummarizeCall(call.Name ?? "", call.Arguments ?? "{}");
                        if (sb.Length > 0) sb.Append('\n');
                        sb.Append("•  ").Append(call.Name ?? "инструмент");
                        if (!string.IsNullOrWhiteSpace(summary)) sb.Append("    ").Append(ClipLine(summary, 180));
                    }
                    if (sb.Length > 0)
                    {
                        float padX = Ui.SF(this, 10f);
                        float padY = Ui.SF(this, 7f);
                        var tflow = BuildFlow(sb.ToString(), Math.Max(40f, width - padX * 2f),
                            _fontSmall, _fontSmallBold, _fontCodeSmall, false);
                        result.Add(new ToolCallBlock
                        {
                            Flow = tflow,
                            PadX = padX,
                            PadY = padY,
                            Height = tflow.Height + padY * 2f,
                            MarginTop = Ui.SF(this, 4f),
                            MarginBottom = Ui.SF(this, 4f),
                            SelectableFlow = tflow,
                            SelectableX = padX,
                            SelectableY = padY
                        });
                    }
                }
                AddAssistantInfoBlock(entry, result);
                return result;
            }

            if (entry.Role == "tool")
            {
                float padX = Ui.SF(this, 10f);
                float padY = Ui.SF(this, 7f);
                float headerH = Ui.SF(this, 18f);
                float bodyGap = Ui.SF(this, 2f);
                string header = string.IsNullOrEmpty(entry.ToolName) ? "инструмент" : entry.ToolName;
                var previewLines = BuildToolPreview(entry.Content ?? "");
                TextFlow bodyFlow = null;
                if (previewLines.Count > 0)
                {
                    string joined = string.Join("\n", previewLines.ToArray());
                    bodyFlow = BuildFlow(joined, Math.Max(40f, width - padX * 2f),
                        _fontCodeSmall, _fontCodeSmall, _fontCodeSmall, false);
                }
                float bodyH = bodyFlow == null ? 0f : bodyFlow.Height;
                float totalH = padY * 2f + headerH + (bodyFlow == null ? 0f : bodyGap + bodyH);
                result.Add(new ToolResultBlock
                {
                    Header = header,
                    Flow = bodyFlow,
                    IsError = entry.IsError,
                    PadX = padX,
                    PadY = padY,
                    HeaderHeight = headerH,
                    BodyGap = bodyGap,
                    Height = totalH,
                    MarginTop = Ui.SF(this, 3f),
                    MarginBottom = Ui.SF(this, 4f),
                    SelectableFlow = bodyFlow,
                    SelectableX = padX,
                    SelectableY = padY + headerH + bodyGap
                });
                return result;
            }

            if (entry.Role == "notice")
            {
                float padX = Ui.SF(this, 10f);
                float padY = Ui.SF(this, 7f);
                var flow = BuildFlow(entry.Content ?? "", Math.Max(40f, width - padX * 2f),
                    _fontBody, _fontBold, _fontCode, true);
                result.Add(new NoticeBlock
                {
                    Flow = flow,
                    IsError = entry.IsError,
                    PadX = padX,
                    PadY = padY,
                    Height = flow.Height + padY * 2f,
                    MarginTop = Ui.SF(this, 6f),
                    MarginBottom = Ui.SF(this, 4f),
                    SelectableFlow = flow,
                    SelectableX = padX,
                    SelectableY = padY
                });
                return result;
            }

            if (entry.Role == "welcome")
            {
                var heading = BuildFlow("Aerocode", width, _fontHeading, _fontHeading, _fontCode, false);
                result.Add(new FlowBlock
                {
                    Flow = heading,
                    ColorMode = 2,
                    Height = heading.Height,
                    MarginTop = Ui.SF(this, 8f),
                    MarginBottom = Ui.SF(this, 8f),
                    SelectableFlow = heading,
                    SelectableX = 0f,
                    SelectableY = 0f
                });
                AddMarkdownBlocks(entry.Content ?? "", width, result);
                return result;
            }
            return result;
        }

        private void AddAssistantInfoBlock(ChatEntry entry, List<ChatBlock> result)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(entry.AgentMode)) parts.Add(entry.AgentMode.Trim());
            if (!string.IsNullOrWhiteSpace(entry.ModelName)) parts.Add(entry.ModelName.Trim());
            if (entry.DurationMs > 0) parts.Add(FormatDuration(entry.DurationMs));
            if (entry.TokensPerSecond > 0)
                parts.Add(entry.TokensPerSecond.ToString("0.0", CultureInfo.InvariantCulture) + " tok/s");
            if (parts.Count == 0) return;
            result.Add(new AssistantInfoBlock
            {
                Info = string.Join(" · ", parts.ToArray()),
                Height = Math.Max(Ui.SF(this, 16f), LineHeight(_fontSmall)),
                MarginTop = Ui.SF(this, 4f),
                MarginBottom = Ui.SF(this, 10f)
            });
        }

        private static string FormatDuration(long milliseconds)
        {
            long seconds = Math.Max(1L, (long)Math.Round(milliseconds / 1000.0));
            long h = seconds / 3600;
            long m = (seconds % 3600) / 60;
            long s = seconds % 60;
            if (h > 0) return h + "h " + m + "m " + s + "s";
            if (m > 0) return m + "m " + s + "s";
            return s + "s";
        }

        private void AddReasoningBlock(ChatEntry entry, float width, List<ChatBlock> result)
        {
            float padX = Ui.SF(this, 10f);
            float padY = Ui.SF(this, 8f);
            float headerH = Ui.SF(this, 24f);
            string r = entry.Reasoning.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
            if (r.Length == 0) return;
            bool truncated = false;
            if (r.Length > 8000)
            {
                r = r.Substring(0, 8000);
                truncated = true;
            }
            TextFlow flow = null;
            if (entry.ReasoningExpanded)
            {
                flow = BuildFlow(r, Math.Max(40f, width - padX * 2f),
                    _fontCodeSmall, _fontCodeSmall, _fontCodeSmall, false);
                float maxContent = Ui.SF(this, 200f);
                int maxLines = Math.Max(1, (int)Math.Floor(maxContent / Math.Max(1, flow.LineHeight)));
                if (flow.Lines.Count > maxLines)
                {
                    flow.Lines.RemoveRange(maxLines, flow.Lines.Count - maxLines);
                    flow.MaxLineWidth = 0f;
                    foreach (var line in flow.Lines)
                        flow.MaxLineWidth = Math.Max(flow.MaxLineWidth, line.Width);
                    truncated = true;
                }
            }
            float contentH = flow == null ? 0f : flow.Height + padY * 2f;
            result.Add(new ReasoningBlock
            {
                Entry = entry,
                Flow = flow,
                Expanded = entry.ReasoningExpanded,
                Truncated = truncated,
                PadX = padX,
                PadY = padY,
                HeaderHeight = headerH,
                Height = headerH + contentH,
                MarginTop = Ui.SF(this, 2f),
                MarginBottom = Ui.SF(this, 4f),
                SelectableFlow = flow,
                SelectableX = padX,
                SelectableY = headerH + padY
            });
        }

        private List<string> BuildToolPreview(string content)
        {
            var lines = new List<string>();
            string normalized = (content ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Trim();
            if (normalized.Length == 0) return lines;
            int maxLines = 5;
            int maxLen = 220;
            var all = new List<string>();
            foreach (var raw in normalized.Split('\n'))
            {
                string ln = raw.TrimEnd();
                if (ln.Length == 0) continue;
                if (ln.Length > maxLen) ln = ln.Substring(0, maxLen) + "…";
                all.Add(ln);
            }
            if (all.Count <= maxLines)
            {
                lines.AddRange(all);
            }
            else
            {
                for (int i = 0; i < maxLines; i++) lines.Add(all[i]);
                lines.Add("… ещё " + (all.Count - maxLines) + " строк");
            }
            return lines;
        }

        private void AddMarkdownBlocks(string text, float width, List<ChatBlock> result)
        {
            if (string.IsNullOrEmpty(text)) return;
            string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] lines = normalized.Split('\n');
            bool inCode = false;
            string codeLang = "";
            var code = new StringBuilder();
            int i = 0;
            while (i < lines.Length)
            {
                string line = lines[i];
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith("```", StringComparison.Ordinal))
                {
                    if (!inCode)
                    {
                        inCode = true;
                        code.Length = 0;
                        codeLang = trimmed.Substring(3).Trim();
                        int sp = codeLang.IndexOf(' ');
                        if (sp > 0) codeLang = codeLang.Substring(0, sp);
                    }
                    else
                    {
                        AddCodeBlock(code.ToString(), codeLang, width, result);
                        inCode = false;
                        codeLang = "";
                    }
                    i++;
                    continue;
                }
                if (inCode)
                {
                    code.Append(line).Append('\n');
                    i++;
                    continue;
                }
                if (line.Length == 0)
                {
                    i++;
                    continue;
                }
                if (trimmed.StartsWith("### ", StringComparison.Ordinal))
                {
                    AddHeading(trimmed.Substring(4), width, _fontSubHeading, result);
                }
                else if (trimmed.StartsWith("## ", StringComparison.Ordinal))
                {
                    AddHeading(trimmed.Substring(3), width, _fontSubHeading, result);
                }
                else if (trimmed.StartsWith("# ", StringComparison.Ordinal))
                {
                    AddHeading(trimmed.Substring(2), width, _fontHeading, result);
                }
                else
                {
                    var flow = BuildFlow(line, width, _fontBody, _fontBold, _fontCode, true);
                    result.Add(new FlowBlock
                    {
                        Flow = flow,
                        ColorMode = 0,
                        Height = flow.Height,
                        MarginTop = Ui.SF(this, 4f),
                        MarginBottom = Ui.SF(this, 4f),
                        SelectableFlow = flow,
                        SelectableX = 0f,
                        SelectableY = 0f
                    });
                }
                i++;
            }
            if (inCode) AddCodeBlock(code.ToString(), codeLang, width, result);
        }

        private void AddHeading(string text, float width, Font font, List<ChatBlock> result)
        {
            var flow = BuildFlow(text ?? "", width, font, font, _fontCode, true);
            result.Add(new FlowBlock
            {
                Flow = flow,
                ColorMode = 2,
                Height = flow.Height,
                MarginTop = Ui.SF(this, 8f),
                MarginBottom = Ui.SF(this, 4f),
                SelectableFlow = flow,
                SelectableX = 0f,
                SelectableY = 0f
            });
        }

        private void AddCodeBlock(string rawCode, string language, float width, List<ChatBlock> result)
        {
            string code = (rawCode ?? "").TrimEnd('\n');
            if (code.EndsWith("\r", StringComparison.Ordinal)) code = code.Substring(0, code.Length - 1);
            float padX = Ui.SF(this, 14f);
            float headerH = Ui.SF(this, 34f);
            float bottomPad = Ui.SF(this, 10f);
            float buttonW = Ui.SF(this, 122f);
            float buttonH = Ui.SF(this, 24f);
            int lineH = (int)Math.Max(Ui.SF(this, 16f), LineHeight(_fontCode));
            float reserve = Ui.SF(this, 18f);
            float wrapWidth = Math.Max(30f, width - padX * 2f - reserve);
            var wrapped = BuildCodeLines(code, wrapWidth, _fontCode, language ?? "");
            if (wrapped.Count == 0) wrapped.Add(new CodeLine());
            int maxVisible = 36;
            int visible = Math.Min(wrapped.Count, maxVisible);
            var block = new CodeBlock
            {
                Code = code,
                Language = language ?? "",
                Lines = wrapped,
                LineHeight = lineH,
                MaxVisibleLines = maxVisible,
                PadX = padX,
                HeaderHeight = headerH,
                ButtonWidth = buttonW,
                ButtonHeight = buttonH,
                ButtonMarginRight = Ui.SF(this, 10f),
                ButtonMarginTop = Math.Max(0f, (headerH - buttonH) / 2f),
                ButtonPadLeft = Ui.SF(this, 9f),
                ButtonIconSize = Ui.SF(this, 11f),
                ButtonIconGap = Ui.SF(this, 5f),
                BottomPad = bottomPad,
                Height = headerH + visible * lineH + bottomPad,
                MarginTop = Ui.SF(this, 8f),
                MarginBottom = Ui.SF(this, 5f),
                Index = _codeBlocks.Count
            };
            _codeBlocks.Add(block);
            result.Add(block);
        }

        private int LineHeight(Font font)
        {
            return TextRenderer.MeasureText("Ag", font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Height + 2;
        }

        private float RawMeasure(string text, Font font)
        {
            if (string.IsNullOrEmpty(text) || font == null) return 0f;
            return TextRenderer.MeasureText(text, font, new Size(1000000, 1000000), GdiMeasureFlags).Width;
        }

        private float MeasurePad(Font font)
        {
            float pad;
            if (_measurePads.TryGetValue(font, out pad)) return pad;
            // TextRenderer.MeasureText reserves a constant overhang margin for every
            // call. Derive it from a real space so per-run widths match natural GDI
            // text advances without adding gaps between words.
            float rawSpace = RawMeasure(" ", font);
            pad = Math.Max(0f, rawSpace - MeasureSpace(font, 1));
            _measurePads[font] = pad;
            return pad;
        }

        private float MeasureString(string text, Font font)
        {
            if (string.IsNullOrEmpty(text) || font == null) return 0f;
            float width = RawMeasure(text, font) - MeasurePad(font);
            return width > 0f ? width : 0f;
        }

        private float MeasureSpace(Font font, int count)
        {
            if (count <= 0 || font == null) return 0f;
            float unit;
            if (!_spaceWidths.TryGetValue(font, out unit))
            {
                float withSpace = RawMeasure("a a", font);
                float without = RawMeasure("aa", font);
                unit = Math.Max(1f, withSpace - without);
                _spaceWidths[font] = unit;
            }
            return unit * count;
        }

        private void DrawGdiText(Graphics g, string text, Font font, float x, float y, Color color)
        {
            if (string.IsNullOrEmpty(text) || font == null) return;
            float width = MeasureString(text, font);
            int height = Math.Max(1, (int)Math.Ceiling(font.GetHeight(g))) + 4;
            var rect = new Rectangle((int)Math.Round(x), (int)Math.Round(y),
                Math.Max(1, (int)Math.Ceiling(width)) + 4, height);
            TextRenderer.DrawText(g, text, font, rect, color, GdiDrawFlags);
        }

        private void DrawGdiTextCentered(Graphics g, string text, Font font, Rectangle rect, Color color)
        {
            if (string.IsNullOrEmpty(text) || font == null || rect.Width <= 0 || rect.Height <= 0) return;
            TextRenderer.DrawText(g, text, font, rect, color, GdiCenteredFlags);
        }

        private TextFlow BuildFlow(string text, float maxWidth, Font baseFont, Font boldFont, Font codeFont, bool markdown)
        {
            var flow = new TextFlow();
            flow.LineHeight = Math.Max(LineHeight(baseFont), LineHeight(codeFont));
            maxWidth = Math.Max(20f, maxWidth);
            if (string.IsNullOrEmpty(text))
                text = "";

            var tokens = Tokenize(text, maxWidth, baseFont, boldFont, codeFont, markdown);
            var line = new FlowLine();
            float x = 0f;
            foreach (var token in tokens)
            {
                if (token.NewLine)
                {
                    flow.Lines.Add(line);
                    flow.MaxLineWidth = Math.Max(flow.MaxLineWidth, line.Width);
                    line = new FlowLine();
                    x = 0f;
                    continue;
                }
                if (token.IsSpace)
                {
                    if (x <= 0f) continue;
                    if (x + token.Width > maxWidth) continue;
                    line.Runs.Add(new FlowRun
                    {
                        Text = token.Text,
                        Font = token.Font,
                        X = x,
                        Width = token.Width,
                        TextWidth = token.Width,
                        IsSpace = true
                    });
                    x += token.Width;
                    line.Width = x;
                    continue;
                }
                if (x > 0f && x + token.Width > maxWidth)
                {
                    TrimTrailingSpaces(line);
                    flow.Lines.Add(line);
                    flow.MaxLineWidth = Math.Max(flow.MaxLineWidth, line.Width);
                    line = new FlowLine();
                    x = 0f;
                }
                line.Runs.Add(new FlowRun
                {
                    Text = token.Text,
                    Font = token.Font,
                    X = x,
                    Width = token.Width,
                    TextWidth = token.TextWidth,
                    IsCode = token.IsCode
                });
                x += token.Width;
                line.Width = x;
            }
            TrimTrailingSpaces(line);
            flow.Lines.Add(line);
            flow.MaxLineWidth = Math.Max(flow.MaxLineWidth, line.Width);
            if (flow.Lines.Count == 0) flow.Lines.Add(new FlowLine());
            return flow;
        }

        private static void TrimTrailingSpaces(FlowLine line)
        {
            while (line.Runs.Count > 0 && line.Runs[line.Runs.Count - 1].IsSpace)
                line.Runs.RemoveAt(line.Runs.Count - 1);
            if (line.Runs.Count == 0)
            {
                line.Width = 0f;
                return;
            }
            var last = line.Runs[line.Runs.Count - 1];
            line.Width = last.X + last.Width;
        }

        private List<FlowToken> Tokenize(string text, float maxWidth, Font baseFont, Font boldFont, Font codeFont, bool markdown)
        {
            var tokens = new List<FlowToken>();
            string normalized = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            string[] logicalLines = normalized.Split('\n');
            for (int li = 0; li < logicalLines.Length; li++)
            {
                if (li > 0) tokens.Add(new FlowToken { NewLine = true });
                string line = logicalLines[li];
                if (line.Length == 0) continue;
                List<InlineRunSpec> runs = markdown
                    ? ParseInlineRuns(line, baseFont, boldFont, codeFont)
                    : new List<InlineRunSpec> { new InlineRunSpec { Text = line, Font = baseFont } };
                foreach (var run in runs)
                {
                    string rt = run.Text ?? "";
                    if (rt.Length == 0) continue;
                    if (run.IsCode)
                    {
                        AddWordChunks(tokens, rt, run.Font, true, maxWidth);
                        continue;
                    }
                    int idx = 0;
                    while (idx < rt.Length)
                    {
                        if (rt[idx] == ' ' || rt[idx] == '\t')
                        {
                            int j = idx;
                            while (j < rt.Length && (rt[j] == ' ' || rt[j] == '\t')) j++;
                            string spaces = rt.Substring(idx, j - idx);
                            float sw = MeasureSpace(run.Font, spaces.Length);
                            if (sw > maxWidth && spaces.Length > 1) sw = maxWidth;
                            tokens.Add(new FlowToken { Text = spaces, Font = run.Font, Width = sw, IsSpace = true });
                            idx = j;
                        }
                        else
                        {
                            int j = idx;
                            while (j < rt.Length && rt[j] != ' ' && rt[j] != '\t') j++;
                            AddWordChunks(tokens, rt.Substring(idx, j - idx), run.Font, false, maxWidth);
                            idx = j;
                        }
                    }
                }
            }
            return tokens;
        }

        private void AddWordChunks(List<FlowToken> tokens, string word, Font font, bool isCode, float maxWidth)
        {
            if (word.Length == 0) return;
            float pad = isCode ? Ui.SF(this, 3f) : 0f;
            float tw = MeasureString(word, font);
            float w = tw + pad * 2f;
            if (w <= maxWidth || word.Length == 1)
            {
                tokens.Add(new FlowToken { Text = word, Font = font, Width = w, TextWidth = tw, IsCode = isCode });
                return;
            }
            var sb = new StringBuilder();
            for (int i = 0; i < word.Length; i++)
            {
                string next = sb.ToString() + word[i];
                float nextW = MeasureString(next, font) + pad * 2f;
                if (sb.Length > 0 && nextW > maxWidth)
                {
                    string chunk = sb.ToString();
                    float cw = MeasureString(chunk, font);
                    tokens.Add(new FlowToken { Text = chunk, Font = font, Width = cw + pad * 2f, TextWidth = cw, IsCode = isCode });
                    sb.Length = 0;
                }
                sb.Append(word[i]);
            }
            if (sb.Length > 0)
            {
                string chunk = sb.ToString();
                float cw = MeasureString(chunk, font);
                tokens.Add(new FlowToken { Text = chunk, Font = font, Width = cw + pad * 2f, TextWidth = cw, IsCode = isCode });
            }
        }

        private List<InlineRunSpec> ParseInlineRuns(string line, Font baseFont, Font boldFont, Font codeFont)
        {
            var runs = new List<InlineRunSpec>();
            var plain = new StringBuilder();
            Action flush = () =>
            {
                if (plain.Length > 0)
                {
                    runs.Add(new InlineRunSpec { Text = plain.ToString(), Font = baseFont });
                    plain.Length = 0;
                }
            };
            int i = 0;
            while (i < line.Length)
            {
                if (line[i] == '`')
                {
                    int close = line.IndexOf('`', i + 1);
                    if (close > i + 1)
                    {
                        flush();
                        runs.Add(new InlineRunSpec { Text = line.Substring(i + 1, close - i - 1), Font = codeFont, IsCode = true });
                        i = close + 1;
                        continue;
                    }
                }
                if (i + 1 < line.Length && line[i] == '*' && line[i + 1] == '*')
                {
                    int close = line.IndexOf("**", i + 2, StringComparison.Ordinal);
                    if (close > i + 2)
                    {
                        flush();
                        runs.Add(new InlineRunSpec { Text = line.Substring(i + 2, close - i - 2), Font = boldFont });
                        i = close + 2;
                        continue;
                    }
                }
                plain.Append(line[i]);
                i++;
            }
            flush();
            return runs;
        }

        private void DrawFlow(Graphics g, TextFlow flow, float x, float y, Color mainColor, Color inlineBack, Color inlineText)
        {
            int lineH = flow.LineHeight;
            int selStart = 0, selEnd = 0;
            bool hasSel = HasSelection;
            if (hasSel) GetSelectionRange(out selStart, out selEnd);
            using (var backBrush = new SolidBrush(inlineBack))
            {
                for (int li = 0; li < flow.Lines.Count; li++)
                {
                    var line = flow.Lines[li];
                    float ly = y + li * lineH;
                    int runOffset = 0;
                    foreach (var run in line.Runs)
                    {
                        int runStart = runOffset;
                        runOffset += run.Text.Length;
                        if (run.IsSpace) continue;
                        float rx = x + run.X;
                        if (run.IsCode)
                        {
                            float pad = Math.Max(0f, (run.Width - run.TextWidth) / 2f);
                            float textH = run.Font.GetHeight(_measureGraphics);
                            float bgH = textH + pad * 2f;
                            float bgY = ly + (lineH - bgH) / 2f;
                            var bg = new RectangleF(rx, bgY, run.Width, bgH);
                            using (var path = Ui.RoundRect(bg, Ui.SF(this, 3f)))
                                g.FillPath(backBrush, path);
                            if (hasSel && line.SelectionStart >= 0)
                            {
                                int absStart = line.SelectionStart + runStart;
                                int localStart = Math.Max(0, selStart - absStart);
                                int localEnd = Math.Min(run.Text.Length, selEnd - absStart);
                                if (localEnd > localStart)
                                {
                                    float x0 = rx + pad + MeasureString(run.Text.Substring(0, localStart), run.Font);
                                    float x1 = rx + pad + MeasureString(run.Text.Substring(0, localEnd), run.Font);
                                    if (x1 > x0)
                                    {
                                        using (var selBrush = new SolidBrush(ChatColors.SelectionBack))
                                            g.FillRectangle(selBrush, x0, bgY + 1f, x1 - x0, Math.Max(1f, bgH - 2f));
                                    }
                                }
                            }
                            var textRect = new Rectangle((int)Math.Round(rx), (int)Math.Round(bgY),
                                Math.Max(1, (int)Math.Round(run.Width)), Math.Max(1, (int)Math.Round(bgH)));
                            DrawGdiTextCentered(g, run.Text, run.Font, textRect, inlineText);
                        }
                        else
                        {
                            DrawGdiText(g, run.Text, run.Font, rx, ly, mainColor);
                        }
                    }
                }
            }
        }

        private static void AddCodeSegment(List<CodeSegment> list, CodeTokenStyle style, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (list.Count > 0 && list[list.Count - 1].Style == style)
            {
                list[list.Count - 1].Text += text;
                return;
            }
            list.Add(new CodeSegment { Text = text, Style = style });
        }

        private static bool IsIdentStart(char c)
        {
            return char.IsLetter(c) || c == '_';
        }

        private static bool IsIdentPart(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_';
        }

        private List<CodeSegment> TokenizeCodeLine(string line, string language)
        {
            var list = new List<CodeSegment>();
            if (string.IsNullOrEmpty(line))
            {
                list.Add(new CodeSegment { Text = "", Style = CodeTokenStyle.Plain });
                return list;
            }
            string lang = (language ?? "").Trim().ToLowerInvariant();
            bool pythonStyle = lang.Length == 0 || lang == "py" || lang == "python" || lang == "sh" ||
                               lang == "bash" || lang == "shell" || lang == "zsh" || lang == "yaml" ||
                               lang == "yml" || lang == "rb" || lang == "ruby" || lang == "ps1" ||
                               lang == "powershell" || lang == "toml" || lang == "r";
            bool clike = lang.Length == 0 || lang == "c" || lang == "h" || lang == "cpp" || lang == "c++" ||
                         lang == "cc" || lang == "cxx" || lang == "cs" || lang == "csharp" || lang == "c#" ||
                         lang == "java" || lang == "js" || lang == "javascript" || lang == "ts" ||
                         lang == "typescript" || lang == "jsx" || lang == "tsx" || lang == "go" ||
                         lang == "golang" || lang == "rust" || lang == "rs" || lang == "swift" ||
                         lang == "kotlin" || lang == "kt" || lang == "php" || lang == "json" ||
                         lang == "jsonc";
            var plain = new StringBuilder();
            Action flush = () =>
            {
                if (plain.Length > 0)
                {
                    AddCodeSegment(list, CodeTokenStyle.Plain, plain.ToString());
                    plain.Length = 0;
                }
            };
            int i = 0;
            while (i < line.Length)
            {
                char c = line[i];
                if (clike && c == '/' && i + 1 < line.Length && line[i + 1] == '/')
                {
                    flush();
                    AddCodeSegment(list, CodeTokenStyle.Comment, line.Substring(i));
                    break;
                }
                if (pythonStyle && c == '#')
                {
                    flush();
                    AddCodeSegment(list, CodeTokenStyle.Comment, line.Substring(i));
                    break;
                }
                if (c == '"' || c == '\'' || c == '`')
                {
                    flush();
                    int start = i;
                    char q = c;
                    bool triple = i + 2 < line.Length && line[i + 1] == q && line[i + 2] == q;
                    if (triple)
                    {
                        i += 3;
                        while (i < line.Length)
                        {
                            if (i + 2 < line.Length && line[i] == q && line[i + 1] == q && line[i + 2] == q)
                            {
                                i += 3;
                                break;
                            }
                            i++;
                        }
                    }
                    else
                    {
                        i++;
                        while (i < line.Length)
                        {
                            if (line[i] == '\\' && i + 1 < line.Length)
                            {
                                i += 2;
                                continue;
                            }
                            if (line[i] == q)
                            {
                                i++;
                                break;
                            }
                            i++;
                        }
                        if (i > line.Length) i = line.Length;
                    }
                    AddCodeSegment(list, CodeTokenStyle.String, line.Substring(start, i - start));
                    continue;
                }
                if (char.IsDigit(c) && (i == 0 || !IsIdentPart(line[i - 1])))
                {
                    flush();
                    int start = i;
                    i++;
                    while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '.' || line[i] == '_'))
                        i++;
                    AddCodeSegment(list, CodeTokenStyle.Number, line.Substring(start, i - start));
                    continue;
                }
                if (IsIdentStart(c))
                {
                    flush();
                    int start = i;
                    i++;
                    while (i < line.Length && IsIdentPart(line[i])) i++;
                    string word = line.Substring(start, i - start);
                    if (CodeKeywords.Contains(word))
                    {
                        AddCodeSegment(list, CodeTokenStyle.Keyword, word);
                    }
                    else
                    {
                        int k = i;
                        while (k < line.Length && (line[k] == ' ' || line[k] == '\t')) k++;
                        if (k < line.Length && line[k] == '(')
                            AddCodeSegment(list, CodeTokenStyle.Function, word);
                        else
                            AddCodeSegment(list, CodeTokenStyle.Plain, word);
                    }
                    continue;
                }
                plain.Append(c);
                i++;
            }
            flush();
            if (list.Count == 0) list.Add(new CodeSegment { Text = "", Style = CodeTokenStyle.Plain });
            return list;
        }

        private List<CodeLine> BuildCodeLines(string code, float maxWidth, Font font, string language)
        {
            var result = new List<CodeLine>();
            string normalized = (code ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            string[] rawLines = normalized.Split('\n');
            foreach (var raw in rawLines)
            {
                var line = new CodeLine();
                float x = 0f;
                var segments = TokenizeCodeLine(raw, language);
                foreach (var seg in segments)
                {
                    string s = seg.Text ?? "";
                    if (s.Length == 0) continue;
                    var chunk = new StringBuilder();
                    int pos = 0;
                    while (pos < s.Length)
                    {
                        string candidate = chunk.ToString() + s[pos];
                        float cw = MeasureString(candidate, font);
                        if ((chunk.Length > 0 || x > 0f) && x + cw > maxWidth + 0.01f)
                        {
                            if (chunk.Length > 0)
                            {
                                string txt = chunk.ToString();
                                float tw = MeasureString(txt, font);
                                line.Runs.Add(new CodeRun { Text = txt, X = x, Width = tw, Style = seg.Style });
                                x += tw;
                                chunk.Length = 0;
                            }
                            result.Add(line);
                            line = new CodeLine();
                            x = 0f;
                            continue;
                        }
                        chunk.Append(s[pos]);
                        pos++;
                    }
                    if (chunk.Length > 0)
                    {
                        string txt = chunk.ToString();
                        float tw = MeasureString(txt, font);
                        line.Runs.Add(new CodeRun { Text = txt, X = x, Width = tw, Style = seg.Style });
                        x += tw;
                    }
                }
                var textBuilder = new StringBuilder();
                foreach (var run in line.Runs) textBuilder.Append(run.Text);
                line.Text = textBuilder.ToString();
                result.Add(line);
            }
            return result;
        }

        private void DrawCopyGlyph(Graphics g, float x, float y, float size)
        {
            float s = size;
            float o = Math.Max(2f, s * 0.28f);
            using (var p = new Pen(ChatColors.CodeMuted, Math.Max(1f, Ui.SF(this, 1f))))
            {
                g.DrawRectangle(p, x + o, y, s - o, s - o);
                g.DrawRectangle(p, x, y + o, s - o, s - o);
            }
        }

        private static string ClipLine(string text, int max)
        {
            if (text == null) return "";
            text = text.Replace("\r", " ").Replace("\n", " ");
            if (text.Length <= max) return text;
            return text.Substring(0, max) + "…";
        }

        private bool HasSelection
        {
            get { return _selAnchor >= 0 && _selFocus >= 0 && _selAnchor != _selFocus; }
        }

        private void GetSelectionRange(out int start, out int end)
        {
            start = Math.Min(_selAnchor, _selFocus);
            end = Math.Max(_selAnchor, _selFocus);
            if (start < 0) start = 0;
            if (end > _selectionPlain.Length) end = _selectionPlain.Length;
            if (end < start) end = start;
        }

        private float FlowCharX(FlowLine line, int charIndex)
        {
            if (charIndex <= 0) return 0f;
            int remaining = charIndex;
            foreach (var run in line.Runs)
            {
                int len = run.Text.Length;
                if (remaining <= 0) return run.X;
                if (remaining <= len)
                {
                    if (run.IsSpace)
                        return run.X + MeasureSpace(run.Font, remaining);
                    if (run.IsCode)
                    {
                        float pad = Math.Max(0f, (run.Width - run.TextWidth) / 2f);
                        return run.X + pad + MeasureString(run.Text.Substring(0, remaining), run.Font);
                    }
                    return run.X + MeasureString(run.Text.Substring(0, remaining), run.Font);
                }
                remaining -= len;
            }
            return line.Width;
        }

        private float CodeCharX(CodeLine line, int charIndex)
        {
            if (charIndex <= 0) return 0f;
            int remaining = charIndex;
            foreach (var run in line.Runs)
            {
                int len = run.Text.Length;
                if (remaining <= 0) return run.X;
                if (remaining <= len)
                    return run.X + MeasureString(run.Text.Substring(0, remaining), _fontCode);
                remaining -= len;
            }
            if (line.Runs.Count > 0)
            {
                var last = line.Runs[line.Runs.Count - 1];
                return last.X + last.Width;
            }
            return 0f;
        }

        private void DrawFlowSelection(Graphics g, ChatBlock block, float x, float y)
        {
            if (!HasSelection || block.SelectableFlow == null) return;
            int selStart, selEnd;
            GetSelectionRange(out selStart, out selEnd);
            if (selEnd <= selStart) return;
            var flow = block.SelectableFlow;
            float baseX = x + block.SelectableX;
            float baseY = y + block.SelectableY;
            using (var brush = new SolidBrush(ChatColors.SelectionBack))
            {
                for (int i = 0; i < flow.Lines.Count; i++)
                {
                    var line = flow.Lines[i];
                    if (line.SelectionStart < 0) continue;
                    int len = line.PlainText == null ? 0 : line.PlainText.Length;
                    int localStart = Math.Max(0, selStart - line.SelectionStart);
                    int localEnd = Math.Min(len, selEnd - line.SelectionStart);
                    if (localEnd <= localStart) continue;
                    float x0 = baseX + FlowCharX(line, localStart);
                    float x1 = baseX + FlowCharX(line, localEnd);
                    if (x1 <= x0) continue;
                    g.FillRectangle(brush, x0, baseY + i * flow.LineHeight, x1 - x0, flow.LineHeight);
                }
            }
        }

        private void DrawCodeSelection(Graphics g, CodeBlock block, float x, float y)
        {
            if (!HasSelection) return;
            int selStart, selEnd;
            GetSelectionRange(out selStart, out selEnd);
            if (selEnd <= selStart) return;
            float baseX = x + block.PadX;
            float codeY = y + block.HeaderHeight;
            using (var brush = new SolidBrush(ChatColors.CodeSelectionBack))
            {
                for (int i = 0; i < block.VisibleLineCount; i++)
                {
                    int idx = block.ScrollLine + i;
                    if (idx < 0 || idx >= block.Lines.Count) continue;
                    var line = block.Lines[idx];
                    if (line.SelectionStart < 0) continue;
                    int len = line.Text == null ? 0 : line.Text.Length;
                    int localStart = Math.Max(0, selStart - line.SelectionStart);
                    int localEnd = Math.Min(len, selEnd - line.SelectionStart);
                    if (localEnd <= localStart) continue;
                    float x0 = baseX + CodeCharX(line, localStart);
                    float x1 = baseX + CodeCharX(line, localEnd);
                    if (x1 <= x0) continue;
                    g.FillRectangle(brush, x0, codeY + i * block.LineHeight, x1 - x0, block.LineHeight);
                }
            }
        }

        private int HitFlowLine(FlowLine line, float localX)
        {
            if (line.Runs.Count == 0) return 0;
            if (localX <= 0f) return 0;
            int acc = 0;
            foreach (var run in line.Runs)
            {
                int len = run.Text.Length;
                if (run.IsSpace)
                {
                    if (localX < run.X) return acc;
                    if (localX <= run.X + run.Width)
                    {
                        float u = (localX - run.X) / Math.Max(0.01f, run.Width);
                        int k = (int)Math.Round(u * len);
                        if (k < 0) k = 0;
                        if (k > len) k = len;
                        return acc + k;
                    }
                    acc += len;
                    continue;
                }
                float textStart = run.X;
                if (run.IsCode)
                    textStart += Math.Max(0f, (run.Width - run.TextWidth) / 2f);
                float textEnd = textStart + run.TextWidth;
                if (localX < textStart) return acc;
                if (localX <= textEnd)
                {
                    int bestK = 0;
                    float best = float.MaxValue;
                    for (int k = 0; k <= len; k++)
                    {
                        float px = MeasureString(run.Text.Substring(0, k), run.Font);
                        float d = Math.Abs(localX - (textStart + px));
                        if (d < best) { best = d; bestK = k; }
                    }
                    return acc + bestK;
                }
                acc += len;
            }
            return acc;
        }

        private int HitCodeLine(CodeLine line, float localX)
        {
            if (line.Runs.Count == 0) return 0;
            if (localX <= 0f) return 0;
            int acc = 0;
            foreach (var run in line.Runs)
            {
                int len = run.Text.Length;
                if (localX < run.X) return acc;
                if (localX <= run.X + run.Width)
                {
                    int bestK = 0;
                    float best = float.MaxValue;
                    for (int k = 0; k <= len; k++)
                    {
                        float px = MeasureString(run.Text.Substring(0, k), _fontCode);
                        float d = Math.Abs(localX - (run.X + px));
                        if (d < best) { best = d; bestK = k; }
                    }
                    return acc + bestK;
                }
                acc += len;
            }
            return acc;
        }

        private bool HitTestText(Point p, out int offset)
        {
            offset = -1;
            float left, width;
            ChatMetrics.GetColumn(this, ClientSize.Width, out left, out width);
            if (width <= 0f) return false;
            float pad = Ui.SF(this, 8f);
            if (p.X < left - pad || p.X > left + width + pad) return false;
            float contentY = p.Y + _scrollY;
            ChatBlock candidate = null;
            ChatBlock previous = null;
            foreach (var block in _blocks)
            {
                bool selectable = block.SelectableFlow != null || block is CodeBlock;
                if (!selectable) continue;
                if (contentY <= block.Top + block.Height)
                {
                    candidate = block;
                    if (contentY < block.Top && previous != null)
                        candidate = previous;
                    break;
                }
                previous = block;
            }
            if (candidate == null) candidate = previous;
            if (candidate == null) return false;

            var cb = candidate as CodeBlock;
            if (cb != null)
            {
                if (cb.VisibleLineCount <= 0 || cb.Lines.Count == 0) return false;
                float localY = contentY - cb.Top - cb.HeaderHeight;
                int lineIndex;
                int charIdx;
                if (localY < 0f)
                {
                    lineIndex = cb.ScrollLine;
                    charIdx = 0;
                }
                else if (localY >= cb.VisibleLineCount * cb.LineHeight)
                {
                    lineIndex = cb.ScrollLine + cb.VisibleLineCount - 1;
                    var lastLine = cb.Lines[lineIndex];
                    charIdx = lastLine.Text == null ? 0 : lastLine.Text.Length;
                }
                else
                {
                    int vis = (int)Math.Floor(localY / Math.Max(1, cb.LineHeight));
                    if (vis < 0) vis = 0;
                    if (vis >= cb.VisibleLineCount) vis = cb.VisibleLineCount - 1;
                    lineIndex = cb.ScrollLine + vis;
                    var line = cb.Lines[lineIndex];
                    charIdx = HitCodeLine(line, p.X - (left + cb.PadX));
                }
                if (lineIndex < 0) lineIndex = 0;
                if (lineIndex >= cb.Lines.Count) lineIndex = cb.Lines.Count - 1;
                var target = cb.Lines[lineIndex];
                if (target.SelectionStart < 0) return false;
                offset = target.SelectionStart + Math.Max(0, Math.Min(charIdx, target.Text == null ? 0 : target.Text.Length));
                return true;
            }
            if (candidate.SelectableFlow == null) return false;
            var flow = candidate.SelectableFlow;
            if (flow.Lines.Count == 0) return false;
            float flowY = contentY - (candidate.Top + candidate.SelectableY);
            int flowLine;
            int flowChar;
            if (flowY < 0f)
            {
                flowLine = 0;
                flowChar = 0;
            }
            else if (flowY >= flow.Height)
            {
                flowLine = flow.Lines.Count - 1;
                var last = flow.Lines[flowLine];
                flowChar = last.PlainText == null ? 0 : last.PlainText.Length;
            }
            else
            {
                flowLine = (int)Math.Floor(flowY / Math.Max(1, flow.LineHeight));
                if (flowLine < 0) flowLine = 0;
                if (flowLine >= flow.Lines.Count) flowLine = flow.Lines.Count - 1;
                var line = flow.Lines[flowLine];
                flowChar = HitFlowLine(line, p.X - (left + candidate.SelectableX));
            }
            var targetLine = flow.Lines[flowLine];
            if (targetLine.SelectionStart < 0) return false;
            int targetLen = targetLine.PlainText == null ? 0 : targetLine.PlainText.Length;
            offset = targetLine.SelectionStart + Math.Max(0, Math.Min(flowChar, targetLen));
            return true;
        }

        private bool CopySelection()
        {
            if (!HasSelection) return false;
            int start, end;
            GetSelectionRange(out start, out end);
            if (end <= start) return false;
            string text = _selectionPlain.Substring(start, end - start).TrimEnd('\n');
            if (text.Length == 0) return false;
            try { Clipboard.SetText(text); return true; }
            catch { return false; }
        }

        private void SelectAll()
        {
            if (_selectionPlain.Length == 0) return;
            _selAnchor = 0;
            _selFocus = _selectionPlain.Length;
            Invalidate();
        }

        private void ShowContextMenu(Point location)
        {
            var menu = Win7Menu.Create();
            bool canCopy = HasSelection && CopySelectionAvailable();
            menu.Items.Add(Win7Menu.Item("Копировать", () => { CopySelection(); }, "Ctrl+C", canCopy));
            menu.Items.Add(Win7Menu.Item("Выделить всё", () => { SelectAll(); }, "Ctrl+A", _selectionPlain.Length > 0));
            Win7Menu.DisposeAfterClose(menu, this);
            menu.Show(this, location);
        }

        private bool CopySelectionAvailable()
        {
            if (!HasSelection) return false;
            int start, end;
            GetSelectionRange(out start, out end);
            return end > start;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.C))
            {
                if (CopySelection()) return true;
            }
            if (keyData == (Keys.Control | Keys.A))
            {
                SelectAll();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private ReasoningBlock HitReasoningHeader(Point p)
        {
            if (!_showReasoning) return null;
            float left, width;
            ChatMetrics.GetColumn(this, ClientSize.Width, out left, out width);
            float contentY = p.Y + _scrollY;
            if (p.X < left || p.X > left + width) return null;
            foreach (var block in _blocks)
            {
                var rb = block as ReasoningBlock;
                if (rb == null) continue;
                if (contentY >= rb.Top && contentY <= rb.Top + rb.HeaderHeight)
                    return rb;
            }
            return null;
        }

        private CodeBlock FindCodeBlockAt(Point p)
        {
            float left, width;
            ChatMetrics.GetColumn(this, ClientSize.Width, out left, out width);
            if (p.X < left || p.X > left + width) return null;
            float contentY = p.Y + _scrollY;
            foreach (var cb in _codeBlocks)
            {
                if (contentY >= cb.Top && contentY <= cb.Top + cb.Height)
                    return cb;
            }
            return null;
        }

        private void GetCodeScrollRects(CodeBlock cb, float x, float y, float width,
            out RectangleF track, out RectangleF thumb)
        {
            float sbW = Ui.SF(this, 5f);
            float marginRight = Ui.SF(this, 9f);
            float trackX = x + width - marginRight - sbW;
            float topPad = Ui.SF(this, 4f);
            float trackY = y + cb.HeaderHeight + topPad;
            float codeH = cb.VisibleLineCount * cb.LineHeight;
            float trackH = Math.Max(0f, codeH - topPad * 2f);
            track = new RectangleF(trackX, trackY, sbW, trackH);
            thumb = RectangleF.Empty;
            if (!cb.HasOverflow || trackH <= 4f) return;
            int total = cb.Lines.Count;
            int visible = Math.Max(1, cb.VisibleLineCount);
            float thumbH = Math.Max(Ui.SF(this, 18f), trackH * visible / Math.Max(1, total));
            if (thumbH > trackH) thumbH = trackH;
            int maxScroll = Math.Max(1, total - visible);
            float t = Math.Max(0f, Math.Min(1f, cb.ScrollLine / (float)maxScroll));
            float thumbY = trackY + (trackH - thumbH) * t;
            thumb = new RectangleF(trackX, thumbY, sbW, thumbH);
        }

        private bool ScrollCodeBlock(CodeBlock cb, int delta)
        {
            if (cb == null || !cb.HasOverflow) return false;
            int steps = delta / 120;
            if (steps == 0) steps = delta > 0 ? 1 : -1;
            int maxScroll = Math.Max(0, cb.Lines.Count - cb.VisibleLineCount);
            int next = cb.ScrollLine - steps * 3;
            if (next < 0) next = 0;
            if (next > maxScroll) next = maxScroll;
            if (next == cb.ScrollLine) return false;
            cb.ScrollLine = next;
            Invalidate();
            return true;
        }

        private void PageCodeScroll(CodeBlock cb, int direction)
        {
            int page = Math.Max(1, cb.VisibleLineCount - 1);
            int maxScroll = Math.Max(0, cb.Lines.Count - cb.VisibleLineCount);
            int next = cb.ScrollLine + direction * page;
            if (next < 0) next = 0;
            if (next > maxScroll) next = maxScroll;
            cb.ScrollLine = next;
            Invalidate();
        }

        private bool HitCopy(Point p, out CodeBlock hit)
        {
            hit = null;
            float left, width;
            ChatMetrics.GetColumn(this, ClientSize.Width, out left, out width);
            float contentY = p.Y + _scrollY;
            foreach (var cb in _codeBlocks)
            {
                float bx = left + width - cb.ButtonMarginRight - cb.ButtonWidth;
                float by = cb.Top + cb.ButtonMarginTop;
                if (contentY >= by && contentY <= by + cb.ButtonHeight &&
                    p.X >= bx && p.X <= bx + cb.ButtonWidth)
                {
                    hit = cb;
                    return true;
                }
            }
            return false;
        }

        private CodeBlock FindCopyBlock(Point p)
        {
            CodeBlock hit;
            return HitCopy(p, out hit) ? hit : null;
        }

        private void CopyBlock(CodeBlock block)
        {
            if (block == null) return;
            try { Clipboard.SetText(block.Code ?? ""); } catch { }
            _copiedIndex = block.Index;
            _copyTimer.Stop();
            _copyTimer.Start();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (var bg = new SolidBrush(ChatColors.ChatBack))
                g.FillRectangle(bg, ClientRectangle);

            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            UpdateThumb();
            float left, width;
            ChatMetrics.GetColumn(this, w, out left, out width);

            var state = g.Save();
            float clipRight = w;
            if (HasScrollbar)
                clipRight = Math.Max(0f, w - Ui.SF(this, 6f) - Ui.SF(this, 12f) - Ui.SF(this, 4f));
            g.SetClip(new RectangleF(0, 0, clipRight, h), CombineMode.Replace);

            foreach (var block in _blocks)
            {
                float y = block.Top - _scrollY;
                if (y + block.Height < -4f) continue;
                if (y > h + 4f) break;
                var codeBlock = block as CodeBlock;
                if (codeBlock != null)
                {
                    codeBlock.Hover = codeBlock.Index == _hoverCopyIndex;
                    codeBlock.Copied = codeBlock.Index == _copiedIndex;
                }
                var reasoningBlock = block as ReasoningBlock;
                if (reasoningBlock != null)
                    reasoningBlock.Hover = ReferenceEquals(reasoningBlock, _hoverReasoningBlock);
                block.Draw(g, left, y, width, this);
            }
            g.Restore(state);

            if (HasScrollbar)
            {
                using (var b = new SolidBrush(ExplorerPalette.ScrollTrack))
                    g.FillRectangle(b, _trackRect);
                if (_thumbRect.Height > 2f)
                {
                    Color top = _hoverThumb || _draggingThumb
                        ? Ui.Blend(ExplorerPalette.ScrollThumbTop, Color.White, ExplorerPalette.IsDark ? 0.10f : 0.25f)
                        : ExplorerPalette.ScrollThumbTop;
                    Ui.FillRoundVertical3(g, _thumbRect, Ui.SF(this, 3f),
                        top, ExplorerPalette.ScrollThumbMid, ExplorerPalette.ScrollThumbBottom);
                    Ui.DrawRound(g, _thumbRect, Ui.SF(this, 3f), ExplorerPalette.ScrollThumbBorder, 1f);
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            bool follow;
            if (_lastClientHeight < 0)
            {
                follow = true;
            }
            else
            {
                float oldMax = Math.Max(0f, _contentHeight - Math.Max(0, _lastClientHeight));
                follow = _scrollY >= oldMax - Ui.SF(this, 6f);
            }
            base.OnResize(e);
            RebuildLayout(follow);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            HandleMouseWheel(e.Delta, e.Location);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                Focus();
                ShowContextMenu(e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            var copy = FindCopyBlock(e.Location);
            if (copy != null)
            {
                CopyBlock(copy);
                return;
            }
            var reasoning = HitReasoningHeader(e.Location);
            if (reasoning != null && reasoning.Entry != null)
            {
                bool follow = IsAtBottom();
                reasoning.Entry.ReasoningExpanded = !reasoning.Entry.ReasoningExpanded;
                _hoverReasoningBlock = null;
                RebuildLayout(follow);
                return;
            }
            var codeAt = FindCodeBlockAt(e.Location);
            if (codeAt != null && codeAt.HasOverflow)
            {
                float colLeft, colWidth;
                ChatMetrics.GetColumn(this, ClientSize.Width, out colLeft, out colWidth);
                float blockY = codeAt.Top - _scrollY;
                RectangleF ctrack, cthumb;
                GetCodeScrollRects(codeAt, colLeft, blockY, colWidth, out ctrack, out cthumb);
                if (!cthumb.IsEmpty && ctrack.Contains(e.Location))
                {
                    if (cthumb.Contains(e.Location))
                    {
                        _draggingCodeScroll = codeAt;
                        _codeScrollDragOffset = e.Y - cthumb.Y;
                        Capture = true;
                    }
                    else
                    {
                        PageCodeScroll(codeAt, e.Y < cthumb.Y ? -1 : 1);
                    }
                    Invalidate();
                    return;
                }
            }
            UpdateThumb();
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
                    int h = ClientSize.Height;
                    float page = Math.Max(Ui.SF(this, 40f), h - Ui.SF(this, 48f));
                    _scrollY += e.Y < _thumbRect.Y ? -page : page;
                    ClampScroll();
                    UpdateThumb();
                    Invalidate();
                }
                return;
            }
            Focus();
            int offset;
            if (HitTestText(e.Location, out offset))
            {
                _selAnchor = offset;
                _selFocus = offset;
                _selecting = true;
                Capture = true;
                Invalidate();
            }
            else if (HasSelection)
            {
                ClearSelection();
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_draggingCodeScroll != null && _draggingCodeScroll.HasOverflow)
            {
                float colLeft, colWidth;
                ChatMetrics.GetColumn(this, ClientSize.Width, out colLeft, out colWidth);
                float blockY = _draggingCodeScroll.Top - _scrollY;
                RectangleF ctrack, cthumb;
                GetCodeScrollRects(_draggingCodeScroll, colLeft, blockY, colWidth, out ctrack, out cthumb);
                if (!cthumb.IsEmpty)
                {
                    float maxTop = Math.Max(1f, ctrack.Height - cthumb.Height);
                    float top = e.Y - _codeScrollDragOffset;
                    float t = Math.Max(0f, Math.Min(1f, (top - ctrack.Y) / maxTop));
                    int maxScroll = Math.Max(1, _draggingCodeScroll.Lines.Count - _draggingCodeScroll.VisibleLineCount);
                    int sl = (int)Math.Round(t * maxScroll);
                    if (sl < 0) sl = 0;
                    if (sl > maxScroll) sl = maxScroll;
                    if (sl != _draggingCodeScroll.ScrollLine)
                    {
                        _draggingCodeScroll.ScrollLine = sl;
                        Invalidate();
                    }
                }
                return;
            }
            if (_draggingThumb)
            {
                float h = ClientSize.Height;
                float thumbH = _thumbRect.Height;
                float usable = Math.Max(1f, h - thumbH - Ui.SF(this, 4f));
                float top = e.Y - _thumbDragOffset - Ui.SF(this, 2f);
                float t = Math.Max(0f, Math.Min(1f, top / usable));
                _scrollY = t * MaxScroll;
                UpdateThumb();
                Invalidate();
                return;
            }
            if (_selecting)
            {
                if (e.Y < 0)
                {
                    _scrollY -= Ui.SF(this, 24f);
                    ClampScroll();
                    UpdateThumb();
                }
                else if (e.Y > ClientSize.Height)
                {
                    _scrollY += Ui.SF(this, 24f);
                    ClampScroll();
                    UpdateThumb();
                }
                int offset;
                if (HitTestText(e.Location, out offset) && offset != _selFocus)
                {
                    _selFocus = offset;
                    Invalidate();
                }
                Cursor = Cursors.IBeam;
                return;
            }
            var copy = FindCopyBlock(e.Location);
            var reasoning = HitReasoningHeader(e.Location);
            bool thumbHover = HasScrollbar && _thumbRect.Contains(e.Location);
            bool codeScrollHover = false;
            var codeAt = FindCodeBlockAt(e.Location);
            if (codeAt != null && codeAt.HasOverflow)
            {
                float colLeft, colWidth;
                ChatMetrics.GetColumn(this, ClientSize.Width, out colLeft, out colWidth);
                RectangleF ctrack, cthumb;
                GetCodeScrollRects(codeAt, colLeft, codeAt.Top - _scrollY, colWidth, out ctrack, out cthumb);
                codeScrollHover = !cthumb.IsEmpty && ctrack.Contains(e.Location);
            }
            int newHover = copy == null ? -1 : copy.Index;
            bool hoverChanged = newHover != _hoverCopyIndex || thumbHover != _hoverThumb ||
                                !ReferenceEquals(reasoning, _hoverReasoningBlock);
            if (hoverChanged)
            {
                _hoverCopyIndex = newHover;
                _hoverThumb = thumbHover;
                _hoverReasoningBlock = reasoning;
                Invalidate();
            }
            if (copy != null || reasoning != null || codeScrollHover || thumbHover)
                Cursor = Cursors.Hand;
            else
            {
                int dummy;
                Cursor = HitTestText(e.Location, out dummy) ? Cursors.IBeam : Cursors.Default;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverCopyIndex != -1 || _hoverThumb || _hoverReasoningBlock != null)
            {
                _hoverCopyIndex = -1;
                _hoverThumb = false;
                _hoverReasoningBlock = null;
                Invalidate();
            }
            if (!_draggingThumb && _draggingCodeScroll == null && !_selecting)
                Cursor = Cursors.Default;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            if (_draggingThumb)
            {
                _draggingThumb = false;
                Capture = false;
                Invalidate();
            }
            if (_draggingCodeScroll != null)
            {
                _draggingCodeScroll = null;
                Capture = false;
                Invalidate();
            }
            if (_selecting)
            {
                _selecting = false;
                Capture = false;
                if (_selAnchor == _selFocus)
                {
                    _selAnchor = -1;
                    _selFocus = -1;
                }
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_filterInstalled)
                {
                    Application.RemoveMessageFilter(this);
                    _filterInstalled = false;
                }
                try { _copyTimer.Dispose(); } catch { }
                try { _streamAnimTimer.Dispose(); } catch { }
                try { if (_measureGraphics != null) _measureGraphics.Dispose(); } catch { }
                try { if (_measureBitmap != null) _measureBitmap.Dispose(); } catch { }
                try { _fontBody.Dispose(); } catch { }
                try { _fontBold.Dispose(); } catch { }
                try { _fontItalic.Dispose(); } catch { }
                try { _fontSmall.Dispose(); } catch { }
                try { _fontSmallBold.Dispose(); } catch { }
                try { _fontHeading.Dispose(); } catch { }
                try { _fontSubHeading.Dispose(); } catch { }
                try { _fontCode.Dispose(); } catch { }
                try { _fontCodeSmall.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
