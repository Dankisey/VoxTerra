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

            if (effect is SpawnZoneCombatEffectData zone)
            {
                GameEntity request = game.CreateEntity();
                request.AddZoneSpawnRequest(
                    CombatDefinition.IdOf(zone.Zone),
                    context.SourceNetworkId,
                    context.Origin,
                    context.Potency,
                    context.Tick);

                return true;
            }

            if (effect is SpawnProjectileCombatEffectData projectile)
            {
                GameEntity request = game.CreateEntity();
                request.AddProjectileSpawnRequest(
                    CombatDefinition.IdOf(projectile.Projectile),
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
                    CombatDefinition.IdOf(damage.DamageType),
                    context.Tick,
                    context.BatchId,
                    damage.IsIndirect);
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
                    CombatDefinition.IdOf(applyStatus.Status),
                    applyStatus.Potency,
                    context.Tick);

                return;
            }

            if (effect is CleanseCombatEffectData)
            {
                GameEntity request = game.CreateEntity();
                request.AddCleanseRequest(targetNetworkId);

                return;
            }

            if (effect is DispelStatusCombatEffectData dispel)
            {
                GameEntity request = game.CreateEntity();
                request.AddStatusDispelRequest(targetNetworkId, CombatDefinition.IdOf(dispel.Status));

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
                    CombatDefinition.IdOf(modifier.Stat),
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
                    KnockbackDirection(game, context, knockback, targetNetworkId),
                    knockback.Force * context.Potency);

                return;
            }

            if (effect is StaggerCombatEffectData stagger)
            {
                GameEntity request = game.CreateEntity();
                request.AddStaggerRequest(targetNetworkId, stagger.DurationTicks);

                return;
            }

            if (effect is GrantInvulnerabilityCombatEffectData invulnerability)
            {
                GameEntity request = game.CreateEntity();
                request.AddInvulnerabilityRequest(targetNetworkId, invulnerability.DurationTicks);

                return;
            }

            if (effect is GrantInvisibilityCombatEffectData invisibility)
            {
                GameEntity request = game.CreateEntity();
                request.AddInvisibilityRequest(targetNetworkId, invisibility.DurationTicks);

                return;
            }

            if (effect is GrantParryCombatEffectData parry)
            {
                GameEntity request = game.CreateEntity();
                request.AddParryRequest(targetNetworkId, parry.DurationTicks, parry.StaggerTicks);
            }
        }

        /// <summary>Куда толкать: от источника к цели или туда, куда целится исполнитель.</summary>
        /// <remarks>
        /// Вертикаль в горизонтальное направление добавляется отдельным числом, а не берётся
        /// из наклона взгляда: иначе высота скачка зависела бы от того, куда игрок смотрит,
        /// и прицел под ноги превращал бы прыжок в подскок на месте.
        /// </remarks>
        private static float3 KnockbackDirection(
            GameContext game,
            in CombatEffectContext context,
            KnockbackCombatEffectData knockback,
            uint targetNetworkId)
        {
            float3 horizontal = knockback.Direction == KnockbackDirectionSource.AlongAim
                ? AimDirection(context)
                : AwayFromSource(game, context, targetNetworkId);

            if (knockback.LiftShare <= 0f)
                return horizontal;

            return math.normalize(horizontal + new float3(0f, knockback.LiftShare, 0f));
        }

        /// <summary>Горизонтальное направление прицела исполнителя.</summary>
        private static float3 AimDirection(in CombatEffectContext context)
        {
            float3 direction = context.Direction;
            direction.y = 0f;

            return math.lengthsq(direction) > math.EPSILON ? math.normalize(direction) : new float3(0f, 0f, 1f);
        }

        /// <summary>От источника к цели; без разницы позиций остаётся направление удара.</summary>
        private static float3 AwayFromSource(GameContext game, in CombatEffectContext context, uint targetNetworkId)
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

            return AimDirection(context);
        }
    }
}
