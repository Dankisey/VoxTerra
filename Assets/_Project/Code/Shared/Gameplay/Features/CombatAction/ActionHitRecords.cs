using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    /// <summary>Кого повторяющаяся инструкция уже задела в этом запуске действия.</summary>
    /// <remarks>
    /// Записи — сущности (<see cref="ActionHitRecordComponent"/>), и снимаются они вместе с концом
    /// действия. Буфер снимается раз в тик и пополняется новыми записями сразу: цель, задетая
    /// в начале прохода, в том же проходе второй раз не задевается.
    /// </remarks>
    public sealed class ActionHitRecords
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly GameContext _game;
        private readonly IGroup<GameEntity> _records;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public ActionHitRecords(GameContext game)
        {
            _game = game;
            _records = game.GetGroup(GameMatcher.ActionHitRecord);
        }

        public void Refresh()
        {
            _records.GetEntities(_buffer);
        }

        public bool WasHit(in ActionFiring firing, uint targetNetworkId)
        {
            foreach (GameEntity recordEntity in _buffer)
            {
                ActionHitRecordComponent record = recordEntity.actionHitRecord;
                bool isSameHit = record.SourceNetworkId == firing.SourceNetworkId
                    && record.ActionInstanceId == firing.Action.ActionInstanceId
                    && record.InstructionIndex == firing.InstructionIndex
                    && record.TargetNetworkId == targetNetworkId;

                if (isSameHit)
                    return true;
            }

            return false;
        }

        public void Record(in ActionFiring firing, uint targetNetworkId)
        {
            GameEntity record = _game.CreateEntity();
            record.AddActionHitRecord(
                firing.SourceNetworkId,
                firing.Action.ActionInstanceId,
                firing.InstructionIndex,
                targetNetworkId
            );
            _buffer.Add(record);
        }
    }
}
