using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using Entitas;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Рассылает клиентам только тот урон, который уже применил Health pipeline.</summary>
    /// <remarks>
    /// Система стоит в последнем sync-слое и видит однотиковый <c>DamageApplied</c> до
    /// cleanup. Она не решает, было ли попадание: к этому моменту сервер уже проверил
    /// геометрию, PvP, исторические i-frames и изменил здоровье цели.
    /// </remarks>
    public sealed class SynchronizeCombatFeedbackSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const float IMPACT_HEIGHT_SHARE = 0.55f;

        private readonly GameContext _game;
        private readonly NetworkManager _network;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _appliedDamage;
        private readonly IGroup<GameEntity> _parriedDamage;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _parriedBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byFeedbackKey = CompareFeedbackKeys;

        public SynchronizeCombatFeedbackSystem(
            Contexts contexts,
            NetworkManager network,
            CombatCatalog catalog)
        {
            _game = contexts.game;
            _network = network;
            _catalog = catalog;
            _appliedDamage = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied));
            _parriedDamage = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageParried));
        }

        public void Execute()
        {
            List<GameEntity> requests = _appliedDamage.GetEntities(_buffer);
            requests.Sort(_byFeedbackKey);

            for (int index = 0; index < requests.Count; index++)
                Synchronize(requests[index]);

            List<GameEntity> parried = _parriedDamage.GetEntities(_parriedBuffer);
            parried.Sort(_byFeedbackKey);

            for (int index = 0; index < parried.Count; index++)
                SynchronizeParry(parried[index]);
        }

        /// <summary>Рассылает удавшееся парирование: урона в нём нет, есть только искры.</summary>
        /// <remarks>
        /// Погашенный запрос живёт один тик и до cleanup виден отсюда, как и применённый урон.
        /// Без этого сообщения парирование на экране неотличимо от промаха атакующего.
        /// </remarks>
        private void SynchronizeParry(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;

            _network.ServerManager.Broadcast(new CombatParryMessage(
                request.TargetNetworkId,
                request.SourceNetworkId,
                ImpactPosition(request.TargetNetworkId),
                request.OriginalTick));
        }

        private void Synchronize(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;

            if (request.SourceNetworkId == 0u)
                return;

            CombatFeedbackMessage message = new CombatFeedbackMessage(
                request.SourceNetworkId,
                request.TargetNetworkId,
                request.SourceKind,
                request.DefinitionId,
                request.EffectId,
                request.OriginalTick,
                entity.damageApplied.Amount,
                ImpactPosition(request.TargetNetworkId),
                ImpactDirection(request.SourceNetworkId, request.TargetNetworkId),
                CanMatchPrediction(request.SourceKind, request.DefinitionId));

            _network.ServerManager.Broadcast(message);
        }

        private Vector3 ImpactPosition(uint targetNetworkId)
        {
            GameEntity target = _game.GetEntityWithNetworkId(targetNetworkId);

            if (target == null || target.isEnabled == false || target.hasPosition == false)
                return Vector3.zero;

            float height = target.hasCapsuleShape ? target.capsuleShape.Height : 0f;

            return target.position.Value + new float3(0f, height * IMPACT_HEIGHT_SHARE, 0f);
        }

        private Vector3 ImpactDirection(uint sourceNetworkId, uint targetNetworkId)
        {
            GameEntity source = _game.GetEntityWithNetworkId(sourceNetworkId);
            GameEntity target = _game.GetEntityWithNetworkId(targetNetworkId);

            if (source == null || target == null || source.hasPosition == false || target.hasPosition == false)
                return Vector3.forward;

            float3 direction = target.position.Value - source.position.Value;
            direction.y = 0f;

            return math.lengthsq(direction) > math.EPSILON
                ? (Vector3)math.normalize(direction)
                : Vector3.forward;
        }

        /// <summary>
        /// Есть ли у этого попадания клиентская предсказанная пара, которую подтверждение
        /// обязано подавить.
        /// </summary>
        /// <remarks>
        /// Предсказывается ровно одно — попадание катаной у её владельца. Попадание стрелой
        /// клиент не считает: он рисует только полёт, а решает про попадание сервер, — и
        /// пометить его предсказуемым значит попросить клиент подавить единственное событие,
        /// которое у него есть.
        /// </remarks>
        private bool CanMatchPrediction(CombatSourceKind sourceKind, ushort definitionId)
        {
            return sourceKind == CombatSourceKind.Action && definitionId == (ushort)CombatActionId.Katana;
        }

        private static int CompareFeedbackKeys(GameEntity left, GameEntity right)
        {
            DamageRequestComponent leftRequest = left.damageRequest;
            DamageRequestComponent rightRequest = right.damageRequest;
            int source = leftRequest.SourceNetworkId.CompareTo(rightRequest.SourceNetworkId);

            if (source != 0)
                return source;

            int target = leftRequest.TargetNetworkId.CompareTo(rightRequest.TargetNetworkId);

            if (target != 0)
                return target;

            int tick = leftRequest.OriginalTick.CompareTo(rightRequest.OriginalTick);

            return tick != 0 ? tick : leftRequest.EffectId.CompareTo(rightRequest.EffectId);
        }
    }
}
