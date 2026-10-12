using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Игрока с выбранным оружием оглушает на земле: он садится, сидит и встаёт.</summary>
    public sealed class PlayerSeatPlay : PlayerTrackPlay
    {
        private const int STAGGER_TICKS = 60;

        public PlayerSeatPlay(string label, ushort weaponId) : base(label, weaponId, default(AbilitySlots))
        {
            AddPhase(CombatActionPhase.Stagger, STAGGER_TICKS);
        }

        public override int TrackPhaseOf(CombatActionPhase phase)
        {
            return 0;
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref HumanoidPoseInput input)
        {
            input.IsStaggered = true;
            input.Action.State = new CombatActionState { PhaseIndex = (byte)CombatActionPhase.Stagger };
        }
    }
}
