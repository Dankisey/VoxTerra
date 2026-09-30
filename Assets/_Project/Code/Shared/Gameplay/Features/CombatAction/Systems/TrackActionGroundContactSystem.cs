using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Systems
{
    /// <summary>Запоминает, был ли исполнитель в воздухе во время идущего действия и когда после этого приземлился.</summary>
    /// <remarks>
    /// Смотрит на опору после шага этого тика — движение уже прошло, — поэтому приземление видно
    /// в тот же тик, в который случилось, и инструкции на него срабатывают следом в этом же тике.
    /// «В воздухе» значит «хотя бы один тик действия без опоры»: начатое в прыжке действие
    /// тоже приземляется. Опору у игрока кладёт мост из шага владельца, у остальных — движение.
    /// </remarks>
    public sealed class TrackActionGroundContactSystem : IteratingSystem
    {
        private const ushort NO_DEFINITION = 0;

        public TrackActionGroundContactSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.CombatActionState)
                .NoneOf(GameMatcher.Dead)
            )
        {
        }

        protected override void Execute(GameEntity entity)
        {
            bool isActionGoing = entity.combatActionState.Value.DefinitionId != NO_DEFINITION;

            if (isActionGoing)
                ActionEventRecorder.RememberGroundContact(entity);
        }
    }
}
