using _Project.Code.Shared.Infrastructure;
using _Project.Code.EntryPoint.Content;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    public sealed class ProjectInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesAndSelfTo<AddressablesUpdateService>().AsSingle();
            Container.BindInterfacesAndSelfTo<AssetsLoader>().AsSingle();
            Container.BindInterfacesAndSelfTo<ConfigLoader>().AsSingle();
            Container.BindInterfacesAndSelfTo<AddressableSceneLoader>().AsSingle();
            Container.BindInterfacesAndSelfTo<GameObjectFactory>().AsSingle();
            Container.BindInterfacesAndSelfTo<GameObjectPool>().AsSingle();
            Container.BindInterfacesAndSelfTo<ContentStartup>().AsSingle();

            // Release scene instances before their config leases.
            Container.BindDisposableExecutionOrder<ContentStartup>(50);
            Container.BindDisposableExecutionOrder<GameObjectPool>(40);
            Container.BindDisposableExecutionOrder<GameObjectFactory>(40);
            Container.BindDisposableExecutionOrder<AddressableSceneLoader>(30);
            Container.BindDisposableExecutionOrder<ConfigLoader>(20);
            Container.BindDisposableExecutionOrder<AssetsLoader>(10);
        }
    }
}
