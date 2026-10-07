using _Project.Code.Shared.Infrastructure;
using _Project.Code.EntryPoint.Content;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>Сервисы, которые переживают смену сцены: загрузка контента, позже сеть и сохранения.</summary>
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

            // Сначала отменяется запуск и уходят экземпляры/сцены, затем конфиги и их handles.
            Container.BindDisposableExecutionOrder<ContentStartup>(50);
            Container.BindDisposableExecutionOrder<GameObjectPool>(40);
            Container.BindDisposableExecutionOrder<GameObjectFactory>(40);
            Container.BindDisposableExecutionOrder<AddressableSceneLoader>(30);
            Container.BindDisposableExecutionOrder<ConfigLoader>(20);
            Container.BindDisposableExecutionOrder<AssetsLoader>(10);
        }
    }
}
