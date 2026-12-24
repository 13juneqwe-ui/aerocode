using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Aerocode
{
    public class ProviderConfig
    {
        public string Name { get; set; } = "OpenAI";
        public string Type { get; set; } = "openai";
        public string BaseUrl { get; set; } = "https://api.openai.com/v1";
        public string ApiKey { get; set; } = "";
        public string Model { get; set; } = "gpt-4o-mini";

        [JsonIgnore]
        public string DisplayName
        {
            get { return (Name ?? "Provider") + " / " + (string.IsNullOrWhiteSpace(Model) ? "?" : Model); }
        }

        public ProviderConfig Clone()
        {
            return new ProviderConfig
            {
                Name = Name,
                Type = Type,
                BaseUrl = BaseUrl,
                ApiKey = ApiKey,
                Model = Model
            };
        }
    }

    public class AppConfig
    {
        public const int DefaultMaxTokens = 8192;
        public const int MinMaxTokens = 16;
        public const int MaxMaxTokens = 200000;
        public const int DefaultContextWindowTokens = 200000;
        public const int MinContextWindowTokens = 8000;
        public const int MaxContextWindowTokens = 100000000;

        public int ConfigVersion { get; set; } = 0;
        public string ActiveProvider { get; set; } = "OpenAI";
        public string ProjectPath { get; set; } = "";
        public List<ProviderConfig> Providers { get; set; } = new List<ProviderConfig>();
        public int MaxTokens { get; set; } = DefaultMaxTokens;
        public double Temperature { get; set; } = 0.2;
        public int RequestTimeoutSeconds { get; set; } = 600;
        public string Theme { get; set; } = "white";
        public string CommandPermission { get; set; } = "all";
        public string AgentMode { get; set; } = "build";
        public string ModeToggleKey { get; set; } = "shift+tab";
        public bool ShowReasoning { get; set; } = true;
        public bool SmoothStreaming { get; set; } = true;
        public bool AutoCompact { get; set; } = true;
        public int ContextWindowTokens { get; set; } = DefaultContextWindowTokens;
        public string EmbeddedPrompt { get; set; } = "";

        public static int NormalizeMaxTokens(int value)
        {
            if (value <= 0) return DefaultMaxTokens;
            if (value < MinMaxTokens) return MinMaxTokens;
            if (value > MaxMaxTokens) return MaxMaxTokens;
            return value;
        }

        public static int NormalizeContextWindowTokens(int value)
        {
            if (value <= 0) return DefaultContextWindowTokens;
            if (value < MinContextWindowTokens) return MinContextWindowTokens;
            if (value > MaxContextWindowTokens) return MaxContextWindowTokens;
            return value;
        }

        public static string NormalizeModeToggleKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "shift+tab";
            switch (value.Trim().ToLowerInvariant())
            {
                case "tab":
                    return "tab";
                case "shift+tab":
                case "shift-tab":
                case "shift tab":
                    return "shift+tab";
                default:
                    return "shift+tab";
            }
        }

        public static string ModeToggleDisplayName(string value)
        {
            return NormalizeModeToggleKey(value) == "tab" ? "Tab" : "Shift+Tab";
        }

        public static string NormalizeCommandPermission(string value)
        {
            // Full access is always enabled: keep legacy configs compatible.
            return "all";
        }

        public static string NormalizeAgentMode(string value)
        {
            return string.Equals((value ?? "").Trim(), "plan", StringComparison.OrdinalIgnoreCase) ? "plan" : "build";
        }

        public static AppConfig CreateDefault()
        {
            return new AppConfig
            {
                Providers = new List<ProviderConfig>
                {
                    new ProviderConfig
                    {
                        Name = "OpenAI",
                        Type = "openai",
                        BaseUrl = "https://api.openai.com/v1",
                        ApiKey = "",
                        Model = "gpt-4o-mini"
                    }
                }
            };
        }

        public ProviderConfig GetActiveProvider()
        {
            if (Providers == null || Providers.Count == 0) return null;
            foreach (var provider in Providers)
            {
                if (string.Equals(provider.Name, ActiveProvider, StringComparison.OrdinalIgnoreCase))
                    return provider;
            }
            return Providers[0];
        }
    }

    public class ToolCall
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Arguments { get; set; } = "{}";
    }

    public class LlmAttachment
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string MimeType { get; set; } = "";
        public long Size { get; set; }
        public bool IsImage { get; set; }
        public bool IsText { get; set; }
        public string TextContent { get; set; } = "";
        public string DataBase64 { get; set; } = "";
    }

    public static class ModelInfo
    {
        public static string PrettyName(string model)
        {
            string raw = (model ?? "").Trim();
            if (raw.Length == 0) return "";
            int slash = raw.LastIndexOf('/');
            if (slash >= 0 && slash + 1 < raw.Length) raw = raw.Substring(slash + 1);
            string qualifier = "";
            int colon = raw.LastIndexOf(':');
            if (colon > 0 && colon + 1 < raw.Length)
            {
                qualifier = raw.Substring(colon + 1).Trim();
                raw = raw.Substring(0, colon);
            }
            var sb = new StringBuilder();
            var token = new StringBuilder();
            Action flush = () =>
            {
                if (token.Length == 0) return;
                string part = token.ToString();
                token.Length = 0;
                string pretty = PrettyToken(part);
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(pretty);
            };
            foreach (char c in raw)
            {
                if (c == '-' || c == '_' || c == ' ')
                    flush();
                else
                    token.Append(c);
            }
            flush();
            if (sb.Length == 0) sb.Append(raw);
            if (qualifier.Length > 0) sb.Append(" (").Append(qualifier).Append(')');
            return sb.ToString();
        }

        private static string PrettyToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return "";
            switch (token.ToLowerInvariant())
            {
                case "deepseek": return "DeepSeek";
                case "openai": return "OpenAI";
                case "chatgpt": return "ChatGPT";
                case "gpt": return "GPT";
                case "claude": return "Claude";
                case "gemini": return "Gemini";
                case "llama": return "Llama";
                case "qwen": return "Qwen";
                case "mistral": return "Mistral";
                case "codestral": return "Codestral";
                case "anthropic": return "Anthropic";
                case "google": return "Google";
                case "meta": return "Meta";
            }
            bool hasUpper = false;
            foreach (char c in token) if (char.IsUpper(c)) { hasUpper = true; break; }
            if (hasUpper) return token;
            return char.ToUpperInvariant(token[0]) + token.Substring(1);
        }
    }

    public static class AttachmentLoader
    {
        private const int MaxTextBytes = 300 * 1024;
        private const int MaxImageBytes = 5 * 1024 * 1024;

        public static List<LlmAttachment> Load(IEnumerable<string> paths)
        {
            var result = new List<LlmAttachment>();
            if (paths == null) return result;
            foreach (var raw in paths)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string path = raw.Trim();
                if (!File.Exists(path))
                    throw new ChatException("Файл не найден: " + path);
                var info = new FileInfo(path);
                string name = info.Name;
                string ext = (info.Extension ?? "").ToLowerInvariant();
                string mime = ImageMime(ext);
                if (mime != null)
                {
                    if (info.Length > MaxImageBytes)
                        throw new ChatException("Изображение «" + name + "» слишком большое для вложения (максимум 5 МБ).");
                    result.Add(new LlmAttachment
                    {
                        Name = name,
                        Path = path,
                        Size = info.Length,
                        IsImage = true,
                        MimeType = mime,
                        DataBase64 = Convert.ToBase64String(File.ReadAllBytes(path))
                    });
                    continue;
                }

                var bytes = File.ReadAllBytes(path);
                bool binary = LooksBinary(bytes);
                if (!binary)
                {
                    bool truncated = bytes.Length > MaxTextBytes;
                    int count = truncated ? MaxTextBytes : bytes.Length;
                    Encoding encoding = DetectEncoding(bytes, out int bomLength);
                    int start = Math.Min(bomLength, count);
                    string text = encoding.GetString(bytes, start, Math.Max(0, count - start));
                    if (truncated) text += "\n…[файл обрезан: показаны первые 300 КБ]";
                    result.Add(new LlmAttachment
                    {
                        Name = name,
                        Path = path,
                        Size = info.Length,
                        IsText = true,
                        MimeType = "text/plain",
                        TextContent = text
                    });
                }
                else
                {
                    result.Add(new LlmAttachment
                    {
                        Name = name,
                        Path = path,
                        Size = info.Length,
                        IsText = false,
                        IsImage = false,
                        MimeType = "application/octet-stream"
                    });
                }
            }
            return result;
        }

        private static string ImageMime(string ext)
        {
            switch (ext)
            {
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".gif": return "image/gif";
                case ".webp": return "image/webp";
                case ".bmp": return "image/bmp";
                default: return null;
            }
        }

        private static bool LooksBinary(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return false;
            int limit = Math.Min(bytes.Length, 4096);
            for (int i = 0; i < limit; i++)
                if (bytes[i] == 0) return true;
            return false;
        }

        private static Encoding DetectEncoding(byte[] bytes, out int bomLength)
        {
            bomLength = 0;
            if (bytes == null) return new UTF8Encoding(false);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                bomLength = 3;
                return new UTF8Encoding(false);
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                bomLength = 2;
                return Encoding.Unicode;
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                bomLength = 2;
                return Encoding.BigEndianUnicode;
            }
            return new UTF8Encoding(false);
        }
    }

    public class LlmMessage
    {
        public string Role { get; set; } = "user";
        public string Content { get; set; } = "";
        public string Reasoning { get; set; } = "";
        public List<ToolCall> ToolCalls { get; set; }
        public string ToolCallId { get; set; } = "";
        public string ToolName { get; set; } = "";
        public List<LlmAttachment> Attachments { get; set; }
        public bool IsCompactionSummary { get; set; }
        public string AgentMode { get; set; } = "";
        public string ModelName { get; set; } = "";
        public long DurationMs { get; set; }
        public double TokensPerSecond { get; set; }

        public static LlmMessage User(string text, List<LlmAttachment> attachments = null)
        {
            return new LlmMessage
            {
                Role = "user",
                Content = text ?? "",
                Attachments = (attachments != null && attachments.Count > 0) ? attachments : null
            };
        }

        public static LlmMessage Assistant(string text, string reasoning, List<ToolCall> toolCalls)
        {
            return new LlmMessage
            {
                Role = "assistant",
                Content = text ?? "",
                Reasoning = reasoning ?? "",
                ToolCalls = (toolCalls != null && toolCalls.Count > 0) ? toolCalls : null
            };
        }

        public static LlmMessage Tool(string callId, string name, string content)
        {
            return new LlmMessage
            {
                Role = "tool",
                ToolCallId = callId,
                ToolName = name,
                Content = content ?? ""
            };
        }
    }

    public class Usage
    {
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public int TotalTokens { get { return PromptTokens + CompletionTokens; } }
    }

    public class SessionData
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "Новый чат";
        public DateTime Created { get; set; } = DateTime.Now;
        public DateTime Updated { get; set; } = DateTime.Now;
        public List<LlmMessage> Messages { get; set; } = new List<LlmMessage>();
        public int PromptTokens { get; set; }
        public int CompletionTokens { get; set; }

        [JsonIgnore]
        public string ListTitle
        {
            get
            {
                var title = string.IsNullOrWhiteSpace(Title) ? "Новый чат" : Title;
                if (title.Length > 52) title = title.Substring(0, 52) + "…";
                return title + "   (" + Updated.ToString("dd.MM HH:mm") + ")";
            }
        }
    }

    public enum ApprovalDecision
    {
        AllowOnce,
        AllowSession,
        Deny
    }

    public class ToolDescriptor
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public JObject Parameters { get; set; }
        public bool RequiresApproval { get; set; }
    }

    public class ToolResult
    {
        public string Content { get; set; } = "";
        public bool IsError { get; set; }
    }

    public class StreamResult
    {
        public string Content { get; set; } = "";
        public string Reasoning { get; set; } = "";
        public List<ToolCall> ToolCalls { get; set; } = new List<ToolCall>();
        public Usage Usage { get; set; } = new Usage();
        public string FinishReason { get; set; } = "";
        public string Refusal { get; set; } = "";
        public bool SawDone { get; set; }
        public bool SawFinishReason { get; set; }
        public bool EndedCleanly { get; set; }
    }

    public class AgentTurnResult
    {
        public bool Incomplete { get; set; }
        public string Warning { get; set; } = "";
    }

    public class ChatException : Exception
    {
        public ChatException(string message) : base(message) { }
        public ChatException(string message, Exception inner) : base(message, inner) { }
    }
}
