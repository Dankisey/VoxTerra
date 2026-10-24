using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    public struct HumanoidActionInput
    {
        public bool HasVisibleAction;
        public VisibleCombatAction VisibleAction;

        public CombatActionState State;

        public bool IsCombatMode;
        public bool IsDodging;

        public float DodgeYaw;

        public ushort EquippedWeaponId;
        public AbilitySlots Abilities;

        public CombatActionPhase VisiblePhase => (CombatActionPhase)State.PhaseIndex;
    }
}
