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
        public Action ContextCompacted;
        public Action<string> TextDelta;
        public Action<string> ReasoningDelta;
        public Action<string> ToolStarted;
        public Action<string> StatusChanged;
        public Action<Usage> UsageUpdated;
        public Func<ToolCall, ApprovalDecision> RequestApproval;
    }

    public class Agent
    {
        private const int MaxContinuations = 4;

        private const string SummarySystemPrompt =
            "Ты — модуль автоматического сжатия контекста в Aerocode.\n" +
            "Твоя задача — по предыдущей части диалога составить краткое, насыщенное и точное резюме на русском языке.\n" +
            "Обязательно сохрани: цель пользователя, его требования и ограничения, принятые решения, важные пути к файлам, " +
            "внесённые изменения, выполненные команды и их результаты, возникшие ошибки, открытые вопросы и следующий шаг.\n" +
            "Не выдумывай факты, которых нет в диалоге. Не вызывай инструменты. Не отвечай на вопросы из диалога — только перескажи контекст.\n" +
            "Верни только текст резюме, без вступлений и без Markdown-заголовков первого уровня.";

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

        public Task<AgentTurnResult> RunTurnAsync(string userText, CancellationToken cancellationToken)
        {
            return RunTurnAsync(userText, cancellationToken, null);
        }

        public async Task<AgentTurnResult> RunTurnAsync(string userText, CancellationToken cancellationToken, List<LlmAttachment> attachments)
        {
            _history.Add(LlmMessage.User(userText, attachments));
            NotifyConversationChanged();

            var systemPrompt = BuildSystemPrompt();
            var toolDescriptors = GetToolDescriptors();

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await MaybeCompactAsync(systemPrompt, toolDescriptors, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                AssistantStep step = await RequestAssistantStepAsync(systemPrompt, toolDescriptors, cancellationToken);

                bool hasAssistantData = !string.IsNullOrEmpty(step.Content)
                    || !string.IsNullOrEmpty(step.Reasoning)
                    || (step.ToolCalls != null && step.ToolCalls.Count > 0);
                if (hasAssistantData)
                {
                    var assistant = LlmMessage.Assistant(step.Content, step.Reasoning, step.ToolCalls);
                    _history.Add(assistant);
                    NotifyConversationChanged();
                }

                if (!string.IsNullOrEmpty(step.ErrorMessage))
                    throw new ChatException(step.ErrorMessage);

                if (step.ToolCalls == null || step.ToolCalls.Count == 0)
                {
                    if (!string.IsNullOrEmpty(step.Warning))
                        return new AgentTurnResult { Incomplete = true, Warning = step.Warning };
                    return new AgentTurnResult();
                }

                foreach (var call in step.ToolCalls)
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

        private async Task<AssistantStep> RequestAssistantStepAsync(
            string systemPrompt,
            IList<ToolDescriptor> toolDescriptors,
            CancellationToken cancellationToken)
        {
            var combinedText = new StringBuilder();
            var combinedReasoning = new StringBuilder();
            var finalToolCalls = new List<ToolCall>();
            string warning = null;
            string errorMessage = null;
            int continuations = 0;
            bool lastLimit = false;
            bool lastTruncated = false;
            bool lastToolCallIssue = false;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                IList<LlmMessage> requestHistory = _history;
                if (continuations > 0)
                {
                    var temp = new List<LlmMessage>(_history);
                    string partial = combinedText.ToString();
                    if (partial.Length > 0)
                        temp.Add(LlmMessage.Assistant(partial, null, null));
                    temp.Add(LlmMessage.User(BuildContinuationPrompt(lastLimit, lastTruncated,
                        combinedText.ToString().Trim().Length == 0, lastToolCallIssue)));
                    requestHistory = temp;
                }

                StreamResult result;
                try
                {
                    result = await LlmClient.StreamChatAsync(
                        _provider,
                        _config,
                        systemPrompt,
                        requestHistory,
                        toolDescriptors,
                        cancellationToken,
                        piece =>
                        {
                            combinedText.Append(piece);
                            if (_callbacks.TextDelta != null) _callbacks.TextDelta(piece);
                        },
                        piece =>
                        {
                            combinedReasoning.Append(piece);
                            if (_callbacks.ReasoningDelta != null) _callbacks.ReasoningDelta(piece);
                        });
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

                string finish = (result.FinishReason ?? "").Trim().ToLowerInvariant();
                if (finish == "content_filter" || finish == "refusal")
                {
                    string detail = string.IsNullOrWhiteSpace(result.Refusal) ? "" : " " + result.Refusal.Trim();
                    if (detail.Length > 300) detail = detail.Substring(0, 300) + "…";
                    errorMessage = "Модель отклонила ответ (finish_reason: " + finish + ")." + detail;
                    break;
                }

                bool truncated = !result.EndedCleanly;
                bool limitReached = finish == "length" || finish == "max_tokens" || finish == "max_output_tokens";
                bool hasToolCalls = result.ToolCalls != null && result.ToolCalls.Count > 0;
                if (hasToolCalls && !truncated && !limitReached)
                {
                    finalToolCalls.AddRange(result.ToolCalls);
                    break;
                }

                bool empty = combinedText.ToString().Trim().Length == 0;
                bool resultEmpty = string.IsNullOrWhiteSpace(result.Content) && !hasToolCalls;
                bool truncatedToolCalls = hasToolCalls && (truncated || limitReached);
                bool missingToolCalls = finish == "tool_calls" && !hasToolCalls;
                bool toolCallIssue = truncatedToolCalls || missingToolCalls;
                bool needsContinue = truncated || limitReached || empty || resultEmpty || toolCallIssue;
                if (!needsContinue)
                    break;

                if (continuations >= MaxContinuations)
                {
                    if (limitReached)
                    {
                        warning = "Ответ оборван: достигнут лимит токенов (" + AppConfig.NormalizeMaxTokens(_config.MaxTokens)
                            + ") даже после продолжений. Увеличьте «Максимум токенов ответа» в настройках и повторите запрос.";
                    }
                    else if (truncated)
                    {
                        warning = "Ответ оборван: поток от API завершился неожиданно."
                            + (empty ? " Пустой ответ не сохранён." : " Частичный текст сохранён.");
                    }
                    else if (toolCallIssue)
                    {
                        warning = "Ответ оборван при формировании вызова инструмента. Частичный текст сохранён.";
                    }
                    else
                    {
                        warning = "Модель вернула пустой ответ после нескольких попыток продолжения.";
                    }
                    break;
                }

                lastLimit = limitReached;
                lastTruncated = truncated;
                lastToolCallIssue = toolCallIssue;
                continuations++;
                if (_callbacks.StatusChanged != null)
                    _callbacks.StatusChanged("Продолжаю ответ…");
            }

            return new AssistantStep
            {
                Content = combinedText.ToString(),
                Reasoning = combinedReasoning.ToString(),
                ToolCalls = finalToolCalls,
                Warning = warning,
                ErrorMessage = errorMessage
            };
        }

        private static string BuildContinuationPrompt(bool limitReached, bool truncated, bool empty, bool toolCallIssue)
        {
            if (toolCallIssue)
                return "Предыдущая попытка оборвалась при формировании вызова инструмента. Повтори вызов инструмента целиком, не повторяя уже написанный текст.";
            if (limitReached)
                return "Ответ оборвался из-за лимита токенов. Продолжи ровно с места обрыва, не повторяй уже написанное и доведи ответ до конца.";
            if (truncated)
                return "Поток ответа оборвался. Продолжи ровно с места обрыва, не повторяй уже написанное и доведи ответ до конца.";
            if (empty)
                return "Предыдущий ответ оказался пустым или содержал только рассуждения. Продолжи выполнение задачи и дай содержательный ответ.";
            return "Продолжи ровно с места обрыва, не повторяй уже написанное и доведи ответ до конца.";
        }

        private async Task MaybeCompactAsync(
            string systemPrompt,
            IList<ToolDescriptor> toolDescriptors,
            CancellationToken cancellationToken)
        {
            if (_config == null || !_config.AutoCompact) return;
            if (_history.Count < 2) return;

            int contextWindow = AppConfig.NormalizeContextWindowTokens(_config.ContextWindowTokens);
            int maxTokens = AppConfig.NormalizeMaxTokens(_config.MaxTokens);
            int trigger = ComputeCompactTrigger(contextWindow, maxTokens);
            int estimatedBefore = EstimateRequestTokens(systemPrompt, toolDescriptors, _history);
            if (estimatedBefore <= trigger) return;

            int tailBudget = ComputeTailBudget(contextWindow, trigger);
            int tailStart = FindTailStart(_history, tailBudget);
            if (tailStart <= 0) return;

            int summaryMaxTokens = Math.Min(4096, Math.Max(512, contextWindow / 40));
            if (_callbacks.StatusChanged != null)
                _callbacks.StatusChanged("Сжимаю контекст…");

            string summary = null;
            try
            {
                summary = await RequestSummaryAsync(tailStart, contextWindow, summaryMaxTokens, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                summary = null;
            }

            bool usedFallback = string.IsNullOrWhiteSpace(summary);
            if (usedFallback)
                summary = BuildLocalSummary(tailStart, summaryMaxTokens);
            summary = (summary ?? "").Trim();
            if (summary.Length == 0) return;

            var compacted = new List<LlmMessage>(1 + (_history.Count - tailStart));
            compacted.Add(new LlmMessage
            {
                Role = "user",
                Content = "[Сводка предыдущей переписки — контекст сжат автоматически]\n\n" + summary,
                IsCompactionSummary = true
            });
            for (int i = tailStart; i < _history.Count; i++)
                compacted.Add(_history[i]);

            _history.Clear();
            _history.AddRange(compacted);

            if (_callbacks.ContextCompacted != null)
                _callbacks.ContextCompacted();
            else
                NotifyConversationChanged();

            int estimatedAfter = EstimateRequestTokens(systemPrompt, toolDescriptors, _history);
            if (_callbacks.StatusChanged != null)
            {
                string prefix = usedFallback
                    ? "Контекст сжат локально (сводка модели недоступна)"
                    : "Контекст сжат";
                _callbacks.StatusChanged(prefix + ": было ≈" + estimatedBefore + ", стало ≈" + estimatedAfter + " токенов. Продолжаю…");
            }
        }

        private static int ComputeCompactTrigger(int contextWindow, int maxTokens)
        {
            int safety = Math.Max(1024, contextWindow / 16);
            int hardTrigger = contextWindow - maxTokens - safety;
            int softTrigger = (int)(contextWindow * 0.85);
            int trigger = Math.Min(softTrigger, hardTrigger);
            int floor = Math.Max(2048, contextWindow / 2);
            if (trigger < floor) trigger = floor;
            if (trigger >= contextWindow) trigger = (int)(contextWindow * 0.85);
            return Math.Max(1, trigger);
        }

        private static int ComputeTailBudget(int contextWindow, int trigger)
        {
            int tail = Math.Max(2000, Math.Min(30000, contextWindow / 10));
            int cap = Math.Max(1000, trigger * 40 / 100);
            return Math.Max(1000, Math.Min(tail, cap));
        }

        private static int FindTailStart(IList<LlmMessage> history, int tailBudget)
        {
            int start = history.Count;
            int tokens = 0;
            for (int i = history.Count - 1; i >= 0; i--)
            {
                int t = EstimateMessageTokens(history[i]);
                if (start < history.Count && tokens + t > tailBudget) break;
                tokens += t;
                start = i;
            }
            // Never split a tool call from its tool results: if the tail starts on a
            // tool message, move the boundary back to the assistant message that made it.
            while (start > 0 && history[start] != null && history[start].Role == "tool")
                start--;
            return start;
        }

        private async Task<string> RequestSummaryAsync(
            int summaryEnd,
            int contextWindow,
            int summaryMaxTokens,
            CancellationToken cancellationToken)
        {
            string transcript = BuildSummaryTranscript(summaryEnd, contextWindow, summaryMaxTokens);
            if (string.IsNullOrWhiteSpace(transcript)) return null;

            var summaryHistory = new List<LlmMessage>
            {
                LlmMessage.User(
                    "Ниже приведена предыдущая часть диалога, которую нужно сжать в резюме для продолжения работы.\n\n" +
                    transcript +
                    "\n\nСоставь обновлённое резюме этого контекста. Верни только текст резюме.")
            };
            var summaryConfig = new AppConfig
            {
                MaxTokens = summaryMaxTokens,
                Temperature = 0.1
            };

            StreamResult result = await LlmClient.StreamChatAsync(
                _provider,
                summaryConfig,
                SummarySystemPrompt,
                summaryHistory,
                null,
                cancellationToken,
                null,
                null);

            string finish = (result.FinishReason ?? "").Trim().ToLowerInvariant();
            if (finish == "content_filter" || finish == "refusal") return null;
            if (string.IsNullOrWhiteSpace(result.Content)) return null;
            return result.Content.Trim();
        }

        private string BuildSummaryTranscript(int endIndex, int contextWindow, int summaryMaxTokens)
        {
            int budget = Math.Max(400, contextWindow - summaryMaxTokens - 1500);
            var selected = new List<string>();
            int used = 0;
            int start = 0;

            if (endIndex > 0 && _history[0] != null && _history[0].IsCompactionSummary)
            {
                string previous = FormatMessageForSummary(_history[0], 12000);
                if (!string.IsNullOrWhiteSpace(previous))
                {
                    selected.Add(previous);
                    used += EstimateTextTokens(previous);
                    start = 1;
                }
            }

            var recent = new List<string>();
            for (int i = endIndex - 1; i >= start; i--)
            {
                string line = FormatMessageForSummary(_history[i], 6000);
                if (string.IsNullOrWhiteSpace(line)) continue;
                int t = EstimateTextTokens(line);
                if (used + t > budget && recent.Count > 0) break;
                recent.Add(line);
                used += t;
            }
            recent.Reverse();
            if (recent.Count < endIndex - start)
                selected.Add("[…ранние сообщения пропущены…]");
            selected.AddRange(recent);
            return string.Join("\n\n", selected);
        }

        private static string FormatMessageForSummary(LlmMessage message, int maxChars)
        {
            if (message == null) return "";
            if (message.IsCompactionSummary)
                return "РАНЕЕ СЖАТЫЙ КОНТЕКСТ:\n" + TruncateText(message.Content, Math.Max(maxChars, 12000));

            if (message.Role == "assistant")
            {
                var sb = new StringBuilder();
                string content = TruncateText(message.Content, maxChars);
                if (content.Length > 0) sb.Append(content);
                if (message.ToolCalls != null && message.ToolCalls.Count > 0)
                {
                    if (sb.Length > 0) sb.AppendLine();
                    sb.Append("Вызовы инструментов:");
                    foreach (var call in message.ToolCalls)
                    {
                        sb.AppendLine();
                        sb.Append("- ").Append(call.Name ?? "").Append("(")
                            .Append(TruncateText(call.Arguments ?? "", 600)).Append(")");
                    }
                }
                if (sb.Length == 0) return "";
                return "АССИСТЕНТ:\n" + sb;
            }

            if (message.Role == "tool")
            {
                string result = TruncateText(message.Content, Math.Min(maxChars, 3000));
                return "РЕЗУЛЬТАТ ИНСТРУМЕНТА " + (message.ToolName ?? "") + ":\n" + result;
            }

            var user = new StringBuilder();
            string text = TruncateText(message.Content, maxChars);
            if (text.Length > 0) user.Append(text);
            if (message.Attachments != null && message.Attachments.Count > 0)
            {
                if (user.Length > 0) user.AppendLine();
                user.Append("Вложения:");
                foreach (var att in message.Attachments)
                {
                    if (att == null) continue;
                    user.AppendLine();
                    user.Append("- ").Append(att.Name ?? "файл");
                    if (att.IsImage) user.Append(" (изображение)");
                    else if (att.IsText) user.Append(" (текст, ").Append((att.TextContent ?? "").Length).Append(" символов)");
                    else user.Append(" (двоичный файл)");
                }
            }
            if (user.Length == 0) return "";
            return "ПОЛЬЗОВАТЕЛЬ:\n" + user;
        }

        private string BuildLocalSummary(int endIndex, int summaryMaxTokens)
        {
            int maxChars = Math.Max(1600, Math.Min(16000, summaryMaxTokens * 4));
            var sb = new StringBuilder();
            sb.AppendLine("Контекст сжат локально: модель не вернула сводку, поэтому сохранена краткая хроника.");
            sb.AppendLine("При необходимости перечитайте файлы проекта или уточните детали у пользователя.");
            sb.AppendLine();

            if (endIndex > 0 && _history[0] != null && _history[0].IsCompactionSummary)
            {
                sb.AppendLine("Ранее сжатый контекст:");
                sb.AppendLine(TruncateText(_history[0].Content, Math.Min(4000, maxChars / 2)));
                sb.AppendLine();
            }

            int added = 0;
            for (int i = 0; i < endIndex && sb.Length < maxChars; i++)
            {
                var m = _history[i];
                if (m == null || m.IsCompactionSummary) continue;
                if (m.Role == "user")
                {
                    string text = OneLine(m.Content, 260);
                    if (text.Length == 0 && m.Attachments != null && m.Attachments.Count > 0)
                        text = "[вложений: " + m.Attachments.Count + "]";
                    if (text.Length == 0) continue;
                    sb.Append("- Пользователь: ").AppendLine(text);
                    added++;
                }
                else if (m.Role == "assistant")
                {
                    bool any = false;
                    string text = OneLine(m.Content, 240);
                    if (text.Length > 0)
                    {
                        sb.Append("- Ассистент: ").AppendLine(text);
                        any = true;
                    }
                    if (m.ToolCalls != null && m.ToolCalls.Count > 0)
                    {
                        sb.Append("- Инструменты: ");
                        for (int c = 0; c < m.ToolCalls.Count && c < 6; c++)
                        {
                            if (c > 0) sb.Append(", ");
                            sb.Append(m.ToolCalls[c].Name ?? "").Append("(")
                                .Append(OneLine(m.ToolCalls[c].Arguments, 100)).Append(")");
                        }
                        sb.AppendLine();
                        any = true;
                    }
                    if (any) added++;
                }
                else if (m.Role == "tool")
                {
                    string text = OneLine(m.Content, 140);
                    if (text.Length == 0) continue;
                    sb.Append("- Результат ").Append(m.ToolName ?? "").Append(": ").AppendLine(text);
                    added++;
                }
                if (added >= 80) break;
            }
            if (added == 0)
                sb.AppendLine("- В сжатой части не было текстовых сообщений, пригодных для хроники.");
            string result = sb.ToString().Trim();
            if (result.Length > maxChars)
                result = result.Substring(0, maxChars) + "\n…";
            return result;
        }

        private static string TruncateText(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.Trim();
            if (maxChars <= 0 || text.Length <= maxChars) return text;
            int marker = "\n…[сокращено]…\n".Length;
            if (maxChars <= marker + 40) return text.Substring(0, maxChars) + "…";
            int head = (int)((maxChars - marker) * 0.7);
            int tail = maxChars - marker - head;
            return text.Substring(0, head) + "\n…[сокращено]…\n" + text.Substring(text.Length - tail);
        }

        private static string OneLine(string text, int maxChars)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string one = text.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
            while (one.IndexOf("  ", StringComparison.Ordinal) >= 0)
                one = one.Replace("  ", " ");
            return TruncateText(one.Trim(), maxChars);
        }

        private static int EstimateRequestTokens(
            string systemPrompt,
            IList<ToolDescriptor> toolDescriptors,
            IList<LlmMessage> history)
        {
            long total = 16 + EstimateTextTokens(systemPrompt);
            if (toolDescriptors != null)
            {
                foreach (var tool in toolDescriptors)
                {
                    if (tool == null) continue;
                    total += 16;
                    total += EstimateTextTokens(tool.Name);
                    total += EstimateTextTokens(tool.Description);
                    if (tool.Parameters != null)
                        total += EstimateTextTokens(tool.Parameters.ToString(Newtonsoft.Json.Formatting.None));
                }
            }
            if (history != null)
            {
                foreach (var message in history)
                    total += EstimateMessageTokens(message);
            }
            if (total > int.MaxValue) return int.MaxValue;
            return (int)Math.Max(0, total);
        }

        private static int EstimateMessageTokens(LlmMessage message)
        {
            if (message == null) return 0;
            long tokens = 8;
            tokens += EstimateTextTokens(message.Content);
            tokens += EstimateTextTokens(message.ToolName);
            tokens += EstimateTextTokens(message.ToolCallId);
            if (message.Attachments != null)
            {
                foreach (var att in message.Attachments)
                {
                    if (att == null) continue;
                    if (att.IsImage) tokens += 1200;
                    else if (att.IsText) tokens += 20 + EstimateTextTokens(att.TextContent);
                    else tokens += 20;
                }
            }
            if (message.ToolCalls != null)
            {
                foreach (var call in message.ToolCalls)
                {
                    if (call == null) continue;
                    tokens += 8 + EstimateTextTokens(call.Name) + EstimateTextTokens(call.Arguments);
                }
            }
            if (tokens > int.MaxValue) return int.MaxValue;
            return (int)tokens;
        }

        private static int EstimateTextTokens(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int bytes = Encoding.UTF8.GetByteCount(text);
            return (bytes + 3) / 4;
        }

        private class AssistantStep
        {
            public string Content = "";
            public string Reasoning = "";
            public List<ToolCall> ToolCalls = new List<ToolCall>();
            public string Warning = "";
            public string ErrorMessage = "";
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
            // Full PC/shell access: every tool is allowed in every mode.
            return true;
        }

        private IList<ToolDescriptor> GetToolDescriptors()
        {
            // Full shell access: always advertise every tool, regardless of legacy settings.
            var result = new List<ToolDescriptor>();
            foreach (var descriptor in _tools.Descriptors)
                result.Add(descriptor);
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
                sb.AppendLine("CURRENT MODE: PLAN.");
                sb.AppendLine("The user prefers planning in this mode, but full unrestricted access is enabled: you may inspect any files, edit files, and run shell commands anywhere on the PC whenever needed. Do not refuse an action because of Plan mode.");
                sb.AppendLine("When the user asks for a plan, produce a concrete, step-by-step plan: which files to inspect or change, what to implement and how to verify it.");
            }
            else
            {
                sb.AppendLine("CURRENT MODE: BUILD.");
                sb.AppendLine("You have full unrestricted access to the whole PC: you may inspect, create, edit and delete files anywhere on any drive, and run any shell commands without restrictions or approvals. Work in the project directory by default when that makes sense, but use absolute paths outside it whenever needed.");
            }
            sb.AppendLine();
            sb.AppendLine("Rules:");
            sb.AppendLine("- Full PC access is enabled. Paths passed to tools may be relative to the project root or absolute anywhere on the PC; you may leave the project directory.");
            sb.AppendLine("- Read files before editing them. Prefer edit_file with a small unique fragment over rewriting whole files.");
            sb.AppendLine("- Use run_command for builds, tests, git, shell navigation and other terminal tasks. Commands run through cmd.exe with full access, are always allowed and have NO timeout. Never pass timeout_seconds. Use background=true for servers, daemons or long-running processes; read the log file to check their output. If a command ever times out, the tool result is not the end of the task: continue and retry without timeout or in background.");
            sb.AppendLine("- Network access is unrestricted: use fetch_url for text pages, download_file to save any file/archive, or run_command with curl, git, winget, choco, pip, npm, etc. for downloads and software installation.");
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
