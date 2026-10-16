using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Данные вылета владельца после шага команды, в которой сработала инструкция.</summary>
    public readonly struct ProjectilePredictionContext
    {
        public readonly IWorld World;
        public readonly CombatAimParams Aim;
        public readonly CombatActionDefinition Definition;
        public readonly CombatActionState Action;
        public readonly CombatTargetingData Targeting;
        public readonly float3 Feet;
        public readonly float BodyHeight;
        public readonly InputCommand Input;

        public ProjectilePredictionContext(
            IWorld world,
            CombatAimParams aim,
            CombatActionDefinition definition,
            CombatActionState action,
            CombatTargetingData targeting,
            float3 feet,
            float bodyHeight,
            InputCommand input
        )
        {
            World = world;
            Aim = aim;
            Definition = definition;
            Action = action;
            Targeting = targeting;
            Feet = feet;
            BodyHeight = bodyHeight;
            Input = input;
        }
    }
}
