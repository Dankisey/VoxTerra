namespace _Project.Code.Client.Meta.Session
{
    // The reason arrives in a message before the transport stops; the coordinator reads it when the connection ends.
    public sealed class SessionEndNotice
    {
        private SessionEnd _end;
        private bool _hasEnd;

        public void Record(SessionEnd end)
        {
            if (_hasEnd)
                return;

            _end = end;
            _hasEnd = true;
        }

        public SessionEnd TakeOr(SessionEndReason fallback)
        {
            SessionEnd end = _hasEnd ? _end : new SessionEnd(fallback);
            Clear();

            return end;
        }

        public void Clear()
        {
            _end = default;
            _hasEnd = false;
        }
    }
}
