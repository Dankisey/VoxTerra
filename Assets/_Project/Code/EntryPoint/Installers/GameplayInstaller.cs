using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>
    /// Состав игровой сцены: контексты Entitas, раннер систем, ввод и отображение.
    /// </summary>
    /// <remarks>
    /// Системы и фичи здесь не биндятся: их создаёт SystemsFactory в момент сборки
    /// раннера. В контейнере лежит только то, что системам нужно получить в конструктор.
    /// </remarks>
    public sealed class GameplayInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            BindSimulation();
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
            Container.Bind<ISimulationClock>().To<SimulationClock>().FromComponentInHierarchy().AsSingle();
        }

        private void BindInput()
        {
            Container.Bind<InputHistory>().AsSingle();
            Container.BindInterfacesAndSelfTo<DesktopInputSource>().AsSingle();
            Container.BindInterfacesAndSelfTo<CursorLock>().AsSingle();
        }

        private void BindPresentation()
        {
            Container.Bind<EntityViewRegistry>().AsSingle();
            Container.Bind<PlayerFactory>().AsSingle();
            Container.BindInterfacesAndSelfTo<EntityViewInterpolator>().AsSingle();
            Container.BindInterfacesAndSelfTo<FollowCamera>().FromComponentInHierarchy().AsSingle();

            // Порядок кадрового прохода задан явно: сначала объекты встают на свои места
            // между тиками, потом камера следует за уже обновлённой целью. Полагаться
            // на порядок исполнения скриптов Unity здесь нельзя — он не гарантирован.
            Container.BindExecutionOrder<EntityViewInterpolator>(0);
            Container.BindExecutionOrder<FollowCamera>(100);
        }
    }
}
