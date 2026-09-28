using System.Collections.Generic;
using Unity.Mathematics;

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
            bool removeOnDeath
        )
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

    /// <summary>Ограниченный набор модификаторов; одинаковый стабильный ключ обновляет свой слот.</summary>
    /// <remarks>Ключ — стат, источник, definition и индекс эффекта.</remarks>
    public unsafe struct CombatStatModifierBuffer
    {
        private const uint NEVER = uint.MaxValue;
        private const byte TRUE_BYTE = 1;
        private const byte FALSE_BYTE = 0;
        private const int NOT_FOUND = -1;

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
            if (IsStored(index) == false)
                return default(CombatStatModifierEntry);

            return new CombatStatModifierEntry(
                _statIds[index],
                _sourceNetworkIds[index],
                _definitionIds[index],
                _effectIds[index],
                _adds[index],
                _multiplies[index],
                _expiresAtTicks[index],
                _removeOnDeath[index] != FALSE_BYTE
            );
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
            uint tick
        )
        {
            int index = IndexOf(statId, sourceNetworkId, definitionId, effectId);

            if (index == NOT_FOUND)
            {
                bool isFull = _count >= CombatRuntimeLimits.STAT_MODIFIER_CAPACITY;

                if (isFull)
                    return false;

                index = _count;
                _count++;
            }

            bool isEndless = durationTicks == 0;

            _statIds[index] = statId;
            _sourceNetworkIds[index] = sourceNetworkId;
            _definitionIds[index] = definitionId;
            _effectIds[index] = effectId;
            _adds[index] = add;
            _multiplies[index] = multiply;
            _expiresAtTicks[index] = isEndless ? NEVER : tick + (uint)durationTicks;
            _removeOnDeath[index] = removeOnDeath ? TRUE_BYTE : FALSE_BYTE;

            return true;
        }

        public bool RemoveExpired(uint tick)
        {
            bool removed = false;

            for (int index = _count - 1; index >= 0; index--)
            {
                uint expiresAtTick = _expiresAtTicks[index];
                bool isExpired = expiresAtTick != NEVER && tick >= expiresAtTick;

                if (isExpired == false)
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
                if (_removeOnDeath[index] == FALSE_BYTE)
                    continue;

                RemoveAt(index);
                removed = true;
            }

            return removed;
        }

        /// <summary>Снимает модификатор по номеру. Нужен очистке: она перебирает и решает по источнику.</summary>
        /// <remarks>Последний элемент переезжает на место удалённого, поэтому обход с удалением идёт с конца.</remarks>
        public void RemoveAt(int index)
        {
            if (IsStored(index) == false)
                return;

            int last = _count - 1;

            if (index != last)
                MoveLastTo(index, last);

            _count--;
        }

        private bool IsStored(int index)
        {
            return index >= 0 && index < _count;
        }

        private int IndexOf(ushort statId, uint sourceNetworkId, ushort definitionId, ushort effectId)
        {
            for (int index = 0; index < _count; index++)
            {
                bool isSameKey = _statIds[index] == statId
                    && _sourceNetworkIds[index] == sourceNetworkId
                    && _definitionIds[index] == definitionId
                    && _effectIds[index] == effectId;

                if (isSameKey)
                    return index;
            }

            return NOT_FOUND;
        }

        private void MoveLastTo(int index, int last)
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
    }

    /// <summary>Базовые и пересчитанные значения статов одной сущности.</summary>
    public unsafe struct CombatStatBuffer
    {
        private const int NOT_FOUND = -1;
        private const ushort NO_STAT = 0;
        private const float MISSING_AMOUNT = 0f;
        private const float MISSING_MULTIPLIER = 1f;

        private fixed ushort _ids[CombatRuntimeLimits.STAT_CAPACITY];
        private fixed byte _kinds[CombatRuntimeLimits.STAT_CAPACITY];
        private fixed float _baseValues[CombatRuntimeLimits.STAT_CAPACITY];
        private fixed float _resolvedValues[CombatRuntimeLimits.STAT_CAPACITY];

        private byte _count;

        public int Count => _count;

        public static CombatStatBuffer FromDefinitions(IReadOnlyList<StatDefinition> definitions)
        {
            CombatStatBuffer buffer = default(CombatStatBuffer);
            int count = math.min(definitions.Count, CombatRuntimeLimits.STAT_CAPACITY);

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
            return IsStored(index) ? _ids[index] : NO_STAT;
        }

        public CombatStatKind KindAt(int index)
        {
            return IsStored(index) ? (CombatStatKind)_kinds[index] : CombatStatKind.None;
        }

        public float BaseAt(int index)
        {
            return IsStored(index) ? _baseValues[index] : MISSING_AMOUNT;
        }

        public float ResolvedAt(int index)
        {
            return IsStored(index) ? _resolvedValues[index] : MISSING_AMOUNT;
        }

        public float ValueOf(CombatStatKind kind)
        {
            int index = IndexOf(kind);

            return index != NOT_FOUND ? _resolvedValues[index] : MISSING_AMOUNT;
        }

        /// <summary>Множитель этого вида. Стат, которого нет, считается единицей.</summary>
        /// <remarks>
        /// Отдельно от <see cref="ValueOf"/> из-за пустого случая: запас без стата равен нулю, а множитель
        /// обязан быть единицей — иначе сущность без статов не наносила бы и не получала урона вовсе.
        /// </remarks>
        public float MultiplierOf(CombatStatKind kind)
        {
            int index = IndexOf(kind);

            return index != NOT_FOUND ? _resolvedValues[index] : MISSING_MULTIPLIER;
        }

        public ushort IdOf(CombatStatKind kind)
        {
            int index = IndexOf(kind);

            return index != NOT_FOUND ? _ids[index] : NO_STAT;
        }

        /// <summary>Задаёт базовое значение стата: пересчёт остаётся за системой.</summary>
        public bool SetBase(CombatStatKind kind, float value)
        {
            int index = IndexOf(kind);

            if (index == NOT_FOUND)
                return false;

            _baseValues[index] = value;

            return true;
        }

        public bool SetResolved(CombatStatKind kind, float value)
        {
            int index = IndexOf(kind);

            if (index == NOT_FOUND)
                return false;

            _resolvedValues[index] = value;

            return true;
        }

        /// <summary>Считает каждый стат как <c>(Base + сумма Add) * произведение Multiply</c>.</summary>
        /// <remarks>
        /// Модификаторы складываются в порядке стабильного ключа, а не хранения: хранение меняется
        /// при удалении, а от порядка сложения float зависит последний бит результата.
        /// </remarks>
        public void Resolve(CombatStatModifierBuffer modifiers)
        {
            int* ordered = stackalloc int[CombatRuntimeLimits.STAT_MODIFIER_CAPACITY];

            for (int index = 0; index < modifiers.Count; index++)
                ordered[index] = index;

            SortModifierIndices(modifiers, ordered);

            for (int statIndex = 0; statIndex < _count; statIndex++)
                _resolvedValues[statIndex] = ResolvedValueOf(statIndex, modifiers, ordered);
        }

        private float ResolvedValueOf(int statIndex, CombatStatModifierBuffer modifiers, int* ordered)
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

            return (_baseValues[statIndex] + additive) * multiplicative;
        }

        private void Add(ushort id, CombatStatKind kind, float baseValue)
        {
            bool isFull = _count >= CombatRuntimeLimits.STAT_CAPACITY;

            if (isFull)
                return;

            int index = _count;
            _count++;
            _ids[index] = id;
            _kinds[index] = (byte)kind;
            _baseValues[index] = baseValue;
            _resolvedValues[index] = baseValue;
        }

        private bool IsStored(int index)
        {
            return index >= 0 && index < _count;
        }

        private int IndexOf(CombatStatKind kind)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_kinds[index] == (byte)kind)
                    return index;
            }

            return NOT_FOUND;
        }

        /// <remarks>Сортировка вставками по индексам: буфер маленький, а аллокаций здесь быть не должно.</remarks>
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
