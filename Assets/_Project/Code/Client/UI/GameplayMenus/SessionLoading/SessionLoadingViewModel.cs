using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.Presentation.Characters;
using R3;

namespace _Project.Code.Client.UI.GameplayMenus.SessionLoading
{
    // Gameplay loads before the connection starts, so the wait is shown here rather than in the menu.
    public sealed class SessionLoadingViewModel
    {
        private const string LOADING_TEXT = "Loading the world...";

        private readonly ISessionControl _session;
        private readonly PlayerProfileStore _profile;
        private readonly ServerAddressParser _addressFormat;
        private readonly LocalPlayerEntity _localPlayer;
        private readonly ReactiveProperty<string> _text = new(LOADING_TEXT);
        private readonly ReactiveProperty<bool> _isJoining = new(false);
        private readonly ReactiveProperty<bool> _isCancelling = new(false);
        private readonly ReactiveProperty<bool> _hasOwnCharacter = new(false);

        public SessionLoadingViewModel(ISessionControl session, PlayerProfileStore profile, ServerAddressParser addressFormat, Contexts contexts)
        {
            _session = session;
            _profile = profile;
            _addressFormat = addressFormat;
            _localPlayer = new LocalPlayerEntity(contexts.game);
        }

        public ReadOnlyReactiveProperty<string> Text => _text;
        public ReadOnlyReactiveProperty<bool> IsJoining => _isJoining;
        public ReadOnlyReactiveProperty<bool> IsCancelling => _isCancelling;
        public ReadOnlyReactiveProperty<bool> HasOwnCharacter => _hasOwnCharacter;

        public void Refresh()
        {
            _hasOwnCharacter.Value = _localPlayer.Entity != null;
            bool isJoining = _session.IsJoining;

            if (isJoining == _isJoining.Value)
                return;

            _isJoining.Value = isJoining;
            _text.Value = isJoining ? $"Connecting to {JoinAddress()}..." : LOADING_TEXT;
        }

        public void CancelIfJoining()
        {
            if (_session.IsJoining == false)
                return;

            _isCancelling.Value = true;
            _session.CancelJoin();
        }

        private string JoinAddress()
        {
            return _addressFormat.Format(_profile.LastAddress, (ushort)_profile.LastPort);
        }
    }
}
