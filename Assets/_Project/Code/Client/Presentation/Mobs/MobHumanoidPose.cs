using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    public struct MobPoseFrame
    {
        public CombatActionState Action;

        public float3 AimPoint;

        public float3 LookPoint;

        public MovementBody Shape;
        public bool IsGrounded;
        public bool IsStaggered;
        public bool IsDead;
        public float3 StepUpDirection;

        public bool IsAlert;
        public bool IsSwimming;
        public ClimbState Climb;
        public bool IsHeld;
        public bool IsThrown;

        public HandReach FreeHandReach;
    }

    public sealed class MobHumanoidPose
    {
        private const float HALF = 0.5f;

        private readonly CreatureBody _body;
        private readonly CombatCatalog _combat;
        private readonly HumanoidPose _pose;
        private readonly HumanoidPoseDriver _driver;
        private readonly ushort _weaponId;
        private readonly bool _isBow;

        public MobHumanoidPose(CreatureBody body, MobWeaponVisual visual, CombatCatalog combat, ActionPresentationCatalog presentation, IWorld world)
        {
            _body = body ?? throw new ArgumentNullException(nameof(body));
            _combat = combat;

            if (visual == null || visual.IsValid == false || body.Renderers.Count == 0)
                throw new ArgumentException("The humanoid weapon visual needs a weapon model and a body material.", nameof(visual));

            CharacterAnimationSettings animation = body.Species.Animation;
            WeaponAssembler weapons = new WeaponAssembler(visual.Weapons, body.Renderers[0].sharedMaterial);
            _pose = new HumanoidPose(body.Rig, weapons, null, combat, presentation, animation, body.RenderParts);
            _driver = new HumanoidPoseDriver(world, animation);
            _weaponId = visual.Weapon.Id;
            _isBow = visual.IsBow;

            _pose.RefreshWeapon(ActionInputOf(CombatActionStateMachine.Idle, _weaponId, _isBow));
        }

        public HumanoidPose Pose => _pose;

        public Vector3 VisibleLaunchPoint
        {
            get
            {
                Transform left = _body.Rig.BoneOf(CreatureBone.LeftHand);
                Transform right = _body.Rig.BoneOf(CreatureBone.RightHand);

                return (left.position + right.position) * HALF;
            }
        }

        public Transform FreeHand => _body.Rig.BoneOf(_pose.FreeHand);

        public void Drive(in MobPoseFrame frame, in PoseClock clock)
        {
            _driver.Drive(_pose, InputOf(frame, clock));
        }

        public void Destroy()
        {
            _pose.Equipment.Destroy();
        }

        public static HumanoidActionInput ActionInputOf(in CombatActionState state, ushort weaponId, bool isBow, bool isCombatMode = true)
        {
            CombatActionPhase phase = (CombatActionPhase)state.PhaseIndex;
            CombatActionPhase shownPhase = isBow ? BowPhaseOf(phase) : phase;
            CombatActionState shown = state;
            shown.PhaseIndex = (byte)shownPhase;

            return new HumanoidActionInput
            {
                HasVisibleAction = state.ActionId != (ushort)CombatActionId.None,
                VisibleAction = new VisibleCombatAction(
                    state.ActionId,
                    state.ComboIndex,
                    state.ActionInstanceId,
                    state.ActionStartedAtTick,
                    true,
                    (byte)shownPhase,
                    state.PhaseStartedAtTick,
                    state.PhaseEndsAtTick
                ),
                State = shown,
                IsCombatMode = isCombatMode,
                DodgeYaw = state.LockedYaw,
                EquippedWeaponId = weaponId
            };
        }

        public static ProjectileDefinition ProjectileOf(CombatActionDefinition action)
        {
            if (action == null)
                return null;

            foreach (ActionInstructionData instruction in action.Instructions)
            {
                if (instruction == null)
                    continue;

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is SpawnProjectileCombatEffectData spawn)
                        return spawn.Projectile;
                }
            }

            return null;
        }

        private static CombatActionPhase BowPhaseOf(CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return CombatActionPhase.Draw;

                case CombatActionPhase.Active:
                    return CombatActionPhase.Release;

                default:
                    return phase;
            }
        }

        private static float2 LookOf(float3 head, float3 lookPoint)
        {
            float3 direction = lookPoint - head;

            return new float2(BowAim.YawOf(direction), BowAim.PitchOf(direction));
        }

        private static bool IsReady(in MobPoseFrame frame)
        {
            bool isActing = frame.Action.ActionId != (ushort)CombatActionId.None;

            return frame.IsAlert || isActing;
        }

        // Swimming can outlive the wall grab; both poses would compete for the hands.
        private HumanoidPoseInput InputOf(in MobPoseFrame frame, in PoseClock clock)
        {
            Transform rig = _body.Rig.transform;
            Transform head = _body.Rig.BoneOf(CreatureBone.Head);
            float3 headPosition = head != null ? (float3)head.position : (float3)rig.position;
            bool isClimbing = frame.Climb.Mode != ClimbMode.None;
            CombatActionDefinition action = _combat != null ? _combat.Definitions.ActionById(frame.Action.DefinitionId) : null;

            return new HumanoidPoseInput
            {
                Clock = clock,
                Action = ActionInputOf(frame.Action, _weaponId, _isBow, IsReady(frame)),
                RootPosition = rig.position,
                RootRotation = rig.rotation,
                NeedsOwnSmoothing = false,
                Look = LookOf(headPosition, frame.LookPoint),
                IsGrounded = frame.IsGrounded,
                IsSwimming = frame.IsSwimming && isClimbing == false,
                StepUpDirection = frame.StepUpDirection,
                Climb = frame.Climb,
                IsHeld = frame.IsHeld,
                IsThrown = frame.IsThrown,
                FreeHandReach = frame.FreeHandReach,
                Shape = frame.Shape,
                IsStaggered = frame.IsStaggered,
                IsDead = frame.IsDead,
                HasBowAim = _isBow,
                BowAimPoint = frame.AimPoint,
                BowProjectile = ProjectileOf(action)
            };
        }
    }
}
