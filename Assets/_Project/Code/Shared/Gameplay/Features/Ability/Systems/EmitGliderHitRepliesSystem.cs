using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Entitas;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    public sealed class EmitGliderHitRepliesSystem : IExecuteSystem
    {
        private const float FULL_POTENCY = 1f;
        private const int INITIAL_BUFFER_CAPACITY = 4;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byPilot;
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly MovementSettings _movement;
        private readonly IGroup<GameEntity> _requests;
        private readonly CombatEffectEmitter _combatEffectEmitter;

        public EmitGliderHitRepliesSystem(Contexts contexts, CombatCatalog catalog, MovementSettings movement,
            CombatEffectEmitter combatEffectEmitterDependency
        )
        {
            _byPilot = ComparePilots;
            _combatEffectEmitter = combatEffectEmitterDependency;
            _game = contexts.game;
            _catalog = catalog;
            _movement = movement;
            _requests = contexts.game.GetGroup(GameMatcher.GliderHitReplyRequest);
        }

        public void Execute()
        {
            List<GameEntity> requests = _requests.GetEntities(_buffer);
            requests.Sort(_byPilot);
            EffectSetDefinition effectSet = requests.Count > 0 ? FindHitEffects() : null;

            foreach (GameEntity request in requests)
            {
                if (effectSet != null)
                    EmitToPilotIfPresent(effectSet, request.gliderHitReplyRequest);

                request.Destroy();
            }
        }

        private EffectSetDefinition FindHitEffects()
        {
            EffectSetDefinition hitEffects = _movement.Glide != null ? _movement.Glide.HitEffects : null;

            if (hitEffects == null)
                return null;

            EffectSetDefinition effectSet = _catalog.Definitions.EffectSetById(hitEffects.Id);

            if (effectSet == null)
                Debug.LogError($"Glider hit reply {hitEffects.name} is missing from the combat catalog");

            return effectSet;
        }

        private void EmitToPilotIfPresent(EffectSetDefinition effectSet, GliderHitReplyRequestComponent request)
        {
            GameEntity pilot = _game.GetEntityWithNetworkId(request.PilotNetworkId);
            bool isPilotPresent = pilot != null && pilot.hasPosition;

            if (isPilotPresent == false)
                return;

            GameEntity attacker = _game.GetEntityWithNetworkId(request.AttackerNetworkId);
            float3 origin = attacker != null && attacker.hasPosition ? attacker.position.Value : pilot.position.Value;
            float3 towardPilot = math.normalizesafe(pilot.position.Value - origin);
            CombatEffectContext context = new(
                request.AttackerNetworkId,
                CombatSourceKind.EffectSet,
                effectSet.Id,
                _combatEffectEmitter.NextBatchId(_game),
                (uint)_game.simulationTick.Value,
                FULL_POTENCY,
                origin,
                towardPilot
            );
            _combatEffectEmitter.Emit(_game, _catalog.Definitions, effectSet.Effects, context, request.PilotNetworkId);
        }

        private int ComparePilots(GameEntity left, GameEntity right)
        {
            GliderHitReplyRequestComponent leftRequest = left.gliderHitReplyRequest;
            GliderHitReplyRequestComponent rightRequest = right.gliderHitReplyRequest;
            int byPilot = leftRequest.PilotNetworkId.CompareTo(rightRequest.PilotNetworkId);

            return byPilot != 0 ? byPilot : leftRequest.AttackerNetworkId.CompareTo(rightRequest.AttackerNetworkId);
        }
    }
}
