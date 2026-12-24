using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Aerocode
{
    public static class LlmClient
    {
        private static readonly HttpClient Client = CreateClient();

        private static HttpClient CreateClient()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
            };
            var client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromMinutes(15);
            return client;
        }

        public static async Task<StreamResult> StreamChatAsync(
            ProviderConfig provider,
            AppConfig config,
            string systemPrompt,
            IList<LlmMessage> history,
            IList<ToolDescriptor> tools,
            CancellationToken cancellationToken,
            Action<string> onText,
            Action<string> onReasoning)
        {
            if (provider == null) throw new ChatException("Провайдер не настроен.");
            if (string.IsNullOrWhiteSpace(provider.ApiKey))
                throw new ChatException("Не указан API-ключ. Откройте Файл → Настройки и впишите ключ.");
            if (string.IsNullOrWhiteSpace(provider.Model))
                throw new ChatException("Не указана модель в настройках.");

            var type = (provider.Type ?? "openai").Trim().ToLowerInvariant();
            if (type == "anthropic" || type == "claude")
                return await StreamAnthropicAsync(provider, config, systemPrompt, history, tools, cancellationToken, onText, onReasoning);
            return await StreamOpenAiAsync(provider, config, systemPrompt, history, tools, cancellationToken, onText, onReasoning);
        }

        // ------------------------------------------------------------------
        // Model list (GET /models)
        // ------------------------------------------------------------------

        public static async Task<List<string>> FetchModelsAsync(ProviderConfig provider, CancellationToken cancellationToken)
        {
            if (provider == null) throw new ChatException("Провайдер не настроен.");
            if (string.IsNullOrWhiteSpace(provider.BaseUrl))
                throw new ChatException("Не указан Base URL провайдера.");

            var type = (provider.Type ?? "openai").Trim().ToLowerInvariant();
            bool anthropic = type == "anthropic" || type == "claude";
            string url = anthropic
                ? BuildAnthropicModelsUrl(provider.BaseUrl)
                : BuildOpenAiModelsUrl(provider.BaseUrl);

            using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));

                if (!string.IsNullOrWhiteSpace(provider.ApiKey))
                {
                    if (anthropic)
                        request.Headers.TryAddWithoutValidation("x-api-key", provider.ApiKey.Trim());
                    else
                        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", provider.ApiKey.Trim());
                }
                if (anthropic)
                    request.Headers.TryAddWithoutValidation("anthropic-version", "2023-06-01");
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                try
                {
                    using (var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token))
                    {
                        if (!response.IsSuccessStatusCode)
                            throw new ChatException(await BuildHttpErrorAsync(response));

                        string body = await response.Content.ReadAsStringAsync();
                        return ParseModels(body);
                    }
                }
                catch (OperationCanceledException)
                {
                    if (cancellationToken.IsCancellationRequested) throw;
                    throw new ChatException("Превышен таймаут получения списка моделей (30 с).");
                }
                catch (ChatException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    if (cancellationToken.IsCancellationRequested)
                        throw new OperationCanceledException(cancellationToken);
                    throw new ChatException("Не удалось получить список моделей (" + url + "): " + ex.Message, ex);
                }
            }
        }

        private static string BuildOpenAiModelsUrl(string baseUrl)
        {
            var url = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.openai.com/v1" : baseUrl.Trim();
            url = url.TrimEnd('/');
            const string chatSuffix = "/chat/completions";
            if (url.EndsWith(chatSuffix, StringComparison.OrdinalIgnoreCase))
                url = url.Substring(0, url.Length - chatSuffix.Length).TrimEnd('/');
            if (url.EndsWith("/models", StringComparison.OrdinalIgnoreCase)) return url;
            return url + "/models";
        }

        private static string BuildAnthropicModelsUrl(string baseUrl)
        {
            var url = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.anthropic.com" : baseUrl.Trim();
            url = url.TrimEnd('/');
            const string messagesSuffix = "/messages";
            if (url.EndsWith(messagesSuffix, StringComparison.OrdinalIgnoreCase))
                return url.Substring(0, url.Length - messagesSuffix.Length).TrimEnd('/') + "/models";
            if (url.EndsWith("/models", StringComparison.OrdinalIgnoreCase)) return url;
            if (url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)) return url + "/models";
            return url + "/v1/models";
        }

        private static List<string> ParseModels(string json)
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var root = JToken.Parse(json ?? "");
                JArray array = root as JArray;
                if (array == null)
                {
                    var obj = root as JObject;
                    if (obj != null)
                        array = (obj["data"] as JArray) ?? (obj["models"] as JArray);
                }
                if (array == null)
                    throw new ChatException("Ответ API не содержит списка моделей.");

                foreach (var item in array)
                {
                    string id = null;
                    if (item.Type == JTokenType.String)
                    {
                        id = (string)item;
                    }
                    else if (item is JObject)
                    {
                        var o = (JObject)item;
                        id = (string)o["id"];
                        if (string.IsNullOrWhiteSpace(id)) id = (string)o["model"];
                        if (string.IsNullOrWhiteSpace(id)) id = (string)o["name"];
                    }
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    id = id.Trim();
                    if (seen.Add(id)) result.Add(id);
                }
            }
            catch (ChatException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ChatException("Не удалось разобрать список моделей: " + ex.Message, ex);
            }
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        // ------------------------------------------------------------------
        // OpenAI-compatible Chat Completions (OpenAI, OpenRouter, DeepSeek,
        // Groq, Together, local llama.cpp/LM Studio/Ollama, etc.)
        // ------------------------------------------------------------------

        private static string BuildOpenAiUrl(string baseUrl)
        {
            var url = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.openai.com/v1" : baseUrl.Trim();
            url = url.TrimEnd('/');
            if (url.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)) return url;
            return url + "/chat/completions";
        }

        private static async Task<StreamResult> StreamOpenAiAsync(
            ProviderConfig provider,
            AppConfig config,
            string systemPrompt,
            IList<LlmMessage> history,
            IList<ToolDescriptor> tools,
            CancellationToken cancellationToken,
            Action<string> onText,
            Action<string> onReasoning)
        {
            var messages = new JArray();
            messages.Add(new JObject { ["role"] = "system", ["content"] = systemPrompt });

            foreach (var m in history)
            {
                if (m.Role == "assistant")
                {
                    var msg = new JObject { ["role"] = "assistant", ["content"] = m.Content ?? "" };
                    if (m.ToolCalls != null && m.ToolCalls.Count > 0)
                    {
                        var calls = new JArray();
                        foreach (var tc in m.ToolCalls)
                        {
                            calls.Add(new JObject
                            {
                                ["id"] = string.IsNullOrEmpty(tc.Id) ? "call_" + Guid.NewGuid().ToString("N").Substring(0, 8) : tc.Id,
                                ["type"] = "function",
                                ["function"] = new JObject
                                {
                                    ["name"] = tc.Name,
                                    ["arguments"] = string.IsNullOrWhiteSpace(tc.Arguments) ? "{}" : tc.Arguments
                                }
                            });
                        }
                        msg["tool_calls"] = calls;
                    }
                    messages.Add(msg);
                }
                else if (m.Role == "tool")
                {
                    messages.Add(new JObject
                    {
                        ["role"] = "tool",
                        ["tool_call_id"] = m.ToolCallId ?? "",
                        ["content"] = m.Content ?? ""
                    });
                }
                else
                {
                    if ((m.Role ?? "user") == "user" && m.Attachments != null && m.Attachments.Count > 0)
                    {
                        var images = new List<LlmAttachment>();
                        string combined = BuildUserContent(m, images);
                        if (images.Count > 0)
                        {
                            var parts = new JArray();
                            if (!string.IsNullOrEmpty(combined))
                                parts.Add(new JObject { ["type"] = "text", ["text"] = combined });
                            foreach (var image in images)
                            {
                                string mime = string.IsNullOrWhiteSpace(image.MimeType) ? "image/png" : image.MimeType;
                                parts.Add(new JObject
                                {
                                    ["type"] = "image_url",
                                    ["image_url"] = new JObject
                                    {
                                        ["url"] = "data:" + mime + ";base64," + (image.DataBase64 ?? "")
                                    }
                                });
                            }
                            messages.Add(new JObject { ["role"] = "user", ["content"] = parts });
                        }
                        else
                        {
                            messages.Add(new JObject { ["role"] = "user", ["content"] = combined });
                        }
                    }
                    else
                    {
                        messages.Add(new JObject { ["role"] = m.Role ?? "user", ["content"] = m.Content ?? "" });
                    }
                }
            }

            var body = new JObject
            {
                ["model"] = provider.Model,
                ["stream"] = true,
                ["messages"] = messages,
                ["max_tokens"] = config.MaxTokens,
                ["temperature"] = config.Temperature
            };

            if (tools != null && tools.Count > 0)
            {
                var toolArray = new JArray();
                foreach (var tool in tools)
                {
                    toolArray.Add(new JObject
                    {
                        ["type"] = "function",
                        ["function"] = new JObject
                        {
                            ["name"] = tool.Name,
                            ["description"] = tool.Description,
                            ["parameters"] = tool.Parameters
                        }
                    });
                }
                body["tools"] = toolArray;
                body["tool_choice"] = "auto";
            }

            var url = BuildOpenAiUrl(provider.BaseUrl);
            using (var request = new HttpRequestMessage(HttpMethod.Post, url))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", provider.ApiKey.Trim());
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
                request.Headers.ExpectContinue = false;
                request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");

                using (var response = await SendAsync(request, cancellationToken))
                {
                    if (!response.IsSuccessStatusCode)
                        throw new ChatException(await BuildHttpErrorAsync(response));

                    var result = new StreamResult();
                    var text = new StringBuilder();
                    var reasoning = new StringBuilder();
                    var calls = new Dictionary<int, OpenAiToolAccumulator>();

                    using (cancellationToken.Register(() => SafeDispose(response)))
                    {
                        var stream = await response.Content.ReadAsStreamAsync();
                        using (var reader = new StreamReader(stream, Encoding.UTF8))
                        {
                            while (true)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                string line;
                                try
                                {
                                    line = await reader.ReadLineAsync();
                                }
                                catch (Exception)
                                {
                                    if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                                    throw;
                                }
                                if (line == null) break;
                                line = line.Trim();
                                if (line.Length == 0 || !line.StartsWith("data:", StringComparison.Ordinal)) continue;
                                var payload = line.Substring(5).Trim();
                                if (payload.Length == 0) continue;
                                if (payload == "[DONE]")
                                {
                                    result.SawDone = true;
                                    break;
                                }

                                JObject chunk;
                                try { chunk = JObject.Parse(payload); }
                                catch { continue; }

                                var error = chunk["error"];
                                if (error != null && error.Type != JTokenType.Null)
                                {
                                    var msg = error.Type == JTokenType.String ? (string)error : ((string)error["message"] ?? error.ToString(Formatting.None));
                                    throw new ChatException("Ошибка API: " + msg);
                                }

                                var usage = chunk["usage"];
                                if (usage != null && usage.Type == JTokenType.Object)
                                {
                                    if (usage["prompt_tokens"] != null) result.Usage.PromptTokens = (int)usage["prompt_tokens"];
                                    if (usage["completion_tokens"] != null) result.Usage.CompletionTokens = (int)usage["completion_tokens"];
                                }

                                var choices = chunk["choices"] as JArray;
                                if (choices == null || choices.Count == 0) continue;
                                var choice = choices[0];
                                var finish = (string)choice["finish_reason"];
                                if (!string.IsNullOrEmpty(finish))
                                {
                                    result.FinishReason = finish;
                                    result.SawFinishReason = true;
                                }

                                var delta = choice["delta"] as JObject;
                                if (delta == null) continue;

                                var refusalTok = delta["refusal"];
                                if (refusalTok != null && refusalTok.Type == JTokenType.String)
                                    result.Refusal += (string)refusalTok;

                                var contentTok = delta["content"];
                                if (contentTok != null && contentTok.Type == JTokenType.String)
                                {
                                    var piece = (string)contentTok;
                                    if (!string.IsNullOrEmpty(piece))
                                    {
                                        text.Append(piece);
                                        if (onText != null) onText(piece);
                                    }
                                }

                                var reasoningTok = delta["reasoning_content"] ?? delta["reasoning"];
                                if (reasoningTok != null && reasoningTok.Type == JTokenType.String)
                                {
                                    var piece = (string)reasoningTok;
                                    if (!string.IsNullOrEmpty(piece))
                                    {
                                        reasoning.Append(piece);
                                        if (onReasoning != null) onReasoning(piece);
                                    }
                                }

                                var toolCalls = delta["tool_calls"] as JArray;
                                if (toolCalls != null)
                                {
                                    foreach (var toolDelta in toolCalls)
                                    {
                                        int index = toolDelta["index"] != null ? (int)toolDelta["index"] : 0;
                                        OpenAiToolAccumulator acc;
                                        if (!calls.TryGetValue(index, out acc))
                                        {
                                            acc = new OpenAiToolAccumulator();
                                            calls[index] = acc;
                                        }
                                        if ((string)toolDelta["id"] != null) acc.Id = (string)toolDelta["id"];
                                        var fn = toolDelta["function"] as JObject;
                                        if (fn != null)
                                        {
                                            if ((string)fn["name"] != null) acc.Name += (string)fn["name"];
                                            if (fn["arguments"] != null)
                                            {
                                                var argStr = fn["arguments"].Type == JTokenType.String
                                                    ? (string)fn["arguments"]
                                                    : fn["arguments"].ToString(Formatting.None);
                                                acc.Arguments.Append(argStr);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }

                    result.Content = text.ToString();
                    result.Reasoning = reasoning.ToString();
                    result.EndedCleanly = result.SawDone || result.SawFinishReason;
                    var indices = new List<int>(calls.Keys);
                    indices.Sort();
                    foreach (var index in indices)
                    {
                        var acc = calls[index];
                        if (string.IsNullOrWhiteSpace(acc.Name)) continue;
                        result.ToolCalls.Add(new ToolCall
                        {
                            Id = string.IsNullOrWhiteSpace(acc.Id) ? "call_" + Guid.NewGuid().ToString("N").Substring(0, 12) : acc.Id,
                            Name = acc.Name.Trim(),
                            Arguments = acc.Arguments.Length == 0 ? "{}" : acc.Arguments.ToString()
                        });
                    }
                    return result;
                }
            }
        }

        private static string BuildUserContent(LlmMessage message, List<LlmAttachment> images)
        {
            var sb = new StringBuilder();
            sb.Append(message.Content ?? "");
            if (message.Attachments == null) return sb.ToString();
            foreach (var att in message.Attachments)
            {
                if (att == null) continue;
                string name = string.IsNullOrWhiteSpace(att.Name) ? "файл" : att.Name;
                if (att.IsImage && !string.IsNullOrEmpty(att.DataBase64))
                {
                    images.Add(att);
                    if (sb.Length > 0) sb.AppendLine();
                    sb.Append("[Прикреплённое изображение: ").Append(name).Append("]");
                    continue;
                }
                if (sb.Length > 0) sb.AppendLine();
                sb.Append("[Прикреплённый файл: ").Append(name).Append("]").AppendLine();
                if (att.IsText)
                {
                    sb.AppendLine("```");
                    string text = att.TextContent ?? "";
                    sb.Append(text);
                    if (!text.EndsWith("\n", StringComparison.Ordinal)) sb.AppendLine();
                    sb.Append("```");
                }
                else
                {
                    sb.Append("Двоичный файл (").Append(att.Size).Append(" байт), содержимое не передано.");
                }
            }
            return sb.ToString();
        }

        private class OpenAiToolAccumulator
        {
            public string Id = "";
            public string Name = "";
            public readonly StringBuilder Arguments = new StringBuilder();
        }

        // ------------------------------------------------------------------
        // Anthropic Messages API
        // ------------------------------------------------------------------

        private static string BuildAnthropicUrl(string baseUrl)
        {
            var url = string.IsNullOrWhiteSpace(baseUrl) ? "https://api.anthropic.com" : baseUrl.Trim();
            url = url.TrimEnd('/');
            if (url.EndsWith("/messages", StringComparison.OrdinalIgnoreCase)) return url;
            if (url.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)) return url + "/messages";
            return url + "/v1/messages";
        }

        private static async Task<StreamResult> StreamAnthropicAsync(
            ProviderConfig provider,
            AppConfig config,
            string systemPrompt,
            IList<LlmMessage> history,
            IList<ToolDescriptor> tools,
            CancellationToken cancellationToken,
            Action<string> onText,
            Action<string> onReasoning)
        {
            var messages = new JArray();

            Action<string, JArray> addMessage = (role, blocks) =>
            {
                if (messages.Count > 0)
                {
                    var last = messages[messages.Count - 1] as JObject;
                    if (last != null && (string)last["role"] == role)
                    {
                        var lastContent = last["content"] as JArray;
                        if (lastContent != null && lastContent.Count > 0 && (string)lastContent[0]["type"] != "text")
                        {
                            // Tool result blocks must follow tool_use directly; merge text is not needed here.
                        }
                        if (lastContent != null)
                        {
                            foreach (var b in blocks) lastContent.Add(b);
                            return;
                        }
                    }
                }
                messages.Add(new JObject { ["role"] = role, ["content"] = blocks });
            };

            foreach (var m in history)
            {
                if (m.Role == "user")
                {
                    var blocks = new JArray();
                    var images = new List<LlmAttachment>();
                    string combined = BuildUserContent(m, images);
                    if (!string.IsNullOrEmpty(combined) || images.Count == 0)
                        blocks.Add(new JObject { ["type"] = "text", ["text"] = combined });
                    foreach (var image in images)
                    {
                        string mime = string.IsNullOrWhiteSpace(image.MimeType) ? "image/png" : image.MimeType;
                        blocks.Add(new JObject
                        {
                            ["type"] = "image",
                            ["source"] = new JObject
                            {
                                ["type"] = "base64",
                                ["media_type"] = mime,
                                ["data"] = image.DataBase64 ?? ""
                            }
                        });
                    }
                    addMessage("user", blocks);
                }
                else if (m.Role == "assistant")
                {
                    var blocks = new JArray();
                    if (!string.IsNullOrEmpty(m.Content))
                        blocks.Add(new JObject { ["type"] = "text", ["text"] = m.Content });
                    if (m.ToolCalls != null)
                    {
                        foreach (var tc in m.ToolCalls)
                        {
                            JObject input;
                            try { input = JObject.Parse(string.IsNullOrWhiteSpace(tc.Arguments) ? "{}" : tc.Arguments); }
                            catch { input = new JObject(); }
                            blocks.Add(new JObject
                            {
                                ["type"] = "tool_use",
                                ["id"] = string.IsNullOrEmpty(tc.Id) ? "toolu_" + Guid.NewGuid().ToString("N").Substring(0, 12) : tc.Id,
                                ["name"] = tc.Name,
                                ["input"] = input
                            });
                        }
                    }
                    if (blocks.Count == 0)
                        blocks.Add(new JObject { ["type"] = "text", ["text"] = "" });
                    addMessage("assistant", blocks);
                }
                else if (m.Role == "tool")
                {
                    var blocks = new JArray();
                    blocks.Add(new JObject
                    {
                        ["type"] = "tool_result",
                        ["tool_use_id"] = m.ToolCallId ?? "",
                        ["content"] = m.Content ?? ""
                    });
                    addMessage("user", blocks);
                }
            }

            if (messages.Count == 0)
            {
                messages.Add(new JObject
                {
                    ["role"] = "user",
                    ["content"] = new JArray { new JObject { ["type"] = "text", ["text"] = "" } }
                });
            }

            var body = new JObject
            {
                ["model"] = provider.Model,
                ["max_tokens"] = config.MaxTokens,
                ["stream"] = true,
                ["system"] = systemPrompt,
                ["messages"] = messages
            };
            if (config.Temperature >= 0 && config.Temperature <= 1)
                body["temperature"] = config.Temperature;

            if (tools != null && tools.Count > 0)
            {
                var toolArray = new JArray();
                foreach (var tool in tools)
                {
                    toolArray.Add(new JObject
                    {
                        ["name"] = tool.Name,
                        ["description"] = tool.Description,
                        ["input_schema"] = tool.Parameters
                    });
                }
                body["tools"] = toolArray;
            }

            var url = BuildAnthropicUrl(provider.BaseUrl);
            using (var request = new HttpRequestMessage(HttpMethod.Post, url))
            {
                request.Headers.TryAddWithoutValidation("x-api-key", provider.ApiKey.Trim());
                request.Headers.TryAddWithoutValidation("anthropic-version", "2023-06-01");
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
                request.Headers.ExpectContinue = false;
                request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");

                using (var response = await SendAsync(request, cancellationToken))
                {
                    if (!response.IsSuccessStatusCode)
                        throw new ChatException(await BuildHttpErrorAsync(response));

                    var result = new StreamResult();
                    var text = new StringBuilder();
                    var reasoning = new StringBuilder();
                    var toolBlocks = new Dictionary<int, AnthropicToolAccumulator>();

                    using (cancellationToken.Register(() => SafeDispose(response)))
                    {
                        var stream = await response.Content.ReadAsStreamAsync();
                        using (var reader = new StreamReader(stream, Encoding.UTF8))
                        {
                            while (true)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                string line;
                                try { line = await reader.ReadLineAsync(); }
                                catch (Exception)
                                {
                                    if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                                    throw;
                                }
                                if (line == null) break;
                                line = line.Trim();
                                if (line.Length == 0 || !line.StartsWith("data:", StringComparison.Ordinal)) continue;
                                var payload = line.Substring(5).Trim();
                                if (payload.Length == 0) continue;

                                JObject evt;
                                try { evt = JObject.Parse(payload); }
                                catch { continue; }

                                var type = (string)evt["type"] ?? "";
                                if (type == "error")
                                {
                                    var err = evt["error"];
                                    var msg = err != null ? ((string)err["message"] ?? err.ToString(Formatting.None)) : "unknown error";
                                    throw new ChatException("Ошибка API: " + msg);
                                }
                                if (type == "message_start")
                                {
                                    var usage = evt["message"] != null ? evt["message"]["usage"] : null;
                                    if (usage != null && usage["input_tokens"] != null)
                                        result.Usage.PromptTokens = (int)usage["input_tokens"];
                                }
                                else if (type == "content_block_start")
                                {
                                    int index = (int)evt["index"];
                                    var block = evt["content_block"] as JObject;
                                    if (block == null) continue;
                                    var blockType = (string)block["type"] ?? "";
                                    if (blockType == "tool_use")
                                    {
                                        var acc = new AnthropicToolAccumulator
                                        {
                                            Id = (string)block["id"] ?? "",
                                            Name = (string)block["name"] ?? ""
                                        };
                                        var initialInput = block["input"] as JObject;
                                        if (initialInput != null && initialInput.Count > 0)
                                            acc.Arguments.Append(initialInput.ToString(Formatting.None));
                                        toolBlocks[index] = acc;
                                    }
                                    else if (blockType == "text")
                                    {
                                        var initialText = (string)block["text"];
                                        if (!string.IsNullOrEmpty(initialText))
                                        {
                                            text.Append(initialText);
                                            if (onText != null) onText(initialText);
                                        }
                                    }
                                }
                                else if (type == "content_block_delta")
                                {
                                    int index = (int)evt["index"];
                                    var delta = evt["delta"] as JObject;
                                    if (delta == null) continue;
                                    var deltaType = (string)delta["type"] ?? "";
                                    if (deltaType == "text_delta")
                                    {
                                        var piece = (string)delta["text"] ?? "";
                                        if (piece.Length > 0)
                                        {
                                            text.Append(piece);
                                            if (onText != null) onText(piece);
                                        }
                                    }
                                    else if (deltaType == "thinking_delta")
                                    {
                                        var piece = (string)delta["thinking"] ?? "";
                                        if (piece.Length > 0)
                                        {
                                            reasoning.Append(piece);
                                            if (onReasoning != null) onReasoning(piece);
                                        }
                                    }
                                    else if (deltaType == "input_json_delta")
                                    {
                                        AnthropicToolAccumulator acc;
                                        if (toolBlocks.TryGetValue(index, out acc))
                                        {
                                            var partial = (string)delta["partial_json"] ?? "";
                                            acc.Arguments.Append(partial);
                                        }
                                    }
                                }
                                else if (type == "message_delta")
                                {
                                    var delta = evt["delta"] as JObject;
                                    if (delta != null && (string)delta["stop_reason"] != null)
                                    {
                                        result.FinishReason = (string)delta["stop_reason"];
                                        result.SawFinishReason = true;
                                    }
                                    var usage = evt["usage"] as JObject;
                                    if (usage != null && usage["output_tokens"] != null)
                                        result.Usage.CompletionTokens = (int)usage["output_tokens"];
                                }
                                else if (type == "message_stop")
                                {
                                    result.SawDone = true;
                                    break;
                                }
                            }
                        }
                    }

                    result.Content = text.ToString();
                    result.Reasoning = reasoning.ToString();
                    result.EndedCleanly = result.SawDone || result.SawFinishReason;
                    var indices = new List<int>(toolBlocks.Keys);
                    indices.Sort();
                    foreach (var index in indices)
                    {
                        var acc = toolBlocks[index];
                        if (string.IsNullOrWhiteSpace(acc.Name)) continue;
                        var args = acc.Arguments.ToString().Trim();
                        if (args.Length == 0) args = "{}";
                        result.ToolCalls.Add(new ToolCall
                        {
                            Id = string.IsNullOrWhiteSpace(acc.Id) ? "toolu_" + Guid.NewGuid().ToString("N").Substring(0, 12) : acc.Id,
                            Name = acc.Name.Trim(),
                            Arguments = args
                        });
                    }
                    return result;
                }
            }
        }

        private class AnthropicToolAccumulator
        {
            public string Id = "";
            public string Name = "";
            public readonly StringBuilder Arguments = new StringBuilder();
        }

        // ------------------------------------------------------------------
        // Shared HTTP helpers
        // ------------------------------------------------------------------

        private static async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            try
            {
                return await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                if (!cancellationToken.IsCancellationRequested)
                    throw new ChatException("Превышен таймаут запроса к API.");
                throw;
            }
            catch (Exception ex)
            {
                throw new ChatException("Не удалось подключиться к API (" + request.RequestUri + "): " + ex.Message, ex);
            }
        }

        private static void SafeDispose(IDisposable disposable)
        {
            try { disposable.Dispose(); } catch { }
        }

        private static async Task<string> BuildHttpErrorAsync(HttpResponseMessage response)
        {
            var status = "HTTP " + (int)response.StatusCode + " " + response.ReasonPhrase;
            string body = "";
            try { body = await response.Content.ReadAsStringAsync(); } catch { }
            if (!string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    var obj = JObject.Parse(body);
                    var err = obj["error"];
                    string message = null;
                    if (err != null)
                    {
                        if (err.Type == JTokenType.String) message = (string)err;
                        else if (err["message"] != null) message = (string)err["message"];
                        else message = err.ToString(Formatting.None);
                    }
                    else if (obj["message"] != null)
                    {
                        message = (string)obj["message"];
                    }
                    if (!string.IsNullOrWhiteSpace(message))
                        return "Ошибка API (" + status + "): " + message;
                }
                catch { }
                if (body.Length > 600) body = body.Substring(0, 600) + "…";
                return "Ошибка API (" + status + "): " + body;
            }
            return "Ошибка API (" + status + ").";
        }
    }
}
