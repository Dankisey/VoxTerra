using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Судит шаг удара объёмом: кого задел клинок там, где их видел атакующий, и выпускает эффекты по каждому.</summary>
    /// <remarks>
    /// Лаг-компенсация здесь строгая, как у катаны всегда: повтор запуска и слишком старый шаг
    /// отбрасываются целиком (<see cref="ICombatHistory.TryAcceptAction"/>, <see cref="ICombatHistory.CanRewindTo"/>),
    /// цель берётся из кадра истории на тик шага вместе с неуязвимостью на тот тик, а атакующий —
    /// текущей позицией, потому что это результат той же команды. Каждая задетая цель получает
    /// свою пачку эффектов: так урон одного реза по двум целям остаётся двумя ударами.
    /// Цели приходят отсортированными по <c>NetworkId</c>: от порядка зависит порядок запросов.
    /// </remarks>
    public sealed class StrikeVolumeJudge
    {
        private const bool IS_HISTORICALLY_VALIDATED = true;
        private const byte WHOLE_BODY_ZONE = 0;
        private const float WHOLE_BODY_MULTIPLIER = 1f;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(1);

        public StrikeVolumeJudge(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = game;
            _world = world;
            _catalog = catalog;
            _history = history;
        }

        private uint CurrentTick => (uint)_game.simulationTick.Value;

        /// <returns>Кого шаг удара задел: по этому инструкции узнают событие «попал».</returns>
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

        /// <remarks>
        /// Повтор и дедупликацию решает экземпляр действия с request ID старта, один раз. Окно отката
        /// проверяется на каждом шаге: шаг заявляет свой тик, и принятый старт не делает законным
        /// любой следующий. Без истории (в тестах) судить в прошлом нечем, и шаг судится по текущим позам.
        /// </remarks>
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

            HitboxPose hitboxPose = HitboxPoseOf(targetNetworkId, targetPose);

            if (CombatHitQuery.TryHit(attackShape, hitboxPose, out hit) == false)
                return false;

            // От глаз, как у способностей: из ступней луч упирался в уступ, на котором стоит цель.
            float3 eye = CombatAimOrigin.EyeOf(firing.SourceFeet, firing.Action.LockedYaw, _catalog.Aim);

            return CombatHitQuery.HasVoxelVisibility(_world, eye, hit.TargetPoint);
        }

        /// <remarks>
        /// Цель — из истории на тике шага: так сервер видит её там, где её видел атакующий, вместе
        /// с неуязвимостью на тот тик. Без истории (в тестах) — нынешняя, с неуязвимостью на тот же тик.
        /// </remarks>
        private bool TryGetTargetPose(GameEntity target, uint judgedTick, out CombatHistoryPose pose)
        {
            if (_history != null)
                return _history.TryGetPose(judgedTick, target.networkId.Value, out pose);

            pose = new CombatHistoryPose
            {
                NetworkId = target.networkId.Value,
                Position = target.position.Value,
                Radius = target.capsuleShape.Radius,
                Height = target.capsuleShape.Height,
                IsAlive = true,
                IsInvulnerable = CombatInvulnerability.IsInvulnerable(target, _catalog.Definitions, judgedTick)
            };

            return true;
        }

        private HitboxPose HitboxPoseOf(uint networkId, CombatHistoryPose target)
        {
            _targetZones.Clear();
            _targetZones.Add(CombatHitShape.Capsule(target.Position, target.Radius, target.Height, WHOLE_BODY_ZONE, WHOLE_BODY_MULTIPLIER));

            return new HitboxPose(networkId, _targetZones);
        }

        private void EmitHitEffects(in ActionFiring firing, uint targetNetworkId, CombatHitResult hit)
        {
            float3 strikeDirection = math.mul(quaternion.RotateY(firing.Action.LockedYaw), new float3(0f, 0f, 1f));
            CombatEffectContext context = new(
                firing.SourceNetworkId,
                CombatActionSource.KindOf(firing.Definition),
                CombatActionSource.IdOf(firing.Action, firing.Definition),
                CombatEffectEmitter.NextBatchId(_game),
                firing.Tick,
                hit.DamageMultiplier,
                firing.SourceFeet,
                strikeDirection,
                IS_HISTORICALLY_VALIDATED
            );

            CombatEffectEmitter.Emit(_game, _catalog.Definitions, firing.Instruction.Effects, context, targetNetworkId);
        }
    }
}
