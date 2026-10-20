using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Гоблин в руке тролля, а затем брошенный: висит над землёй и летит дугой вперёд.</summary>
    /// <remarks>Путь тела — только для вида: в игре его ведёт сервер, здесь — простая дуга под тяжестью.</remarks>
    public sealed class GoblinCarriedPlay : MobTrackPlay
    {
        private const int HANG_TICKS = 60;
        private const int FLIGHT_TICKS = 36;
        private const float HANG_HEIGHT = 2.5f;
        private const float FLIGHT_SPEED = 10f;
        private const float LAUNCH_RISE_SPEED = 10f;
        private const float GRAVITY = -25f;
        private const float HALF = 0.5f;
        private const float TICK_SECONDS = MobPoseStand.FRAMES_PER_TICK * MobPoseStand.FRAME_SECONDS;

        public GoblinCarriedPlay(string label) : base(label, MobStandBody.Goblin)
        {
            AddPhase(CombatActionPhase.Windup, HANG_TICKS);
            AddPhase(CombatActionPhase.Active, FLIGHT_TICKS);
        }

        public override int TrackPhaseOf(CombatActionPhase phase)
        {
            return phase == CombatActionPhase.Windup ? CharacterCarriedPoseSettings.HANG_PHASE : CharacterCarriedPoseSettings.TUMBLE_PHASE;
        }

        public override string PhaseNameOf(CombatActionPhase phase)
        {
            return phase == CombatActionPhase.Windup ? "Held" : "Thrown";
        }

        public override void Write(uint tick, uint startTick, Transform root, ref MobStandFrame frame)
        {
            base.Write(tick, startTick, root, ref frame);
            int elapsedTicks = (int)tick - (int)startTick;
            float flightSeconds = Mathf.Clamp(elapsedTicks - HANG_TICKS, 0, FLIGHT_TICKS) * TICK_SECONDS;
            bool hasStarted = elapsedTicks >= 0;
            float height = hasStarted ? HANG_HEIGHT + LAUNCH_RISE_SPEED * flightSeconds + HALF * GRAVITY * flightSeconds * flightSeconds : 0f;
            root.position = new Vector3(0f, Mathf.Max(height, 0f), FLIGHT_SPEED * flightSeconds);
            frame.IsGrounded = hasStarted == false;
        }

        protected override void WritePhase(in PosePhaseMark phase, uint startTick, ref MobStandFrame frame)
        {
            frame.IsHeld = phase.Phase == CombatActionPhase.Windup;
            frame.IsThrown = phase.Phase == CombatActionPhase.Active;
        }
    }
}
