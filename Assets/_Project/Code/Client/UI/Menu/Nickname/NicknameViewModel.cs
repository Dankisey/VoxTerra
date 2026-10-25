using _Project.Code.Client.Meta.Profile;
using _Project.Code.Shared.Net.Session;
using R3;

namespace _Project.Code.Client.UI.Menu.Nickname
{
    public sealed class NicknameViewModel
    {
        private readonly PlayerProfileStore _profile;
        private readonly ReactiveProperty<string> _error = new(string.Empty);

        public NicknameViewModel(PlayerProfileStore profile)
        {
            _profile = profile;
        }

        public ReactiveProperty<string> Nickname { get; } = new(string.Empty);
        public ReadOnlyReactiveProperty<string> Error => _error;
        public string Hint => $"{NicknameRules.MIN_LENGTH} to {NicknameRules.MAX_LENGTH} letters, digits, or _.";

        public void Reset()
        {
            Nickname.Value = _profile.Nickname.CurrentValue;
            _error.Value = string.Empty;
        }

        public bool TrySave()
        {
            if (_profile.TryRename(Nickname.Value.Trim()))
                return true;

            _error.Value = "This nickname is not allowed.";

            return false;
        }
    }
}
