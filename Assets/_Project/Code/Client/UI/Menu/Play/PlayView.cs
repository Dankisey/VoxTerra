using System;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu.Play
{
    public sealed class PlayView : IInitializable, IDisposable
    {
        private const string SCREEN = "play-screen";
        private const string SEED_FIELD = "seed-field";
        private const string BACK_BUTTON = "play-back-button";
        private const string START_BUTTON = "play-start-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly PlayViewModel _viewModel;
        private readonly ElementBinder _binder;

        private MenuScreen _screen;

        public PlayView(IMenuRoot root, MenuScreenStack screens, PlayViewModel viewModel, ElementBinder binder)
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button start = root.Q<Button>(START_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), start).WithBack(Close);
            _binder.BindField(root.Q<TextField>(SEED_FIELD), _viewModel.Seed);
            _binder.BindPending(start, _viewModel.IsStarting, "Starting...");
            root.Q<Button>(BACK_BUTTON).clicked += Close;
            start.clicked += _viewModel.StartWorld;
        }

        public void Dispose()
        {
            _binder.Dispose();
        }

        public void Open()
        {
            _viewModel.Reset();
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }
    }
}
