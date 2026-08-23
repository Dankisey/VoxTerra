using _Project.Code.Shared.Infrastructure;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>
    /// Сквозные сервисы, живущие дольше одной сцены.
    /// </summary>
    /// <remarks>
    /// Уровней контекста два не для симметрии. В вехе M9 появятся меню и переходы между
    /// сценами, и всё, что сложено в SceneContext, будет пересоздаваться на каждом переходе,
    /// теряя состояние. Загрузка контента, а позже сеть и сохранения, пересоздаваться
    /// не должны — поэтому они здесь.
    /// </remarks>
    public sealed class ProjectInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesAndSelfTo<AssetProvider>().AsSingle();
        }
    }
}
