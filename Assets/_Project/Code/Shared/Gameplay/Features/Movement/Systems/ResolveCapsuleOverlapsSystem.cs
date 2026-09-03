using System;
using System.Collections.Generic;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement.Systems
{
    /// <summary>
    /// Разводит персонажей, капсулы которых перекрылись после перемещения.
    /// </summary>
    /// <remarks>
    /// Обе капсулы вертикальные, поэтому задача плоская: расстояние между осями считается
    /// в XZ, а по вертикали проверяется, пересекаются ли капсулы вообще — стоящего на голове
    /// у другого разводить не за что.
    ///
    /// Перекрытие делится поровну между обоими: если двигать только одного, игрок сможет
    /// протолкнуть другого сквозь стену, когда стены появятся в вехе M11.
    ///
    /// Сущности сортируются по <c>NetworkId</c> перед разведением. Это не оптимизация,
    /// а условие корректности: Entitas отдаёт группу в порядке создания сущностей, а он
    /// на сервере и на клиенте разный, и результат расталкивания зависит от того, кого
    /// обработали первым. Без стабильного порядка клиент в вехе M5 переиграет тик
    /// и получит другую позицию (инвариант 9 в <c>CLAUDE.md</c>).
    /// </remarks>
    public sealed class ResolveCapsuleOverlapsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly MovementSettings _settings;
        private readonly IGroup<GameEntity> _capsules;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public ResolveCapsuleOverlapsSystem(Contexts contexts, MovementSettings settings)
        {
            _settings = settings;
            _capsules = contexts.game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.CapsuleShape));
        }

        public void Execute()
        {
            List<GameEntity> capsules = _capsules.GetEntities(_buffer);

            if (capsules.Count < 2)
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

            if (IsOverlappingVertically(leftPosition.y, left.capsuleShape.Height, rightPosition.y, right.capsuleShape.Height) == false)
                return;

            float2 offset = new float2(rightPosition.x - leftPosition.x, rightPosition.z - leftPosition.z);
            float minDistance = left.capsuleShape.Radius + right.capsuleShape.Radius;
            float distanceSquared = math.lengthsq(offset);

            if (distanceSquared >= minDistance * minDistance)
                return;

            // Нормализация написана явно через sqrt: math.normalize внутри может свернуться
            // в rsqrt, а тот не обязан быть корректно округлён.
            float distance = math.sqrt(distanceSquared);
            float penetration = minDistance - distance;

            if (penetration < MovementConstants.MIN_RESOLVED_OVERLAP)
                return;

            float2 separation = distance > MovementConstants.MIN_SEPARATION_DISTANCE
                ? offset / distance
                : new float2(1f, 0f);

            float2 shift = separation * (penetration * overlapShare);

            left.ReplacePosition(new float3(leftPosition.x - shift.x, leftPosition.y, leftPosition.z - shift.y));
            right.ReplacePosition(new float3(rightPosition.x + shift.x, rightPosition.y, rightPosition.z + shift.y));
        }

        private static bool IsOverlappingVertically(float leftBottom, float leftHeight, float rightBottom, float rightHeight)
        {
            return leftBottom < rightBottom + rightHeight && rightBottom < leftBottom + leftHeight;
        }
    }
}
