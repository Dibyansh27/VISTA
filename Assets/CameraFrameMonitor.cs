namespace Vista.Runtime
{
    // An AR session can be running even when the camera driver only returns errors.
    public sealed class CameraFrameMonitor
    {
        public const float TimeoutSeconds = 12f;
        long? _lastTimestamp;
        float _elapsed;

        public void Received(long? timestampNs)
        {
            // Some providers omit timestamps. For those, a frame event is enough.
            if (timestampNs.HasValue && (timestampNs <= 0 || timestampNs == _lastTimestamp))
                return;
            _lastTimestamp = timestampNs;
            _elapsed = 0;
        }

        public void Reset() => _elapsed = 0;

        public bool TimedOut(bool expectingFrames, float seconds)
        {
            _elapsed = expectingFrames ? _elapsed + seconds : 0;
            return _elapsed >= TimeoutSeconds;
        }
    }
}
