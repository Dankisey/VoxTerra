using _Project.Code.Client.Meta.Session;
using _Project.Code.Shared.Net.Session;
using Cysharp.Threading.Tasks;
using R3;

namespace _Project.Code.Client.UI.Menu.Play
{
    public sealed class PlayViewModel
    {
        private readonly ISessionControl _session;
        private readonly ReactiveProperty<bool> _isStarting = new(false);

        public PlayViewModel(ISessionControl session)
        {
            _session = session;
        }

        public ReactiveProperty<string> Seed { get; } = new(string.Empty);
        public ReadOnlyReactiveProperty<bool> IsStarting => _isStarting;

        public void Reset()
        {
            Seed.Value = string.Empty;
        }

        // A new world starts closed; the host opens it from the pause menu.
        public void StartWorld()
        {
            _isStarting.Value = true;
            HostOptions options = new HostOptions(Seed.Value, SessionLimits.DEFAULT_PORT, SessionLimits.DEFAULT_MAX_PLAYERS, isOpen: false);
            _session.HostAsync(options).Forget();
        }
    }
}
