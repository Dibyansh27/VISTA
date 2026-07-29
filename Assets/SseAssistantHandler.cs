using System;
using System.Text;
using UnityEngine.Networking;
using Newtonsoft.Json.Linq;

namespace Vista.Runtime
{
    /// Streaming download handler that parses OpenAI-style Server-Sent Events
    /// (as served by Groq) and fires a delta callback on the main thread as
    /// tokens arrive. Lets us show text and start TTS before the full reply lands.
    public class SseAssistantHandler : DownloadHandlerScript
    {
        private readonly Action<string> _onDelta;
        private readonly StringBuilder _pending = new();
        private readonly byte[] _buffer = new byte[4096];

        public SseAssistantHandler(Action<string> onDelta) : base(new byte[4096])
        {
            _onDelta = onDelta;
        }

        protected override bool ReceiveData(byte[] data, int dataLength)
        {
            if (data == null || dataLength <= 0) return false;

            _pending.Append(Encoding.UTF8.GetString(data, 0, dataLength));
            string all = _pending.ToString();

            // SSE frames end with \n\n. Consume complete frames, keep partial tail.
            int lastEnd = 0;
            int idx;
            while ((idx = all.IndexOf("\n\n", lastEnd, StringComparison.Ordinal)) >= 0)
            {
                string frame = all.Substring(lastEnd, idx - lastEnd);
                lastEnd = idx + 2;
                HandleFrame(frame);
            }
            _pending.Remove(0, lastEnd);
            return true;
        }

        private void HandleFrame(string frame)
        {
            foreach (string line in frame.Split('\n'))
            {
                string trimmed = line.Trim();
                if (!trimmed.StartsWith("data:", StringComparison.Ordinal)) continue;
                string payload = trimmed.Substring(5).Trim();
                if (payload.Length == 0 || payload == "[DONE]") continue;

                try
                {
                    var obj = JObject.Parse(payload);
                    var delta = obj["choices"]?[0]?["delta"]?["content"]?.ToString();
                    if (!string.IsNullOrEmpty(delta))
                        _onDelta?.Invoke(delta);
                }
                catch { /* partial or non-JSON keepalive — ignore */ }
            }
        }
    }
}
