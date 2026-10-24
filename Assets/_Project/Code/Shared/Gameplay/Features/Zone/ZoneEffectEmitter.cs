using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    public sealed class ZoneEffectEmitter
    {
        private const float FULL_POTENCY = 1f;
        private readonly CombatEffectEmitter _combatEffectEmitter;

        public ZoneEffectEmitter(CombatEffectEmitter combatEffectEmitterDependency)
        {
            _combatEffectEmitter = combatEffectEmitterDependency;
        }

        public void Emit(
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
                _combatEffectEmitter.NextBatchId(game),
                tick,
                FULL_POTENCY,
                targets.Point,
                targets.Direction
            );
            _combatEffectEmitter.Emit(game, definitions, effects, context, targets);
        }
    }
}
