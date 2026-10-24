using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using UnityEngine;

namespace _Project.Code.Tests.Combat.Defaults
{
    internal sealed class CombatDefinitionFactory
    {
        private const float HALF = 0.5f;
        private const byte SINGLE_HIT_ZONE = 0;
        private const float NEUTRAL_DAMAGE_MULTIPLIER = 1f;

        public T AssignName<T>(T definition, string name) where T : CombatDefinition
        {
            definition.name = name;

            return definition;
        }

        public CombatHitShapeDefinition CreateForwardSector(float distance, float fullAngleDegrees, float height)
        {
            return new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                distance,
                height,
                fullAngleDegrees * HALF,
                SINGLE_HIT_ZONE,
                NEUTRAL_DAMAGE_MULTIPLIER
            );
        }
    }
}
