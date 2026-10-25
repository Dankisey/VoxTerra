using _Project.Code.Client.UI.Menu;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    public sealed class MenuInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.Bind<UIDocument>().FromComponentInHierarchy().AsSingle();
            Container.Bind<SessionEndText>().AsSingle();
            Container.BindInterfacesAndSelfTo<MainMenuPresenter>().AsSingle();
        }
    }
}
