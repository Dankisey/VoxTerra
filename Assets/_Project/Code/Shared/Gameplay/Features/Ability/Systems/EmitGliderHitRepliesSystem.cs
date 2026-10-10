using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Entitas;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    /// <summary>Выпускает пилоту эффекты попадания по планеру — тиком позже самого урона.</summary>
    /// <remarks>
    /// Последствие — набор эффектов из GlideSettings, а не зашитое правило: обычно прерывание, которое само
    /// складывает планер и роняет тело. Исполнитель — тот, кто попал; направление смотрит от него на пилота,
    /// поэтому защиты и союзность работают как у любого эффекта. Запросы сортируются по пилоту.
    /// </remarks>
    public sealed class EmitGliderHitRepliesSystem : IExecuteSystem
    {
        private const float FULL_POTENCY = 1f;
        private const int INITIAL_BUFFER_CAPACITY = 4;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byPilot = ComparePilots;
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly MovementSettings _movement;
        private readonly IGroup<GameEntity> _requests;

        public EmitGliderHitRepliesSystem(Contexts contexts, CombatCatalog catalog, MovementSettings movement)
        {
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

        /// <remarks>Пустая ссылка выключает ответ планера на попадание.</remarks>
        private EffectSetDefinition FindHitEffects()
        {
            EffectSetDefinition hitEffects = _movement.Glide != null ? _movement.Glide.HitEffects : null;

            if (hitEffects == null)
                return null;

            EffectSetDefinition effectSet = _catalog.Definitions.EffectSetById(hitEffects.Id);

            if (effectSet == null)
                Debug.LogError($"Ответа планера на попадание {hitEffects.name} нет в боевом каталоге");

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
                CombatEffectEmitter.NextBatchId(_game),
                (uint)_game.simulationTick.Value,
                FULL_POTENCY,
                origin,
                towardPilot
            );

            CombatEffectEmitter.Emit(_game, _catalog.Definitions, effectSet.Effects, context, request.PilotNetworkId);
        }

        private static int ComparePilots(GameEntity left, GameEntity right)
        {
            GliderHitReplyRequestComponent leftRequest = left.gliderHitReplyRequest;
            GliderHitReplyRequestComponent rightRequest = right.gliderHitReplyRequest;
            int byPilot = leftRequest.PilotNetworkId.CompareTo(rightRequest.PilotNetworkId);

            return byPilot != 0 ? byPilot : leftRequest.AttackerNetworkId.CompareTo(rightRequest.AttackerNetworkId);
        }
    }
}
