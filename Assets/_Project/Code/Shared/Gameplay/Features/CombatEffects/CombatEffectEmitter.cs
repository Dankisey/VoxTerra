using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Health;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    public sealed class CombatEffectEmitter
    {
        private const uint FIRST_BATCH_ID = 1u;
        private const uint NO_TARGET = 0u;
        private const uint NO_SOURCE = 0u;
        private const uint FIRST_TICK = 0u;
        private readonly CombatEffectModules _combatEffectModules;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly PlayerInteraction _playerInteraction;

        public CombatEffectEmitter(
            CombatEffectModules combatEffectModulesDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            PlayerInteraction playerInteractionDependency
        )
        {
            _combatEffectModules = combatEffectModulesDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _playerInteraction = playerInteractionDependency;
        }

        public uint NextBatchId(GameContext game)
        {
            uint value = game.hasNextEffectBatchId ? game.nextEffectBatchId.Value : FIRST_BATCH_ID;
            game.ReplaceNextEffectBatchId(value + 1u);

            return value;
        }

        public void Emit(
            GameContext game,
            CombatCatalogData definitions,
            IReadOnlyList<CombatEffectData> effects,
            in CombatEffectContext context,
            uint targetNetworkId
        )
        {
            AbilityTargetBuffer targets = default;
            targets.TryAdd(targetNetworkId);
            Emit(game, definitions, effects, context, targets);
        }

        public void Emit(
            GameContext game,
            CombatCatalogData definitions,
            IReadOnlyList<CombatEffectData> effects,
            in CombatEffectContext context,
            in AbilityTargetBuffer targets
        )
        {
            if (effects == null)
            {
                Debug.LogError($"{context.SourceKind} {context.DefinitionId} has no effect list");

                return;
            }

            for (int effectIndex = 0; effectIndex < effects.Count; effectIndex++)
            {
                CombatEffectData effect = effects[effectIndex];

                if (effect == null)
                {
                    Debug.LogError($"{context.SourceKind} {context.DefinitionId} has null effect {effectIndex}");

                    continue;
                }

                if (_combatEffectModules.TryGet(effect.GetType(), out CombatEffectModule module) == false)
                {
                    Debug.LogError($"{context.SourceKind} {context.DefinitionId} effect {effectIndex} has an unknown type: {effect.GetType().Name}");

                    continue;
                }

                if (module.RequestKind == CombatEffectRequestKind.ChargedShot)
                {
                    Debug.LogError("Only LaunchChargedShotsSystem emits charged shots");

                    continue;
                }

                if (module.RequestKind == CombatEffectRequestKind.Batch)
                {
                    module.EmitRequest(game, effect, context, (ushort)effectIndex, NO_TARGET);

                    continue;
                }

                for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                    EmitTargetEffectIfAllowed(game, definitions, module, effect, context, (ushort)effectIndex, targets.NetworkIdAt(targetIndex));
            }
        }

        private void EmitTargetEffectIfAllowed(
            GameContext game,
            CombatCatalogData definitions,
            CombatEffectModule module,
            CombatEffectData effect,
            in CombatEffectContext context,
            ushort effectId,
            uint targetNetworkId
        )
        {
            if (targetNetworkId == NO_TARGET)
                return;

            bool needsTargetFilter = module.UsesDamageFilters == false;

            if (needsTargetFilter && CanAffect(game, definitions, context.SourceNetworkId, targetNetworkId) == false)
                return;

            module.EmitRequest(game, effect, context, effectId, targetNetworkId);
        }

        private bool CanAffect(GameContext game, CombatCatalogData definitions, uint sourceNetworkId, uint targetNetworkId)
        {
            GameEntity source = sourceNetworkId == NO_SOURCE ? null : game.GetEntityWithNetworkId(sourceNetworkId);
            GameEntity target = game.GetEntityWithNetworkId(targetNetworkId);
            uint tick = game.hasSimulationTick ? (uint)game.simulationTick.Value : FIRST_TICK;

            if (_playerInteraction.CanAffect(source, target) == false)
                return false;

            return _combatInvulnerability.IsShieldedFrom(source, target, definitions, tick) == false;
        }

    }
}
