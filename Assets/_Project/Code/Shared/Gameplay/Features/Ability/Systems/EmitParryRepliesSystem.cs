using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using Entitas;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    public sealed class EmitParryRepliesSystem : IExecuteSystem
    {
        private const float FULL_POTENCY = 1f;
        private const int INITIAL_BUFFER_CAPACITY = 8;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byParrierThenAttacker;
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _replies;
        private readonly CombatEffectEmitter _combatEffectEmitter;
        private readonly LivingEntityFinder _livingEntityFinder;

        public EmitParryRepliesSystem(Contexts contexts, CombatCatalog catalog,
            CombatEffectEmitter combatEffectEmitterDependency,
            LivingEntityFinder livingEntityFinderDependency
        )
        {
            _byParrierThenAttacker = CompareReplies;
            _combatEffectEmitter = combatEffectEmitterDependency;
            _livingEntityFinder = livingEntityFinderDependency;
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
                Debug.LogError($"Parry reply {reply.EffectSetId} is missing from the combat catalog");

                return;
            }

            GameEntity parrier = _game.GetEntityWithNetworkId(reply.ParrierNetworkId);
            GameEntity attacker = _livingEntityFinder.Find(_game, reply.AttackerNetworkId);
            bool areBothPresent = parrier != null && parrier.hasPosition && attacker != null && attacker.hasPosition;

            if (areBothPresent == false)
                return;

            float3 origin = parrier.position.Value;
            float3 towardAttacker = math.normalizesafe(attacker.position.Value - origin);
            CombatEffectContext context = new(
                reply.ParrierNetworkId,
                CombatSourceKind.EffectSet,
                effectSet.Id,
                _combatEffectEmitter.NextBatchId(_game),
                (uint)_game.simulationTick.Value,
                FULL_POTENCY,
                origin,
                towardAttacker
            );
            _combatEffectEmitter.Emit(_game, _catalog.Definitions, effectSet.Effects, context, reply.AttackerNetworkId);
        }

        private int CompareReplies(GameEntity left, GameEntity right)
        {
            ParryReplyRequestComponent leftReply = left.parryReplyRequest;
            ParryReplyRequestComponent rightReply = right.parryReplyRequest;
            int byParrier = leftReply.ParrierNetworkId.CompareTo(rightReply.ParrierNetworkId);

            return byParrier != 0 ? byParrier : leftReply.AttackerNetworkId.CompareTo(rightReply.AttackerNetworkId);
        }
    }
}
