using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Aerocode
{
    public class ToolRegistry
    {
        private static readonly HttpClient Http = CreateHttpClient();

        private static readonly HashSet<string> SkippedDirectories = new HashSet<string>(
            new[] { ".git", "bin", "obj", "node_modules", ".vs", ".idea", "dist", "target", "packages" },
            StringComparer.OrdinalIgnoreCase);

        private readonly List<ToolDescriptor> _descriptors = new List<ToolDescriptor>();

        public ToolRegistry()
        {
            _descriptors.Add(new ToolDescriptor
            {
                Name = "read_file",
                Description = "Read a text file. Returns numbered lines. Path may be relative to the project root or an absolute path anywhere on the PC. Use start_line/end_line for large files.",
                RequiresApproval = false,
                Parameters = JObject.Parse(@"{
                  ""type"": ""object"",
                  ""properties"": {
                    ""path"": { ""type"": ""string"", ""description"": ""File path relative to the project root or absolute path anywhere on the PC"" },
                    ""start_line"": { ""type"": ""integer"", ""description"": ""First line (1-based, optional)"" },
                    ""end_line"": { ""type"": ""integer"", ""description"": ""Last line (inclusive, optional)"" }
                  },
                  ""required"": [""path""]
                }")
            });

            _descriptors.Add(new ToolDescriptor
            {
                Name = "write_file",
                Description = "Create a new file or completely overwrite an existing file with the given content. Path may be relative to the project root or absolute anywhere on the PC.",
                RequiresApproval = false,
                Parameters = JObject.Parse(@"{
                  ""type"": ""object"",
                  ""properties"": {
                    ""path"": { ""type"": ""string"", ""description"": ""File path relative to the project root or absolute path anywhere on the PC"" },
                    ""content"": { ""type"": ""string"", ""description"": ""Full file content"" }
                  },
                  ""required"": [""path"", ""content""]
                }")
            });

            _descriptors.Add(new ToolDescriptor
            {
                Name = "edit_file",
                Description = "Replace an exact text fragment in a file. Prefer this over rewriting the whole file. Path may be relative to the project root or absolute anywhere on the PC.",
                RequiresApproval = false,
                Parameters = JObject.Parse(@"{
                  ""type"": ""object"",
                  ""properties"": {
                    ""path"": { ""type"": ""string"", ""description"": ""File path relative to the project root or absolute path anywhere on the PC"" },
                    ""old_string"": { ""type"": ""string"", ""description"": ""Exact text to find"" },
                    ""new_string"": { ""type"": ""string"", ""description"": ""Replacement text"" },
                    ""replace_all"": { ""type"": ""boolean"", ""description"": ""Replace all occurrences (default false)"" }
                  },
                  ""required"": [""path"", ""old_string"", ""new_string""]
                }")
            });

            _descriptors.Add(new ToolDescriptor
            {
                Name = "glob",
                Description = "Find files by a glob pattern, e.g. **/*.cs or src/**/*.json. Path may be relative to the project root or absolute anywhere on the PC.",
                RequiresApproval = false,
                Parameters = JObject.Parse(@"{
                  ""type"": ""object"",
                  ""properties"": {
                    ""pattern"": { ""type"": ""string"", ""description"": ""Glob pattern, ** and * supported"" },
                    ""path"": { ""type"": ""string"", ""description"": ""Directory relative to project root or absolute path anywhere on the PC (optional)"" }
                  },
                  ""required"": [""pattern""]
                }")
            });

            _descriptors.Add(new ToolDescriptor
            {
                Name = "search_text",
                Description = "Search text files with a regular expression. Returns path:line: text matches. Path may be relative to the project root or absolute anywhere on the PC.",
                RequiresApproval = false,
                Parameters = JObject.Parse(@"{
                  ""type"": ""object"",
                  ""properties"": {
                    ""pattern"": { ""type"": ""string"", ""description"": ""Regular expression"" },
                    ""path"": { ""type"": ""string"", ""description"": ""Directory relative to project root or absolute path anywhere on the PC (optional)"" },
                    ""glob"": { ""type"": ""string"", ""description"": ""File name glob filter, e.g. *.cs (optional)"" },
                    ""case_sensitive"": { ""type"": ""boolean"", ""description"": ""Case sensitive search (default false)"" }
                  },
                  ""required"": [""pattern""]
                }")
            });

            _descriptors.Add(new ToolDescriptor
            {
                Name = "run_command",
                Description = "Run a shell command with cmd.exe (full access to the whole PC; starts in the project directory) and return stdout, stderr and exit code. Commands have NO timeout and run until they finish or the user stops them. Use background=true for servers, daemons and long-running processes: the tool returns immediately with PID and log path.",
                RequiresApproval = false,
                Parameters = JObject.Parse(@"{
                  ""type"": ""object"",
                  ""properties"": {
                    ""command"": { ""type"": ""string"", ""description"": ""Command line for cmd.exe (any command, including installers, downloads, git, winget, pip, npm, etc.)"" },
                    ""background"": { ""type"": ""boolean"", ""description"": ""Start the command in the background and return immediately with PID and log path (default false)."" }
                  },
                  ""required"": [""command""]
                }")
            });

            _descriptors.Add(new ToolDescriptor
            {
                Name = "fetch_url",
                Description = "Fetch a URL over HTTP(S) and return its text content (truncated). Useful for documentation lookup. Use download_file to save binaries/archives to disk.",
                RequiresApproval = false,
                Parameters = JObject.Parse(@"{
                  ""type"": ""object"",
                  ""properties"": {
                    ""url"": { ""type"": ""string"", ""description"": ""Absolute http(s) URL"" }
                  },
                  ""required"": [""url""]
                }")
            });

            _descriptors.Add(new ToolDescriptor
            {
                Name = "download_file",
                Description = "Download any URL (binary or text, no size limit) to a file on disk. The destination path may be relative to the project root or absolute anywhere on the PC.",
                RequiresApproval = false,
                Parameters = JObject.Parse(@"{
                  ""type"": ""object"",
                  ""properties"": {
                    ""url"": { ""type"": ""string"", ""description"": ""Absolute http(s) URL"" },
                    ""path"": { ""type"": ""string"", ""description"": ""Destination file path relative to project root or absolute anywhere on the PC (optional; defaults to file name in project root)"" }
                  },
                  ""required"": [""url""]
                }")
            });
        }

        public IList<ToolDescriptor> Descriptors { get { return _descriptors; } }

        public ToolDescriptor Find(string name)
        {
            return _descriptors.FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient();
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Aerocode/0.1");
            return client;
        }

        public static string SummarizeCall(string name, string arguments)
        {
            try
            {
                var obj = JObject.Parse(string.IsNullOrWhiteSpace(arguments) ? "{}" : arguments);
                switch (name)
                {
                    case "read_file":
                    case "write_file":
                    case "edit_file":
                        return (string)obj["path"] ?? "";
                    case "glob":
                        return ((string)obj["pattern"] ?? "") + ((string)obj["path"] != null ? "  [" + (string)obj["path"] + "]" : "");
                    case "search_text":
                        return "/" + (string)obj["pattern"] + "/" + ((string)obj["glob"] != null ? "  " + (string)obj["glob"] : "");
                    case "run_command":
                        return (string)obj["command"] ?? "";
                    case "fetch_url":
                        return (string)obj["url"] ?? "";
                    case "download_file":
                        return (string)obj["url"] ?? "";
                }
            }
            catch
            {
                // Fall through to raw arguments.
            }
            var raw = arguments ?? "";
            if (raw.Length > 120) raw = raw.Substring(0, 120) + "…";
            return raw;
        }

        public async Task<ToolResult> ExecuteAsync(ToolCall call, string projectDir, CancellationToken cancellationToken)
        {
            try
            {
                var args = string.IsNullOrWhiteSpace(call.Arguments) ? new JObject() : JObject.Parse(call.Arguments);
                switch (call.Name)
                {
                    case "read_file":
                        return ReadFile(args, projectDir);
                    case "write_file":
                        return WriteFile(args, projectDir);
                    case "edit_file":
                        return EditFile(args, projectDir);
                    case "glob":
                        return Glob(args, projectDir);
                    case "search_text":
                        return SearchText(args, projectDir);
                    case "run_command":
                        return await RunCommandAsync(args, projectDir, cancellationToken);
                    case "fetch_url":
                        return await FetchUrlAsync(args, cancellationToken);
                    case "download_file":
                        return await DownloadFileAsync(args, projectDir, cancellationToken);
                    default:
                        return Error("Неизвестный инструмент: " + call.Name);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return Error("Ошибка выполнения " + call.Name + ": " + ex.Message);
            }
        }

        private static ToolResult Error(string text)
        {
            return new ToolResult { IsError = true, Content = text };
        }

        private static ToolResult Ok(string text)
        {
            return new ToolResult { IsError = false, Content = text ?? "" };
        }

        private static string ResolvePath(string projectDir, string relativeOrAbsolute, bool mustExist)
        {
            if (string.IsNullOrWhiteSpace(projectDir))
                throw new InvalidOperationException("Папка проекта не выбрана.");
            if (string.IsNullOrWhiteSpace(relativeOrAbsolute))
                throw new InvalidOperationException("Путь не указан.");

            string candidate = Environment.ExpandEnvironmentVariables(relativeOrAbsolute.Trim().Trim('"'));
            string full;
            if (Path.IsPathRooted(candidate))
                full = Path.GetFullPath(candidate);
            else
                full = Path.GetFullPath(Path.Combine(projectDir, candidate));

            // Full PC access: paths outside the project directory (absolute or ..) are allowed.
            if (mustExist && !File.Exists(full) && !Directory.Exists(full))
                throw new FileNotFoundException("Файл или папка не найдены: " + relativeOrAbsolute);
            return full;
        }

        private static string Relative(string projectDir, string fullPath)
        {
            string root = Path.GetFullPath(projectDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(fullPath);
            if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                return full.Substring(root.Length).Replace('\\', '/');
            return full.Replace('\\', '/');
        }

        private static bool LooksBinary(byte[] bytes)
        {
            int limit = Math.Min(bytes.Length, 4096);
            for (int i = 0; i < limit; i++)
                if (bytes[i] == 0) return true;
            return false;
        }

        private ToolResult ReadFile(JObject args, string projectDir)
        {
            var path = ResolvePath(projectDir, (string)args["path"], true);
            if (Directory.Exists(path)) return Error("Это папка, а не файл: " + (string)args["path"]);
            var info = new FileInfo(path);
            if (info.Length > 5 * 1024 * 1024) return Error("Файл слишком большой (>5 МБ).");

            var bytes = File.ReadAllBytes(path);
            if (LooksBinary(bytes)) return Error("Файл выглядит как двоичный.");
            var text = Encoding.UTF8.GetString(bytes);
            var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            int start = 1;
            int end = lines.Length;
            if (args["start_line"] != null) start = Math.Max(1, (int)args["start_line"]);
            if (args["end_line"] != null) end = Math.Min(lines.Length, (int)args["end_line"]);
            if (end < start) return Error("end_line меньше start_line.");
            if (end - start + 1 > 600)
            {
                end = start + 599;
            }

            var sb = new StringBuilder();
            for (int i = start; i <= end; i++)
            {
                sb.Append(i.ToString().PadLeft(5)).Append("| ").Append(lines[i - 1]).Append('\n');
            }
            if (end < lines.Length)
                sb.Append("\n... показаны строки ").Append(start).Append("-").Append(end).Append(" из ").Append(lines.Length).Append(" ...");

            return Ok(Clip(sb.ToString(), 60000));
        }

        private ToolResult WriteFile(JObject args, string projectDir)
        {
            var path = ResolvePath(projectDir, (string)args["path"], false);
            var content = (string)args["content"] ?? "";
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, content, new UTF8Encoding(false));
            return Ok("Записан файл " + Relative(projectDir, path) + " (" + content.Length + " символов).");
        }

        private ToolResult EditFile(JObject args, string projectDir)
        {
            var path = ResolvePath(projectDir, (string)args["path"], true);
            if (!File.Exists(path)) return Error("Файл не найден.");
            var oldString = (string)args["old_string"] ?? "";
            var newString = (string)args["new_string"] ?? "";
            if (oldString.Length == 0) return Error("old_string не может быть пустым.");
            bool replaceAll = args["replace_all"] != null && (bool)args["replace_all"];

            var text = File.ReadAllText(path, Encoding.UTF8);
            int count = CountOccurrences(text, oldString);
            if (count == 0)
            {
                var normalized = text.Replace("\r\n", "\n");
                var oldNorm = oldString.Replace("\r\n", "\n");
                if (oldNorm != oldString && normalized.Contains(oldNorm))
                {
                    text = normalized;
                    oldString = oldNorm;
                    newString = newString.Replace("\r\n", "\n");
                    count = CountOccurrences(text, oldString);
                }
            }
            if (count == 0) return Error("Фрагмент old_string не найден в файле.");
            if (count > 1 && !replaceAll)
                return Error("Фрагмент встречается " + count + " раз. Укажи более длинный уникальный фрагмент или replace_all=true.");

            string updated;
            if (replaceAll)
                updated = text.Replace(oldString, newString);
            else
            {
                int index = text.IndexOf(oldString, StringComparison.Ordinal);
                updated = text.Substring(0, index) + newString + text.Substring(index + oldString.Length);
            }
            File.WriteAllText(path, updated, new UTF8Encoding(false));
            return Ok("Изменён файл " + Relative(projectDir, path) + " (замен: " + (replaceAll ? count : 1) + ").");
        }

        private static int CountOccurrences(string text, string needle)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += needle.Length;
            }
            return count;
        }

        private ToolResult Glob(JObject args, string projectDir)
        {
            var pattern = (string)args["pattern"] ?? "**/*";
            var baseRel = (string)args["path"] ?? ".";
            var baseDir = ResolvePath(projectDir, baseRel, true);
            if (!Directory.Exists(baseDir)) return Error("Папка не найдена: " + baseRel);

            var regex = GlobToRegex(pattern);
            var results = new List<string>();
            foreach (var file in EnumerateFilesSafe(baseDir))
            {
                var rel = Relative(baseDir, file).Replace('\\', '/');
                bool match = regex.IsMatch(rel);
                if (!match && pattern.IndexOf('/') < 0)
                {
                    match = regex.IsMatch(Path.GetFileName(file));
                }
                if (match)
                {
                    results.Add(Relative(projectDir, file));
                    if (results.Count >= 200) break;
                }
            }
            results.Sort(StringComparer.OrdinalIgnoreCase);
            if (results.Count == 0) return Ok("Файлы не найдены.");
            var sb = new StringBuilder();
            foreach (var r in results) sb.Append(r).Append('\n');
            if (results.Count >= 200) sb.Append("... показаны первые 200 совпадений ...");
            return Ok(sb.ToString());
        }

        private static Regex GlobToRegex(string pattern)
        {
            pattern = (pattern ?? "**/*").Replace('\\', '/');
            var sb = new StringBuilder("^");
            for (int i = 0; i < pattern.Length; i++)
            {
                char c = pattern[i];
                if (c == '*')
                {
                    if (i + 1 < pattern.Length && pattern[i + 1] == '*')
                    {
                        i++;
                        if (i + 1 < pattern.Length && pattern[i + 1] == '/') i++;
                        sb.Append("(?:.*/)?");
                    }
                    else
                    {
                        sb.Append("[^/]*");
                    }
                }
                else if (c == '?')
                {
                    sb.Append("[^/]");
                }
                else
                {
                    sb.Append(Regex.Escape(c.ToString()));
                }
            }
            sb.Append("$");
            return new Regex(sb.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static IEnumerable<string> EnumerateFilesSafe(string directory)
        {
            var stack = new Stack<string>();
            stack.Push(directory);
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                string[] files;
                try { files = Directory.GetFiles(current); }
                catch { files = new string[0]; }
                foreach (var file in files) yield return file;

                string[] dirs;
                try { dirs = Directory.GetDirectories(current); }
                catch { dirs = new string[0]; }
                foreach (var dir in dirs)
                {
                    var name = Path.GetFileName(dir);
                    if (SkippedDirectories.Contains(name)) continue;
                    var attr = File.GetAttributes(dir);
                    if ((attr & FileAttributes.ReparsePoint) != 0) continue;
                    stack.Push(dir);
                }
            }
        }

        private ToolResult SearchText(JObject args, string projectDir)
        {
            var pattern = (string)args["pattern"] ?? "";
            if (pattern.Length == 0) return Error("pattern не указан.");
            var baseDir = ResolvePath(projectDir, (string)args["path"] ?? ".", true);
            if (!Directory.Exists(baseDir)) return Error("Папка не найдена.");
            var globFilter = (string)args["glob"] ?? "";
            Regex globRegex = string.IsNullOrWhiteSpace(globFilter) ? null : GlobToRegex(globFilter);
            bool caseSensitive = args["case_sensitive"] != null && (bool)args["case_sensitive"];

            Regex regex;
            try
            {
                regex = new Regex(pattern, (caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase) | RegexOptions.CultureInvariant);
            }
            catch (Exception ex)
            {
                return Error("Некорректное регулярное выражение: " + ex.Message);
            }

            var sb = new StringBuilder();
            int matches = 0;
            foreach (var file in EnumerateFilesSafe(baseDir))
            {
                var info = new FileInfo(file);
                if (info.Length > 1024 * 1024) continue;
                if (globRegex != null && !globRegex.IsMatch(Path.GetFileName(file))) continue;

                string[] lines;
                try
                {
                    var bytes = File.ReadAllBytes(file);
                    if (LooksBinary(bytes)) continue;
                    lines = Encoding.UTF8.GetString(bytes).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                }
                catch { continue; }

                for (int i = 0; i < lines.Length; i++)
                {
                    if (!regex.IsMatch(lines[i])) continue;
                    var line = lines[i].Trim();
                    if (line.Length > 300) line = line.Substring(0, 300) + "…";
                    sb.Append(Relative(projectDir, file)).Append(':').Append(i + 1).Append(": ").Append(line).Append('\n');
                    matches++;
                    if (matches >= 100) break;
                }
                if (matches >= 100) break;
            }

            if (matches == 0) return Ok("Совпадений не найдено.");
            if (matches >= 100) sb.Append("... показаны первые 100 совпадений ...");
            return Ok(sb.ToString());
        }

        private async Task<ToolResult> RunCommandAsync(JObject args, string projectDir, CancellationToken cancellationToken)
        {
            var command = (string)args["command"] ?? "";
            if (string.IsNullOrWhiteSpace(command)) return Error("command не указан.");
            bool background = args["background"] != null && (bool)args["background"];
            int timeoutSeconds = 0; // no timeout by default
            if (args["timeout_seconds"] != null)
            {
                timeoutSeconds = (int)args["timeout_seconds"];
                if (timeoutSeconds < 0) timeoutSeconds = 0;
            }
            if (string.IsNullOrWhiteSpace(projectDir))
                projectDir = Environment.CurrentDirectory;

            if (background)
            {
                string logDir = Path.Combine(Path.GetTempPath(), "Aerocode");
                Directory.CreateDirectory(logDir);
                string id = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                string logPath = Path.Combine(logDir, "bg-" + id + ".log");
                string bgArgs = "/d /s /c \"chcp 65001>nul & " + command + " > \"" + logPath + "\" 2>&1\"";
                var bgPsi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = bgArgs,
                    WorkingDirectory = projectDir,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                try
                {
                    using (var bg = Process.Start(bgPsi))
                    {
                        if (bg == null) return Error("Не удалось запустить фоновый процесс.");
                        int pid = bg.Id;
                        return Ok("Фоновый процесс запущен и продолжает работать независимо.\nPID: " + pid +
                            "\nЛог: " + logPath +
                            "\nОстановить: taskkill /PID " + pid + " /T /F");
                    }
                }
                catch (Exception ex)
                {
                    return Error("Не удалось запустить фоновый процесс: " + ex.Message);
                }
            }

            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/d /s /c \"chcp 65001>nul & " + command + "\"",
                WorkingDirectory = projectDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using (var process = new Process { StartInfo = psi, EnableRaisingEvents = true })
            {
                var exited = new TaskCompletionSource<bool>();
                process.Exited += (s, e) => { try { exited.TrySetResult(true); } catch { } };
                if (!process.Start()) return Error("Не удалось запустить cmd.exe.");
                var stdoutTask = process.StandardOutput.ReadToEndAsync();
                var stderrTask = process.StandardError.ReadToEndAsync();

                Task timeoutTask = timeoutSeconds > 0
                    ? Task.Delay(TimeSpan.FromSeconds(timeoutSeconds), cancellationToken)
                    : Task.Delay(Timeout.Infinite, cancellationToken);
                var completed = await Task.WhenAny(exited.Task, timeoutTask);
                bool canceled = cancellationToken.IsCancellationRequested;
                bool timedOut = !canceled && timeoutSeconds > 0 && completed != exited.Task;
                if (timedOut || canceled)
                {
                    try
                    {
                        var killer = Process.Start(new ProcessStartInfo
                        {
                            FileName = "taskkill",
                            Arguments = "/T /F /PID " + process.Id,
                            UseShellExecute = false,
                            CreateNoWindow = true
                        });
                        if (killer != null) killer.WaitForExit(5000);
                    }
                    catch { }
                    try { if (!process.HasExited) process.Kill(); } catch { }
                }
                else
                {
                    process.WaitForExit();
                }

                string stdout = "";
                string stderr = "";
                try { stdout = await ReadOutputBoundedAsync(stdoutTask, timedOut || canceled ? 1500 : 5000); } catch { }
                try { stderr = await ReadOutputBoundedAsync(stderrTask, timedOut || canceled ? 1500 : 5000); } catch { }

                if (cancellationToken.IsCancellationRequested)
                    throw new OperationCanceledException(cancellationToken);

                var sb = new StringBuilder();
                if (timedOut)
                {
                    sb.Append("[превышен таймаут ").Append(timeoutSeconds).Append(" с, процесс остановлен]\n");
                    sb.Append("Это результат инструмента, а не конец задачи. Продолжай работу: если команда всё ещё нужна, перезапусти её без таймаута (без timeout_seconds) или с background=true, либо выбери другой способ и сообщи пользователю результат.\n");
                }
                sb.Append("exit code: ").Append(timedOut ? "timeout" : SafeExitCode(process)).Append('\n');
                if (!string.IsNullOrEmpty(stdout)) sb.Append("--- stdout ---\n").Append(stdout).Append('\n');
                if (!string.IsNullOrEmpty(stderr)) sb.Append("--- stderr ---\n").Append(stderr).Append('\n');
                if (string.IsNullOrEmpty(stdout) && string.IsNullOrEmpty(stderr)) sb.Append("(нет вывода)");
                return Ok(Clip(sb.ToString(), 40000));
            }
        }

        private static async Task<string> ReadOutputBoundedAsync(Task<string> readTask, int timeoutMs)
        {
            var completed = await Task.WhenAny(readTask, Task.Delay(timeoutMs));
            if (completed != readTask) return "";
            return await readTask;
        }

        private static string SafeExitCode(Process process)
        {
            try { return process.ExitCode.ToString(); }
            catch { return "?"; }
        }

        private async Task<ToolResult> FetchUrlAsync(JObject args, CancellationToken cancellationToken)
        {
            var url = (string)args["url"] ?? "";
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
                return Error("Нужен абсолютный http(s) URL.");
            using (var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                if (!response.IsSuccessStatusCode)
                    return Error("HTTP " + (int)response.StatusCode + " " + response.ReasonPhrase);
                var bytes = await response.Content.ReadAsByteArrayAsync();
                if (bytes.Length > 200 * 1024)
                {
                    var part = new byte[200 * 1024];
                    Array.Copy(bytes, part, part.Length);
                    bytes = part;
                }
                if (LooksBinary(bytes)) return Error("Ответ выглядит как двоичные данные.");
                var text = Encoding.UTF8.GetString(bytes);
                return Ok(Clip(text, 30000));
            }
        }

        private async Task<ToolResult> DownloadFileAsync(JObject args, string projectDir, CancellationToken cancellationToken)
        {
            var url = (string)args["url"] ?? "";
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
                return Error("Нужен абсолютный http(s) URL.");
            string requestedPath = (string)args["path"] ?? "";
            if (string.IsNullOrWhiteSpace(requestedPath))
            {
                string name = Path.GetFileName(Uri.UnescapeDataString(uri.AbsolutePath));
                if (string.IsNullOrWhiteSpace(name)) name = "download.bin";
                requestedPath = name;
            }
            string target = ResolvePath(projectDir, requestedPath, false);
            if (Directory.Exists(target)) return Error("Путь является папкой: " + requestedPath);
            string dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            using (var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                if (!response.IsSuccessStatusCode)
                    return Error("HTTP " + (int)response.StatusCode + " " + response.ReasonPhrase);
                using (var stream = await response.Content.ReadAsStreamAsync())
                using (var file = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                {
                    await stream.CopyToAsync(file, 81920, cancellationToken);
                }
            }
            long size = new FileInfo(target).Length;
            return Ok("Файл скачан: " + target + " (" + size + " байт).");
        }

        private static string Clip(string text, int max)
        {
            if (text == null) return "";
            if (text.Length <= max) return text;
            return text.Substring(0, max) + "\n... (обрезано, всего " + text.Length + " символов)";
        }
    }
}
