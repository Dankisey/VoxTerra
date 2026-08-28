namespace _Project.Code.Shared.Combat
{
    public enum CombatStatusApplyResult : byte
    {
        Added,
        Refreshed,
        Stacked,
        ReplacedStronger,
        IgnoredWeaker,
        OverflowRejected
    }

    /// <summary>Один снимок статуса из bounded value-буфера.</summary>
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
            uint nextPeriodicAtTick)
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

    /// <summary>Статусы сущности без ссылок и аллокаций; новый элемент при overflow отклоняется.</summary>
    public unsafe struct CombatStatusBuffer
    {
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
            if (index < 0 || index >= _count)
                return default(CombatStatusEntry);

            return new CombatStatusEntry(
                _statusIds[index],
                _sourceNetworkIds[index],
                _stacks[index],
                _potencies[index],
                _appliedAtTicks[index],
                _expiresAtTicks[index],
                _nextPeriodicAtTicks[index]);
        }

        public CombatStatusApplyResult Apply(
            StatusDefinition definition,
            uint sourceNetworkId,
            float potency,
            uint tick)
        {
            uint scopedSource = definition.StackScope == StatusStackScope.PerSource ? sourceNetworkId : 0u;
            int existingIndex = IndexOf(definition.Id, scopedSource);

            if (existingIndex >= 0)
                return ApplyExisting(existingIndex, definition, potency, tick);

            if (_count >= CombatRuntimeLimits.STATUS_CAPACITY)
                return CombatStatusApplyResult.OverflowRejected;

            int index = _count;
            _count++;
            Write(
                index,
                definition.Id,
                scopedSource,
                1,
                potency,
                tick,
                EndTick(tick, definition.DurationTicks),
                PeriodicTick(tick, definition));

            return CombatStatusApplyResult.Added;
        }

        public bool IsPeriodicDue(int index, uint tick)
        {
            if (index < 0 || index >= _count)
                return false;

            uint nextTick = _nextPeriodicAtTicks[index];

            return nextTick != uint.MaxValue
                && tick >= nextTick
                && tick < _expiresAtTicks[index];
        }

        public void AdvancePeriodic(int index, int periodTicks)
        {
            if (index < 0 || index >= _count)
                return;

            _nextPeriodicAtTicks[index] += (uint)periodTicks;
        }

        public int RemoveExpired(uint tick)
        {
            int removed = 0;

            for (int index = _count - 1; index >= 0; index--)
            {
                if (_expiresAtTicks[index] == uint.MaxValue || tick < _expiresAtTicks[index])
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

        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _count)
                return;

            int last = _count - 1;

            if (index != last)
            {
                Write(
                    index,
                    _statusIds[last],
                    _sourceNetworkIds[last],
                    _stacks[last],
                    _potencies[last],
                    _appliedAtTicks[last],
                    _expiresAtTicks[last],
                    _nextPeriodicAtTicks[last]);
            }

            _count--;
        }

        private CombatStatusApplyResult ApplyExisting(
            int index,
            StatusDefinition definition,
            float potency,
            uint tick)
        {
            if (definition.StackPolicy == StatusStackPolicy.ReplaceStronger)
            {
                if (potency < _potencies[index])
                    return CombatStatusApplyResult.IgnoredWeaker;

                _stacks[index] = 1;
                _potencies[index] = potency;
                Refresh(index, definition, tick);

                return CombatStatusApplyResult.ReplacedStronger;
            }

            if (definition.StackPolicy == StatusStackPolicy.AddStack)
            {
                _stacks[index] = (byte)Unity.Mathematics.math.min(definition.MaxStacks, _stacks[index] + 1);
                _potencies[index] = Unity.Mathematics.math.max(_potencies[index], potency);
                Refresh(index, definition, tick);

                return CombatStatusApplyResult.Stacked;
            }

            _potencies[index] = Unity.Mathematics.math.max(_potencies[index], potency);
            Refresh(index, definition, tick);

            return CombatStatusApplyResult.Refreshed;
        }

        private void Refresh(int index, StatusDefinition definition, uint tick)
        {
            _appliedAtTicks[index] = tick;
            _expiresAtTicks[index] = EndTick(tick, definition.DurationTicks);
            _nextPeriodicAtTicks[index] = PeriodicTick(tick, definition);
        }

        private int IndexOf(ushort statusId, uint sourceNetworkId)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_statusIds[index] == statusId && _sourceNetworkIds[index] == sourceNetworkId)
                    return index;
            }

            return -1;
        }

        private void Write(
            int index,
            ushort statusId,
            uint sourceNetworkId,
            byte stacks,
            float potency,
            uint appliedAtTick,
            uint expiresAtTick,
            uint nextPeriodicAtTick)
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
            return durationTicks == 0 ? uint.MaxValue : tick + (uint)durationTicks;
        }

        private static uint PeriodicTick(uint tick, StatusDefinition definition)
        {
            return definition.PeriodicEffects.Count == 0 ? uint.MaxValue : tick + (uint)definition.PeriodTicks;
        }
    }
}
