using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <remarks>
    /// Вход и пребывание — разные пачки: у каждой свой номер, и урон входа не сливается
    /// с уроном пребывания в один удар, даже если они легли в одном тике.
    /// </remarks>
    public static class ZoneEffectEmitter
    {
        private const float FULL_POTENCY = 1f;

        public static void Emit(
            GameContext game,
            CombatCatalogData definitions,
            GameEntity zone,
            IReadOnlyList<CombatEffectData> effects,
            in AbilityTargetBuffer targets,
            uint tick
        )
        {
            ZoneComponent state = zone.zone;

            CombatEffectContext context = new CombatEffectContext(
                state.OwnerNetworkId,
                CombatSourceKind.Zone,
                state.DefinitionId,
                CombatEffectEmitter.NextBatchId(game),
                tick,
                FULL_POTENCY,
                targets.Point,
                targets.Direction
            );

            CombatEffectEmitter.Emit(game, definitions, effects, context, targets);
        }
    }
}
