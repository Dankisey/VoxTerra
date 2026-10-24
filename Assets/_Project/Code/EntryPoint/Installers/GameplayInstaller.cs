using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Infrastructure;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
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
            SharedCalculatorsInstaller.Install(Container);
            ServerCalculatorsInstaller.Install(Container);
#if !UNITY_SERVER
            ClientCalculatorsInstaller.Install(Container);
#endif
            SharedGameplayInstaller.Install(Container, _assets);
            ServerGameplayInstaller.Install(Container, _assets);

#if !UNITY_SERVER
            ClientGameplayInstaller.Install(Container, _assets);
#endif

            // Bind last to preserve initialization and reverse teardown order.
            Container.BindInterfacesAndSelfTo<GameplayBootstrap>().AsSingle();
        }
    }
}
