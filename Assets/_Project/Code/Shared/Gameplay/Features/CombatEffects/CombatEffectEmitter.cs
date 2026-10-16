using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Modules;
using _Project.Code.Shared.Gameplay.Features.Health;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    public static class CombatEffectEmitter
    {
        private const uint FIRST_BATCH_ID = 1u;
        private const uint NO_TARGET = 0u;
        private const uint NO_SOURCE = 0u;
        private const uint FIRST_TICK = 0u;

        /// <summary>По номеру пачки урон одной эмиссии узнаётся как один удар.</summary>
        public static uint NextBatchId(GameContext game)
        {
            uint value = game.hasNextEffectBatchId ? game.nextEffectBatchId.Value : FIRST_BATCH_ID;
            game.ReplaceNextEffectBatchId(value + 1u);

            return value;
        }

        public static void Emit(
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

        public static void Emit(
            GameContext game,
            CombatCatalogData definitions,
            IReadOnlyList<CombatEffectData> effects,
            in CombatEffectContext context,
            in AbilityTargetBuffer targets
        )
        {
            if (effects == null)
            {
                Debug.LogError($"У {context.SourceKind} {context.DefinitionId} нет списка эффектов");

                return;
            }

            for (int effectIndex = 0; effectIndex < effects.Count; effectIndex++)
            {
                CombatEffectData effect = effects[effectIndex];

                if (effect == null)
                {
                    Debug.LogError($"У {context.SourceKind} {context.DefinitionId} пустой эффект {effectIndex}");

                    continue;
                }

                if (CombatEffectModules.Default.TryGet(effect.GetType(), out CombatEffectModule module) == false)
                {
                    Debug.LogError($"У {context.SourceKind} {context.DefinitionId} эффект {effectIndex} неизвестного типа: {effect.GetType().Name}");

                    continue;
                }

                if (module.RequestKind == CombatEffectRequestKind.ChargedShot)
                {
                    Debug.LogError("Выстрел из заряда выпускает только LaunchChargedShotsSystem");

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

        private static void EmitTargetEffectIfAllowed(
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

        /// <remarks>
        /// Урон между игроками и урон по неуязвимому решают свои фильтры ниже по тику: там же
        /// парирование и история на тике удара. Остальное отсекается здесь — и PvP, и неуязвимость.
        /// </remarks>
        private static bool CanAffect(GameContext game, CombatCatalogData definitions, uint sourceNetworkId, uint targetNetworkId)
        {
            GameEntity source = sourceNetworkId == NO_SOURCE ? null : game.GetEntityWithNetworkId(sourceNetworkId);
            GameEntity target = game.GetEntityWithNetworkId(targetNetworkId);
            uint tick = game.hasSimulationTick ? (uint)game.simulationTick.Value : FIRST_TICK;

            if (PlayerInteraction.CanAffect(source, target) == false)
                return false;

            return CombatInvulnerability.IsShieldedFrom(source, target, definitions, tick) == false;
        }

    }
}
