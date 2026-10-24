using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Net.Input;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Dodge.Systems
{
    // Apply before history capture so this tick is already protected.
    public sealed class ApplyDodgeIframesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float FULL_POTENCY = 1f;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly DodgeDefinition _dodge;
        private readonly IGroup<GameEntity> _dodgers;
        private readonly StatusApplier _statusApplier;

        public ApplyDodgeIframesSystem(Contexts contexts, CombatCatalog catalog, StatusApplier statusApplierDependency)
        {
            _statusApplier = statusApplierDependency;
            _game = contexts.game;
            _dodge = catalog.Definitions.Dodge;
            _dodgers = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Input, GameMatcher.CombatActionState, GameMatcher.CombatStatuses, GameMatcher.CanPerformCombatActions)
            );
        }

        public void Execute()
        {
            if (_dodge.IframeStatus == null)
                return;

            List<GameEntity> dodgers = _dodgers.GetEntities(_buffer);
            dodgers.Sort(_byNetworkId);
            uint tick = (uint)_game.simulationTick.Value;

            foreach (GameEntity dodger in dodgers)
                ApplyIfIframesStartNow(dodger, tick);
        }

        private void ApplyIfIframesStartNow(GameEntity dodger, uint tick)
        {
            CombatActionState action = dodger.combatActionState.Value;
            bool isDodging = action.ActionId == (ushort)CombatActionId.Dodge;

            if (isDodging == false)
                return;

            InputCommand input = dodger.input.Value;
            uint iframesStartAtTick = action.ActionStartedAtTick + (uint)_dodge.IframeStartTick;
            bool doIframesStartNow = iframesStartAtTick == input.ClaimedTick;

            if (doIframesStartNow && HasIframesOfThisDodge(dodger, action) == false)
                _statusApplier.Apply(dodger, _dodge.IframeStatus, dodger.networkId.Value, FULL_POTENCY, tick);
        }

        private bool HasIframesOfThisDodge(GameEntity dodger, CombatActionState action)
        {
            CombatStatusBuffer statuses = dodger.combatStatuses.Value;
            ushort iframesStatusId = _dodge.IframeStatus.Id;

            for (int index = 0; index < statuses.Count; index++)
            {
                CombatStatusEntry status = statuses.EntryAt(index);
                bool isOfThisDodge = status.StatusId == iframesStatusId && status.AppliedAtTick >= action.ActionStartedAtTick;

                if (isOfThisDodge)
                    return true;
            }

            return false;
        }
    }
}
