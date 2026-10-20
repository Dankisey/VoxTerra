using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Строит кадр позы гуманоида из входа кадра: продвигает слои, собирает позу и накладывает остальные слои.</summary>
    /// <remarks>
    /// Порядок продвижения — код: шагатель идёт раньше тела, а действие — раньше слоёв, которым нужен его вес.
    /// Порядок наложения — данные, список слоёв в настройках.
    /// </remarks>
    public sealed class HumanoidPoseDriver
    {
        private const float PROCEDURAL = BoneBlender.FULL_WEIGHT;

        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _settings;
        private readonly PoseComposer _composer = new PoseComposer();

        public HumanoidPoseDriver(IWorld world, CharacterAnimationSettings settings)
        {
            _world = world;
            _settings = settings;
        }

        public void Drive(HumanoidPose pose, in HumanoidPoseInput input)
        {
            // Сглаживание первым: стопы ставятся по разнице позиций арматуры за кадр.
            pose.SmoothRig(input);

            CreatureRigView rig = pose.Rig;
            PoseClock clock = input.Clock;
            float deltaTime = clock.DeltaTime;

            if (input.IsDead)
            {
                pose.HeadStagger.Reset();
                pose.StaggerSeat.Reset();
                pose.ClimbPose.Reset();
                pose.SwimPose.Reset();
                pose.GlidePose.Reset();
                pose.CarriedPose.Reset();
                pose.Belly.Reset();
            }

            if (pose.HitReaction.IsHitStopped(clock.Now))
                return;

            Transform rigTransform = rig.transform;

            // Масштаб корня выводится из высоты формы и обязан войти в мировые размеры.
            CharacterProportions body = CharacterProportions.Of(rig, rigTransform.lossyScale.y, _settings);
            StrikeLayer strike = pose.StrikeLayer;
            BowLayer bow = pose.BowLayer;

            bool isStaggeredAlive = input.IsStaggered && input.IsDead == false;
            strike.SampleAt(input.Action, clock.Tick, clock.Alpha, isStaggeredAlive, deltaTime, _settings.Body.StaggerPose.SitDownSeconds);
            bow.SampleAt(input, strike.HasStrike, rigTransform, _world);

            float actionWeight = input.Action.IsDodging ? PROCEDURAL : math.max(strike.Weight, bow.Weight);

            pose.StaggerSeat.Advance(input.IsStaggered, input.IsGrounded, input.IsDead, actionWeight, deltaTime, _settings.Body.StaggerPose);
            pose.ClimbPose.Advance(input.Climb, rigTransform.position, rigTransform.rotation, deltaTime, _settings.Body.ClimbPose);
            pose.SwimPose.Advance(
                input.IsSwimming,
                input.IsDead,
                actionWeight,
                rigTransform.position,
                rigTransform.rotation,
                IsHeadUnderWater(rig),
                deltaTime,
                _settings.Body.SwimPose
            );
            pose.GlidePose.Advance(input.Glide, input.IsDead, deltaTime, _settings.Body.GlidePose);
            pose.CarriedPose.Advance(input.IsHeld, input.IsThrown, input.IsDead, deltaTime, _settings.Body.CarriedPose);
            pose.RefreshWeapon(input.Action);
            pose.HandReachLayer.ReachFor(pose.FreeHand, input.FreeHandReach);

            float guardDegrees = pose.AdvanceGuardStance(pose.Equipment.GuardStanceDegreesOf(), deltaTime);
            float stanceYaw = math.radians(_settings.Pose.AimStanceDegrees) * pose.AdvanceAimStance(bow.HasBow, deltaTime) + math.radians(guardDegrees);
            Quaternion stanceRotation = rigTransform.rotation * Quaternion.Euler(0f, math.degrees(stanceYaw), 0f);

            pose.StepperLayer.Advance(input, rigTransform.position, stanceRotation, body, _world);
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation);
            float headBaseYaw = bow.HeadBaseYawOf(bodyYaw);
            pose.BodyMotionLayer.Advance(input, rigTransform, body, headBaseYaw - bodyYaw);
            strike.ChooseHand(input.Action);
            pose.OffHandLayer.ChooseHold(input.Action, deltaTime);
            bow.ChooseHands(rigTransform);
            ShowStaggerSeat(pose);
            pose.DamageLeanLayer.Advance(clock.Now);

            if (input.IsDead == false)
                pose.HeadStagger.Advance(input.IsStaggered, deltaTime, _settings.Body.HeadStagger);

            AdvanceBelly(pose, body.Scale, deltaTime);

            float headPitchOffset = strike.HasStrike ? strike.HeadPitch : bow.HeadPitch;
            PoseFrame frame = new PoseFrame(input, rig, body, stanceYaw, headPitchOffset, headBaseYaw, _world, _settings, pose.Body.DodgePoseShare);

            _composer.Compose(pose.Layers, frame, pose.FirstHand);
            bow.FitStringToHand(rig);
            pose.Equipment.RefreshGliderWing(pose.GlidePose);
        }

        /// <remarks>
        /// Оружие с ножнами убрано, пока руки на земле, и кисти пусты. Оружие без ножен остаётся в кисти — дубина
        /// тролля, — и посадка кладёт его своим направлением: иначе оно сохраняло бы угол стойки и торчало вверх.
        /// </remarks>
        private void ShowStaggerSeat(HumanoidPose pose)
        {
            bool holdsWeapon = pose.Equipment.TryGetPosedPieceOnHand(out CreatureBone holdBone, out Quaternion placement);
            PoseTrackHands hands = holdsWeapon ? PoseTrackHands.HoldingBlade(holdBone, placement) : PoseTrackHands.Empty;

            pose.StaggerSeatLayer.ShowAt(
                _settings.Body.StaggerPose.Seat,
                CharacterStaggerPoseSettings.SEAT_PHASE,
                CharacterStaggerPoseSettings.SEAT_PHASE_SHARE,
                pose.StaggerSeat.Weight,
                hands
            );
        }

        /// <remarks>Таз ещё в позе прошлого кадра: сборщик ставит его ниже, а пружине хватает и этой высоты.</remarks>
        private void AdvanceBelly(HumanoidPose pose, float scale, float deltaTime)
        {
            Transform hips = pose.Rig.BoneOf(CreatureBone.Hips);
            bool hasBelly = hips != null && pose.Rig.BoneOf(CreatureBone.Belly) != null;

            if (hasBelly)
                pose.Belly.Advance(hips.position.y, scale, deltaTime, _settings.Body.Belly);
        }

        private bool IsHeadUnderWater(CreatureRigView rig)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            return head != null && _world.GetBlock((int3)math.floor((float3)head.position)) == BlockType.Water;
        }
    }
}
