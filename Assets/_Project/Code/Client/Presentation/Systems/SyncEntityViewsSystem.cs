using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Client.Presentation.Systems
{
    /// <summary>
    /// Отдаёт отображениям состояние закончившегося тика.
    /// </summary>
    /// <remarks>
    /// Выполняется последней в тике: к этому моменту позиция и поворот уже окончательные.
    /// Сама трансформация объектов сцены здесь не происходит — вью запоминает состояние,
    /// а рисует его между тиками, в кадре.
    /// </remarks>
    public sealed class SyncEntityViewsSystem : IteratingSystem
    {
        private readonly EntityViewRegistry _registry;

        public SyncEntityViewsSystem(Contexts contexts, EntityViewRegistry registry)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.Rotation))
        {
            _registry = registry;
        }

        protected override void Execute(GameEntity entity)
        {
            if (_registry.TryGet(entity.networkId.Value, out EntityView view) == false)
                return;

            view.SetSimulationState(entity.position.Value, entity.rotation.Value);
        }
    }
}
