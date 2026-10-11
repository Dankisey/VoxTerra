using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Строит кадр позы гуманоида из входа кадра: слои, стопы, корпус, действие, голова — в одном порядке.</summary>
    /// <remarks>
    /// Оси берутся у объекта арматуры, а не у корня: сглаживание двигает их отдельно, и от корня стопы
    /// отставали бы от видимого тела.
    /// </remarks>
    public sealed class HumanoidPoseDriver
    {
        private const float PROCEDURAL = BoneBlender.FULL_WEIGHT;
        private const float NO_PITCH = 0f;
        private const float NO_WEIGHT = 0f;

        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _settings;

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
            ActionPoses poses = SampleActionPoses(pose, input, body);
            float actionWeight = input.Action.IsDodging ? PROCEDURAL : math.max(poses.StrikeWeight, poses.BowWeight);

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

            float stanceYaw = math.radians(_settings.Pose.AimStanceDegrees) * pose.AdvanceAimStance(poses.HasBow, deltaTime);
            Quaternion stanceRotation = rigTransform.rotation * Quaternion.Euler(0f, math.degrees(stanceYaw), 0f);

            PlaceFeetOnSupport(pose, input, rigTransform.position, stanceRotation, body);

            DriveBody(pose, input, rigTransform, body, poses.HeadPitch, stanceYaw);

            // Удар и лук пишут позвоночник абсолютно: без возврата основы спад веса смешивал финальную позу с ней же,
            // и спина оставалась скрученной.
            rig.RestoreTorso(BoneBlender.FULL_WEIGHT);

            PlaceActionPose(pose, input.Action, rigTransform, poses, stanceYaw);
            PlaceFeet(pose, input.Action, rigTransform, body, poses);
            ApplyDamageReaction(pose, rig, clock.Now);
            pose.ClimbPose.Apply(rig, body, input.Shape, _settings.Body.ClimbPose, _world);
            pose.SwimPose.Apply(rig, body, _settings.Body.SwimPose);
            pose.GlidePose.Apply(rig, body, _settings.Body.GlidePose);
            pose.RefreshGliderWing();
            pose.StaggerPose.Apply(rig, body, _settings.Body.StaggerPose, _world);
            DriveStaggeredHead(pose, input.IsStaggered, input.IsDead, deltaTime);
        }

        private void PlaceFeetOnSupport(HumanoidPose pose, in HumanoidPoseInput input, float3 root, quaternion rotation, in CharacterProportions body)
        {
            float deltaTime = input.Clock.DeltaTime;

            if (input.IsSteppingUp)
            {
                pose.Feet.UpdateSteppingUp(root, rotation, body, input.StepUpDirection, deltaTime, _world, _settings);

                return;
            }

            pose.Feet.Update(root, rotation, body, input.IsGrounded, deltaTime, _world, _settings);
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

        /// <remarks>Удар и натяжение исключают друг друга: обе позы сразу — кисти в двух местах.</remarks>
        private ActionPoses SampleActionPoses(HumanoidPose pose, in HumanoidPoseInput input, in CharacterProportions body)
        {
            HumanoidPoseClock clock = input.Clock;
            ActionPoses poses = new ActionPoses();
            poses.HasStrike = pose.TryGetStrikeSample(input.Action, clock.Tick, clock.Alpha, out poses.Strike, out poses.StrikeWeight);

            if (poses.HasStrike == false && pose.TryGetBowSample(input.Action, clock.Tick, clock.Alpha, out poses.Bow, out poses.BowWeight))
            {
                float pitch = pose.AdvanceBowPitch(_world, input);
                poses.HasBow = true;
                poses.Bow = BowMotion.WithAimPitch(poses.Bow, pitch, body.Scale);
            }
            else
            {
                pose.StopBowPitch();
            }

            return poses;
        }

        /// <remarks>
        /// Таз — до всего: он корень цепочки, и считается от покоя, иначе присед копился. Кисти — точками
        /// мира, локтя нет. Голова — последней: таз перезаписал бы её поворот.
        /// </remarks>
        private void DriveBody(
            HumanoidPose pose,
            in HumanoidPoseInput input,
            Transform rigTransform,
            in CharacterProportions body,
            float headPitchOffset,
            float stanceYaw
        )
        {
            CreatureRigView rig = pose.Rig;
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation);

            pose.Body.Update(
                rigTransform.position,
                rigTransform.rotation,
                input.Look,
                input.Action.IsCombatMode,
                pose.Feet.BodyVelocity,
                pose.Feet.GaitPhase,
                input.IsAirborne,
                body,
                input.Clock.DeltaTime,
                _settings,
                input.Action.IsDodging,
                input.Action.DodgeYaw
            );

            PlaceHips(rig, rigTransform, pose.Body, bodyYaw + stanceYaw);
            PlaceHands(pose, rigTransform, bodyYaw);

            float headYaw = bodyYaw + pose.Body.HeadYaw;
            float headPitch = pose.Body.HeadPitch + headPitchOffset;
            TurnHead(rig, headYaw, headPitch);
        }

        /// <remarks>
        /// Кисть с оружием — в точку стойки оружия: процедурная стойка про оружие не знает и парковала бы её
        /// сбоку. Ставится всегда, даже в ударе: поза удара ляжет поверх с весом и уйдёт отсюда плавно.
        /// </remarks>
        private static void PlaceHands(HumanoidPose pose, Transform rigTransform, float bodyYaw)
        {
            CreatureRigView rig = pose.Rig;
            float3 leftHand = pose.Body.LeftHand;
            float3 rightHand = pose.Body.RightHand;

            if (pose.TryGetGuard(out Vector3 guardLocal, out CreatureBone holdingBone))
            {
                float3 guard = rigTransform.TransformPoint(guardLocal);

                if (holdingBone == CreatureBone.LeftHand)
                    leftHand = guard;
                else
                    rightHand = guard;
            }

            BoneBlender.PlaceTowards(rig, CreatureBone.LeftHand, leftHand, bodyYaw, NO_PITCH, PROCEDURAL);
            BoneBlender.PlaceTowards(rig, CreatureBone.RightHand, rightHand, bodyYaw, NO_PITCH, PROCEDURAL);
        }

        private static void PlaceActionPose(
            HumanoidPose pose,
            in HumanoidActionInput action,
            Transform rigTransform,
            in ActionPoses poses,
            float stanceYaw
        )
        {
            CreatureBone posedHand = CreatureBone.RightHand;

            if (poses.HasStrike)
                posedHand = ActionPosePlacer.PlaceStrike(pose, action, rigTransform, poses.Strike, poses.StrikeWeight);

            // Пока поза ведёт вторую кисть, она главнее хвата и ножен: иначе жест двумя руками — с одной рукой у бедра.
            bool drivesOffHand = poses.HasStrike && poses.Strike.UsesOffHand;

            if (drivesOffHand)
                ActionPosePlacer.PlaceOffHand(pose, rigTransform, poses.Strike, poses.StrikeWeight, posedHand);
            else
                ActionPosePlacer.PlaceOffHandOnGrip(pose, action);

            // Лук — последним: он ведёт обе кисти, и хват второй руки ему не нужен.
            if (poses.HasBow)
                ActionPosePlacer.PlaceBow(pose, rigTransform, poses.Bow, poses.BowWeight, stanceYaw);
            else
                pose.ResetBowPose();
        }

        /// <remarks>Курс стопы — от шагателя, а не от корпуса: опорная стопа держит курс, с которым встала, иначе выглядит приклеенной.</remarks>
        private void PlaceFeet(
            HumanoidPose pose,
            in HumanoidActionInput action,
            Transform rigTransform,
            in CharacterProportions body,
            in ActionPoses poses
        )
        {
            FootPlacement feet = pose.Feet;
            float dodgeShare = pose.Body.DodgePoseShare;
            float dodgeTrail = _settings.Pose.DodgeFootTrail * body.Scale;
            float3 leftFoot = DodgePose.TrailingFoot(feet.LeftFoot, action.DodgeYaw, dodgeShare, dodgeTrail);
            float3 rightFoot = DodgePose.TrailingFoot(feet.RightFoot, action.DodgeYaw, dodgeShare, dodgeTrail);
            float leftPitch = feet.LeftPitch;
            float rightPitch = feet.RightPitch;

            if (poses.HasStrike)
            {
                DriveFootByPose(
                    pose,
                    rigTransform,
                    body,
                    poses.Strike,
                    poses.StrikeWeight,
                    ref leftFoot,
                    ref rightFoot,
                    ref leftPitch,
                    ref rightPitch
                );
            }

            BoneBlender.PlaceTowards(pose.Rig, CreatureBone.LeftFoot, leftFoot, feet.LeftYaw, leftPitch, PROCEDURAL);
            BoneBlender.PlaceTowards(pose.Rig, CreatureBone.RightFoot, rightFoot, feet.RightYaw, rightPitch, PROCEDURAL);
        }

        /// <remarks>
        /// Вторая стопа держит вес и остаётся у шагателя. Вместе с точкой приходит наклон стопы: без него пинок
        /// бьёт подъёмом, как по мячу.
        /// </remarks>
        private static void DriveFootByPose(
            HumanoidPose pose,
            Transform rigTransform,
            in CharacterProportions body,
            in StrikeSample strike,
            float weight,
            ref float3 leftFoot,
            ref float3 rightFoot,
            ref float leftPitch,
            ref float rightPitch
        )
        {
            if (strike.FootSide == StrikeFootSide.None)
                return;

            // Только длиной ноги: «стопа ниже таза» — правило ходьбы, а колено выше таза в пинке — нормальная фаза.
            float3 driven = FootStepper.WithinJointReach(
                rigTransform.TransformPoint((Vector3)strike.Foot),
                pose.Feet.Hip,
                body.LegReach
            );
            float drivenPitch = math.radians(strike.FootPitchDegrees);

            if (strike.FootSide == StrikeFootSide.Left)
            {
                leftFoot = math.lerp(leftFoot, driven, weight);
                leftPitch = math.lerp(leftPitch, drivenPitch, weight);

                return;
            }

            rightFoot = math.lerp(rightFoot, driven, weight);
            rightPitch = math.lerp(rightPitch, drivenPitch, weight);
        }

        private static void ApplyDamageReaction(HumanoidPose pose, CreatureRigView rig, float now)
        {
            if (pose.HitReaction.TryGetLean(now, out Vector3 direction, out float leanDegrees) == false)
                return;

            Vector3 axis = Vector3.Cross(Vector3.up, direction);

            if (axis.sqrMagnitude <= Mathf.Epsilon)
                axis = Vector3.right;

            Quaternion spineKick = Quaternion.AngleAxis(leanDegrees * ActionPosePlacer.SPINE_SHARE, axis.normalized);
            Quaternion chestKick = Quaternion.AngleAxis(leanDegrees * ActionPosePlacer.CHEST_SHARE, axis.normalized);
            Transform spine = rig.BoneOf(CreatureBone.Spine);
            Transform chest = rig.BoneOf(CreatureBone.Chest);

            if (spine != null)
                spine.rotation = spineKick * spine.rotation;

            if (chest != null)
                chest.rotation = chestKick * chest.rotation;
        }

        /// <remarks>
        /// Только поворот: положение головы решает цепочка от таза. Порядок как у камеры — курс, потом наклон,
        /// иначе голова уходит набок, стоит посмотреть вверх и повернуться.
        /// </remarks>
        private static void TurnHead(CreatureRigView rig, float yaw, float pitch)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            if (head == null)
                return;

            quaternion orientation = math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch));
            Quaternion target = math.mul(orientation, rig.RestRotationOf(CreatureBone.Head));

            BoneBlender.TurnTowards(head, target, PROCEDURAL);
        }

        private static void PlaceHips(CreatureRigView rig, Transform rigTransform, BodyMotion body, float bodyYaw)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hips == null)
                return;

            Vector3 restPosition = rigTransform.TransformPoint(rig.RestPositionOf(CreatureBone.Hips));
            quaternion orientation = math.mul(
                quaternion.RotateY(bodyYaw),
                math.mul(quaternion.RotateX(body.Lean), quaternion.RotateZ(body.Roll))
            );
            Vector3 targetPosition = restPosition - new Vector3(0f, body.HipDrop, 0f);
            Quaternion targetRotation = math.mul(orientation, rig.RestRotationOf(CreatureBone.Hips));

            BoneBlender.MoveTowards(hips, targetPosition, targetRotation, PROCEDURAL);
        }

        private struct ActionPoses
        {
            public bool HasStrike;
            public StrikeSample Strike;
            public float StrikeWeight;
            public bool HasBow;
            public BowSample Bow;
            public float BowWeight;

            /// <summary>Встречный наклон головы из позы: он держит её горизонтально, когда корпус складывается.</summary>
            public float HeadPitch
            {
                get
                {
                    if (HasStrike)
                        return math.radians(Strike.HeadPitch) * StrikeWeight;

                    return HasBow ? math.radians(Bow.HeadPitch) * BowWeight : NO_WEIGHT;
                }
            }
        }
    }
}
