using System;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.Networking;

namespace Vista.Runtime
{
    // Groq writes one JSON object per data line. A network read can split a
    // UTF-8 code point or contain several events, with LF or CRLF separators.
    public sealed class AssistantStream
    {
        readonly Action<string> _onDelta;
        readonly Decoder _decoder = Encoding.UTF8.GetDecoder();
        readonly char[] _chars = new char[4097];
        readonly StringBuilder _line = new();
        public bool Finished { get; private set; }
        public bool Failed { get; private set; }

        public AssistantStream(Action<string> onDelta) => _onDelta = onDelta;

        public void Feed(byte[] data, int length)
        {
            int count = _decoder.GetChars(data, 0, length, _chars, 0);
            for (int i = 0; i < count && !Finished && !Failed; ++i)
            {
                char ch = _chars[i];
                if (ch == '\n' || ch == '\r') EndLine();
                else if (_line.Length < 65536) _line.Append(ch);
                else Failed = true;
            }
        }

        public void EndLine()
        {
            if (_line.Length == 0) return;
            string line = _line.ToString();
            _line.Clear();
            if (!line.StartsWith("data:", StringComparison.Ordinal)) return;
            string payload = line.Substring(5).Trim();
            if (payload.Length == 0) return;
            if (payload == "[DONE]") { Finished = true; return; }

            JObject item;
            try { item = JObject.Parse(payload); }
            catch (JsonException) { Failed = true; return; }
            if (item["error"] is JObject) { Failed = true; return; }
            if (item["choices"]?.First is not JObject choice) return;
            if (choice["delta"] is JObject delta && delta["content"]?.Type == JTokenType.String)
                _onDelta((string)delta["content"]);
        }
    }

    public sealed class SseAssistantHandler : DownloadHandlerScript
    {
        public readonly AssistantStream Stream;
        public SseAssistantHandler(Action<string> callback) : base(new byte[4096])
            => Stream = new AssistantStream(callback);

        protected override bool ReceiveData(byte[] data, int length)
        {
            if (data != null && length > 0) Stream.Feed(data, length);
            return !Stream.Failed;
        }

        protected override void CompleteContent() => Stream.EndLine();
    }
}
