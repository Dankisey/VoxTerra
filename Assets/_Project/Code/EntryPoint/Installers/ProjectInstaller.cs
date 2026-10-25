using _Project.Code.Client.Meta.Display;
using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.Screens;
using _Project.Code.EntryPoint.Content;
using _Project.Code.EntryPoint.Session;
using _Project.Code.Server.Net.Session;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.Net.Launch;
using _Project.Code.Shared.Net.Session;
using _Project.Code.Shared.World;
using UnityEngine;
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
            Container.BindInterfacesAndSelfTo<DisplayModeStarter>().AsSingle();
            Container.BindInterfacesAndSelfTo<ContentStartup>().AsSingle();
            BindSession();

            // Release scene instances before their config leases.
            Container.BindDisposableExecutionOrder<SessionCoordinator>(60);
            Container.BindDisposableExecutionOrder<ContentStartup>(50);
            Container.BindDisposableExecutionOrder<NetworkManagerLoader>(45);
            Container.BindDisposableExecutionOrder<GameObjectPool>(40);
            Container.BindDisposableExecutionOrder<GameObjectFactory>(40);
            Container.BindDisposableExecutionOrder<AddressableSceneLoader>(30);
            Container.BindDisposableExecutionOrder<ConfigLoader>(20);
            Container.BindDisposableExecutionOrder<AssetsLoader>(10);
        }

        private void BindSession()
        {
            Container.Bind<NetworkLaunchArguments>().AsSingle();
            Container.Bind<BuildVersionReader>().AsSingle();
            Container.Bind<NicknameRules>().AsSingle();
            Container.Bind<ProfileIdRules>().AsSingle();
            Container.Bind<ProcessKey>().AsSingle();
            Container.Bind<WorldSeedTextReader>().AsSingle();
            Container.Bind<ServerSessionSettings>().AsSingle();
            Container.Bind<ProfileFileLocator>().AsSingle().WithArguments(Application.persistentDataPath);
            Container.Bind<PlayerProfileStore>().AsSingle();
            Container.Bind<SavedServerStore>().AsSingle();
            Container.Bind<ServerAddressParser>().AsSingle();
            Container.Bind<LocalAddressFinder>().AsSingle();
            Container.Bind<PendingButtonMarker>().AsSingle();
            Container.Bind<SessionEndNotice>().AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkManagerLoader>().AsSingle();
            Container.Bind<GameplaySceneLoader>().AsSingle();
            Container.Bind<MenuSceneLoader>().AsSingle();
            Container.Bind<NetworkConnectionStarter>().AsSingle();
            Container.BindInterfacesAndSelfTo<SessionCoordinator>().AsSingle();
        }
    }
}
