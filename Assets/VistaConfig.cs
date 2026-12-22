using System;
using System.IO;
using UnityEngine;

namespace Vista.Runtime
{
    public static class VistaConfig
    {
        public const string DefaultModel = "openai/gpt-oss-20b";
        public const string DefaultPrompt =
            "You are Vista, a friendly AR avatar. Reply in one to three short sentences of plain, " +
            "spoken language without markup or emoji. You can wave, dance and jump. " +
            "Only acknowledge those actions when asked. You cannot see the camera feed.";

        public static string GroqApiKey { get; private set; }
        public static string GroqModel { get; private set; }
        public static string SystemPrompt { get; private set; }
        public static bool HasApiKey => !string.IsNullOrWhiteSpace(GroqApiKey);

        // Reinitialize even with domain reload disabled. Never load a key from Resources.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Load()
        {
            GroqModel = DefaultModel;
            SystemPrompt = DefaultPrompt;
            GroqApiKey = "";
#if UNITY_EDITOR
            string path = Path.Combine(Application.dataPath, "..", "UserSettings", "VistaConfig.txt");
            if (File.Exists(path))
            {
                foreach (string line in File.ReadLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq < 1 || line.TrimStart().StartsWith("#")) continue;
                    string value = line.Substring(eq + 1).Trim();
                    if (value.Length == 0) continue;
                    switch (line.Substring(0, eq).Trim())
                    {
                        case "GROQ_API_KEY": SetSessionKey(value); break;
                        case "GROQ_MODEL": GroqModel = value; break;
                        case "SYSTEM_PROMPT": SystemPrompt = value; break;
                    }
                }
            }
#endif
#if UNITY_EDITOR || UNITY_STANDALONE
            string envKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
            if (!string.IsNullOrWhiteSpace(envKey)) SetSessionKey(envKey);
#endif
        }

        public static bool SetSessionKey(string value)
        {
            value = value?.Trim() ?? "";
            if (value.Length > 0 && (!value.StartsWith("gsk_", StringComparison.Ordinal)
                || value.Length < 20 || value.Length > 256)) return false;
            foreach (char c in value)
                if (c < 33 || c > 126) return false;
            GroqApiKey = value;
            return true;
        }
    }
}
