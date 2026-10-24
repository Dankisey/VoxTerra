using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    // Aim inside the visible hitbox so the offset bow ray still enters the body.
    public sealed class CrosshairTargetFinder
    {
        private const int ZONES_PER_BODY = 2;
        private const byte FIRST_ZONE = 0;
        private const float ANY_DAMAGE = 1f;
        private const float HALF = 0.5f;

        private readonly List<CombatHitShape> _zones;
        private readonly CombatAimRayCast _combatAimRayCast;

        public CrosshairTargetFinder(CombatAimRayCast combatAimRayCastDependency)
        {
            _combatAimRayCast = combatAimRayCastDependency;
            _zones = new List<CombatHitShape>(ZONES_PER_BODY);
        }

        public CrosshairAim Find(IWorld world, CombatAimRay ray, float maxDistance, List<VisibleCharacter> characters)
        {
            float blockDistance = _combatAimRayCast.DistanceToFirstBlock(world, ray, maxDistance);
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

        private bool TryCrossFirstZone(CombatAimRay ray, VisibleCharacter character, float blockDistance, out float entry, out float exit)
        {
            entry = blockDistance;
            exit = blockDistance;
            bool hasHit = false;

            _zones.Clear();
            character.Hitbox.AddZonesTo(_zones, character.Feet, character.Rotation, FIRST_ZONE, ANY_DAMAGE);

            foreach (CombatHitShape zone in _zones)
            {
                bool isCrossed = _combatAimRayCast.TryCrossYawBox(ray, zone, blockDistance, out float zoneEntry, out float zoneExit);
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
