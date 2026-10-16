using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <summary>Кто стоял в зоне на прошлой проверке: номера без ссылок и аллокаций.</summary>
    /// <remarks>
    /// Ёмкость та же, что у выборки целей: внутри считаются ровно те, кого взяла выборка,
    /// и больше в буфер не попадёт никогда. Вышедший из выборки выпадает и отсюда — поэтому
    /// вернувшийся снова считается вошедшим.
    /// </remarks>
    public unsafe struct ZoneOccupantBuffer
    {
        private fixed uint _networkIds[CombatRuntimeLimits.TARGET_CAPACITY];

        private byte _count;

        public int Count => _count;

        public static ZoneOccupantBuffer Of(in AbilityTargetBuffer inside)
        {
            ZoneOccupantBuffer occupants = default(ZoneOccupantBuffer);

            for (int index = 0; index < inside.Count; index++)
                occupants.Add(inside.NetworkIdAt(index));

            return occupants;
        }

        public bool Contains(uint networkId)
        {
            for (int index = 0; index < _count; index++)
            {
                if (_networkIds[index] == networkId)
                    return true;
            }

            return false;
        }

        /// <summary>Те из стоящих внутри, кого на прошлой проверке здесь не было.</summary>
        /// <remarks>Порядок выборки сохраняется: от него зависит порядок созданных запросов.</remarks>
        public AbilityTargetBuffer ArrivalsAmong(in AbilityTargetBuffer inside)
        {
            AbilityTargetBuffer arrivals = default(AbilityTargetBuffer);
            arrivals.Point = inside.Point;
            arrivals.Direction = inside.Direction;

            for (int index = 0; index < inside.Count; index++)
            {
                uint networkId = inside.NetworkIdAt(index);
                bool hasJustEntered = Contains(networkId) == false;

                if (hasJustEntered)
                    arrivals.TryAdd(networkId);
            }

            return arrivals;
        }

        private void Add(uint networkId)
        {
            bool isFull = _count >= CombatRuntimeLimits.TARGET_CAPACITY;

            if (isFull)
                throw new InvalidOperationException($"Список гостей зоны переполнен: {CombatRuntimeLimits.TARGET_CAPACITY}");

            _networkIds[_count] = networkId;
            _count++;
        }
    }
}
