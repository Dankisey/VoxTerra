using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Net;
using Entitas;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Рассылает клиентам уже применённый урон и удавшиеся парирования.</summary>
    /// <remarks>
    /// Однотиковые <c>DamageApplied</c> и <c>DamageParried</c> видны здесь до cleanup.
    /// Про попадание система не решает: геометрию, PvP и здоровье к этому моменту уже проверил сервер.
    /// В цифру уходит полная сила удара, а не списанное здоровье: на добивании иначе атакующий
    /// видел бы одно число, а жертва и зрители — другое.
    /// </remarks>
    public sealed class SynchronizeCombatFeedbackSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const float IMPACT_HEIGHT_SHARE = 0.55f;
        private const uint NO_SOURCE = 0u;

        private readonly List<GameEntity> _appliedBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _parriedBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byFeedbackKey = CompareFeedbackKeys;
        private readonly GameContext _game;
        private readonly NetworkManager _network;
        private readonly IGroup<GameEntity> _appliedDamage;
        private readonly IGroup<GameEntity> _parriedDamage;

        public SynchronizeCombatFeedbackSystem(Contexts contexts, NetworkManager network)
        {
            _game = contexts.game;
            _network = network;
            _appliedDamage = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied));
            _parriedDamage = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageParried));
        }

        public void Execute()
        {
            List<GameEntity> applied = _appliedDamage.GetEntities(_appliedBuffer);
            List<GameEntity> parried = _parriedDamage.GetEntities(_parriedBuffer);
            applied.Sort(_byFeedbackKey);
            parried.Sort(_byFeedbackKey);

            foreach (GameEntity request in applied)
                AnnounceDamage(request);

            foreach (GameEntity request in parried)
                AnnounceParry(request);
        }

        private void AnnounceDamage(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;

            if (request.SourceNetworkId == NO_SOURCE)
                return;

            Vector3 impactPosition = ImpactPositionOn(request.TargetNetworkId);
            Vector3 impactDirection = ImpactDirection(request.SourceNetworkId, request.TargetNetworkId);
            bool isPredictedByOwner = IsPredictedByOwner(request.SourceKind, request.DefinitionId);
            CombatFeedbackMessage message = new(
                request.SourceNetworkId,
                request.TargetNetworkId,
                request.SourceKind,
                request.DefinitionId,
                request.EffectId,
                request.OriginalTick,
                entity.damageApplied.FullAmount,
                impactPosition,
                impactDirection,
                isPredictedByOwner
            );

            _network.ServerManager.Broadcast(message);
        }

        /// <remarks>Без этого сообщения парирование на экране неотличимо от промаха.</remarks>
        private void AnnounceParry(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            Vector3 impactPosition = ImpactPositionOn(request.TargetNetworkId);
            CombatParryMessage message = new(request.TargetNetworkId, request.SourceNetworkId, impactPosition, request.OriginalTick);

            _network.ServerManager.Broadcast(message);
        }

        private Vector3 ImpactPositionOn(uint targetNetworkId)
        {
            GameEntity target = _game.GetEntityWithNetworkId(targetNetworkId);
            bool hasPosition = target != null && target.isEnabled && target.hasPosition;

            if (hasPosition == false)
                return Vector3.zero;

            float height = target.hasCapsuleShape ? target.capsuleShape.Height : 0f;
            float3 impactOffset = new(0f, height * IMPACT_HEIGHT_SHARE, 0f);

            return target.position.Value + impactOffset;
        }

        private Vector3 ImpactDirection(uint sourceNetworkId, uint targetNetworkId)
        {
            GameEntity source = _game.GetEntityWithNetworkId(sourceNetworkId);
            GameEntity target = _game.GetEntityWithNetworkId(targetNetworkId);
            bool haveBothPositions = source != null && target != null && source.hasPosition && target.hasPosition;

            if (haveBothPositions == false)
                return Vector3.forward;

            float3 direction = target.position.Value - source.position.Value;
            direction.y = 0f;
            bool hasHorizontalDirection = math.lengthsq(direction) > math.EPSILON;

            return hasHorizontalDirection ? (Vector3)math.normalize(direction) : Vector3.forward;
        }

        /// <remarks>
        /// Владелец предсказывает только попадание катаной. Стрелу клиент не считает, и пометить
        /// её предсказанной значило бы подавить единственное событие о попадании.
        /// </remarks>
        private static bool IsPredictedByOwner(CombatSourceKind sourceKind, ushort definitionId)
        {
            return sourceKind == CombatSourceKind.Action && definitionId == (ushort)CombatActionId.Katana;
        }

        private static int CompareFeedbackKeys(GameEntity left, GameEntity right)
        {
            DamageRequestComponent leftRequest = left.damageRequest;
            DamageRequestComponent rightRequest = right.damageRequest;
            int bySource = leftRequest.SourceNetworkId.CompareTo(rightRequest.SourceNetworkId);

            if (bySource != 0)
                return bySource;

            int byTarget = leftRequest.TargetNetworkId.CompareTo(rightRequest.TargetNetworkId);

            if (byTarget != 0)
                return byTarget;

            int byTick = leftRequest.OriginalTick.CompareTo(rightRequest.OriginalTick);

            return byTick != 0 ? byTick : leftRequest.EffectId.CompareTo(rightRequest.EffectId);
        }
    }
}
