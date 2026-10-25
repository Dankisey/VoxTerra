using _Project.Code.Client.UI.Menu.DirectConnect;
using _Project.Code.Client.UI.Menu.MainMenu;
using _Project.Code.Client.UI.Menu.Nickname;
using _Project.Code.Client.UI.Menu.Play;
using _Project.Code.Client.UI.Menu.ServerEdit;
using _Project.Code.Client.UI.Menu.ServerList;
using _Project.Code.Client.UI.Menu.SessionEnd;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    public sealed class MenuInstaller : MonoInstaller
    {
        // The main screen opens the others, so it initializes after them.
        private const int MAIN_MENU_INITIALIZE_ORDER = 100;

        public override void InstallBindings()
        {
            Container.Bind<UIDocument>().FromComponentInHierarchy().AsSingle();
            Container.Bind<IMenuRoot>().To<SceneDocumentRoot>().AsSingle();
            Container.BindInterfacesAndSelfTo<MenuScreenStack>().AsSingle();
            Container.BindInterfacesAndSelfTo<ConfirmDialog>().AsSingle();
            Container.Bind<ElementBinder>().AsTransient();
            Container.Bind<SessionEndText>().AsSingle();
            BindScreens();
            Container.BindInitializableExecutionOrder<MainMenuView>(MAIN_MENU_INITIALIZE_ORDER);
        }

        private void BindScreens()
        {
            Container.Bind<PlayViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<PlayView>().AsSingle();
            Container.Bind<NicknameViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<NicknameView>().AsSingle();
            Container.Bind<ServerEditViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<ServerEditView>().AsSingle();
            Container.Bind<DirectConnectViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<DirectConnectView>().AsSingle();
            Container.BindInterfacesAndSelfTo<ServerListViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<ServerListView>().AsSingle();
            Container.Bind<SessionEndViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<SessionEndView>().AsSingle();
            Container.Bind<MainMenuViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<MainMenuView>().AsSingle();
        }
    }
}
