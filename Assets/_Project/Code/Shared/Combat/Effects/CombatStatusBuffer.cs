using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Effects
{
    public enum CombatStatusApplyResult : byte
    {
        Added,
        Refreshed,
        Extended,
        Stacked,
        ReplacedStronger,
        IgnoredWeaker,
        OverflowRejected,
        NoCarrier
    }

    /// <summary>Один снимок статуса из ограниченного буфера.</summary>
    public readonly struct CombatStatusEntry
    {
        public readonly ushort StatusId;
        public readonly uint SourceNetworkId;
        public readonly byte Stacks;
        public readonly float Potency;
        public readonly uint AppliedAtTick;
        public readonly uint ExpiresAtTick;
        public readonly uint NextPeriodicAtTick;

        public CombatStatusEntry(
            ushort statusId,
            uint sourceNetworkId,
            byte stacks,
            float potency,
            uint appliedAtTick,
            uint expiresAtTick,
            uint nextPeriodicAtTick
        )
        {
            StatusId = statusId;
            SourceNetworkId = sourceNetworkId;
            Stacks = stacks;
            Potency = potency;
            AppliedAtTick = appliedAtTick;
            ExpiresAtTick = expiresAtTick;
            NextPeriodicAtTick = nextPeriodicAtTick;
        }
    }

    /// <summary>Статусы сущности без ссылок и аллокаций; новый статус при переполнении отклоняется.</summary>
    /// <remarks>partial: генератор репликации дописывает сюда запись и чтение приватных буферов.</remarks>
    public unsafe partial struct CombatStatusBuffer
    {
        private const uint NEVER = uint.MaxValue;
        private const uint SHARED_SOURCE = 0u;
        private const byte FIRST_STACK = 1;
        private const int NOT_FOUND = -1;

        private fixed ushort _statusIds[CombatRuntimeLimits.STATUS_CAPACITY];
        private fixed uint _sourceNetworkIds[CombatRuntimeLimits.STATUS_CAPACITY];
        private fixed byte _stacks[CombatRuntimeLimits.STATUS_CAPACITY];
        private fixed float _potencies[CombatRuntimeLimits.STATUS_CAPACITY];
        private fixed uint _appliedAtTicks[CombatRuntimeLimits.STATUS_CAPACITY];
        private fixed uint _expiresAtTicks[CombatRuntimeLimits.STATUS_CAPACITY];
        private fixed uint _nextPeriodicAtTicks[CombatRuntimeLimits.STATUS_CAPACITY];

        private byte _count;

        public int Count => _count;

        public CombatStatusEntry EntryAt(int index)
        {
            if (IsStored(index) == false)
                return default(CombatStatusEntry);

            return new CombatStatusEntry(
                _statusIds[index],
                _sourceNetworkIds[index],
                _stacks[index],
                _potencies[index],
                _appliedAtTicks[index],
                _expiresAtTicks[index],
                _nextPeriodicAtTicks[index]
            );
        }

        /// <remarks>Статус с общим стеком хранится без источника: повторное наложение от любого попадает в тот же слот.</remarks>
        public CombatStatusApplyResult Apply(StatusDefinition definition, uint sourceNetworkId, float potency, uint tick)
        {
            bool isStackedPerSource = definition.StackScope == StatusStackScope.PerSource;
            uint scopedSource = isStackedPerSource ? sourceNetworkId : SHARED_SOURCE;
            int existingIndex = IndexOf(definition.Id, scopedSource);

            if (existingIndex != NOT_FOUND)
                return ApplyExisting(existingIndex, definition, potency, tick);

            bool isFull = _count >= CombatRuntimeLimits.STATUS_CAPACITY;

            if (isFull)
                return CombatStatusApplyResult.OverflowRejected;

            int index = _count;
            _count++;
            Write(
                index,
                definition.Id,
                scopedSource,
                FIRST_STACK,
                potency,
                tick,
                EndTick(tick, definition.DurationTicks),
                PeriodicTick(tick, definition)
            );

            return CombatStatusApplyResult.Added;
        }

        public bool IsPeriodicDue(int index, uint tick)
        {
            if (IsStored(index) == false)
                return false;

            uint nextTick = _nextPeriodicAtTicks[index];
            bool isPeriodic = nextTick != NEVER;

            return isPeriodic && tick >= nextTick && tick < _expiresAtTicks[index];
        }

        public void AdvancePeriodic(int index, int periodTicks)
        {
            if (IsStored(index) == false)
                return;

            _nextPeriodicAtTicks[index] += (uint)periodTicks;
        }

        public int RemoveExpired(uint tick)
        {
            int removed = 0;

            for (int index = _count - 1; index >= 0; index--)
            {
                if (IsExpired(index, tick) == false)
                    continue;

                RemoveAt(index);
                removed++;
            }

            return removed;
        }

        public int RemoveStatus(ushort statusId)
        {
            int removed = 0;

            for (int index = _count - 1; index >= 0; index--)
            {
                if (_statusIds[index] != statusId)
                    continue;

                RemoveAt(index);
                removed++;
            }

            return removed;
        }

        /// <remarks>Последний элемент переезжает на место удалённого, поэтому обход с удалением идёт с конца.</remarks>
        public void RemoveAt(int index)
        {
            if (IsStored(index) == false)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"В наборе {_count} статусов");

            int last = _count - 1;

            if (index != last)
                MoveLastTo(index, last);

            _count--;
        }

        private CombatStatusApplyResult ApplyExisting(int index, StatusDefinition definition, float potency, uint tick)
        {
            switch (definition.StackPolicy)
            {
                case StatusStackPolicy.ReplaceStronger:
                    return ReplaceIfStronger(index, definition, potency, tick);

                case StatusStackPolicy.AddStack:
                    _stacks[index] = (byte)math.min(definition.MaxStacks, _stacks[index] + 1);
                    _potencies[index] = math.max(_potencies[index], potency);
                    Refresh(index, definition, tick);

                    return CombatStatusApplyResult.Stacked;

                case StatusStackPolicy.ExtendDuration:
                    _potencies[index] = math.max(_potencies[index], potency);
                    Extend(index, definition, tick);

                    return CombatStatusApplyResult.Extended;

                default:
                    _potencies[index] = math.max(_potencies[index], potency);
                    Refresh(index, definition, tick);

                    return CombatStatusApplyResult.Refreshed;
            }
        }

        private CombatStatusApplyResult ReplaceIfStronger(int index, StatusDefinition definition, float potency, uint tick)
        {
            bool isWeaker = potency < _potencies[index];

            if (isWeaker)
                return CombatStatusApplyResult.IgnoredWeaker;

            _stacks[index] = FIRST_STACK;
            _potencies[index] = potency;
            Refresh(index, definition, tick);

            return CombatStatusApplyResult.ReplacedStronger;
        }

        private void Refresh(int index, StatusDefinition definition, uint tick)
        {
            _appliedAtTicks[index] = tick;
            _expiresAtTicks[index] = EndTick(tick, definition.DurationTicks);
            _nextPeriodicAtTicks[index] = PeriodicTick(tick, definition);
        }

        /// <remarks>
        /// Срок прибавляется к оставшемуся, а начало и периодика остаются прежними: статус тот же,
        /// просто длится дольше. Бесконечный статус продлевать некуда.
        /// </remarks>
        private void Extend(int index, StatusDefinition definition, uint tick)
        {
            uint expiresAtTick = _expiresAtTicks[index];

            if (expiresAtTick == NEVER)
                return;

            bool isEndlessNow = definition.DurationTicks == 0;
            uint extendedFromTick = math.max(expiresAtTick, tick);
            _expiresAtTicks[index] = isEndlessNow ? NEVER : extendedFromTick + (uint)definition.DurationTicks;
        }

        private bool IsStored(int index)
        {
            return index >= 0 && index < _count;
        }

        private bool IsExpired(int index, uint tick)
        {
            uint expiresAtTick = _expiresAtTicks[index];

            return expiresAtTick != NEVER && tick >= expiresAtTick;
        }

        private int IndexOf(ushort statusId, uint sourceNetworkId)
        {
            for (int index = 0; index < _count; index++)
            {
                bool isSameSlot = _statusIds[index] == statusId && _sourceNetworkIds[index] == sourceNetworkId;

                if (isSameSlot)
                    return index;
            }

            return NOT_FOUND;
        }

        private void MoveLastTo(int index, int last)
        {
            Write(
                index,
                _statusIds[last],
                _sourceNetworkIds[last],
                _stacks[last],
                _potencies[last],
                _appliedAtTicks[last],
                _expiresAtTicks[last],
                _nextPeriodicAtTicks[last]
            );
        }

        private void Write(
            int index,
            ushort statusId,
            uint sourceNetworkId,
            byte stacks,
            float potency,
            uint appliedAtTick,
            uint expiresAtTick,
            uint nextPeriodicAtTick
        )
        {
            _statusIds[index] = statusId;
            _sourceNetworkIds[index] = sourceNetworkId;
            _stacks[index] = stacks;
            _potencies[index] = potency;
            _appliedAtTicks[index] = appliedAtTick;
            _expiresAtTicks[index] = expiresAtTick;
            _nextPeriodicAtTicks[index] = nextPeriodicAtTick;
        }

        private static uint EndTick(uint tick, int durationTicks)
        {
            bool isEndless = durationTicks == 0;

            return isEndless ? NEVER : tick + (uint)durationTicks;
        }

        private static uint PeriodicTick(uint tick, StatusDefinition definition)
        {
            bool hasPeriodicEffects = definition.PeriodicEffects.Count > 0;

            return hasPeriodicEffects ? tick + (uint)definition.PeriodTicks : NEVER;
        }
    }
}
