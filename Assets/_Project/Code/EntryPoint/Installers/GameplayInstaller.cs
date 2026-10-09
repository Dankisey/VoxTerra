using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Infrastructure;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>Собирает общий, серверный и клиентский состав игровой сцены.</summary>
    /// <remarks>
    /// Desktop содержит обе роли для штатного FishNet host; серверный ECS шагает только
    /// после запуска сервера. Dedicated не подключает клиентский состав.
    /// </remarks>
    public sealed class GameplayInstaller : MonoInstaller
    {
        private GameplayAssets _assets;

        [Inject]
        public void Construct(ConfigLoader configs)
        {
            _assets = configs.GetLoaded<GameplayAssets>(GameplayAssets.ADDRESS);
        }

        public override void InstallBindings()
        {
            SharedGameplayInstaller.Install(Container, _assets);
            ServerGameplayInstaller.Install(Container, _assets);

#if !UNITY_SERVER
            ClientGameplayInstaller.Install(Container, _assets);
#endif

            // Последняя регистрация сохраняет порядок Initialize и обратного TearDown ECS.
            Container.BindInterfacesAndSelfTo<GameplayBootstrap>().AsSingle();
        }
    }
}
