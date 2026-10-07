using System;
using _Project.Code.Shared.Randomness;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Устойчивое место появления, не зависящее от номера живой сущности или порядка загрузки.</summary>
    public readonly struct MobSpawnKey : IEquatable<MobSpawnKey>, IComparable<MobSpawnKey>
    {
        private const uint HASH_BASIS = 0x811C9DC5u;

        public readonly int Seed;
        public readonly int2 Column;
        public readonly MobSpawnKind Kind;
        public readonly ushort Slot;

        public MobSpawnKey(int seed, int2 column, MobSpawnKind kind, ushort slot)
        {
            Seed = seed;
            Column = column;
            Kind = kind;
            Slot = slot;
        }

        public MobSpawnKey ToGroupKey()
        {
            return new MobSpawnKey(Seed, Column, Kind, 0);
        }

        public bool Equals(MobSpawnKey other)
        {
            bool haveSameFields = Seed == other.Seed
                && Column.x == other.Column.x
                && Column.y == other.Column.y
                && Kind == other.Kind
                && Slot == other.Slot;

            return haveSameFields;
        }

        public override bool Equals(object obj)
        {
            return obj is MobSpawnKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            uint hash = IntegerHash.Mix(HASH_BASIS ^ (uint)Seed);
            hash = IntegerHash.Mix(hash ^ (uint)Column.x);
            hash = IntegerHash.Mix(hash ^ (uint)Column.y);
            hash = IntegerHash.Mix(hash ^ (uint)Kind);
            hash = IntegerHash.Mix(hash ^ Slot);

            return (int)hash;
        }

        public int CompareTo(MobSpawnKey other)
        {
            int comparison = Seed.CompareTo(other.Seed);

            if (comparison != 0)
                return comparison;

            comparison = Column.x.CompareTo(other.Column.x);

            if (comparison != 0)
                return comparison;

            comparison = Column.y.CompareTo(other.Column.y);

            if (comparison != 0)
                return comparison;

            comparison = ((byte)Kind).CompareTo((byte)other.Kind);

            if (comparison != 0)
                return comparison;

            return Slot.CompareTo(other.Slot);
        }

        public static bool operator ==(MobSpawnKey first, MobSpawnKey second)
        {
            return first.Equals(second);
        }

        public static bool operator !=(MobSpawnKey first, MobSpawnKey second)
        {
            return first.Equals(second) == false;
        }
    }
}
