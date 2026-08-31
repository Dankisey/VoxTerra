using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.Features.Status;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Превращает список атомарных эффектов в обычные ECS-запросы.</summary>
    /// <remarks>
    /// Это единственное место, где данные эффекта становятся сущностью-запросом. Дальше
    /// каждый запрос исполняет процессор своей механики в фиксированном порядке фич, поэтому
    /// новая комбинация уже существующих эффектов не требует ни одного нового класса.
    ///
    /// Эмиссия обязана быть воспроизводимой: цели приходят уже отсортированными по
    /// NetworkId, а порядок создания запросов повторяет порядок эффектов в definition.
    /// </remarks>
    public static class CombatEffectEmitter
    {
        /// <summary>Выдаёт номер следующей пачки; по нему вампиризм находит свой урон.</summary>
        public static uint NextBatchId(GameContext game)
        {
            uint value = game.hasNextEffectBatchId ? game.nextEffectBatchId.Value : 1u;
            game.ReplaceNextEffectBatchId(value + 1u);

            return value;
        }

        /// <summary>Эмитит эффекты на одну цель.</summary>
        public static void Emit(
            GameContext game,
            IReadOnlyList<CombatEffectData> effects,
            in CombatEffectContext context,
            uint targetNetworkId)
        {
            AbilityTargetBuffer targets = default(AbilityTargetBuffer);
            targets.TryAdd(targetNetworkId);
            Emit(game, effects, context, targets);
        }

        /// <summary>Эмитит эффекты на весь набор целей одной пачкой.</summary>
        public static void Emit(
            GameContext game,
            IReadOnlyList<CombatEffectData> effects,
            in CombatEffectContext context,
            in AbilityTargetBuffer targets)
        {
            if (effects == null)
                return;

            for (int effectIndex = 0; effectIndex < effects.Count; effectIndex++)
            {
                CombatEffectData effect = effects[effectIndex];

                if (effect == null)
                    continue;

                if (EmitSourceEffect(game, effect, context))
                    continue;

                for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                    EmitTargetEffect(game, effect, context, (ushort)effectIndex, targets.NetworkIdAt(targetIndex));
            }
        }

        /// <summary>Эффекты, которым цель не нужна: они принадлежат самой пачке.</summary>
        private static bool EmitSourceEffect(GameContext game, CombatEffectData effect, in CombatEffectContext context)
        {
            if (effect is LifestealCombatEffectData lifesteal)
            {
                GameEntity request = game.CreateEntity();
                request.AddLifestealRequest(context.SourceNetworkId, lifesteal.Fraction, lifesteal.DurationTicks);

                return true;
            }

            if (effect is SpawnProjectileCombatEffectData projectile)
            {
                GameEntity request = game.CreateEntity();
                request.AddProjectileSpawnRequest(
                    projectile.ProjectileId,
                    context.SourceNetworkId,
                    context.Origin,
                    context.Direction,
                    context.Potency,
                    context.Tick);

                return true;
            }

            return false;
        }

        private static void EmitTargetEffect(
            GameContext game,
            CombatEffectData effect,
            in CombatEffectContext context,
            ushort effectId,
            uint targetNetworkId)
        {
            if (targetNetworkId == 0u)
                return;

            if (effect is DamageCombatEffectData damage)
            {
                GameEntity request = game.CreateEntity();
                request.AddDamageRequest(
                    targetNetworkId,
                    context.SourceNetworkId,
                    damage.Amount * context.Potency,
                    context.SourceKind,
                    context.DefinitionId,
                    effectId,
                    damage.DamageTypeId,
                    context.Tick,
                    context.BatchId);
                request.isDamageHistoricalStateValidated = context.IsHistoricallyValidated;

                return;
            }

            if (effect is HealCombatEffectData heal)
            {
                GameEntity request = game.CreateEntity();
                request.AddHealRequest(targetNetworkId, context.SourceNetworkId, heal.Amount * context.Potency);

                return;
            }

            if (effect is ApplyStatusCombatEffectData applyStatus)
            {
                GameEntity request = game.CreateEntity();
                request.AddStatusApplyRequest(
                    targetNetworkId,
                    context.SourceNetworkId,
                    applyStatus.StatusId,
                    applyStatus.Potency,
                    context.Tick);

                return;
            }

            if (effect is DispelStatusCombatEffectData dispel)
            {
                GameEntity request = game.CreateEntity();
                request.AddStatusDispelRequest(targetNetworkId, dispel.StatusId);

                return;
            }

            if (effect is ModifyStatCombatEffectData modifier)
            {
                GameEntity request = game.CreateEntity();
                request.AddStatModifierRequest(
                    targetNetworkId,
                    context.SourceNetworkId,
                    context.DefinitionId,
                    effectId,
                    modifier.StatId,
                    modifier.Add,
                    modifier.Multiply,
                    modifier.DurationTicks,
                    modifier.RemoveOnDeath,
                    context.Tick);

                return;
            }

            if (effect is KnockbackCombatEffectData knockback)
            {
                GameEntity request = game.CreateEntity();
                request.AddKnockbackRequest(
                    targetNetworkId,
                    KnockbackDirection(game, context, targetNetworkId),
                    knockback.Force * context.Potency);

                return;
            }

            if (effect is StaggerCombatEffectData stagger)
            {
                GameEntity request = game.CreateEntity();
                request.AddStaggerRequest(targetNetworkId, stagger.DurationTicks);

                return;
            }

            if (effect is ResourceChangeCombatEffectData resource)
            {
                GameEntity request = game.CreateEntity();
                request.AddResourceChangeRequest(targetNetworkId, resource.Amount * context.Potency);
            }
        }

        /// <summary>Толкает от источника к цели; без разницы позиций остаётся направление удара.</summary>
        private static float3 KnockbackDirection(GameContext game, in CombatEffectContext context, uint targetNetworkId)
        {
            GameEntity source = context.SourceNetworkId == 0u
                ? null
                : game.GetEntityWithNetworkId(context.SourceNetworkId);
            GameEntity target = game.GetEntityWithNetworkId(targetNetworkId);

            if (source != null && source.hasPosition && target != null && target.hasPosition)
            {
                float3 offset = target.position.Value - source.position.Value;
                offset.y = 0f;

                if (math.lengthsq(offset) > math.EPSILON)
                    return math.normalize(offset);
            }

            float3 direction = context.Direction;
            direction.y = 0f;

            return math.lengthsq(direction) > math.EPSILON ? math.normalize(direction) : new float3(0f, 0f, 1f);
        }
    }
}
