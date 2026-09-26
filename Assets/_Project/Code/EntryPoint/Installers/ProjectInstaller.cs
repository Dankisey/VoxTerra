using _Project.Code.Shared.Infrastructure;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>Сервисы, которые переживают смену сцены: загрузка контента, позже сеть и сохранения.</summary>
    public sealed class ProjectInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesAndSelfTo<AssetProvider>().AsSingle();
        }
    }
}
