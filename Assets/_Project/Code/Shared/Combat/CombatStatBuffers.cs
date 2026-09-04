using System.Collections.Generic;

namespace _Project.Code.Shared.Combat
{
    public readonly struct CombatStatModifierEntry
    {
        public readonly ushort StatId;
        public readonly uint SourceNetworkId;
        public readonly ushort DefinitionId;
        public readonly ushort EffectId;
        public readonly float Add;
        public readonly float Multiply;
        public readonly uint ExpiresAtTick;
        public readonly bool RemoveOnDeath;

        public CombatStatModifierEntry(
            ushort statId,
            uint sourceNetworkId,
            ushort definitionId,
            ushort effectId,
            float add,
            float multiply,
            uint expiresAtTick,
            bool removeOnDeath)
        {
            StatId = statId;
            SourceNetworkId = sourceNetworkId;
            DefinitionId = definitionId;
            EffectId = effectId;
            Add = add;
            Multiply = multiply;
            ExpiresAtTick = expiresAtTick;
            RemoveOnDeath = removeOnDeath;
        }
    }

    /// <summary>Ограниченный набор модификаторов; одинаковый stable key обновляет слот.</summary>
    public unsafe struct CombatStatModifierBuffer
    {
        private fixed ushort _statIds[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];
        private fixed uint _sourceNetworkIds[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];
        private fixed ushort _definitionIds[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];
        private fixed ushort _effectIds[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];
        private fixed float _adds[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];
        private fixed float _multiplies[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];
        private fixed uint _expiresAtTicks[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];
        private fixed byte _removeOnDeath[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];

        private byte _count;

        public int Count => _count;

        public CombatStatModifierEntry EntryAt(int index)
        {
            if (index < 0 || index >= _count)
                return default(CombatStatModifierEntry);

            return new CombatStatModifierEntry(
                _statIds[index],
                _sourceNetworkIds[index],
                _definitionIds[index],
                _effectIds[index],
                _adds[index],
                _multiplies[index],
                _expiresAtTicks[index],
                _removeOnDeath[index] != 0);
        }

        public bool TryAddOrRefresh(
            ushort statId,
            uint sourceNetworkId,
            ushort definitionId,
            ushort effectId,
            float add,
            float multiply,
            int durationTicks,
            bool removeOnDeath,
            uint tick)
        {
            int index = IndexOf(statId, sourceNetworkId, definitionId, effectId);

            if (index < 0)
            {
                if (_count >= CombatRuntimeLimits.STAT_MODIFIER_CAPACITY)
                    return false;

                index = _count;
                _count++;
            }

            _statIds[index] = statId;
            _sourceNetworkIds[index] = sourceNetworkId;
            _definitionIds[index] = definitionId;
            _effectIds[index] = effectId;
            _adds[index] = add;
            _multiplies[index] = multiply;
            _expiresAtTicks[index] = durationTicks == 0 ? uint.MaxValue : tick + (uint)durationTicks;
            _removeOnDeath[index] = removeOnDeath ? (byte)1 : (byte)0;

            return true;
        }

        public bool RemoveExpired(uint tick)
        {
            bool removed = false;

            for (int index = _count - 1; index >= 0; index--)
            {
                if (_expiresAtTicks[index] == uint.MaxValue || tick < _expiresAtTicks[index])
                    continue;

                RemoveAt(index);
                removed = true;
            }

            return removed;
        }

        public bool RemoveOnDeath()
        {
            bool removed = false;

            for (int index = _count - 1; index >= 0; index--)
            {
                if (_removeOnDeath[index] == 0)
                    continue;

                RemoveAt(index);
                removed = true;
            }

            return removed;
        }

        private int IndexOf(ushort statId, uint sourceNetworkId, ushort definitionId, ushort effectId)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_statIds[index] == statId
                    && _sourceNetworkIds[index] == sourceNetworkId
                    && _definitionIds[index] == definitionId
                    && _effectIds[index] == effectId)
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>Снимает модификатор по номеру. Нужен очистке: она перебирает и решает по источнику.</summary>
        public void RemoveAt(int index)
        {
            int last = _count - 1;

            if (index != last)
            {
                _statIds[index] = _statIds[last];
                _sourceNetworkIds[index] = _sourceNetworkIds[last];
                _definitionIds[index] = _definitionIds[last];
                _effectIds[index] = _effectIds[last];
                _adds[index] = _adds[last];
                _multiplies[index] = _multiplies[last];
                _expiresAtTicks[index] = _expiresAtTicks[last];
                _removeOnDeath[index] = _removeOnDeath[last];
            }

            _count--;
        }
    }

    /// <summary>Base и resolved значения статов в одном value-type owner.</summary>
    public unsafe struct CombatStatBuffer
    {
        private fixed ushort _ids[CombatRuntimeLimits.STAT_CAPACITY];
        private fixed byte _kinds[CombatRuntimeLimits.STAT_CAPACITY];
        private fixed float _baseValues[CombatRuntimeLimits.STAT_CAPACITY];
        private fixed float _resolvedValues[CombatRuntimeLimits.STAT_CAPACITY];

        private byte _count;

        public int Count => _count;

        public static CombatStatBuffer FromDefinitions(IReadOnlyList<StatDefinition> definitions)
        {
            CombatStatBuffer buffer = default(CombatStatBuffer);
            int count = Unity.Mathematics.math.min(definitions.Count, CombatRuntimeLimits.STAT_CAPACITY);

            for (int index = 0; index < count; index++)
            {
                StatDefinition definition = definitions[index];

                if (definition == null)
                    continue;

                buffer.Add(definition.Id, definition.Kind, definition.BaseValue);
            }

            return buffer;
        }

        public ushort IdAt(int index)
        {
            return index >= 0 && index < _count ? _ids[index] : (ushort)0;
        }

        public CombatStatKind KindAt(int index)
        {
            return index >= 0 && index < _count ? (CombatStatKind)_kinds[index] : CombatStatKind.None;
        }

        public float BaseAt(int index)
        {
            return index >= 0 && index < _count ? _baseValues[index] : 0f;
        }

        public float ResolvedAt(int index)
        {
            return index >= 0 && index < _count ? _resolvedValues[index] : 0f;
        }

        public float ValueOf(CombatStatKind kind)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_kinds[index] == (byte)kind)
                    return _resolvedValues[index];
            }

            return 0f;
        }

        /// <summary>Множитель этого вида. Стат, которого нет, считается единицей.</summary>
        /// <remarks>
        /// Отдельно от <see cref="ValueOf"/> именно из-за пустого случая: запас без стата
        /// честно равен нулю, а множитель без стата обязан быть единицей — иначе сущность
        /// без набора статов не наносила бы и не получала бы урона вовсе.
        /// </remarks>
        public float MultiplierOf(CombatStatKind kind)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_kinds[index] == (byte)kind)
                    return _resolvedValues[index];
            }

            return 1f;
        }

        public ushort IdOf(CombatStatKind kind)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_kinds[index] == (byte)kind)
                    return _ids[index];
            }

            return 0;
        }

        /// <summary>Задаёт базовое значение стата: пересчёт resolved остаётся за системой.</summary>
        public bool SetBase(CombatStatKind kind, float value)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_kinds[index] != (byte)kind)
                    continue;

                _baseValues[index] = value;

                return true;
            }

            return false;
        }

        public bool SetResolved(CombatStatKind kind, float value)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_kinds[index] != (byte)kind)
                    continue;

                _resolvedValues[index] = value;

                return true;
            }

            return false;
        }

        public void Resolve(CombatStatModifierBuffer modifiers)
        {
            int* ordered = stackalloc int[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];

            for (int index = 0; index < modifiers.Count; index++)
                ordered[index] = index;

            SortModifierIndices(modifiers, ordered);

            for (int statIndex = 0; statIndex < _count; statIndex++)
            {
                float additive = 0f;
                float multiplicative = 1f;

                for (int orderIndex = 0; orderIndex < modifiers.Count; orderIndex++)
                {
                    CombatStatModifierEntry modifier = modifiers.EntryAt(ordered[orderIndex]);

                    if (modifier.StatId != _ids[statIndex])
                        continue;

                    additive += modifier.Add;
                    multiplicative *= modifier.Multiply;
                }

                _resolvedValues[statIndex] = (_baseValues[statIndex] + additive) * multiplicative;
            }
        }

        private void Add(ushort id, CombatStatKind kind, float baseValue)
        {
            if (_count >= CombatRuntimeLimits.STAT_CAPACITY)
                return;

            int index = _count;
            _count++;
            _ids[index] = id;
            _kinds[index] = (byte)kind;
            _baseValues[index] = baseValue;
            _resolvedValues[index] = baseValue;
        }

        private static void SortModifierIndices(CombatStatModifierBuffer modifiers, int* ordered)
        {
            for (int index = 1; index < modifiers.Count; index++)
            {
                int value = ordered[index];
                int previous = index - 1;

                while (previous >= 0 && Compare(modifiers.EntryAt(ordered[previous]), modifiers.EntryAt(value)) > 0)
                {
                    ordered[previous + 1] = ordered[previous];
                    previous--;
                }

                ordered[previous + 1] = value;
            }
        }

        private static int Compare(CombatStatModifierEntry left, CombatStatModifierEntry right)
        {
            int comparison = left.StatId.CompareTo(right.StatId);

            if (comparison != 0)
                return comparison;

            comparison = left.SourceNetworkId.CompareTo(right.SourceNetworkId);

            if (comparison != 0)
                return comparison;

            comparison = left.DefinitionId.CompareTo(right.DefinitionId);

            return comparison != 0 ? comparison : left.EffectId.CompareTo(right.EffectId);
        }
    }
}
