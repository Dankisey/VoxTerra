using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Stats;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public struct PlayerSimulationState
    {
        public MovementState Movement;

        public MovementStats Stats;

        public ClimbState Climb;

        public GlideState Glide;

        public uint CombatModeUntilTick;

        public PlayerCombatState Combat;

        public StaminaState Stamina;

        public HealthState Health;

        public AbilityCooldownState Abilities;
    }
}
