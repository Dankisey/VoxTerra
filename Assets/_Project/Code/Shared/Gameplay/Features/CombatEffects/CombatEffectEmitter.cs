using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Единственное место, где данные эффекта становятся сущностью-запросом.</summary>
    /// <remarks>
    /// Исполняет запрос процессор своей механики ниже по тику. Эмиссия воспроизводима: цели приходят
    /// отсортированными, а запросы создаются в порядке эффектов definition. Всё, что длится, —
    /// статус: здесь его только заказывают через <c>ApplyStatus</c>.
    /// </remarks>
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

                if (TryEmitBatchEffect(game, effect, context))
                    continue;

                for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                    EmitTargetEffectIfAllowed(game, definitions, effect, context, (ushort)effectIndex, targets.NetworkIdAt(targetIndex));
            }
        }

        /// <summary>Эффекты, которым цель не нужна: они принадлежат самой пачке.</summary>
        private static bool TryEmitBatchEffect(GameContext game, CombatEffectData effect, in CombatEffectContext context)
        {
            switch (effect)
            {
                case SpawnZoneCombatEffectData zone:
                    ushort zoneId = CombatDefinition.IdOf(zone.Zone);
                    game.CreateEntity().AddZoneSpawnRequest(zoneId, context.SourceNetworkId, context.Origin, context.Potency, context.Tick);
                    return true;

                case SpawnProjectileCombatEffectData projectile:
                    ushort projectileId = CombatDefinition.IdOf(projectile.Projectile);
                    game.CreateEntity().AddProjectileSpawnRequest(projectileId, context.SourceNetworkId, context.Origin, context.Direction, context.Potency, context.Tick);
                    return true;

                default:
                    return false;
            }
        }

        private static void EmitTargetEffectIfAllowed(
            GameContext game,
            CombatCatalogData definitions,
            CombatEffectData effect,
            in CombatEffectContext context,
            ushort effectId,
            uint targetNetworkId
        )
        {
            if (targetNetworkId == NO_TARGET)
                return;

            bool isDamage = effect is DamageCombatEffectData;

            if (isDamage == false && CanAffect(game, definitions, context.SourceNetworkId, targetNetworkId) == false)
                return;

            switch (effect)
            {
                case DamageCombatEffectData damage:
                    EmitDamage(game, damage, context, effectId, targetNetworkId);
                    break;

                case HealCombatEffectData heal:
                    game.CreateEntity().AddHealRequest(targetNetworkId, context.SourceNetworkId, heal.Amount * context.Potency);
                    break;

                case ApplyStatusCombatEffectData applyStatus:
                    ushort statusId = CombatDefinition.IdOf(applyStatus.Status);
                    game.CreateEntity().AddStatusApplyRequest(targetNetworkId, context.SourceNetworkId, statusId, applyStatus.Potency, context.Tick);
                    break;

                case CleanseCombatEffectData _:
                    game.CreateEntity().AddCleanseRequest(targetNetworkId);
                    break;

                case DispelStatusCombatEffectData dispel:
                    game.CreateEntity().AddStatusDispelRequest(targetNetworkId, CombatDefinition.IdOf(dispel.Status));
                    break;

                case KnockbackCombatEffectData knockback:
                    EmitKnockback(game, knockback, context, targetNetworkId);
                    break;

                case StaggerCombatEffectData stagger:
                    game.CreateEntity().AddStaggerRequest(targetNetworkId, stagger.DurationTicks);
                    break;
            }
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

        private static void EmitDamage(GameContext game, DamageCombatEffectData damage, in CombatEffectContext context, ushort effectId, uint targetNetworkId)
        {
            GameEntity request = game.CreateEntity();
            float amount = damage.Amount * context.Potency;
            ushort damageTypeId = CombatDefinition.IdOf(damage.DamageType);

            request.AddDamageRequest(
                targetNetworkId,
                context.SourceNetworkId,
                amount,
                context.SourceKind,
                context.DefinitionId,
                effectId,
                damageTypeId,
                context.Tick,
                context.BatchId,
                damage.IsIndirect
            );
            request.isDamageHistoricalStateValidated = context.IsHistoricallyValidated;
        }

        private static void EmitKnockback(GameContext game, KnockbackCombatEffectData knockback, in CombatEffectContext context, uint targetNetworkId)
        {
            Unity.Mathematics.float3 direction = KnockbackDirectionFinder.Find(game, context, knockback, targetNetworkId);
            float force = knockback.Force * context.Potency;

            game.CreateEntity().AddKnockbackRequest(targetNetworkId, direction, force);
        }
    }
}
