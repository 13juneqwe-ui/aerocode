using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace Aerocode
{
    public static class AppPaths
    {
        public static string DataDir
        {
            get
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Aerocode");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string ConfigFile { get { return Path.Combine(DataDir, "config.json"); } }
        public static string SessionsDir
        {
            get
            {
                var dir = Path.Combine(DataDir, "sessions");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }
    }

    public static class ConfigStore
    {
        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(AppPaths.ConfigFile))
                {
                    var json = File.ReadAllText(AppPaths.ConfigFile, Encoding.UTF8);
                    var config = JsonConvert.DeserializeObject<AppConfig>(json);
                    if (config == null) config = AppConfig.CreateDefault();
                    Normalize(config);
                    return config;
                }
            }
            catch
            {
                // Broken config falls back to defaults instead of blocking startup.
            }

            var fresh = AppConfig.CreateDefault();
            Save(fresh);
            return fresh;
        }

        public static void Save(AppConfig config)
        {
            try
            {
                Normalize(config);
                var json = JsonConvert.SerializeObject(config, Formatting.Indented);
                File.WriteAllText(AppPaths.ConfigFile, json, new UTF8Encoding(false));
            }
            catch
            {
                // Saving settings should never crash the app.
            }
        }

        private static void Normalize(AppConfig config)
        {
            if (config.Providers == null) config.Providers = new List<ProviderConfig>();
            config.MaxTokens = AppConfig.NormalizeMaxTokens(config.MaxTokens);
            config.ContextWindowTokens = AppConfig.NormalizeContextWindowTokens(config.ContextWindowTokens);
            if (config.ConfigVersion < 1)
            {
                // Older builds hard-coded 4096 with no UI setting, so 4096 is an old default, not a user choice.
                if (config.MaxTokens == 4096) config.MaxTokens = AppConfig.DefaultMaxTokens;
                config.ConfigVersion = 1;
            }
            if (config.Temperature < 0 || config.Temperature > 2) config.Temperature = 0.2;
            if (config.RequestTimeoutSeconds <= 0) config.RequestTimeoutSeconds = 600;
            config.Theme = ThemeManager.NormalizeKey(config.Theme);
            config.CommandPermission = AppConfig.NormalizeCommandPermission(config.CommandPermission);
            config.AgentMode = AppConfig.NormalizeAgentMode(config.AgentMode);
            config.ModeToggleKey = AppConfig.NormalizeModeToggleKey(config.ModeToggleKey);
            if (config.EmbeddedPrompt == null) config.EmbeddedPrompt = "";
            foreach (var provider in config.Providers)
            {
                if (string.IsNullOrWhiteSpace(provider.Type)) provider.Type = "openai";
                if (string.IsNullOrWhiteSpace(provider.Name)) provider.Name = "Provider";
            }
        }
    }

    public static class SessionStore
    {
        public static List<SessionData> List()
        {
            var result = new List<SessionData>();
            try
            {
                foreach (var file in Directory.GetFiles(AppPaths.SessionsDir, "*.json"))
                {
                    try
                    {
                        var session = JsonConvert.DeserializeObject<SessionData>(
                            File.ReadAllText(file, Encoding.UTF8));
                        if (session == null) continue;
                        if (string.IsNullOrEmpty(session.Id))
                            session.Id = Path.GetFileNameWithoutExtension(file);
                        if (session.Messages == null) session.Messages = new List<LlmMessage>();
                        result.Add(session);
                    }
                    catch
                    {
                        // Skip a corrupted session file.
                    }
                }
            }
            catch
            {
                // Return whatever was loaded.
            }

            result.Sort((a, b) => b.Updated.CompareTo(a.Updated));
            return result;
        }

        public static void Save(SessionData session)
        {
            try
            {
                if (session == null || string.IsNullOrEmpty(session.Id)) return;
                session.Updated = DateTime.Now;
                var path = Path.Combine(AppPaths.SessionsDir, session.Id + ".json");
                var tmp = path + ".tmp";
                var json = JsonConvert.SerializeObject(session, Formatting.Indented);
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch
            {
                // Session persistence is best-effort.
            }
        }

        public static SessionData CreateNew()
        {
            return new SessionData
            {
                Id = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" +
                     Guid.NewGuid().ToString("N").Substring(0, 6),
                Title = "Новый чат",
                Created = DateTime.Now,
                Updated = DateTime.Now,
                Messages = new List<LlmMessage>()
            };
        }

        public static SessionData Clone(SessionData source)
        {
            if (source == null) return null;
            var copy = JsonConvert.DeserializeObject<SessionData>(
                JsonConvert.SerializeObject(source));
            if (copy == null) copy = new SessionData();
            copy.Id = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" +
                      Guid.NewGuid().ToString("N").Substring(0, 6);
            string title = string.IsNullOrWhiteSpace(source.Title) ? "Новый чат" : source.Title;
            copy.Title = title + " (копия)";
            copy.Created = DateTime.Now;
            copy.Updated = DateTime.Now;
            if (copy.Messages == null) copy.Messages = new List<LlmMessage>();
            Save(copy);
            return copy;
        }

        public static bool Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            try
            {
                string path = Path.Combine(AppPaths.SessionsDir, id + ".json");
                if (File.Exists(path)) File.Delete(path);
                string tmp = path + ".tmp";
                if (File.Exists(tmp)) File.Delete(tmp);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
