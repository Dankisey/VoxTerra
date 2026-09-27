using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Находит первое, во что упирается луч перекрестия: блок или видимый персонаж.</summary>
    /// <remarks>
    /// Персонажи берутся такими, какими их видит игрок: сервер держит их в других местах,
    /// и точка по его позициям разошлась бы с тем, куда игрок навёл перекрестие.
    /// </remarks>
    public static class CrosshairTargetFinder
    {
        public static CrosshairAim Find(IWorld world, CombatAimRay ray, float maxDistance, List<VisibleCharacter> characters)
        {
            float distance = CombatAimRayCast.DistanceToFirstBlock(world, ray, maxDistance);
            uint targetNetworkId = CrosshairAim.NO_TARGET;

            foreach (VisibleCharacter character in characters)
            {
                bool isHit = CombatAimRayCast.TryHitCharacterBox(
                    ray,
                    character.Feet,
                    character.Radius,
                    character.Height,
                    distance,
                    out float hitDistance
                );
                bool isCloser = isHit && hitDistance < distance;

                if (isCloser == false)
                    continue;

                distance = hitDistance;
                targetNetworkId = character.NetworkId;
            }

            return new CrosshairAim(ray.Origin + ray.Direction * distance, targetNetworkId);
        }
    }
}
