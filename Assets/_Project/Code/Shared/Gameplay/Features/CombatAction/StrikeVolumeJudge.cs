using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class StrikeVolumeJudge
    {
        private const bool IS_HISTORICALLY_VALIDATED = true;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(1);
        private readonly CombatActionSource _combatActionSource;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;

        public StrikeVolumeJudge(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history,
            CombatActionSource combatActionSourceDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatEffectEmitter combatEffectEmitterDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency
        )
        {
            _combatActionSource = combatActionSourceDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatEffectEmitter = combatEffectEmitterDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _game = game;
            _world = world;
            _catalog = catalog;
            _history = history;
        }

        private uint CurrentTick => (uint)_game.simulationTick.Value;

        public AbilityTargetBuffer Strike(in ActionFiring firing, CombatHitShapeDefinition volume, List<GameEntity> targets, ActionHitRecords records)
        {
            AbilityTargetBuffer struck = default;

            if (volume == null || CanJudgeStepAt(firing) == false)
                return struck;

            CombatHitShape attackShape = volume.ToWorld(firing.SourceFeet, firing.Action.LockedYaw);

            foreach (GameEntity target in targets)
            {
                uint targetNetworkId = target.networkId.Value;
                bool wasAlreadyHit = firing.IsRepeating && records.WasHit(firing, targetNetworkId);

                if (wasAlreadyHit || TryHit(firing, target, attackShape, out CombatHitResult hit) == false)
                    continue;

                EmitHitEffects(firing, targetNetworkId, hit);
                struck.TryAdd(targetNetworkId);

                if (firing.IsRepeating)
                    records.Record(firing, targetNetworkId);
            }

            return struck;
        }

        private bool CanJudgeStepAt(in ActionFiring firing)
        {
            if (_history == null)
                return true;

            uint serverTick = CurrentTick;
            bool isActionAccepted = _history.TryAcceptAction(
                serverTick,
                firing.SourceNetworkId,
                firing.Action.ActionInstanceId,
                firing.Tick,
                firing.Action.RequestId
            );

            return isActionAccepted && _history.CanRewindTo(serverTick, firing.Tick);
        }

        private bool TryHit(in ActionFiring firing, GameEntity target, CombatHitShape attackShape, out CombatHitResult hit)
        {
            hit = default;
            uint targetNetworkId = target.networkId.Value;
            bool isSelf = targetNetworkId == firing.SourceNetworkId;

            if (isSelf)
                return false;

            bool hasPose = TryGetTargetPose(target, firing.Tick, out CombatHistoryPose targetPose);

            if (hasPose == false || targetPose.IsAlive == false || targetPose.IsInvulnerable)
                return false;

            HitboxPose hitboxPose = _combatPoseGeometry.ToHitboxPose(targetNetworkId, targetPose, _targetZones);

            if (_combatHitQuery.TryHit(attackShape, hitboxPose, out hit) == false)
                return false;

            float3 eye = _combatAimOrigin.EyeOf(firing.SourceFeet, firing.Action.LockedYaw, _catalog.Aim);

            return _combatHitQuery.HasVoxelVisibility(_world, eye, hit.TargetPoint);
        }

        private bool TryGetTargetPose(GameEntity target, uint judgedTick, out CombatHistoryPose pose)
        {
            CombatPoseTime time = new CombatPoseTime(_history, CurrentTick, judgedTick);

            if (_combatPoseReader.TryReadPose(target, time, out pose) == false)
                return false;

            if (time.IsPresent)
                pose.IsInvulnerable = _combatInvulnerability.IsInvulnerable(target, _catalog.Definitions, judgedTick);

            return true;
        }

        private void EmitHitEffects(in ActionFiring firing, uint targetNetworkId, CombatHitResult hit)
        {
            float3 strikeDirection = math.mul(quaternion.RotateY(firing.Action.LockedYaw), new float3(0f, 0f, 1f));
            CombatEffectContext context = new CombatEffectContext(
                firing.SourceNetworkId,
                _combatActionSource.KindOf(firing.Definition),
                _combatActionSource.IdOf(firing.Action, firing.Definition),
                _combatEffectEmitter.NextBatchId(_game),
                firing.Tick,
                hit.DamageMultiplier,
                firing.SourceFeet,
                strikeDirection,
                IS_HISTORICALLY_VALIDATED
            )
                .WithWeakSpot(default(WeakSpotJudge).IsWeakSpot(hit.DamageMultiplier));
            _combatEffectEmitter.Emit(_game, _catalog.Definitions, firing.Instruction.Effects, context, targetNetworkId);
        }
    }
}
