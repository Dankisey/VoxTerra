using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Двигает кубик рассыпавшегося тела: падение, отскок от блоков и скольжение по земле.</summary>
    /// <remarks>
    /// Косметика кадра: блоки спрашиваются по вокселям, без физики Unity и без отката. Кубик меряется
    /// одной точкой центра, а с землёй — низом: так он ложится на верхнюю грань блока и не тонет в нём.
    /// Шаг не длиннее <see cref="MAX_STEP_SECONDS"/>: на долгом кадре кубик не проскочит блок насквозь.
    /// </remarks>
    public sealed class ShatterCubeMover
    {
        public const float MAX_STEP_SECONDS = 1f / 30f;

        private const float HALF = 0.5f;

        private readonly IBlockReader _world;
        private readonly DeathShatterVisual _visual;

        public ShatterCubeMover(IBlockReader world, DeathShatterVisual visual)
        {
            _world = world;
            _visual = visual;
        }

        /// <summary>Стоит ли центр кубика внутри твёрдого блока: такой кубик некуда выпускать.</summary>
        public bool IsInsideBlock(Vector3 position)
        {
            return _world.IsSolid(CellOf(position));
        }

        public void Move(ref ShatterCube cube, float deltaTime)
        {
            float remainingSeconds = deltaTime;

            while (remainingSeconds > 0f)
            {
                float stepSeconds = Mathf.Min(remainingSeconds, MAX_STEP_SECONDS);
                Step(ref cube, stepSeconds);
                remainingSeconds -= stepSeconds;
            }
        }

        private void Step(ref ShatterCube cube, float deltaTime)
        {
            float halfSize = _visual.CubeSize * HALF;

            cube.Velocity += Vector3.down * (_visual.Gravity * deltaTime);
            Vector3 next = cube.Position + cube.Velocity * deltaTime;

            next = MoveSideways(ref cube, next);
            next = MoveVertically(ref cube, next, halfSize);

            if (cube.IsLying)
                Slide(ref cube, deltaTime);

            cube.Position = next;
        }

        /// <remarks>Ось за осью: упёршись в стену по X, кубик всё ещё скользит вдоль неё по Z.</remarks>
        private Vector3 MoveSideways(ref ShatterCube cube, Vector3 next)
        {
            Vector3 current = cube.Position;
            bool isBlockedAlongX = _world.IsSolid(CellOf(new Vector3(next.x, current.y, current.z)));

            if (isBlockedAlongX)
            {
                next.x = current.x;
                cube.Velocity.x = -cube.Velocity.x * _visual.Bounce;
            }

            bool isBlockedAlongZ = _world.IsSolid(CellOf(new Vector3(next.x, current.y, next.z)));

            if (isBlockedAlongZ)
            {
                next.z = current.z;
                cube.Velocity.z = -cube.Velocity.z * _visual.Bounce;
            }

            return next;
        }

        private Vector3 MoveVertically(ref ShatterCube cube, Vector3 next, float halfSize)
        {
            bool isFalling = cube.Velocity.y <= 0f;
            int3 cellUnderBottom = CellOf(new Vector3(next.x, next.y - halfSize, next.z));

            if (isFalling && _world.IsSolid(cellUnderBottom))
            {
                next.y = cellUnderBottom.y + 1f + halfSize;
                Land(ref cube);

                return next;
            }

            cube.IsLying = false;
            int3 cellAboveTop = CellOf(new Vector3(next.x, next.y + halfSize, next.z));
            bool isHittingCeiling = isFalling == false && _world.IsSolid(cellAboveTop);

            if (isHittingCeiling)
            {
                next.y = cube.Position.y;
                cube.Velocity.y = -cube.Velocity.y * _visual.Bounce;
            }

            return next;
        }

        /// <remarks>Медленный удар гасит отскок совсем: иначе лежащий кубик дрожал бы на блоке каждый кадр.</remarks>
        private void Land(ref ShatterCube cube)
        {
            float impactSpeed = -cube.Velocity.y;
            bool isSoftLanding = impactSpeed < _visual.RestSpeed;

            if (cube.IsLying == false)
            {
                cube.Velocity.x *= _visual.ImpactFriction;
                cube.Velocity.z *= _visual.ImpactFriction;
            }

            cube.Velocity.y = isSoftLanding ? 0f : impactSpeed * _visual.Bounce;
            cube.IsLying = isSoftLanding;
        }

        private void Slide(ref ShatterCube cube, float deltaTime)
        {
            float keptShare = Mathf.Max(0f, 1f - _visual.SlideFriction * deltaTime);
            cube.Velocity.x *= keptShare;
            cube.Velocity.z *= keptShare;
        }

        private static int3 CellOf(Vector3 position)
        {
            return new int3(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y), Mathf.FloorToInt(position.z));
        }
    }
}
