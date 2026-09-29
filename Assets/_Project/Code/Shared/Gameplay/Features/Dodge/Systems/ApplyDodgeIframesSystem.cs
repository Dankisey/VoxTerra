using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Net;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Dodge.Systems
{
    /// <summary>Вешает статус кадров рывка в тот тик рывка, с которого он защищает.</summary>
    /// <remarks>
    /// Рывок стартует шаг владельца, а статусы — дело сервера, поэтому здесь только перевод
    /// случившегося в статус. Момент считается из definition, как у способностей, а не ловится
    /// по фазе; сверка с заявленным тиком команды не даёт повтору FishNet наложить статус дважды.
    /// Статус ложится сразу, а не запросом: запрос опоздал бы на тик, и история лаг-компенсации
    /// этого тика записала бы цель уязвимой.
    /// </remarks>
    public sealed class ApplyDodgeIframesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float FULL_POTENCY = 1f;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly DodgeDefinition _dodge;
        private readonly IGroup<GameEntity> _dodgers;

        public ApplyDodgeIframesSystem(Contexts contexts, CombatCatalog catalog)
        {
            _game = contexts.game;
            _dodge = catalog.Definitions.Dodge;
            _dodgers = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Input, GameMatcher.CombatActionState, GameMatcher.CombatStatuses)
                .NoneOf(GameMatcher.Dead)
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
                StatusApplier.Apply(dodger, _dodge.IframeStatus, dodger.networkId.Value, FULL_POTENCY, tick);
        }

        /// <remarks>
        /// Команда того же тика может прийти повторно (сервер достраивает пропущенную последней
        /// известной). Кадры одного рывка ложатся один раз и не продлеваются повтором.
        /// </remarks>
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
