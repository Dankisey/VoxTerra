using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using Entitas;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Выпускает атакующему эффекты ответа на пойманный удар — тиком позже самого парирования.</summary>
    /// <remarks>
    /// Ответ — набор эффектов, чей номер хранило окно. Стоит среди источников эффектов, чтобы ответ
    /// прошёл через те же процессоры, что и эффекты способностей. Исполнитель ответа — тот, кто
    /// парировал; направление смотрит от него на атакующего.
    /// Ответы сортируются: их порядок задаёт порядок запросов.
    /// </remarks>
    public sealed class EmitParryRepliesSystem : IExecuteSystem
    {
        private const float FULL_POTENCY = 1f;
        private const int INITIAL_BUFFER_CAPACITY = 8;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byParrierThenAttacker = CompareReplies;
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _replies;

        public EmitParryRepliesSystem(Contexts contexts, CombatCatalog catalog)
        {
            _game = contexts.game;
            _catalog = catalog;
            _replies = contexts.game.GetGroup(GameMatcher.ParryReplyRequest);
        }

        public void Execute()
        {
            List<GameEntity> replies = _replies.GetEntities(_buffer);
            replies.Sort(_byParrierThenAttacker);

            foreach (GameEntity reply in replies)
            {
                EmitIfBothPresent(reply.parryReplyRequest);
                reply.Destroy();
            }
        }

        private void EmitIfBothPresent(ParryReplyRequestComponent reply)
        {
            EffectSetDefinition effectSet = _catalog.Definitions.EffectSetById(reply.EffectSetId);

            if (effectSet == null)
            {
                Debug.LogError($"Ответа на парирование {reply.EffectSetId} нет в боевом каталоге");

                return;
            }

            GameEntity parrier = _game.GetEntityWithNetworkId(reply.ParrierNetworkId);
            GameEntity attacker = LivingEntityFinder.Find(_game, reply.AttackerNetworkId);
            bool areBothPresent = parrier != null && parrier.hasPosition && attacker != null && attacker.hasPosition;

            if (areBothPresent == false)
                return;

            float3 origin = parrier.position.Value;
            float3 towardAttacker = math.normalizesafe(attacker.position.Value - origin);
            CombatEffectContext context = new(
                reply.ParrierNetworkId,
                CombatSourceKind.EffectSet,
                effectSet.Id,
                CombatEffectEmitter.NextBatchId(_game),
                (uint)_game.simulationTick.Value,
                FULL_POTENCY,
                origin,
                towardAttacker
            );

            CombatEffectEmitter.Emit(_game, _catalog.Definitions, effectSet.Effects, context, reply.AttackerNetworkId);
        }

        private static int CompareReplies(GameEntity left, GameEntity right)
        {
            ParryReplyRequestComponent leftReply = left.parryReplyRequest;
            ParryReplyRequestComponent rightReply = right.parryReplyRequest;
            int byParrier = leftReply.ParrierNetworkId.CompareTo(rightReply.ParrierNetworkId);

            return byParrier != 0 ? byParrier : leftReply.AttackerNetworkId.CompareTo(rightReply.AttackerNetworkId);
        }
    }
}
