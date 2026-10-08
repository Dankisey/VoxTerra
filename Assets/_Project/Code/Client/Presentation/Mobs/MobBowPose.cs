using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Гуманоид с луком: общий шагатель, движение тела и кистей, натяжение и посадка при прерывании.</summary>
    /// <remarks>Только отображение. Стрела появляется по серверной инструкции, а не по положению тетивы.</remarks>
    public sealed class MobBowPose
    {
        private const float FULL_WEIGHT = 1f;
        private const float HALF = 0.5f;
        private const float MIN_DIRECTION_SQUARED = 0.000001f;
        private const float MIN_HORIZONTAL_SPEED = 0.0001f;
        private const int LEFT_FOOT = 0;
        private const int RIGHT_FOOT = 1;

        private readonly CreatureBody _body;
        private readonly MobBowVisual _visual;
        private readonly MobAttackPoser _attacks;
        private readonly WeaponAssembly _weapon;
        private readonly BodyMotion _motion = new BodyMotion();
        private readonly CharacterStaggerPose _stagger = new CharacterStaggerPose();
        private readonly CharacterClimbPose _climb = new CharacterClimbPose();
        private readonly CharacterSwimPose _swim = new CharacterSwimPose();
        private readonly CharacterProportions _sizes;

        private BowSample _lastBow;
        private float _bowWeight;
        private float _bowPitch;
        private float _bowYaw;
        private float _stanceWeight;
        private bool _hasPitch;

        public MobBowPose(CreatureBody body, MobBowVisual visual, MobAttackPoser attacks)
        {
            _body = body ?? throw new ArgumentNullException(nameof(body));
            _visual = visual ?? throw new ArgumentNullException(nameof(visual));
            _attacks = attacks ?? throw new ArgumentNullException(nameof(attacks));

            if (visual.IsValid == false || body.Renderers.Count == 0)
                throw new ArgumentException("The humanoid bow visual needs a weapon model and a body material.", nameof(visual));

            WeaponAssembler assembler = new WeaponAssembler(visual.Weapons, body.Renderers[0].sharedMaterial);
            _weapon = assembler.Assemble(body.Rig, visual.Bow.Id);
            HumanRestSizes rest = HumanRestSizes.Of(body.Rig);

            // Масштаб уже включён в координаты покоя вложенной арматуры; повторно масштабировать их нельзя.
            _sizes = CharacterProportions.From(
                visual.Scale,
                rest.AnkleHeight,
                rest.HipsPosition.y,
                rest.ShoulderPosition.y,
                math.abs(rest.ShoulderPosition.x),
                rest.ArmLength,
                body.Species.Animation
            );
            _weapon.SetState(true, false, CombatActionPhase.Neutral);
        }

        public Vector3 VisibleLaunchPoint
        {
            get
            {
                Transform left = _body.Rig.BoneOf(CreatureBone.LeftHand);
                Transform right = _body.Rig.BoneOf(CreatureBone.RightHand);

                return (left.position + right.position) * HALF;
            }
        }

        /// <param name="aimPoint">Серверная точка прицела: упреждение и навес уже в ней, в неё смотрят лук, корпус и стрела.</param>
        /// <param name="lookPoint">Сама цель: на неё смотрит голова, иначе взгляд уходит в точку упреждения и вверх по дуге.</param>
        public void Advance(
            in CombatActionState action,
            float3 aimPoint,
            float3 lookPoint,
            MovementBody shape,
            bool isGrounded,
            bool isStaggered,
            float3 stepDirection,
            bool isSwimming,
            in ClimbState climb,
            uint tick,
            float alpha,
            float deltaTime,
            IWorld world
        )
        {
            CreatureRigView rig = _body.Rig;
            Transform root = rig.transform;
            CharacterAnimationSettings settings = _body.Species.Animation;
            _body.HeadStagger.RestoreHead(rig);
            _stagger.RestorePose(rig);
            _swim.RestorePose(rig);
            _climb.RestorePose(rig);

            bool hasBow = _attacks.TrySampleBow(action, tick, alpha, out BowSample bow, out CombatActionPhase phase, out ProjectileDefinition projectile);
            bool isClimbing = climb.Mode != ClimbMode.None;
            hasBow = hasBow && isStaggered == false && isClimbing == false;
            UpdateBow(bow, hasBow, phase == CombatActionPhase.Release, projectile, aimPoint, shape.Height, deltaTime, settings, world);
            _climb.Advance(climb, root.position, root.rotation, deltaTime, settings.Body.ClimbPose);
            float actionWeight = isStaggered ? FULL_WEIGHT : _bowWeight;
            _swim.Advance(isSwimming && isClimbing == false, false, actionWeight, root.position, root.rotation,
                IsHeadUnderWater(rig, world), deltaTime, settings.Body.SwimPose);

            _stanceWeight = FootStepper.SmoothedScalar(
                _stanceWeight,
                hasBow ? FULL_WEIGHT : 0f,
                deltaTime,
                settings.Pose.AimStanceTimeConstant
            );
            float stanceYaw = math.radians(settings.Pose.AimStanceDegrees) * _stanceWeight;
            quaternion stanceRotation = math.mul((quaternion)root.rotation, quaternion.RotateY(stanceYaw));

            if (math.lengthsq(stepDirection) > MIN_DIRECTION_SQUARED)
                _body.Feet.UpdateSteppingUp(root.position, stanceRotation, _sizes, stepDirection, deltaTime, world, settings);
            else
                _body.Feet.Update(root.position, stanceRotation, _sizes, isGrounded, deltaTime, world, settings);

            float bodyYaw = MovementStep.YawOf(root.rotation);
            float headBaseYaw = HeadBaseYaw(bodyYaw);
            float2 look = hasBow ? LookRelativeTo(headBaseYaw, bodyYaw, lookPoint) : new float2(bodyYaw, _bowPitch);
            _motion.Update(
                root.position,
                root.rotation,
                look,
                hasBow,
                _body.Feet.BodyVelocity,
                _body.Feet.GaitPhase,
                isGrounded == false,
                _sizes,
                deltaTime,
                settings
            );
            _stagger.Advance(isStaggered, isGrounded, false, _bowWeight, deltaTime, settings.Body.StaggerPose);
            bool isPutAway = isStaggered || _stagger.IsSupportingGround || _climb.IsHoldingWall || _swim.IsStroking;
            _weapon.SetState(isPutAway == false, false, hasBow ? phase : CombatActionPhase.Neutral);

            PlaceBody(bodyYaw, stanceYaw);
            PlaceHands(bodyYaw);

            if (_bowWeight > 0f && isPutAway == false)
                PlaceBow(stanceYaw);

            // Голова — дочерняя кость груди: ставится после доворота корпуса к точке упреждения, иначе он уносит взгляд.
            PlaceHead(headBaseYaw);

            // Остаточный вес плавно возвращает кисти, но свободная кисть уже не тянет тетиву.
            if (hasBow == false || isPutAway)
                _weapon.ResetBowPose();

            PlaceFeet();
            _climb.Apply(rig, _sizes, shape, settings.Body.ClimbPose, world);
            _swim.Apply(rig, _sizes, settings.Body.SwimPose);
            _stagger.Apply(rig, _sizes, settings.Body.StaggerPose, world);
            _body.HeadStagger.Advance(isStaggered, deltaTime, settings.Body.HeadStagger);
            _body.HeadStagger.Apply(rig);
        }

        public void Reset()
        {
            _stagger.Reset(_body.Rig);
            _swim.Reset(_body.Rig);
            _climb.Reset(_body.Rig);
            _body.HeadStagger.Reset(_body.Rig);
            _weapon.ResetBowPose();
            _bowWeight = 0f;
            _stanceWeight = 0f;
            _hasPitch = false;
        }

        public void Destroy()
        {
            _weapon.Destroy();
        }

        private static bool IsHeadUnderWater(CreatureRigView rig, IWorld world)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            return head != null && world.GetBlock((int3)math.floor((float3)head.position)) == BlockType.Water;
        }

        /// <summary>Наклон того же вылета, которым сервер выпускает снаряд: со стороны лука прямо в точку прицела.</summary>
        /// <remarks>Навес уже заложен в саму точку прицелом существа (<c>ProjectileArcAim</c>), поза его не добавляет.</remarks>
        public static float LaunchPitch(IWorld world, float3 feet, float height, float3 aimPoint, float3 forward, ProjectileDefinition projectile)
        {
            float3 direction = LaunchDirection(world, feet, height, aimPoint, forward, projectile);

            return -math.atan2(direction.y, math.max(math.length(direction.xz), MIN_HORIZONTAL_SPEED));
        }

        private static float3 LaunchDirection(IWorld world, float3 feet, float height, float3 aimPoint, float3 forward, ProjectileDefinition projectile)
        {
            float3 chest = ProjectileLaunchPoint.AtChestOf(feet, height);
            float3 direction = aimPoint - chest;

            if (math.lengthsq(direction) < MIN_DIRECTION_SQUARED)
                direction = forward;

            if (projectile == null)
                return direction;

            ProjectileLaunch launch = ProjectileLaunch.FromBody(world, projectile, feet, height, aimPoint, direction, projectile.Speed);

            return launch.Velocity;
        }

        private void UpdateBow(
            in BowSample sample,
            bool hasBow,
            bool isReleased,
            ProjectileDefinition projectile,
            float3 aimPoint,
            float bodyHeight,
            float deltaTime,
            CharacterAnimationSettings settings,
            IWorld world
        )
        {
            _bowWeight = FootStepper.SmoothedScalar(
                _bowWeight,
                hasBow ? FULL_WEIGHT : 0f,
                deltaTime,
                settings.Pose.AimStanceTimeConstant
            );

            if (hasBow == false)
            {
                _hasPitch = false;

                return;
            }

            Transform root = _body.Rig.transform;
            float3 direction = LaunchDirection(world, root.position, bodyHeight, aimPoint, root.forward, projectile);
            float pitch = -math.atan2(direction.y, math.max(math.length(direction.xz), MIN_HORIZONTAL_SPEED));
            float yaw = math.atan2(direction.x, direction.z);
            _bowPitch = _hasPitch && isReleased == false
                ? FootStepper.SmoothedScalar(_bowPitch, pitch, deltaTime, settings.Pose.BowPitchTimeConstant)
                : pitch;
            _bowYaw = _hasPitch && isReleased == false
                ? FootStepper.SmoothedAngleTowards(_bowYaw, yaw, deltaTime, settings.Pose.BowPitchTimeConstant)
                : yaw;
            _hasPitch = true;
            BowSample scaled = new BowSample(
                sample.BowHand * _visual.Scale,
                sample.StringHand * _visual.Scale,
                sample.BowUp,
                sample.BowRoll,
                sample.Lean,
                sample.Twist,
                sample.HeadPitch
            );
            _lastBow = scaled;
        }

        /// <remarks>
        /// С луком грудь смотрит в точку выстрела, а корень тела — куда тело идёт: при отходе это прочь от цели.
        /// Поворот головы отсчитывается от груди, иначе анатомический предел держал бы её у корня, затылком к цели.
        /// </remarks>
        private float HeadBaseYaw(float bodyYaw)
        {
            if (_hasPitch == false)
                return bodyYaw;

            return bodyYaw + FootStepper.WrappedAngle(_bowYaw - bodyYaw) * _bowWeight;
        }

        /// <summary>Углы взгляда для BodyMotion: курс задан так, чтобы поворот головы вышел относительно груди.</summary>
        private float2 LookRelativeTo(float headBaseYaw, float bodyYaw, float3 lookPoint)
        {
            float3 head = _body.Rig.BoneOf(CreatureBone.Head).position;
            float3 direction = lookPoint - head;
            float yaw = math.atan2(direction.x, direction.z);
            float pitch = -math.atan2(direction.y, math.max(math.length(direction.xz), MIN_HORIZONTAL_SPEED));
            float yawFromChest = FootStepper.WrappedAngle(yaw - headBaseYaw);

            return new float2(bodyYaw + yawFromChest, pitch);
        }

        private void PlaceBody(float bodyYaw, float stanceYaw)
        {
            CreatureRigView rig = _body.Rig;
            Transform root = rig.transform;
            Transform hips = rig.BoneOf(CreatureBone.Hips);
            quaternion rotation = math.mul(
                quaternion.RotateY(bodyYaw + stanceYaw),
                math.mul(quaternion.RotateX(_motion.Lean), quaternion.RotateZ(_motion.Roll))
            );
            Vector3 position = root.TransformPoint(rig.RestPositionOf(CreatureBone.Hips)) - Vector3.up * _motion.HipDrop;
            hips.SetPositionAndRotation(position, math.mul(rotation, rig.RestRotationOf(CreatureBone.Hips)));
            rig.RestoreTorso(FULL_WEIGHT);
        }

        private void PlaceHead(float headBaseYaw)
        {
            CreatureRigView rig = _body.Rig;
            quaternion headRotation = math.mul(quaternion.RotateY(headBaseYaw + _motion.HeadYaw), quaternion.RotateX(_motion.HeadPitch));
            rig.BoneOf(CreatureBone.Head).rotation = math.mul(headRotation, rig.RestRotationOf(CreatureBone.Head));
        }

        private void PlaceHands(float bodyYaw)
        {
            CreatureRigView rig = _body.Rig;
            float3 left = _motion.LeftHand;
            float3 right = _motion.RightHand;

            if (_weapon.TryGetGuard(false, out Vector3 guard, out CreatureBone hand))
            {
                float3 position = rig.transform.TransformPoint(guard * _visual.Scale);

                if (hand == CreatureBone.LeftHand)
                    left = position;
                else
                    right = position;
            }

            BonePlacement.PlaceInWorld(rig, CreatureBone.LeftHand, left, bodyYaw, 0f);
            BonePlacement.PlaceInWorld(rig, CreatureBone.RightHand, right, bodyYaw, 0f);
        }

        private void PlaceBow(float stanceYaw)
        {
            CreatureRigView rig = _body.Rig;
            Transform root = rig.transform;
            TurnTorso(CreatureBone.Spine, _bowYaw + stanceYaw, ActionPosePlacer.SPINE_SHARE);
            TurnTorso(CreatureBone.Chest, _bowYaw + stanceYaw, ActionPosePlacer.CHEST_SHARE);

            if (_weapon.TryGetHeldPiece(out CreatureBone handBone, out Quaternion placement) == false)
                return;

            Transform hand = rig.BoneOf(handBone);
            Quaternion aimRotation = AimRotationOf(_lastBow, _bowYaw, _bowPitch);
            Quaternion aimTurn = aimRotation * Quaternion.Inverse(root.rotation);
            Vector3 shoulder = root.TransformPoint(new Vector3(0f, _sizes.ShoulderHeight, 0f));
            Vector3 bowHand = shoulder + aimTurn * (root.TransformPoint((Vector3)_lastBow.BowHand) - shoulder);
            Quaternion bowRotation = aimRotation * (Quaternion)BowMotion.WeaponRotation(_lastBow);
            Quaternion handRotation = bowRotation * Quaternion.Inverse(placement) * rig.RestRotationOf(handBone);
            BoneBlender.MoveTowards(hand, bowHand, handRotation, _bowWeight);
            CreatureBone stringBone = handBone == CreatureBone.LeftHand ? CreatureBone.RightHand : CreatureBone.LeftHand;
            Transform stringHand = rig.BoneOf(stringBone);
            Vector3 aim = aimRotation * (Vector3)BowMotion.AimDirection(_lastBow);
            Vector3 up = aimRotation * (Vector3)_lastBow.BowUp;
            Vector3 nock = shoulder + aimTurn * (root.TransformPoint((Vector3)BowMotion.ArrowNock(_lastBow)) - shoulder);
            Quaternion stringRotation = Quaternion.LookRotation(aim, up) * rig.RestRotationOf(stringBone);
            BoneBlender.MoveTowards(stringHand, nock, stringRotation, _bowWeight);
            _weapon.ApplyBowPose(stringHand.position, aim);
        }

        /// <summary>Общая поза кистей и лука доворачивается точно на направление серверного вылета.</summary>
        /// <remarks>Поворот ненаклонённой позы сохраняет плоскость лука даже при вертикальном прицеле.</remarks>
        public static Quaternion AimRotationOf(in BowSample sample, float yaw, float pitch)
        {
            Quaternion yawRotation = Quaternion.AngleAxis(math.degrees(yaw), Vector3.up);
            Quaternion launchRotation = yawRotation * Quaternion.AngleAxis(math.degrees(pitch), Vector3.right);
            Vector3 wanted = launchRotation * Vector3.forward;
            Vector3 authored = yawRotation * (Vector3)BowMotion.AimDirection(sample);

            return Quaternion.FromToRotation(authored, wanted) * yawRotation;
        }

        private void TurnTorso(CreatureBone bone, float yaw, float share)
        {
            CreatureRigView rig = _body.Rig;
            quaternion rotation = math.mul(
                quaternion.RotateY(yaw + math.radians(_lastBow.Twist) * share),
                quaternion.RotateX(math.radians(_lastBow.Lean) * share)
            );
            Quaternion wanted = math.mul(rotation, rig.RestRotationOf(bone));
            BoneBlender.TurnTowards(rig.BoneOf(bone), wanted, _bowWeight);
        }

        private void PlaceFeet()
        {
            FootPlacement feet = _body.Feet;
            BonePlacement.PlaceInWorld(_body.Rig, CreatureBone.LeftFoot, feet.FootOf(LEFT_FOOT), feet.FootYawOf(LEFT_FOOT), feet.FootPitchOf(LEFT_FOOT));
            BonePlacement.PlaceInWorld(_body.Rig, CreatureBone.RightFoot, feet.FootOf(RIGHT_FOOT), feet.FootYawOf(RIGHT_FOOT), feet.FootPitchOf(RIGHT_FOOT));
        }
    }
}
