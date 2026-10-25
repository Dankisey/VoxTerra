using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Shared.Net.Session;
using Cysharp.Threading.Tasks;
using R3;

namespace _Project.Code.Client.UI.Menu.SessionEnd
{
    public sealed class SessionEndViewModel
    {
        private readonly ISessionControl _session;
        private readonly PlayerProfileStore _profile;
        private readonly SessionEndText _texts;
        private readonly BuildVersionReader _buildVersions;
        private readonly ReactiveProperty<bool> _isReconnecting = new(false);

        public SessionEndViewModel(ISessionControl session, PlayerProfileStore profile, SessionEndText texts, BuildVersionReader buildVersions)
        {
            _session = session;
            _profile = profile;
            _texts = texts;
            _buildVersions = buildVersions;
        }

        public bool CanReconnect => _session.CanReconnect && string.IsNullOrEmpty(_profile.LastAddress) == false;
        public ReadOnlyReactiveProperty<bool> IsReconnecting => _isReconnecting;

        public bool TryGetReason(out string reason)
        {
            reason = _texts.Describe(_session.LastEnd, _buildVersions.Read());

            return reason.Length > 0;
        }

        public void Reconnect()
        {
            _isReconnecting.Value = true;
            _session.JoinAsync(_profile.LastAddress, (ushort)_profile.LastPort).Forget();
        }
    }
}
