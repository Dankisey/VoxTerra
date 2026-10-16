using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Дорожку играет игрок: он стоит на месте с оружием в руках, а действие идёт по своим фазам.</summary>
    public abstract class PlayerTrackPlay : PoseTrackPlay
    {
        private const float SHAPE_RADIUS = 0.4f;
        private const float PREVIEW_FOCUS_HEIGHT = 1f;

        private readonly ushort _weaponId;
        private readonly AbilitySlots _abilities;

        protected PlayerTrackPlay(string label, ushort weaponId, AbilitySlots abilities) : base(label)
        {
            _weaponId = weaponId;
            _abilities = abilities;
        }

        public ushort WeaponId => _weaponId;

        public override float PreviewFocusHeight => PREVIEW_FOCUS_HEIGHT;

        public override IPosePreviewStand CreatePreviewStand(IWorld world)
        {
            return new PlayerPosePreviewStand(this, world);
        }

        /// <param name="startTick">Тик, с которого идёт действие.</param>
        public virtual void Write(uint tick, uint startTick, ref HumanoidPoseInput input)
        {
            StandStill(ref input);
            input.Action.IsCombatMode = true;
            input.Action.EquippedWeaponId = _weaponId;
            input.Action.Abilities = _abilities;

            int actionTick = (int)tick - (int)startTick;

            if (TryGetPhaseAt(actionTick, out PosePhaseMark phase))
                WritePhase(phase, startTick, ref input);
        }

        protected abstract void WritePhase(in PosePhaseMark phase, uint startTick, ref HumanoidPoseInput input);

        /// <summary>Действие владельца с известными границами фаз, как его отдаёт предсказание.</summary>
        protected static void WriteAction(ushort actionId, byte comboIndex, in PosePhaseMark phase, uint startTick, ref HumanoidActionInput action)
        {
            uint phaseStart = startTick + (uint)phase.StartTick;
            uint phaseEnd = startTick + (uint)phase.EndTick;
            uint instanceId = startTick;

            action.HasVisibleAction = true;
            action.VisibleAction = new VisibleCombatAction(
                actionId,
                comboIndex,
                instanceId,
                startTick,
                true,
                (byte)phase.Phase,
                phaseStart,
                phaseEnd
            );
            action.State = new CombatActionState
            {
                ActionId = actionId,
                PhaseIndex = (byte)phase.Phase,
                PhaseStartedAtTick = phaseStart,
                PhaseEndsAtTick = phaseEnd,
                ActionStartedAtTick = startTick,
                ActionInstanceId = instanceId,
                ComboIndex = comboIndex
            };
        }

        private static void StandStill(ref HumanoidPoseInput input)
        {
            input.RootPosition = float3.zero;
            input.RootRotation = Quaternion.identity;
            input.Look = float2.zero;
            input.IsGrounded = true;
            input.IsSwimming = false;
            input.StepUpDirection = float3.zero;
            input.Climb = default(ClimbState);
            input.Glide = default(GlideState);
            input.Shape = new MovementBody { Radius = SHAPE_RADIUS, Height = CharacterRigConstants.SHAPE_HEIGHT };
            input.IsStaggered = false;
            input.IsDead = false;
            input.Action = default(HumanoidActionInput);
            input.HasBowAim = false;
            input.BowAimPoint = float3.zero;
            input.BowProjectile = null;
        }
    }
}
