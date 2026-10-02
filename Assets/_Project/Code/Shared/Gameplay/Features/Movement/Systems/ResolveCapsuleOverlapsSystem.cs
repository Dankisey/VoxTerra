using System;
using System.Collections.Generic;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>Разводит персонажей, чьи капсулы перекрылись после перемещения.</summary>
    /// <remarks>
    /// Перекрытие делится поровну — иначе одного можно протолкнуть сквозь стену.
    /// Сортировка по <c>NetworkId</c> — условие корректности, а не оптимизация: результат
    /// зависит от порядка, а порядок группы у сервера и клиента разный.
    /// </remarks>
    public sealed class ResolveCapsuleOverlapsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const int MIN_PAIR_COUNT = 2;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly MovementSettings _settings;
        private readonly IGroup<GameEntity> _capsules;

        public ResolveCapsuleOverlapsSystem(Contexts contexts, MovementSettings settings)
        {
            _settings = settings;
            _capsules = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Alive));
        }

        public void Execute()
        {
            List<GameEntity> capsules = _capsules.GetEntities(_buffer);

            if (capsules.Count < MIN_PAIR_COUNT)
                return;

            capsules.Sort(_byNetworkId);

            for (int i = 0; i < capsules.Count - 1; i++)
            {
                for (int j = i + 1; j < capsules.Count; j++)
                    Resolve(capsules[i], capsules[j], _settings.OverlapPushShare);
            }
        }

        private static void Resolve(GameEntity left, GameEntity right, float overlapShare)
        {
            float3 leftPosition = left.position.Value;
            float3 rightPosition = right.position.Value;
            bool overlapsVertically = IsOverlappingVertically(leftPosition.y, left.capsuleShape.Height, rightPosition.y, right.capsuleShape.Height);

            if (overlapsVertically == false)
                return;

            float2 offset = new(rightPosition.x - leftPosition.x, rightPosition.z - leftPosition.z);
            float minDistance = left.capsuleShape.Radius + right.capsuleShape.Radius;
            float distanceSquared = math.lengthsq(offset);

            if (distanceSquared >= minDistance * minDistance)
                return;

            float distance = math.sqrt(distanceSquared);
            float penetration = minDistance - distance;

            if (penetration < MovementConstants.MIN_RESOLVED_OVERLAP)
                return;

            float2 separation = SeparationDirection(offset, distance);
            float2 shift = separation * (penetration * overlapShare);

            left.ReplacePosition(new float3(leftPosition.x - shift.x, leftPosition.y, leftPosition.z - shift.y));
            right.ReplacePosition(new float3(rightPosition.x + shift.x, rightPosition.y, rightPosition.z + shift.y));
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
