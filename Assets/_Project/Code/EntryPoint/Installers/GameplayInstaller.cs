using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation;
using _Project.Code.Server.Features.Players;
using _Project.Code.Server.Net;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using FishNet;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>
    /// Состав игровой сцены: контексты Entitas, раннер систем, сервер, ввод и отображение.
    /// </summary>
    /// <remarks>
    /// Системы и фичи здесь не биндятся: их создаёт SystemsFactory в момент сборки
    /// раннера. В контейнере лежит только то, что системам нужно получить в конструктор.
    ///
    /// Серверная и клиентская половины биндятся обе, потому что разработка идёт от
    /// listen-server: хост — это сервер и клиент в одном процессе. Серверные сервисы
    /// на чистом клиенте существуют, но ничего не делают: события подключения приходят
    /// только серверу, а раннер систем без сервера не тикает.
    /// </remarks>
    public sealed class GameplayInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            BindSimulation();
            BindServer();
            BindInput();
            BindPresentation();

            Container.BindInterfacesAndSelfTo<GameplayBootstrap>().AsSingle();
        }

        private void BindSimulation()
        {
            Container.Bind<Contexts>().AsSingle();
            Container.Bind<SystemsFactory>().AsSingle();
            Container.Bind<NetworkIdAllocator>().AsSingle();
            Container.Bind<ECSRunner>().AsSingle();

            // NetworkManager берётся через InstanceFinder, а не FromComponentInHierarchy:
            // FishNet помечает его DontDestroyOnLoad в Awake, который благодаря
            // [DefaultExecutionOrder(short.MinValue)] успевает отработать раньше SceneContext.
            // К моменту сборки контейнера объекта в сцене уже нет, и поиск по иерархии падает.
            Container.Bind<NetworkManager>().FromMethod(_ => InstanceFinder.NetworkManager).AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkSimulationClock>().AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkLauncher>().AsSingle();
        }

        private void BindServer()
        {
            Container.Bind<NetworkObjectRegistry>().AsSingle();
            Container.Bind<PlayerFactory>().AsSingle();
            Container.BindInterfacesAndSelfTo<PlayerSpawner>().AsSingle();
        }

        private void BindInput()
        {
            Container.Bind<InputHistory>().AsSingle();
            Container.BindInterfacesAndSelfTo<DesktopInputSource>().AsSingle();
            Container.BindInterfacesAndSelfTo<CursorLock>().AsSingle();
            Container.BindInterfacesAndSelfTo<LocalInputSender>().AsSingle();
        }

        private void BindPresentation()
        {
            Container.BindInterfacesAndSelfTo<FollowCamera>().FromComponentInHierarchy().AsSingle();
            Container.BindInterfacesAndSelfTo<LocalPlayerCameraBinder>().AsSingle();

            // Порядок кадрового прохода задан явно: сначала камера получает цель,
            // потом следует за ней. Полагаться на порядок исполнения скриптов Unity
            // здесь нельзя — он не гарантирован.
            Container.BindExecutionOrder<LocalPlayerCameraBinder>(0);
            Container.BindExecutionOrder<FollowCamera>(100);
        }
    }
}
