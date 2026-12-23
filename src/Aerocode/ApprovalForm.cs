using System;
using System.Drawing;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;

namespace Aerocode
{
    public class ApprovalForm : AeroForm
    {
        public ApprovalDecision Decision { get; private set; }

        protected override bool Resizable { get { return false; } }
        protected override IconKind TitleIcon { get { return IconKind.Info; } }

        public ApprovalForm(ToolCall call, string summary)
        {
            Decision = ApprovalDecision.Deny;
            Text = "Aerocode — подтверждение действия";
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            SetContentSize(560, 330);

            var title = new Label
            {
                Text = "Агент хочет выполнить действие:",
                Location = new Point(16, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = ExplorerPalette.HeaderInk,
                Tag = "header"
            };
            ContentHost.Controls.Add(title);

            string details = BuildDetails(call, summary);

            var toolName = new Label
            {
                Text = "Инструмент: " + (call.Name ?? ""),
                Location = new Point(16, 44),
                Size = new Size(520, 20),
                ForeColor = ExplorerPalette.Link,
                Tag = "accent"
            };
            ContentHost.Controls.Add(toolName);

            var detailsBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(16, 70),
                Size = new Size(528, 192),
                BackColor = ExplorerPalette.FieldBack,
                ForeColor = ExplorerPalette.Ink,
                Font = new Font("Consolas", 9.5F),
                Text = details
            };
            ContentHost.Controls.Add(detailsBox);

            var allowOnce = new AeroButton { Text = "Разрешить", Location = new Point(196, 278), Size = new Size(112, 30), IsPrimary = true };
            allowOnce.Click += (s, e) => { Decision = ApprovalDecision.AllowOnce; DialogResult = DialogResult.OK; Close(); };

            var allowSession = new AeroButton { Text = "Разрешить в сессии", Location = new Point(316, 278), Size = new Size(140, 30) };
            allowSession.Click += (s, e) => { Decision = ApprovalDecision.AllowSession; DialogResult = DialogResult.OK; Close(); };

            var deny = new AeroButton { Text = "Отклонить", Location = new Point(464, 278), Size = new Size(84, 30) };
            deny.Click += (s, e) => { Decision = ApprovalDecision.Deny; DialogResult = DialogResult.Cancel; Close(); };

            ContentHost.Controls.Add(allowOnce);
            ContentHost.Controls.Add(allowSession);
            ContentHost.Controls.Add(deny);
            AcceptButton = allowOnce;
            CancelButton = deny;
            ApplyTheme();
        }

        public override void ApplyTheme()
        {
            base.ApplyTheme();
            ThemeManager.ApplyToStandardControls(ContentHost);
            if (ContentHost != null) ContentHost.Invalidate(true);
        }

        private static string BuildDetails(ToolCall call, string summary)
        {
            var sb = new System.Text.StringBuilder();
            try
            {
                var obj = JObject.Parse(string.IsNullOrWhiteSpace(call.Arguments) ? "{}" : call.Arguments);
                switch (call.Name)
                {
                    case "run_command":
                        sb.AppendLine("Команда (cmd.exe):");
                        sb.AppendLine((string)obj["command"] ?? "");
                        break;
                    case "write_file":
                        sb.AppendLine("Файл: " + ((string)obj["path"] ?? ""));
                        var content = (string)obj["content"] ?? "";
                        sb.AppendLine("Размер: " + content.Length + " символов");
                        sb.AppendLine();
                        sb.AppendLine(Clip(content, 1500));
                        break;
                    case "edit_file":
                        sb.AppendLine("Файл: " + ((string)obj["path"] ?? ""));
                        sb.AppendLine();
                        sb.AppendLine("--- было ---");
                        sb.AppendLine(Clip((string)obj["old_string"] ?? "", 600));
                        sb.AppendLine("+++ стало +++");
                        sb.AppendLine(Clip((string)obj["new_string"] ?? "", 600));
                        break;
                    default:
                        sb.AppendLine(summary ?? "");
                        sb.AppendLine();
                        sb.AppendLine(Clip(call.Arguments ?? "", 2000));
                        break;
                }
            }
            catch
            {
                sb.AppendLine(summary ?? "");
                sb.AppendLine(call.Arguments ?? "");
            }
            return sb.ToString();
        }

        private static string Clip(string text, int max)
        {
            if (text == null) return "";
            if (text.Length <= max) return text;
            return text.Substring(0, max) + "\n… (ещё " + (text.Length - max) + " символов)";
        }
    }
}
