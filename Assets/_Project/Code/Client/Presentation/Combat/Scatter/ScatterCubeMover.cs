using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Scatter
{
    /// <summary>Двигает кубик разлёта: падение, отскок от блоков, скольжение по земле и исчезновение брызг в воде.</summary>
    /// <remarks>
    /// Кубик меряется точкой центра, а с землёй — низом: так он ложится на верхнюю грань блока и не тонет в нём.
    /// Шаг не длиннее <see cref="MAX_STEP_SECONDS"/>: на долгом кадре кубик не проскочит блок насквозь.
    /// </remarks>
    public sealed class ScatterCubeMover
    {
        public const float MAX_STEP_SECONDS = 1f / 30f;

        private const float HALF = 0.5f;

        private readonly IBlockReader _world;
        private readonly VoxelScatterMotion _motion;

        public ScatterCubeMover(IBlockReader world, VoxelScatterMotion motion)
        {
            _world = world;
            _motion = motion;
        }

        public bool IsInsideBlock(Vector3 position)
        {
            return _world.IsSolid(CellOf(position));
        }

        public void Move(ref ScatterCube cube, float deltaTime)
        {
            float remainingSeconds = deltaTime;

            while (remainingSeconds > 0f && cube.IsGone == false)
            {
                float stepSeconds = Mathf.Min(remainingSeconds, MAX_STEP_SECONDS);
                Step(ref cube, stepSeconds);
                remainingSeconds -= stepSeconds;
            }
        }

        private void Step(ref ScatterCube cube, float deltaTime)
        {
            float halfSize = cube.Size * HALF;

            cube.Velocity += Vector3.down * (_motion.Gravity * deltaTime);
            Vector3 next = cube.Position + cube.Velocity * deltaTime;

            if (IsFallingIntoWater(cube, next, halfSize))
            {
                cube.IsGone = true;

                return;
            }

            next = MoveSideways(ref cube, next);
            next = MoveVertically(ref cube, next, halfSize);

            if (cube.IsLying)
                Slide(ref cube, deltaTime);

            cube.Position = next;
        }

        private bool IsFallingIntoWater(in ScatterCube cube, Vector3 next, float halfSize)
        {
            bool isFallingSplash = cube.VanishesInWater && cube.Velocity.y <= 0f;
            int3 cellUnderBottom = CellOf(new Vector3(next.x, next.y - halfSize, next.z));

            return isFallingSplash && _world.GetBlock(cellUnderBottom) == BlockType.Water;
        }

        /// <remarks>Ось за осью: упёршись в стену по X, кубик всё ещё скользит вдоль неё по Z.</remarks>
        private Vector3 MoveSideways(ref ScatterCube cube, Vector3 next)
        {
            Vector3 current = cube.Position;
            bool isBlockedAlongX = _world.IsSolid(CellOf(new Vector3(next.x, current.y, current.z)));

            if (isBlockedAlongX)
            {
                next.x = current.x;
                cube.Velocity.x = -cube.Velocity.x * _motion.Bounce;
            }

            bool isBlockedAlongZ = _world.IsSolid(CellOf(new Vector3(next.x, current.y, next.z)));

            if (isBlockedAlongZ)
            {
                next.z = current.z;
                cube.Velocity.z = -cube.Velocity.z * _motion.Bounce;
            }

            return next;
        }

        private Vector3 MoveVertically(ref ScatterCube cube, Vector3 next, float halfSize)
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
                cube.Velocity.y = -cube.Velocity.y * _motion.Bounce;
            }

            return next;
        }

        /// <remarks>Медленный удар гасит отскок совсем: иначе лежащий кубик дрожал бы на блоке каждый кадр.</remarks>
        private void Land(ref ScatterCube cube)
        {
            float impactSpeed = -cube.Velocity.y;
            bool isSoftLanding = impactSpeed < _motion.RestSpeed;

            if (cube.IsLying == false)
            {
                cube.Velocity.x *= _motion.ImpactFriction;
                cube.Velocity.z *= _motion.ImpactFriction;
            }

            cube.Velocity.y = isSoftLanding ? 0f : impactSpeed * _motion.Bounce;
            cube.IsLying = isSoftLanding;
        }

        private void Slide(ref ScatterCube cube, float deltaTime)
        {
            float keptShare = Mathf.Max(0f, 1f - _motion.SlideFriction * deltaTime);
            cube.Velocity.x *= keptShare;
            cube.Velocity.z *= keptShare;
        }

        private static int3 CellOf(Vector3 position)
        {
            return new int3(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y), Mathf.FloorToInt(position.z));
        }
    }
}
