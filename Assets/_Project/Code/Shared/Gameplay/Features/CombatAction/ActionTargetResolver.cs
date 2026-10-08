using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Считает точку, направление и цели сработавшей инструкции по её выбору целей.</summary>
    /// <remarks>
    /// Кого накрыл объём, решает общий <see cref="CombatTargetPicker"/> — тот же, что у зон:
    /// правила отбора обязаны быть одни на весь бой. Инструкция при этом смотрит глазами
    /// исполнителя, а цели берёт там, где их видел игрок в тик срабатывания: у удалённого клиента
    /// между этим и нынешним положением цели пинг и интерполяция. Объём удара сюда не попадает —
    /// его судит строже <see cref="StrikeVolumeJudge"/>.
    /// </remarks>
    public sealed class ActionTargetResolver
    {
        private const float BODY_MIDDLE_SHARE = 0.5f;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly CombatTargetPicker _picker;
        private readonly AbilityAimPointFinder _aimPoints;
        private readonly AimedTargetFinder _aimedTargets;

        public ActionTargetResolver(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = game;
            _catalog = catalog;
            _history = history;
            _picker = new CombatTargetPicker(world);
            _aimPoints = new AbilityAimPointFinder(world, catalog);
            _aimedTargets = new AimedTargetFinder(game, world, catalog, history);
        }

        public AbilityTargetBuffer Resolve(in ActionFiring firing, List<GameEntity> candidates)
        {
            float3 origin = firing.SourceFeet;
            AbilityTargetBuffer targets = default;
            targets.Point = origin;
            targets.Direction = LookDirection.Of(firing.Action.LockedYaw, firing.Command.Pitch);

            switch (firing.Instruction.Targeting)
            {
                case SelfCombatTargetingData _:
                    targets.TryAdd(firing.SourceNetworkId);
                    break;

                case TrackedProjectileCombatTargetingData _:
                    GameEntity target = LivingEntityFinder.Find(_game, firing.ClaimedTargetNetworkId);
                    bool hasAim = target != null && firing.Source.hasMobAimPoint;
                    targets.Direction = float3.zero;

                    if (hasAim)
                    {
                        targets.Point = firing.Source.mobAimPoint.Value;
                        float height = firing.Source.hasCapsuleShape ? firing.Source.capsuleShape.Height : 0f;
                        float3 launchPoint = ProjectileLaunchPoint.AtChestOf(origin, height);
                        targets.Direction = math.normalizesafe(targets.Point - launchPoint);
                    }

                    break;

                case DirectionCombatTargetingData direction:
                    _aimPoints.Find(firing.Command, origin, direction.Distance, ref targets);
                    break;

                case AimPointCombatTargetingData aimPoint:
                    _aimPoints.Find(firing.Command, origin, aimPoint.MaxDistance, ref targets);
                    break;

                case PointFromAimCombatTargetingData pointFromAim:
                    _aimPoints.Find(firing.Command, origin, pointFromAim.MaxDistance, ref targets);
                    break;

                case RadialAroundSelfCombatTargetingData radial:
                    CombatHitShape sphere = SphereAroundBody(firing.Source, origin, radial.Radius);
                    CombatTargetQuery aroundSelf = new CombatTargetQuery(sphere, firing.Source, firing.SourceNetworkId, radial.Side, radial.IncludesSelf, radial.MaxTargets);
                    _picker.Pick(AsSeenByCaster(aroundSelf, firing), candidates, ref targets);
                    break;

                case TargetsInVolumeCombatTargetingData volume when volume.Volume != null:
                    CombatHitShape shape = volume.Volume.ToWorld(origin, firing.Action.LockedYaw);
                    CombatTargetQuery inVolume = new CombatTargetQuery(shape, firing.Source, firing.SourceNetworkId, volume.Side, volume.IncludesSelf, volume.MaxTargets);
                    _picker.Pick(AsSeenByCaster(inVolume, firing), candidates, ref targets);
                    break;

                case AimedTargetCombatTargetingData aimedTarget:
                    _aimedTargets.Find(firing, aimedTarget, ref targets);
                    break;
            }

            return targets;
        }

        /// <remarks>
        /// Исполнитель стоит там, где стоит сейчас: его позицию сервер и так считает по его же
        /// командам. Откатываются только цели — их игрок видел в прошлом.
        /// </remarks>
        private CombatTargetQuery AsSeenByCaster(CombatTargetQuery query, in ActionFiring firing)
        {
            float3 eye = CombatAimOrigin.EyeOf(firing.SourceFeet, firing.Action.LockedYaw, _catalog.Aim);
            CombatTargetQuery seen = query.SeenFrom(eye);
            uint serverTick = (uint)_game.simulationTick.Value;

            if (CombatHistory.CanUsePastPoses(_history, serverTick, firing.Tick) == false)
                return seen;

            return seen.WithPosesAt(_history, firing.Tick);
        }

        /// <summary>Вокруг середины роста: от ступней волна не достала бы стоящих выше.</summary>
        private static CombatHitShape SphereAroundBody(GameEntity source, float3 origin, float radius)
        {
            float height = source.hasCapsuleShape ? source.capsuleShape.Height : 0f;
            float3 center = origin + new float3(0f, height * BODY_MIDDLE_SHARE, 0f);

            return new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, radius, 0f, 0f, 0, 1f);
        }
    }
}
