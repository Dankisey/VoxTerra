using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    public readonly struct AbilityAim
    {
        public readonly float3 Point;
        public readonly float3 Direction;

        public AbilityAim(float3 point, float3 direction)
        {
            Point = point;
            Direction = direction;
        }
    }

    public sealed class AbilityAimPointFinder
    {
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly AbilityAimCalculator _calculator;

        public AbilityAimPointFinder(IWorld world, CombatCatalog catalog, AbilityAimCalculator calculator)
        {
            _world = world;
            _catalog = catalog;
            _calculator = calculator;
        }

        public void Find(InputCommand command, float3 origin, float maxDistance, ref AbilityTargetBuffer targets)
        {
            AbilityAim result = _calculator.AimOf(_world, _catalog.Aim, origin, command, maxDistance);

            targets.Point = result.Point;
            targets.Direction = result.Direction;
        }
    }
    }
