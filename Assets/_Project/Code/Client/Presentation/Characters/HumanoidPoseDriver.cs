using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Строит кадр позы гуманоида из входа кадра: продвигает слои, собирает позу и накладывает остальные слои.</summary>
    /// <remarks>
    /// Порядок продвижения — код: шагатель идёт раньше тела, а действие — раньше слоёв, которым нужен его вес.
    /// Порядок наложения — данные, список слоёв в настройках. Лазание, плавание, планер, посадка и покачивание
    /// головы ещё накладываются поверх собранного кадра в прежнем порядке.
    /// </remarks>
    public sealed class HumanoidPoseDriver
    {
        private const float PROCEDURAL = BoneBlender.FULL_WEIGHT;

        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _settings;
        private readonly HumanoidPoseComposer _composer = new HumanoidPoseComposer();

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
            HumanoidPoseClock clock = input.Clock;
            float deltaTime = clock.DeltaTime;

            if (input.IsDead)
            {
                pose.HeadStagger.Reset(rig);
                pose.StaggerPose.Reset(rig);
                pose.ClimbPose.Reset(rig);
                pose.SwimPose.Reset(rig);
                pose.GlidePose.Reset(rig);
            }

            if (pose.HitReaction.IsHitStopped(clock.Now))
                return;

            Transform rigTransform = rig.transform;

            pose.HeadStagger.RestoreHead(rig);
            pose.StaggerPose.RestorePose(rig);
            pose.ClimbPose.RestorePose(rig);
            pose.SwimPose.RestorePose(rig);
            pose.GlidePose.RestorePose(rig);

            // Масштаб корня выводится из высоты формы и обязан войти в мировые размеры.
            CharacterProportions body = CharacterProportions.Of(rig, rigTransform.lossyScale.y, _settings);
            StrikeLayer strike = pose.StrikeLayer;
            BowLayer bow = pose.BowLayer;

            strike.SampleAt(input.Action, clock.Tick, clock.Alpha);
            bow.SampleAt(input, strike.HasStrike, body, _world);

            float actionWeight = input.Action.IsDodging ? PROCEDURAL : math.max(strike.Weight, bow.Weight);

            pose.StaggerPose.Advance(input.IsStaggered, input.IsGrounded, input.IsDead, actionWeight, deltaTime, _settings.Body.StaggerPose);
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
            pose.RefreshWeapon(input.Action);

            float stanceYaw = math.radians(_settings.Pose.AimStanceDegrees) * pose.AdvanceAimStance(bow.HasBow, deltaTime);
            Quaternion stanceRotation = rigTransform.rotation * Quaternion.Euler(0f, math.degrees(stanceYaw), 0f);

            pose.StepperLayer.Advance(input, rigTransform.position, stanceRotation, body, _world);
            pose.BodyMotionLayer.Advance(input, rigTransform, body);
            strike.ChooseHand(input.Action);
            pose.OffHandLayer.ChooseHold(input.Action);
            bow.ChooseHands(rigTransform);
            pose.DamageLeanLayer.Advance(clock.Now);

            float headPitchOffset = strike.HasStrike ? strike.HeadPitch : bow.HeadPitch;
            HumanoidPoseFrame frame = new HumanoidPoseFrame(input, rig, body, stanceYaw, headPitchOffset);

            _composer.Compose(pose.Layers, frame, pose.FirstHand);
            bow.FitStringToHand(rig);

            pose.ClimbPose.Apply(rig, body, input.Shape, _settings.Body.ClimbPose, _world);
            pose.SwimPose.Apply(rig, body, _settings.Body.SwimPose);
            pose.GlidePose.Apply(rig, body, _settings.Body.GlidePose);
            pose.RefreshGliderWing();
            pose.StaggerPose.Apply(rig, body, _settings.Body.StaggerPose, _world);
            DriveStaggeredHead(pose, input.IsStaggered, input.IsDead, deltaTime);
        }

        private bool IsHeadUnderWater(CreatureRigView rig)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            return head != null && _world.GetBlock((int3)math.floor((float3)head.position)) == BlockType.Water;
        }

        private void DriveStaggeredHead(HumanoidPose pose, bool isStaggered, bool isDead, float deltaTime)
        {
            if (isDead)
            {
                pose.HeadStagger.Reset(pose.Rig);

                return;
            }

            pose.HeadStagger.Advance(isStaggered, deltaTime, _settings.Body.HeadStagger);
            pose.HeadStagger.Apply(pose.Rig);
        }
    }
}
