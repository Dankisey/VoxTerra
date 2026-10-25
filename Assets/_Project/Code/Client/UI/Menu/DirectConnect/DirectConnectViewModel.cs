using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using Cysharp.Threading.Tasks;
using R3;

namespace _Project.Code.Client.UI.Menu.DirectConnect
{
    public sealed class DirectConnectViewModel
    {
        private readonly ISessionControl _session;
        private readonly PlayerProfileStore _profile;
        private readonly ServerAddressParser _addresses;
        private readonly ReactiveProperty<string> _error = new(string.Empty);
        private readonly ReactiveProperty<bool> _isJoining = new(false);

        public DirectConnectViewModel(ISessionControl session, PlayerProfileStore profile, ServerAddressParser addresses)
        {
            _session = session;
            _profile = profile;
            _addresses = addresses;
        }

        public ReactiveProperty<string> Address { get; } = new(string.Empty);
        public ReadOnlyReactiveProperty<string> Error => _error;
        public ReadOnlyReactiveProperty<bool> IsJoining => _isJoining;

        public void Reset()
        {
            bool hasLastAddress = string.IsNullOrEmpty(_profile.LastAddress) == false;
            Address.Value = hasLastAddress ? _addresses.Format(_profile.LastAddress, (ushort)_profile.LastPort) : string.Empty;
            _error.Value = string.Empty;
        }

        public bool TryJoin()
        {
            if (_addresses.TryParse(Address.Value, out string address, out ushort port) == false)
            {
                _error.Value = ServerAddressParser.INVALID_ADDRESS_TEXT;

                return false;
            }

            _isJoining.Value = true;
            _session.JoinAsync(address, port).Forget();

            return true;
        }
    }
}
