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
    /// <summary>Что гуманоидный моб знает о себе в кадре: всё, что его отображению даёт сеть.</summary>
    public struct MobPoseFrame
    {
        public CombatActionState Action;

        /// <summary>Серверная точка прицела: упреждение и навес уже в ней, в неё смотрят лук, корпус и стрела.</summary>
        public float3 AimPoint;

        /// <summary>Сама цель: на неё смотрит голова, иначе взгляд уходит в точку упреждения и вверх по дуге.</summary>
        public float3 LookPoint;

        public MovementBody Shape;
        public bool IsGrounded;
        public bool IsStaggered;
        public bool IsDead;
        public float3 StepUpDirection;

        /// <summary>У существа есть враг: оружие наготове.</summary>
        public bool IsAlert;
        public bool IsSwimming;
        public ClimbState Climb;
        public bool IsHeld;
        public bool IsThrown;

        /// <summary>Куда тянется свободная кисть: к телу, которое существо хватает и поднимает.</summary>
        public HandReach FreeHandReach;
    }

    /// <summary>Гуманоидный моб на общем исполнителе позы: вход кадра собирается из данных существа.</summary>
    /// <remarks>
    /// Только отображение. Стрела появляется по серверной инструкции, а не по положению тетивы. Атака с луком
    /// показывает свои фазы натяжением и выпуском, атака с другим оружием — обычными фазами удара.
    /// </remarks>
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

            // Оружие собирается сразу: иначе в кадр появления существо было бы без него. Собирается в руке, как всегда;
            // в спокойную носку его переложит первый кадр.
            _pose.RefreshWeapon(ActionInputOf(CombatActionStateMachine.Idle, _weaponId, _isBow));
        }

        public HumanoidPose Pose => _pose;

        /// <summary>Стрела лежит между кистями: оттуда видимая стрела сходится с серверной дугой.</summary>
        public Vector3 VisibleLaunchPoint
        {
            get
            {
                Transform left = _body.Rig.BoneOf(CreatureBone.LeftHand);
                Transform right = _body.Rig.BoneOf(CreatureBone.RightHand);

                return (left.position + right.position) * HALF;
            }
        }

        /// <summary>Кисть без оружия: ею существо хватает своих.</summary>
        public Transform FreeHand => _body.Rig.BoneOf(_pose.FreeHand);

        public void Drive(in MobPoseFrame frame, in PoseClock clock)
        {
            _driver.Drive(_pose, InputOf(frame, clock));
        }

        public void Destroy()
        {
            _pose.Equipment.Destroy();
        }

        /// <summary>Действие существа так, как его показывает поза.</summary>
        /// <remarks>
        /// У выстрела существа нет своих фаз лука: замах показывается натяжением, активная фаза — выпуском. Границы
        /// фаз известны из состояния, поэтому движение идёт от них, как у владельца.
        /// </remarks>
        /// <param name="isCombatMode">Оружие наготове; иначе — в спокойной носке, в своём «убранном» месте.</param>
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

        /// <summary>Снаряд, которым стреляет действие существа; без снаряда стрела выходит из груди.</summary>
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

        /// <summary>Углы взгляда от головы на цель: курс и наклон в радианах, наклон вниз положителен.</summary>
        private static float2 LookOf(float3 head, float3 lookPoint)
        {
            float3 direction = lookPoint - head;

            return new float2(BowAim.YawOf(direction), BowAim.PitchOf(direction));
        }

        /// <remarks>
        /// Без врага оружие в спокойной носке — в своём «убранном» месте, у всех гуманоидов одинаково. Атака всегда
        /// наготове: сервер начинает её и без памяти о враге у зрителя.
        /// </remarks>
        private static bool IsReady(in MobPoseFrame frame)
        {
            bool isActing = frame.Action.ActionId != (ushort)CombatActionId.None;

            return frame.IsAlert || isActing;
        }

        /// <remarks>
        /// Плывущему на стене плавание не показывается: признак плавания у моба может пережить хват за стену, а
        /// гребок и хват заняли бы одни и те же руки.
        /// </remarks>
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
