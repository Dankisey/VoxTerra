using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Переносит персонажа на накопленную скорость, не давая ему войти в твёрдые блоки.
    /// </summary>
    /// <remarks>
    /// Перемещение и разрешение столкновений слиты в одну систему сознательно: подшаги
    /// требуют их чередования, а не последовательности, и разнести их по двум системам
    /// значило бы записать позицию дважды за тик.
    ///
    /// Форма персонажа против сетки — <b>коробка</b>, а не капсула. Против регулярной сетки
    /// кубов капсула требует «ближайшей точки отрезка к коробке», разрешения проникновения
    /// и приоритета осей — заметно больше кода и краевых случаев на самом горячем пути
    /// симуляции при почти неразличимом результате. Капсула остаётся для столкновений
    /// между сущностями. <c>Position</c> персонажа — ступни, поэтому коробка строится
    /// вверх от неё.
    ///
    /// <b>Подшаги обязательны.</b> При тике 30 Гц и терминальной скорости падения 50 м/с
    /// смещение за тик — 1.67 м, и без разбиения персонаж, спрыгнувший с горы, пролетает
    /// сквозь землю целиком: между двумя проверками пол просто не попадается.
    ///
    /// <b>Оси разрешаются по отдельности и в фиксированном порядке Y, X, Z.</b> Порядок
    /// влияет на результат, а инвариант 9 требует, чтобы переигрывание тика на клиенте дало
    /// то же самое. <c>Y</c> идёт первым, чтобы «встать на землю» произошло до
    /// горизонтального движения — иначе на склонах персонаж цепляется за ступеньки.
    /// </remarks>
    public sealed class MoveWithVoxelCollisionSystem : IteratingSystem
    {
        private const int AXIS_X = 0;
        private const int AXIS_Y = 1;
        private const int AXIS_Z = 2;

        private readonly IWorld _world;

        public MoveWithVoxelCollisionSystem(Contexts contexts, IWorld world)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.Position,
                GameMatcher.Velocity,
                GameMatcher.CapsuleShape))
        {
            _world = world;
        }

        protected override void Execute(GameEntity entity)
        {
            float3 position = entity.position.Value;
            float3 velocity = entity.velocity.Value;
            float halfWidth = entity.capsuleShape.Radius;
            float height = entity.capsuleShape.Height;
            int substeps = SubstepCountOf(velocity);

            for (int substep = 0; substep < substeps; substep++)
            {
                float3 stepDelta = velocity * (SimulationTime.TICK_DELTA / substeps);

                MoveAlongAxis(AXIS_Y, stepDelta.y, halfWidth, height, ref position, ref velocity);
                MoveAlongAxis(AXIS_X, stepDelta.x, halfWidth, height, ref position, ref velocity);
                MoveAlongAxis(AXIS_Z, stepDelta.z, halfWidth, height, ref position, ref velocity);
            }

            entity.ReplacePosition(position);
            entity.ReplaceVelocity(velocity);
        }

        private static int SubstepCountOf(float3 velocity)
        {
            float distance = math.length(velocity) * SimulationTime.TICK_DELTA;

            return math.max(1, (int)math.ceil(distance / MovementConstants.MAX_SUBSTEP));
        }

        private void MoveAlongAxis(int axis, float amount, float halfWidth, float height, ref float3 position, ref float3 velocity)
        {
            if (amount == 0f)
                return;

            position[axis] += amount;

            if (VoxelBox.IsBlocked(_world, position, halfWidth, height, out int3 blockMin, out int3 blockMax) == false)
                return;

            position[axis] = ResolvedCoordinateOf(axis, amount, halfWidth, height, blockMin, blockMax);
            velocity[axis] = 0f;
        }

        /// <summary>
        /// Возвращает координату, при которой коробка встаёт вплотную к грани блока.
        /// </summary>
        /// <remarks>
        /// Подшаг короче блока, поэтому проникновение не может быть глубже одного блока,
        /// а мешающий блок обязательно лежит в крайнем по направлению движения слое.
        /// На этом и стоит расчёт: слой известен, и возвращаться есть куда ровно на одну грань.
        /// </remarks>
        private static float ResolvedCoordinateOf(int axis, float amount, float halfWidth, float height, int3 blockMin, int3 blockMax)
        {
            if (axis == AXIS_Y)
            {
                if (amount > 0f)
                    return blockMax.y - height;

                return blockMin.y + 1;
            }

            if (amount > 0f)
                return blockMax[axis] - halfWidth;

            return blockMin[axis] + 1 + halfWidth;
        }
    }
}
