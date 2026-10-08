using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Где и как сидит снаряд в зоне тела, в осях тела от ступней: наконечник, направление полёта и поворот вокруг древка.</summary>
    public readonly struct BodyRestPlacement
    {
        public readonly float3 Tip;
        public readonly float3 Direction;
        public readonly float RollDegrees;

        /// <summary>Где древко входит в коробку зоны или, после <see cref="BodyRestFitter"/>, в саму модель.</summary>
        public readonly float3 Entry;

        /// <summary>На сколько наконечник уходит за точку входа вдоль древка по сиду; толщина тела может его укоротить.</summary>
        public readonly float Depth;

        public BodyRestPlacement(float3 tip, float3 direction, float rollDegrees, float3 entry, float depth)
        {
            Tip = tip;
            Direction = direction;
            RollDegrees = rollDegrees;
            Entry = entry;
            Depth = depth;
        }
    }

    /// <summary>Ставит застрявший снаряд в зону тела, как стрелы в Minecraft: случайно, но со стороны выстрела.</summary>
    /// <remarks>
    /// Чистая формула без состояния, поэтому статика: её зовёт отображение и проверяют тесты. Точка выбирается
    /// в коробке зоны на половине, обращённой к стрелку (по главной оси направления полёта); древко — смесь
    /// направления полёта и направления наружу от середины коробки, поэтому хвост торчит к стрелку и из тела.
    /// Древко входит в коробку там, где его линия из точки выходит назад, а наконечник уходит за эту грань
    /// на случайную глубину, не ближе <see cref="BodyRestLook.TipInset"/> к любой грани. Коробка — только габарит
    /// модели в позе покоя, поэтому в игре наконечник досаживает в сам меш <see cref="BodyRestFitter"/>;
    /// эта постановка остаётся запасной, когда модели нет.
    /// </remarks>
    public static class BodyRestPlacer
    {
        private const float HALF = 0.5f;
        private const float MIN_LENGTH = 0.0001f;
        private const int AXIS_COUNT = 3;
        private const int SPOT_X = 0;
        private const int SPOT_Y = 1;
        private const int SPOT_Z = 2;
        private const int DEPTH = 3;
        private const int ROLL = 4;

        private static readonly float3 Ahead = new float3(0f, 0f, 1f);

        /// <param name="incomingDirection">Куда летел снаряд, в осях тела.</param>
        /// <param name="sourceNetworkId">Стрелок и номер снаряда — сид: одно и то же у всех зрителей.</param>
        public static BodyRestPlacement Place(
            BodyBox box,
            float3 incomingDirection,
            uint sourceNetworkId,
            uint predictionKey,
            BodyRestLook look
        )
        {
            float3 middle = box.Center;
            float3 half = math.max(box.Size * HALF, MIN_LENGTH);
            float3 flight = math.normalizesafe(incomingDirection, Ahead);

            float3 spot = middle + SpotShares(flight, sourceNetworkId, predictionKey, look) * half;
            float3 outward = math.normalizesafe(spot - middle, -flight);
            float3 direction = math.normalizesafe(math.lerp(flight, -outward, look.OutwardShare), flight);

            float3 entry = spot - direction * DistanceToFace(spot - middle, -direction, half);
            float depthShare = SeededFraction.Of(sourceNetworkId, (int)predictionKey, DEPTH);
            float depth = math.lerp(look.MinDepth, look.MaxDepth, depthShare);
            float3 inset = math.max(half - look.TipInset, 0f);
            float3 tip = math.clamp(entry + direction * depth, middle - inset, middle + inset);
            float roll = SeededFraction.Of(sourceNetworkId, (int)predictionKey, ROLL) * look.MaxRollDegrees;

            return new BodyRestPlacement(tip, direction, roll, entry, depth);
        }

        /// <summary>Доли полуразмера от середины коробки; по главной оси полёта — только на стороне стрелка.</summary>
        private static float3 SpotShares(float3 flight, uint sourceNetworkId, uint predictionKey, BodyRestLook look)
        {
            float3 shares = new float3(
                Signed(SeededFraction.Of(sourceNetworkId, (int)predictionKey, SPOT_X)),
                Signed(SeededFraction.Of(sourceNetworkId, (int)predictionKey, SPOT_Y)),
                Signed(SeededFraction.Of(sourceNetworkId, (int)predictionKey, SPOT_Z))
            ) * look.SpotShare;

            int mainAxis = MainAxisOf(flight);
            float towardShooter = -math.sign(flight[mainAxis]);
            shares[mainAxis] = towardShooter * math.abs(shares[mainAxis]);

            return shares;
        }

        private static float Signed(float fraction)
        {
            return fraction * 2f - 1f;
        }

        private static int MainAxisOf(float3 direction)
        {
            float3 size = math.abs(direction);

            if (size.x >= size.y && size.x >= size.z)
                return 0;

            return size.y >= size.z ? 1 : 2;
        }

        /// <summary>Сколько пройти от точки внутри коробки в сторону <paramref name="direction"/> до её грани.</summary>
        private static float DistanceToFace(float3 fromMiddle, float3 direction, float3 half)
        {
            float distance = float.MaxValue;

            for (int axis = 0; axis < AXIS_COUNT; axis++)
            {
                float step = direction[axis];

                if (math.abs(step) < MIN_LENGTH)
                    continue;

                float face = math.sign(step) * half[axis];
                distance = math.min(distance, (face - fromMiddle[axis]) / step);
            }

            return math.max(0f, distance);
        }
    }
}
