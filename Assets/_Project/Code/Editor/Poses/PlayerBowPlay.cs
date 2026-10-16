using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Выстрел игрока из лука: натяжение на полный заряд, один цикл удержания, выпуск и отход.</summary>
    /// <remarks>Удержание в игре длится, пока держат кнопку; здесь — один цикл его дыхания.</remarks>
    public sealed class PlayerBowPlay : PlayerTrackPlay
    {
        private const int HOLD_TICKS = 30;
        private const byte NO_COMBO = 0;

        public PlayerBowPlay(string label, CombatCatalog combat, ushort bowWeaponId) : base(label, bowWeaponId, default(AbilitySlots))
        {
            HasWeaponPose = true;
            CombatActionDefinition shot = combat.Definitions.BowWeaponById(bowWeaponId)?.Shot;
            ChargeHoldRuleData charge = shot == null ? null : ActionInputRules.ChargeOf(shot);

            if (charge == null)
                return;

            AddPhase(CombatActionPhase.Draw, charge.MaxChargeTicks);
            AddPhase(CombatActionPhase.Hold, HOLD_TICKS);
            AddPhase(CombatActionPhase.Release, shot.ActiveTicks);
            AddPhase(CombatActionPhase.Recovery, shot.RecoveryTicks);
        }

        public override bool IsBow => true;

        public override int TrackPhaseOf(CombatActionPhase phase)
        {
            return ActionMotionFinder.BowTrackPhaseOf(phase);
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref HumanoidPoseInput input)
        {
            WriteAction((ushort)CombatActionId.Bow, NO_COMBO, phase, startTick, ref input.Action);
        }
    }
}
