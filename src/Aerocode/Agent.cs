using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Aerocode
{
    public class AgentCallbacks
    {
        public Action ConversationChanged;
        public Action<string> TextDelta;
        public Action<string> ReasoningDelta;
        public Action<string> ToolStarted;
        public Action<Usage> UsageUpdated;
        public Func<ToolCall, ApprovalDecision> RequestApproval;
    }

    public class Agent
    {
        private readonly AppConfig _config;
        private readonly ProviderConfig _provider;
        private readonly string _projectDir;
        private readonly List<LlmMessage> _history;
        private readonly ToolRegistry _tools;
        private readonly AgentCallbacks _callbacks;
        private readonly bool _planMode;

        public Agent(
            AppConfig config,
            ProviderConfig provider,
            string projectDir,
            List<LlmMessage> history,
            ToolRegistry tools,
            AgentCallbacks callbacks,
            bool planMode = false)
        {
            _config = config;
            _provider = provider;
            _projectDir = projectDir;
            _history = history;
            _tools = tools;
            _callbacks = callbacks;
            _planMode = planMode;
        }

        public Task RunTurnAsync(string userText, CancellationToken cancellationToken)
        {
            return RunTurnAsync(userText, cancellationToken, null);
        }

        public async Task RunTurnAsync(string userText, CancellationToken cancellationToken, List<LlmAttachment> attachments)
        {
            _history.Add(LlmMessage.User(userText, attachments));
            NotifyConversationChanged();

            var systemPrompt = BuildSystemPrompt();
            var toolDescriptors = GetToolDescriptors();

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                StreamResult result;
                try
                {
                    result = await LlmClient.StreamChatAsync(
                        _provider,
                        _config,
                        systemPrompt,
                        _history,
                        toolDescriptors,
                        cancellationToken,
                        piece => { if (_callbacks.TextDelta != null) _callbacks.TextDelta(piece); },
                        piece => { if (_callbacks.ReasoningDelta != null) _callbacks.ReasoningDelta(piece); });
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (ChatException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    throw new ChatException("Ошибка запроса к модели: " + ex.Message, ex);
                }

                if (_callbacks.UsageUpdated != null && result.Usage != null && result.Usage.TotalTokens > 0)
                    _callbacks.UsageUpdated(result.Usage);

                var assistant = LlmMessage.Assistant(result.Content, result.Reasoning, result.ToolCalls);
                _history.Add(assistant);
                NotifyConversationChanged();

                if (result.ToolCalls == null || result.ToolCalls.Count == 0)
                    return;

                foreach (var call in result.ToolCalls)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var descriptor = _tools.Find(call.Name);
                    if (descriptor == null)
                    {
                        AddToolResult(call, new ToolResult
                        {
                            IsError = true,
                            Content = "Неизвестный инструмент: " + call.Name
                        });
                        continue;
                    }

                    if (!IsToolAllowedInMode(call.Name))
                    {
                        AddToolResult(call, new ToolResult
                        {
                            IsError = true,
                            Content = "В режиме Plan нельзя изменять файлы и запускать команды. Переключитесь в режим Build, чтобы выполнить действие."
                        });
                        continue;
                    }

                    if (_callbacks.ToolStarted != null) _callbacks.ToolStarted(call.Name + ": " + ToolRegistry.SummarizeCall(call.Name, call.Arguments));

                    bool isCommand = string.Equals(call.Name, "run_command", StringComparison.OrdinalIgnoreCase);
                    string commandPermission = AppConfig.NormalizeCommandPermission(_config.CommandPermission);
                    if (isCommand && commandPermission == "none")
                    {
                        AddToolResult(call, new ToolResult
                        {
                            IsError = true,
                            Content = "Запуск команд запрещён в настройках («Разрешать агенту команды»: Ничего)."
                        });
                        continue;
                    }

                    bool needsApproval = descriptor.RequiresApproval;
                    if (isCommand && commandPermission == "all") needsApproval = false;

                    if (needsApproval && _callbacks.RequestApproval != null)
                    {
                        var decision = _callbacks.RequestApproval(call);
                        if (decision == ApprovalDecision.Deny)
                        {
                            AddToolResult(call, new ToolResult
                            {
                                IsError = true,
                                Content = "Действие отклонено пользователем."
                            });
                            continue;
                        }
                    }

                    ToolResult toolResult;
                    try
                    {
                        toolResult = await _tools.ExecuteAsync(call, _projectDir, cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        toolResult = new ToolResult { IsError = true, Content = "Ошибка инструмента: " + ex.Message };
                    }
                    AddToolResult(call, toolResult);
                }
            }
        }

        private void AddToolResult(ToolCall call, ToolResult result)
        {
            _history.Add(LlmMessage.Tool(call.Id, call.Name, result.Content));
            NotifyConversationChanged();
        }

        private void NotifyConversationChanged()
        {
            if (_callbacks.ConversationChanged != null) _callbacks.ConversationChanged();
        }

        private bool IsToolAllowedInMode(string name)
        {
            if (!_planMode) return true;
            return string.Equals(name, "read_file", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "glob", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "search_text", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "fetch_url", StringComparison.OrdinalIgnoreCase);
        }

        private IList<ToolDescriptor> GetToolDescriptors()
        {
            bool commandsAllowed = !_planMode &&
                AppConfig.NormalizeCommandPermission(_config.CommandPermission) != "none";
            var result = new List<ToolDescriptor>();
            foreach (var descriptor in _tools.Descriptors)
            {
                if (!IsToolAllowedInMode(descriptor.Name)) continue;
                if (string.Equals(descriptor.Name, "run_command", StringComparison.OrdinalIgnoreCase) && !commandsAllowed) continue;
                result.Add(descriptor);
            }
            return result;
        }

        private string BuildSystemPrompt()
        {
            var sb = new StringBuilder();
            sb.AppendLine("You are Aerocode, an AI coding assistant running inside a native Windows desktop application.");
            sb.AppendLine("Operating system: Windows. Shell: cmd.exe (Windows command prompt).");
            sb.AppendLine("Project directory: " + (_projectDir ?? ""));
            sb.AppendLine("Current date: " + DateTime.Now.ToString("yyyy-MM-dd"));
            sb.AppendLine();

            if (_planMode)
            {
                sb.AppendLine("CURRENT MODE: PLAN (read-only).");
                sb.AppendLine("In Plan mode you may only inspect the project and reason. Editing files and running shell commands are disabled.");
                sb.AppendLine("Do not claim that anything was changed. Produce a concrete, step-by-step plan: which files to inspect or change, what to implement and how to verify it.");
                sb.AppendLine("Ask the user to switch to Build mode (mode toggle or the mode button) when the plan is ready to execute.");
            }
            else
            {
                sb.AppendLine("CURRENT MODE: BUILD.");
                sb.AppendLine("In Build mode you may inspect the project and, subject to user permissions, edit files and run shell commands.");
                string permission = AppConfig.NormalizeCommandPermission(_config.CommandPermission);
                if (permission == "none")
                    sb.AppendLine("Shell commands are disabled by user settings. Do not call run_command.");
                else if (permission == "all")
                    sb.AppendLine("The user allows shell commands without confirmation. Use run_command when needed.");
                else
                    sb.AppendLine("The user wants confirmation for shell commands; the application will ask before each run_command call.");
            }
            sb.AppendLine();
            sb.AppendLine("Rules:");
            sb.AppendLine("- Work only inside the project directory. Paths passed to tools are relative to the project root.");
            sb.AppendLine("- Read files before editing them. Prefer edit_file with a small unique fragment over rewriting whole files.");
            if (!_planMode)
                sb.AppendLine("- Use run_command for builds, tests, git and other terminal tasks when allowed. Commands run through cmd.exe.");
            sb.AppendLine("- You may call multiple tools, but never invent tool results. Wait for real results.");
            sb.AppendLine("- When a task is done, summarize what changed and how it was verified.");
            sb.AppendLine("- Keep answers concise and respond in the same language the user writes in.");
            sb.AppendLine("- Do not print huge files or command output back to the user; summarize.");
            string embeddedPrompt = _config == null ? null : (_config.EmbeddedPrompt ?? "").Trim();
            if (embeddedPrompt.Length > 0)
            {
                sb.AppendLine();
                sb.AppendLine("USER EMBEDDED PROMPT (permanent user instructions from settings — always follow them in every reply and tool call):");
                sb.AppendLine(embeddedPrompt);
                sb.AppendLine();
                sb.AppendLine("Apply the embedded prompt consistently together with the current mode, permissions and rules above.");
            }
            return sb.ToString();
        }
    }
}
