using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Melee.Systems
{
    /// <summary>Создаёт авторитетные запросы урона по целям в активном секторе катаны.</summary>
    /// <remarks>
    /// Обе группы сортируются по <c>NetworkId</c>: порядок создания запросов влияет на конвейер дальше.
    /// Запись попадания — отдельная сущность, чтобы активная фаза не ударила одну цель дважды.
    /// Каждый активный шаг судится в тике <see cref="KatanaStrikeTiming"/>, в том же, что и косметика владельца.
    /// </remarks>
    public sealed class CreateKatanaDamageRequestsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const bool IS_HISTORICALLY_VALIDATED = true;

        private readonly List<GameEntity> _attackerBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _recordBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<CombatHitShape> _targetZones = new(1);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly IGroup<GameEntity> _attackers;
        private readonly IGroup<GameEntity> _targets;
        private readonly IGroup<GameEntity> _records;

        public CreateKatanaDamageRequestsSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history = null)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _history = history;
            _attackers = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CombatActionState).NoneOf(GameMatcher.Dead));
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health).NoneOf(GameMatcher.Dead));
            _records = _game.GetGroup(GameMatcher.AllOf(GameMatcher.MeleeHitRecord));
        }

        private uint CurrentTick => (uint)_game.simulationTick.Value;

        public void Execute()
        {
            List<GameEntity> attackers = _attackers.GetEntities(_attackerBuffer);
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);

            if (attackers.Count == 0 || targets.Count == 0)
                return;

            attackers.Sort(_byNetworkId);
            targets.Sort(_byNetworkId);
            _records.GetEntities(_recordBuffer);

            foreach (GameEntity attacker in attackers)
                StrikeTargets(attacker, targets);
        }

        private void StrikeTargets(GameEntity attacker, List<GameEntity> targets)
        {
            CombatActionStateComponent actionState = attacker.combatActionState;
            bool isActiveKatanaStrike = actionState.ActionId == (ushort)CombatActionId.Katana
                && actionState.PhaseIndex == (byte)CombatActionPhase.Active;

            if (isActiveKatanaStrike == false || TryGetStrike(actionState, out CombatActionTiming strike) == false)
                return;

            uint judgedTick = KatanaStrikeTiming.JudgedTickOf(attacker, CurrentTick);

            if (CanJudgeStrikeAt(attacker, actionState, judgedTick) == false)
                return;

            CombatHitShape attackShape = strike.HitShape.ToWorld(attacker.position.Value, actionState.LockedYaw);

            foreach (GameEntity target in targets)
            {
                if (TryHit(attacker, target, actionState, attackShape, judgedTick, out CombatHitResult hit) == false)
                    continue;

                EmitHitEffects(attacker, target, strike, hit, actionState);
                CreateHitRecord(attacker.networkId.Value, actionState.ActionInstanceId, target.networkId.Value);
            }
        }

        private bool TryGetStrike(CombatActionStateComponent actionState, out CombatActionTiming strike)
        {
            MeleeWeaponDefinition katana = _catalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana);
            bool hasStrike = katana != null && actionState.ComboIndex < katana.Actions.Count;
            strike = hasStrike ? katana.Actions[actionState.ComboIndex] : null;

            return strike != null && strike.HitShape != null;
        }

        private bool TryHit(
            GameEntity attacker,
            GameEntity target,
            CombatActionStateComponent actionState,
            CombatHitShape attackShape,
            uint judgedTick,
            out CombatHitResult hit
        )
        {
            hit = default;
            uint targetNetworkId = target.networkId.Value;
            bool isSelf = targetNetworkId == attacker.networkId.Value;

            if (isSelf || WasAlreadyHit(attacker.networkId.Value, actionState.ActionInstanceId, targetNetworkId))
                return false;

            bool hasPose = TryGetTargetPose(target, judgedTick, out CombatHistoryPose targetPose);

            if (hasPose == false || targetPose.IsAlive == false || targetPose.IsInvulnerable)
                return false;

            HitboxPose hitboxPose = HitboxPoseOf(targetNetworkId, targetPose);

            if (CombatHitQuery.TryHit(attackShape, hitboxPose, out hit) == false)
                return false;

            // От глаз, как у способностей: из ступней луч упирался в уступ, на котором стоит цель.
            float3 eye = CombatAimOrigin.EyeOf(attacker.position.Value, actionState.LockedYaw, _catalog.Aim);

            return CombatHitQuery.HasVoxelVisibility(_world, eye, hit.TargetPoint);
        }

        /// <remarks>
        /// Повтор и дедупликацию решает экземпляр действия с request ID старта, один раз. Окно отката
        /// проверяется на каждом шаге: шаг заявляет свой тик, и принятый старт не делает законным
        /// любой следующий. Без истории (в тестах) судить в прошлом нечем, и шаг судится по текущим позам.
        /// </remarks>
        private bool CanJudgeStrikeAt(GameEntity attacker, CombatActionStateComponent action, uint judgedTick)
        {
            if (_history == null)
                return true;

            uint serverTick = CurrentTick;
            bool isActionAccepted = _history.TryAcceptAction(
                serverTick,
                attacker.networkId.Value,
                action.ActionInstanceId,
                judgedTick,
                action.RequestId
            );

            return isActionAccepted && _history.CanRewindTo(serverTick, judgedTick);
        }

        /// <remarks>
        /// Цель — из истории на тике шага: так сервер видит её там, где её видел атакующий, вместе
        /// с неуязвимостью на тот тик. Атакующий при этом берётся текущим — это результат той же
        /// команды, и владелец предсказал ровно его.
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
                IsInvulnerable = CombatInvulnerability.IsInvulnerable(target, _catalog.Definitions.Dodge, judgedTick)
            };

            return true;
        }

        private HitboxPose HitboxPoseOf(uint networkId, CombatHistoryPose target)
        {
            _targetZones.Clear();
            _targetZones.Add(CombatHitShape.Capsule(target.Position, target.Radius, target.Height, 0, 1f));

            return new HitboxPose(networkId, _targetZones);
        }

        private void EmitHitEffects(GameEntity attacker, GameEntity target, CombatActionTiming strike, CombatHitResult hit, CombatActionStateComponent actionState)
        {
            float3 strikeDirection = math.mul(quaternion.RotateY(actionState.LockedYaw), new float3(0f, 0f, 1f));
            CombatEffectContext context = new(
                attacker.networkId.Value,
                CombatSourceKind.Action,
                actionState.ActionId,
                CombatEffectEmitter.NextBatchId(_game),
                actionState.ClaimedTick,
                hit.DamageMultiplier,
                attacker.position.Value,
                strikeDirection,
                IS_HISTORICALLY_VALIDATED
            );

            CombatEffectEmitter.Emit(_game, strike.Effects, context, target.networkId.Value);
        }

        private bool WasAlreadyHit(uint sourceNetworkId, uint actionInstanceId, uint targetNetworkId)
        {
            foreach (GameEntity recordEntity in _recordBuffer)
            {
                MeleeHitRecordComponent record = recordEntity.meleeHitRecord;
                bool isSameHit = record.SourceNetworkId == sourceNetworkId
                    && record.ActionInstanceId == actionInstanceId
                    && record.TargetNetworkId == targetNetworkId;

                if (isSameHit)
                    return true;
            }

            return false;
        }

        private void CreateHitRecord(uint sourceNetworkId, uint actionInstanceId, uint targetNetworkId)
        {
            GameEntity record = _game.CreateEntity();
            record.AddMeleeHitRecord(sourceNetworkId, actionInstanceId, targetNetworkId);
            _recordBuffer.Add(record);
        }
    }
}
