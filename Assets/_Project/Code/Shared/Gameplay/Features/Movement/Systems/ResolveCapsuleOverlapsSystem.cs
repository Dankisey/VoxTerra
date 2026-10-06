using System;
using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Разводит персонажей, чьи капсулы перекрылись после перемещения.</summary>
    /// <remarks>
    /// Перекрытие делится поровну; воксели ограничивают каждое смещение тем же шагом, что движение.
    /// Сортировка по <c>NetworkId</c> — условие корректности, а не оптимизация: результат
    /// зависит от порядка, а порядок группы у сервера и клиента разный.
    /// Проход повторяется: следующая пара может опять сдвинуть уже разведённую. В тесном закрытом
    /// месте полного разнесения может не быть; предел проходов удерживает стоимость тика.
    /// </remarks>
    public sealed class ResolveCapsuleOverlapsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const int MIN_PAIR_COUNT = 2;
        private const int MAX_PASSES = 128;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly MovementSettings _settings;
        private readonly IWorld _world;
        private readonly IGroup<GameEntity> _capsules;

        public ResolveCapsuleOverlapsSystem(Contexts contexts, IWorld world, MovementSettings settings)
        {
            _settings = settings;
            _world = world;
            _capsules = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Alive));
        }

        public void Execute()
        {
            List<GameEntity> capsules = _capsules.GetEntities(_buffer);

            if (capsules.Count < MIN_PAIR_COUNT)
                return;

            capsules.Sort(_byNetworkId);

            for (int pass = 0; pass < MAX_PASSES; pass++)
            {
                bool hasMoved = ResolvePairs(capsules);

                if (hasMoved == false)
                    break;
            }
        }

        private bool ResolvePairs(List<GameEntity> capsules)
        {
            bool hasMoved = false;

            for (int left = 0; left < capsules.Count - 1; left++)
            {
                for (int right = left + 1; right < capsules.Count; right++)
                    hasMoved |= TryResolve(capsules[left], capsules[right]);
            }

            return hasMoved;
        }

        private bool TryResolve(GameEntity left, GameEntity right)
        {
            float3 leftPosition = left.position.Value;
            float3 rightPosition = right.position.Value;
            bool overlapsVertically = IsOverlappingVertically(leftPosition.y, left.capsuleShape.Height, rightPosition.y, right.capsuleShape.Height);

            if (overlapsVertically == false)
                return false;

            float2 offset = new(rightPosition.x - leftPosition.x, rightPosition.z - leftPosition.z);
            float minDistance = left.capsuleShape.Radius + right.capsuleShape.Radius;
            float distanceSquared = math.lengthsq(offset);

            if (distanceSquared >= minDistance * minDistance)
                return false;

            float distance = math.sqrt(distanceSquared);
            float penetration = minDistance - distance;

            if (penetration < MovementConstants.MIN_RESOLVED_OVERLAP)
                return false;

            float2 separation = SeparationDirection(offset, distance);
            float2 shift = separation * (penetration * _settings.OverlapPushShare);
            bool hasLeftMoved = TryMoveApart(left, new float3(-shift.x, 0f, -shift.y));
            bool hasRightMoved = TryMoveApart(right, new float3(shift.x, 0f, shift.y));

            return hasLeftMoved || hasRightMoved;
        }

        private bool TryMoveApart(GameEntity capsule, float3 shift)
        {
            float3 position = capsule.position.Value;
            float3 correctionSpeed = shift / SimulationTime.TICK_DELTA;

            MovementStep.MoveThroughVoxels(_world, _settings, capsule.capsuleShape.Radius, capsule.capsuleShape.Height, ref position, ref correctionSpeed);

            bool hasMoved = math.any(position != capsule.position.Value);

            if (hasMoved)
                capsule.ReplacePosition(position);

            return hasMoved;
        }

        /// <remarks>Нормализация явно через sqrt; капсулы в одной точке разводятся по оси X.</remarks>
        private static float2 SeparationDirection(float2 offset, float distance)
        {
            bool hasDirection = distance > MovementConstants.MIN_SEPARATION_DISTANCE;

            return hasDirection ? offset / distance : new float2(1f, 0f);
        }

        private static bool IsOverlappingVertically(float leftBottom, float leftHeight, float rightBottom, float rightHeight)
        {
            return leftBottom < rightBottom + rightHeight && rightBottom < leftBottom + leftHeight;
        }
    }
}
