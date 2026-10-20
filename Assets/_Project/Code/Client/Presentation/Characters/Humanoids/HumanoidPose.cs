using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Состояние позы одного гуманоида между кадрами: шагатель, слои, выборка действия, оружие в руках.</summary>
    /// <remarks>Про сеть не знает: всё о симуляции приходит входом кадра, поэтому позу можно гонять без моста.</remarks>
    public sealed class HumanoidPose
    {
        private const float AIMING = 1f;
        private const float NOT_AIMING = 0f;

        private readonly CreatureRigView _rig;
        private readonly CharacterAnimationSettings _settings;
        private readonly FootPlacement _feet = new FootPlacement();
        private readonly BodyMotion _body = new BodyMotion();
        private readonly RigSmoothing _rigSmoothing = new RigSmoothing();
        private readonly CharacterHitReaction _hitReaction = new CharacterHitReaction();
        private readonly ActionPoseSampler _actions;
        private readonly List<IPoseLayer> _orderedLayers = new List<IPoseLayer>();

        private float _aimStance;
        private float _guardStanceDegrees;

        public HumanoidPose(
            CreatureRigView rig,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings,
            CombatantRenderParts renderParts = null
        )
        {
            _rig = rig;
            _settings = settings;
            _actions = new ActionPoseSampler(combatCatalog, presentationCatalog, settings);
            Equipment = new CharacterEquipment(rig, weaponAssembler, gliderAssembler, combatCatalog, presentationCatalog, settings, _actions, renderParts ?? new CombatantRenderParts());
            StepperLayer = new StepperLayer(_feet, settings);
            BodyMotionLayer = new BodyMotionLayer(this, settings);
            StrikeLayer = new StrikeLayer(this);
            OffHandLayer = new OffHandLayer(this, StrikeLayer);
            BowLayer = new BowLayer(this, settings);
            DamageLeanLayer = new DamageLeanLayer(_hitReaction);
            ClimbLayer = new OverlayPoseLayer(PoseLayerKind.Climb, ClimbPose);
            SwimLayer = new OverlayPoseLayer(PoseLayerKind.Swim, SwimPose);
            GlideLayer = new OverlayPoseLayer(PoseLayerKind.Glide, GlidePose);
            CarriedLayer = new OverlayPoseLayer(PoseLayerKind.Carried, CarriedPose);
            HandReachLayer = new HandReachLayer();
            StaggerSeatLayer = new PoseTrackLayer(PoseLayerKind.StaggerSeat, _feet);
            StaggerHeadLayer = new StaggerHeadLayer(HeadStagger);
            BellyLayer = new BellyLayer(Belly);
        }

        public CreatureRigView Rig => _rig;

        public CharacterEquipment Equipment { get; }

        public FootPlacement Feet => _feet;

        public BodyMotion Body => _body;

        public CharacterHitReaction HitReaction => _hitReaction;

        public StaggerHeadMotion HeadStagger { get; } = new StaggerHeadMotion();

        public StaggerSeatFader StaggerSeat { get; } = new StaggerSeatFader();

        public BellyMotion Belly { get; } = new BellyMotion();

        public CharacterClimbPose ClimbPose { get; } = new CharacterClimbPose();

        public CharacterSwimPose SwimPose { get; } = new CharacterSwimPose();

        public CharacterGlidePose GlidePose { get; } = new CharacterGlidePose();

        public CharacterCarriedPose CarriedPose { get; } = new CharacterCarriedPose();

        public StepperLayer StepperLayer { get; }

        public BodyMotionLayer BodyMotionLayer { get; }

        public StrikeLayer StrikeLayer { get; }

        public OffHandLayer OffHandLayer { get; }

        public BowLayer BowLayer { get; }

        public float BowPhaseElapsedTicks => _actions.BowPhaseElapsedTicks;

        public DamageLeanLayer DamageLeanLayer { get; }

        public OverlayPoseLayer ClimbLayer { get; }

        public OverlayPoseLayer SwimLayer { get; }

        public OverlayPoseLayer GlideLayer { get; }

        public OverlayPoseLayer CarriedLayer { get; }

        public HandReachLayer HandReachLayer { get; }

        public PoseTrackLayer StaggerSeatLayer { get; }

        public StaggerHeadLayer StaggerHeadLayer { get; }

        public BellyLayer BellyLayer { get; }

        /// <summary>Слои снизу вверх в порядке из настроек.</summary>
        /// <remarks>Собираются при первом обращении: вью без настроек — обычное дело тестов, которым поза не нужна.</remarks>
        public IReadOnlyList<IPoseLayer> Layers
        {
            get
            {
                if (_orderedLayers.Count == 0)
                    OrderLayers();

                return _orderedLayers;
            }
        }

        /// <summary>Кисть без оружия: ею существо хватает и держит.</summary>
        public CreatureBone FreeHand
        {
            get
            {
                bool holdsWeapon = Equipment.TryGetPosedPieceOnHand(out CreatureBone weaponHand, out Quaternion _);
                bool isFreeLeft = holdsWeapon == false || weaponHand == CreatureBone.RightHand;

                return isFreeLeft ? CreatureBone.LeftHand : CreatureBone.RightHand;
            }
        }

        /// <summary>Кисть, которую сборщик ставит первой: с неё вторая берёт хват.</summary>
        public CreatureBone FirstHand => Equipment.TryGetHeldPiece(out CreatureBone bone, out _) ? bone : CreatureBone.RightHand;

        public bool TryGetStrikeMoment(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            return _actions.TryGetStrikeMoment(action, tick, alpha, out moment, out weight);
        }

        public bool TryGetBowMoment(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            return _actions.TryGetBowMoment(action, tick, alpha, out moment, out weight);
        }

        public void SmoothRig(in HumanoidPoseInput input)
        {
            if (input.NeedsOwnSmoothing == false)
            {
                _rigSmoothing.Reset();

                return;
            }

            _rigSmoothing.Sample(input.Clock.Tick, input.RootPosition, input.RootRotation);
            _rig.transform.SetPositionAndRotation(_rigSmoothing.PositionAt(input.Clock.Alpha), _rigSmoothing.RotationAt(input.Clock.Alpha));
        }

        /// <summary>Ноль — фронтально, единица — боком.</summary>
        /// <remarks>Сглаживается по кадрам: поворот боком за один кадр читается рывком всего тела.</remarks>
        public float AdvanceAimStance(bool isAiming, float deltaTime)
        {
            float target = isAiming ? AIMING : NOT_AIMING;
            _aimStance = FootStepper.SmoothedScalar(_aimStance, target, deltaTime, _settings.Pose.AimStanceTimeConstant);

            return _aimStance;
        }

        /// <summary>Поворот тела к оружию в стойке, градусы; сглажен тем же сроком, что разворот к прицелу.</summary>
        public float AdvanceGuardStance(float targetDegrees, float deltaTime)
        {
            _guardStanceDegrees = FootStepper.SmoothedScalar(_guardStanceDegrees, targetDegrees, deltaTime, _settings.Pose.AimStanceTimeConstant);

            return _guardStanceDegrees;
        }

        public void RefreshWeapon(in HumanoidActionInput action)
        {
            bool isArmed = action.IsCombatMode
                && StaggerSeat.IsSupportingGround == false
                && ClimbPose.IsHoldingWall == false
                && SwimPose.IsStroking == false
                && GlidePose.IsHoldingBar == false
                && CarriedPose.IsFlailing == false;

            Equipment.RefreshWeapon(action, isArmed);
        }
        /// <remarks>Битый список в настройках — ошибка контента: поза строится по умолчанию, а не пропадает.</remarks>
        private void OrderLayers()
        {
            PoseLayerKind[] order = _settings.LayerOrder;

            if (CharacterAnimationSettings.IsCompleteLayerOrder(order) == false)
            {
                Debug.LogError($"{nameof(CharacterAnimationSettings)}: порядок слоёв позы должен перечислять каждый слой ровно один раз; взят порядок по умолчанию");
                order = CharacterAnimationSettings.DefaultLayerOrder();
            }

            foreach (PoseLayerKind kind in order)
                _orderedLayers.Add(LayerOf(kind));
        }

        private IPoseLayer LayerOf(PoseLayerKind kind)
        {
            return kind switch
            {
                PoseLayerKind.Stepper => StepperLayer,

                PoseLayerKind.BodyMotion => BodyMotionLayer,

                PoseLayerKind.Strike => StrikeLayer,

                PoseLayerKind.OffHand => OffHandLayer,

                PoseLayerKind.Bow => BowLayer,

                PoseLayerKind.DamageLean => DamageLeanLayer,

                PoseLayerKind.Climb => ClimbLayer,

                PoseLayerKind.Swim => SwimLayer,

                PoseLayerKind.Glide => GlideLayer,

                PoseLayerKind.Carried => CarriedLayer,

                PoseLayerKind.HandReach => HandReachLayer,

                PoseLayerKind.StaggerSeat => StaggerSeatLayer,

                PoseLayerKind.StaggerHead => StaggerHeadLayer,

                PoseLayerKind.Belly => BellyLayer,

                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "слой без объекта")
            };
        }

    }
}
