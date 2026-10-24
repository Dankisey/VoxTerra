using Zenject;
using _Project.Code.Server.Features.Players;
using _Project.Code.Server.Net;
using _Project.Code.Server.Net.Systems;

namespace _Project.Code.EntryPoint.Installers
{
    public sealed class ServerCalculatorsInstaller : Installer<ServerCalculatorsInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<ProjectileVisualMessageBuilder>().AsSingle();
            Container.Bind<SpawnablePrefabFinder>().AsSingle();
            Container.Bind<StartingAbilitiesValidator>().AsSingle();
            Container.Bind<ZoneVisualMessageBuilder>().AsSingle();
        }
    }
}
