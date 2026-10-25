using _Project.Code.Client.UI.Menu;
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
            Container.Bind<SessionEndText>().AsSingle();
            Container.BindInterfacesAndSelfTo<PlayScreenPresenter>().AsSingle();
            Container.BindInterfacesAndSelfTo<NicknamePresenter>().AsSingle();
            Container.BindInterfacesAndSelfTo<ServerEditPresenter>().AsSingle();
            Container.BindInterfacesAndSelfTo<DirectConnectPresenter>().AsSingle();
            Container.BindInterfacesAndSelfTo<ServerListPresenter>().AsSingle();
            Container.BindInterfacesAndSelfTo<SessionEndPresenter>().AsSingle();
            Container.BindInterfacesAndSelfTo<MainMenuPresenter>().AsSingle();
            Container.BindInitializableExecutionOrder<MainMenuPresenter>(MAIN_MENU_INITIALIZE_ORDER);
        }
    }
}
