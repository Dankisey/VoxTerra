using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Что ищет <see cref="CombatTargetPicker"/>: объём, чей он, кого берёт, откуда смотрят и в какой момент.</summary>
    /// <remarks>
    /// По умолчанию смотрят из начала фигуры, а цели стоят там, где стоят сейчас: так выбирают
    /// зоны. Способности смотрят глазами исполнителя и откатывают цели к тику, в который тот
    /// применил способность, — это две добавки поверх, а не отдельный способ выбора.
    /// </remarks>
    public readonly struct CombatTargetQuery
    {
        public readonly CombatHitShape Shape;
        public readonly GameEntity Source;
        public readonly uint SourceNetworkId;
        public readonly CombatTargetSide Side;
        public readonly bool IncludesSource;
        public readonly int MaxTargets;
        public readonly float3 SightOrigin;

        /// <summary>История поз, из которой цели берутся на <see cref="PoseTick"/>; пусто — нынешние позы.</summary>
        public readonly ICombatHistory History;

        public readonly uint PoseTick;

        public CombatTargetQuery(
            CombatHitShape shape,
            GameEntity source,
            uint sourceNetworkId,
            CombatTargetSide side,
            bool includesSource,
            int maxTargets
        )
            : this(shape, source, sourceNetworkId, side, includesSource, maxTargets, shape.Position, null, 0u)
        {
        }

        private CombatTargetQuery(
            CombatHitShape shape,
            GameEntity source,
            uint sourceNetworkId,
            CombatTargetSide side,
            bool includesSource,
            int maxTargets,
            float3 sightOrigin,
            ICombatHistory history,
            uint poseTick
        )
        {
            Shape = shape;
            Source = source;
            SourceNetworkId = sourceNetworkId;
            Side = side;
            IncludesSource = includesSource;
            MaxTargets = maxTargets;
            SightOrigin = sightOrigin;
            History = history;
            PoseTick = poseTick;
        }

        public CombatTargetQuery SeenFrom(float3 sightOrigin)
        {
            return new CombatTargetQuery(Shape, Source, SourceNetworkId, Side, IncludesSource, MaxTargets, sightOrigin, History, PoseTick);
        }

        public CombatTargetQuery WithPosesAt(ICombatHistory history, uint tick)
        {
            return new CombatTargetQuery(Shape, Source, SourceNetworkId, Side, IncludesSource, MaxTargets, SightOrigin, history, tick);
        }
    }
}
