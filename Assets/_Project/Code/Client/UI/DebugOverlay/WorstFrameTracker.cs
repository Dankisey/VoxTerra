namespace _Project.Code.Client.UI.DebugOverlay
{
    public sealed class WorstFrameTracker
    {
        private const float WINDOW_SECONDS = 1f;

        private float _worstInWindowSeconds;
        private float _windowCountdown;

        public float WorstSeconds { get; private set; }

        public void Track(float frameSeconds)
        {
            if (frameSeconds > _worstInWindowSeconds)
                _worstInWindowSeconds = frameSeconds;

            _windowCountdown -= frameSeconds;

            if (_windowCountdown <= 0f)
                CloseWindow();
        }

        private void CloseWindow()
        {
            _windowCountdown = WINDOW_SECONDS;
            WorstSeconds = _worstInWindowSeconds;
            _worstInWindowSeconds = 0f;
        }
    }
}
