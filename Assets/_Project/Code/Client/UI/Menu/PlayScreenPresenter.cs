using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.Screens;
using _Project.Code.Shared.Net.Session;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu
{
    public sealed class PlayScreenPresenter : IInitializable
    {
        private const string SCREEN = "play-screen";
        private const string SEED_FIELD = "seed-field";
        private const string BACK_BUTTON = "play-back-button";
        private const string START_BUTTON = "play-start-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly ISessionControl _session;
        private readonly PendingButtonMarker _pending;

        private MenuScreen _screen;
        private TextField _seed;
        private Button _start;

        public PlayScreenPresenter(IMenuRoot root, MenuScreenStack screens, ISessionControl session, PendingButtonMarker pending)
        {
            _root = root;
            _screens = screens;
            _session = session;
            _pending = pending;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            _seed = root.Q<TextField>(SEED_FIELD);
            _start = root.Q<Button>(START_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), _start).WithBack(Close);
            root.Q<Button>(BACK_BUTTON).clicked += Close;
            _start.clicked += OnStartClicked;
        }

        public void Open()
        {
            _seed.value = string.Empty;
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        // A new world starts closed; the host opens it from the pause menu.
        private void OnStartClicked()
        {
            _pending.Mark(_start, "Starting...");
            HostOptions options = new HostOptions(_seed.value, SessionLimits.DEFAULT_PORT, SessionLimits.DEFAULT_MAX_PLAYERS, isOpen: false);
            _session.HostAsync(options).Forget();
        }
    }
}
