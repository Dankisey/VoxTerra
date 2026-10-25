using _Project.Code.Client.Meta.Profile;
using R3;
using UnityEngine;

namespace _Project.Code.Client.UI.Menu.MainMenu
{
    public sealed class MainMenuViewModel
    {
        private readonly PlayerProfileStore _profile;

        public MainMenuViewModel(PlayerProfileStore profile)
        {
            _profile = profile;
        }

        public ReadOnlyReactiveProperty<string> Nickname => _profile.Nickname;
        public string Version => Application.version;

        public void Quit()
        {
            Application.Quit();
        }
    }
}
