using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Находит первое, во что упирается луч перекрестия: блок или видимый персонаж.</summary>
    /// <remarks>
    /// Персонажи берутся такими, какими их видит игрок: сервер держит их в других местах,
    /// и точка по его позициям разошлась бы с тем, куда игрок навёл перекрестие.
    /// Луч проверяется по настоящим повёрнутым коробкам торса и головы (<c>BodyHitbox.AddZonesTo</c>), по которым
    /// судят попадание. Точка прицела — середина пути луча внутри первой задетой коробки: так у неё наибольший
    /// запас со всех сторон, и стрела, летящая из лука, а не из камеры, всё равно приходит в тело.
    /// </remarks>
    public sealed class CrosshairTargetFinder
    {
        private const int ZONES_PER_BODY = 2;
        private const byte FIRST_ZONE = 0;
        private const float ANY_DAMAGE = 1f;
        private const float HALF = 0.5f;

        private readonly List<CombatHitShape> _zones = new List<CombatHitShape>(ZONES_PER_BODY);

        public CrosshairAim Find(IWorld world, CombatAimRay ray, float maxDistance, List<VisibleCharacter> characters)
        {
            float blockDistance = CombatAimRayCast.DistanceToFirstBlock(world, ray, maxDistance);
            float nearestEntry = blockDistance;
            float pointDistance = blockDistance;
            uint targetNetworkId = CrosshairAim.NO_TARGET;

            foreach (VisibleCharacter character in characters)
            {
                bool isHit = TryCrossFirstZone(ray, character, blockDistance, out float entry, out float exit);
                bool isCloser = isHit && entry < nearestEntry;

                if (isCloser == false)
                    continue;

                nearestEntry = entry;
                pointDistance = (entry + exit) * HALF;
                targetNetworkId = character.NetworkId;
            }

            return new CrosshairAim(ray.Origin + ray.Direction * pointDistance, targetNetworkId);
        }

        /// <summary>Отрезок луча внутри ближайшей задетой зоны бойца, обрезанный первым блоком.</summary>
        private bool TryCrossFirstZone(CombatAimRay ray, VisibleCharacter character, float blockDistance, out float entry, out float exit)
        {
            entry = blockDistance;
            exit = blockDistance;
            bool hasHit = false;

            _zones.Clear();
            character.Hitbox.AddZonesTo(_zones, character.Feet, character.Rotation, FIRST_ZONE, ANY_DAMAGE);

            foreach (CombatHitShape zone in _zones)
            {
                bool isCrossed = CombatAimRayCast.TryCrossYawBox(ray, zone, blockDistance, out float zoneEntry, out float zoneExit);
                bool isEarlier = isCrossed && zoneEntry < entry;

                if (isEarlier == false)
                    continue;

                entry = zoneEntry;
                exit = zoneExit;
                hasHit = true;
            }

            return hasHit;
        }
    }
}
