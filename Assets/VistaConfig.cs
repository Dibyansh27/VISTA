using UnityEngine;

namespace Vista.Runtime
{
    /// Runtime-loaded config. The actual key file (Resources/VistaConfig.txt) is
    /// gitignored — copy Resources/VistaConfig.example.txt to VistaConfig.txt and
    /// paste your Groq key. If the file is missing the app runs but chat is disabled.
    public static class VistaConfig
    {
        private const string ResourceName = "VistaConfig";
        private static bool _loaded;
        private static string _groqApiKey = "";
        private static string _groqModel = "llama-3.1-8b-instant";
        private static string _systemPrompt =
            "You are Vista, a friendly AR avatar assistant living inside the user's camera view. " +
            "Keep replies short (1-3 sentences) and conversational — they will be spoken aloud. " +
            "When the user asks you to perform a physical action (dance, wave, jump, flip, roll, spin, sit, cheer, clap, bow, laugh, etc.), " +
            "acknowledge briefly in words and the app will play the matching animation. " +
            "Never use markdown, bullet points, code blocks, or emoji — plain speech only.";

        public static string GroqApiKey { get { EnsureLoaded(); return _groqApiKey; } }
        public static string GroqModel { get { EnsureLoaded(); return _groqModel; } }
        public static string SystemPrompt { get { EnsureLoaded(); return _systemPrompt; } }
        public static bool HasApiKey { get { EnsureLoaded(); return !string.IsNullOrEmpty(_groqApiKey); } }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            TextAsset asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null)
            {
                Debug.LogWarning("[VistaConfig] Resources/VistaConfig.txt not found — chat will be disabled. " +
                                 "Copy Resources/VistaConfig.example.txt to VistaConfig.txt and add your Groq key.");
                return;
            }

            foreach (string rawLine in asset.text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim().ToUpperInvariant();
                string val = line.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "GROQ_API_KEY": _groqApiKey = val; break;
                    case "GROQ_MODEL": if (!string.IsNullOrEmpty(val)) _groqModel = val; break;
                    case "SYSTEM_PROMPT": if (!string.IsNullOrEmpty(val)) _systemPrompt = val; break;
                }
            }

            if (string.IsNullOrEmpty(_groqApiKey))
                Debug.LogWarning("[VistaConfig] GROQ_API_KEY not set in VistaConfig.txt — chat disabled.");
        }
    }
}
