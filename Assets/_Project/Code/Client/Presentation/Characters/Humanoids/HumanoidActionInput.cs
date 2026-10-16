using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Боевое действие и оружие персонажа в этом кадре — то, по чему выбирается поза и состояние оружия.</summary>
    public struct HumanoidActionInput
    {
        public bool HasVisibleAction;
        public VisibleCombatAction VisibleAction;

        /// <summary>Состояние действия целиком: по нему лук находит наклон выстрела.</summary>
        public CombatActionState State;

        public bool IsCombatMode;
        public bool IsDodging;

        /// <summary>Курс, зафиксированный симуляцией на старте рывка.</summary>
        public float DodgeYaw;

        public ushort EquippedWeaponId;
        public AbilitySlots Abilities;

        public CombatActionPhase VisiblePhase => (CombatActionPhase)State.PhaseIndex;
    }
}
