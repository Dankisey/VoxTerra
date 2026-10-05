using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Раз в кадр правит кости персонажей: таз, кисти, голова, поза действия, стопы.</summary>
    /// <remarks>
    /// Сервис с явным порядком в кадре, а не <c>MonoBehaviour</c>: шагатель обязан идти до подтяжки торса.
    /// Оси берутся у объекта арматуры, а не у корня — сглаживание двигает их отдельно, и от корня стопы
    /// отставали бы от видимого тела. Кости правит только процедурный слой; решателя IK нет, а его
    /// ограничения — длина ноги и руки, стопа ниже таза — сделаны явно (<c>FootStepper.ConstrainedToJoint</c>).
    /// </remarks>
    public sealed class CharacterRigDriver : ILateTickable
    {
        private const float PROCEDURAL = BoneBlender.FULL_WEIGHT;
        private const float NO_PITCH = 0f;
        private const float NO_WEIGHT = 0f;

        private readonly CharacterViewRegistry _characters;
        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _settings;
        private readonly NetworkManager _network;
        private readonly CombatContentState _combatContent;

        public CharacterRigDriver(
            CharacterViewRegistry characters,
            Contexts contexts,
            IWorld world,
            CharacterAnimationSettings settings,
            NetworkManager network,
            CombatContentState combatContent
        )
        {
            _characters = characters;
            _game = contexts.game;
            _world = world;
            _settings = settings;
            _network = network;
            _combatContent = combatContent;
        }

        public void LateTick()
        {
            float deltaTime = Time.deltaTime;
            uint tick = _network.TimeManager.Tick;
            float alpha = (float)_network.TimeManager.GetTickPercentAsDouble();

            foreach (CharacterView character in _characters.Views)
                Drive(character, tick, alpha, deltaTime);
        }

        /// <remarks>Подъём на ступень — не полёт: симуляция держит тело не на земле, но ноги всходят на уступ.</remarks>
        private static bool IsAirborne(CharacterView character)
        {
            return character.IsGrounded == false && character.IsSteppingUp == false;
        }

        private void PlaceFeetOnSupport(CharacterView character, float3 root, quaternion rotation, in CharacterProportions body, float deltaTime)
        {
            float3 stepDirection = character.StepUpDirection;
            bool isSteppingUp = math.lengthsq(stepDirection) > 0f;

            if (isSteppingUp)
            {
                character.Feet.UpdateSteppingUp(root, rotation, body, stepDirection, deltaTime, _world, _settings);

                return;
            }

            character.Feet.Update(root, rotation, body, character.IsGrounded, deltaTime, _world, _settings);
        }

        private void Drive(CharacterView character, uint tick, float alpha, float deltaTime)
        {
            if (character.IsAlive == false)
                return;

            // Сглаживание первым: стопы ставятся по разнице позиций арматуры за кадр.
            character.SmoothRig(tick, alpha);

            CreatureRigView rig = character.Rig;
            GameEntity entity = _game.GetEntityWithNetworkId(character.NetworkId);
            bool isStaggered = StaggerPresentationRules.IsActiveAt(character, entity, tick, out bool isDead);

            if (isDead)
            {
                character.HeadStagger.Reset(rig);
                character.StaggerPose.Reset(rig);
                character.ClimbPose.Reset(rig);
                character.SwimPose.Reset(rig);
                character.GlidePose.Reset(rig);
            }

            if (character.IsHitStopped(Time.unscaledTime))
                return;

            Transform rigTransform = rig.transform;

            character.HeadStagger.RestoreHead(rig);
            character.StaggerPose.RestorePose(rig);
            character.ClimbPose.RestorePose(rig);
            character.SwimPose.RestorePose(rig);
            character.GlidePose.RestorePose(rig);

            // Масштаб корня выводится из высоты формы и обязан войти в мировые размеры.
            CharacterProportions body = CharacterProportions.Of(rig, rigTransform.lossyScale.y, _settings);
            ActionPoses poses = SampleActionPoses(character, tick, alpha, deltaTime, body);
            float actionWeight = character.IsDodging(tick) ? PROCEDURAL : math.max(poses.StrikeWeight, poses.BowWeight);

            character.StaggerPose.Advance(isStaggered, character.IsGrounded, isDead, actionWeight, deltaTime, _settings.Body.StaggerPose);
            character.ClimbPose.Advance(character.Climb, rigTransform.position, rigTransform.rotation, deltaTime, _settings.Body.ClimbPose);
            character.SwimPose.Advance(
                character.IsSwimming,
                isDead,
                actionWeight,
                rigTransform.position,
                rigTransform.rotation,
                IsHeadUnderWater(rig),
                deltaTime,
                _settings.Body.SwimPose
            );
            character.GlidePose.Advance(character.Glide, isDead, deltaTime, _settings.Body.GlidePose);
            character.RefreshWeaponForPose(tick);

            // Целясь, персонаж встаёт боком: таз, корпус и стопы разворачиваются, кисти и голова — нет.
            float stanceYaw = math.radians(_settings.Pose.AimStanceDegrees) * character.AdvanceAimStance(poses.HasBow, deltaTime);
            Quaternion stanceRotation = rigTransform.rotation * Quaternion.Euler(0f, math.degrees(stanceYaw), 0f);

            PlaceFeetOnSupport(character, rigTransform.position, stanceRotation, body, deltaTime);

            DriveBody(character, rigTransform, body, tick, deltaTime, poses.HeadPitch, stanceYaw);

            // Удар и лук пишут позвоночник абсолютно: возвращаем основу, иначе спад веса смешивал
            // финальную позу с ней же, и спина оставалась скрученной навсегда.
            rig.RestoreTorso(BoneBlender.FULL_WEIGHT);

            PlaceActionPose(character, rigTransform, poses, stanceYaw);
            PlaceFeet(character, rigTransform, body, poses);
            ApplyDamageReaction(character, rig, Time.unscaledTime);
            character.ClimbPose.Apply(rig, body, character.Shape, _settings.Body.ClimbPose, _world);
            character.SwimPose.Apply(rig, body, _settings.Body.SwimPose);
            character.GlidePose.Apply(rig, body, _settings.Body.GlidePose);
            character.RefreshGliderWing();
            character.StaggerPose.Apply(rig, body, _settings.Body.StaggerPose, _world);
            DriveStaggeredHead(character, isStaggered, isDead, deltaTime);
        }

        private bool IsHeadUnderWater(CreatureRigView rig)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            return head != null && _world.GetBlock((int3)math.floor((float3)head.position)) == BlockType.Water;
        }

        private void DriveStaggeredHead(CharacterView character, bool isStaggered, bool isDead, float deltaTime)
        {
            if (isDead)
            {
                character.HeadStagger.Reset(character.Rig);

                return;
            }

            character.HeadStagger.Advance(isStaggered, deltaTime, _settings.Body.HeadStagger);
            character.HeadStagger.Apply(character.Rig);
        }

        /// <remarks>Удар и натяжение исключают друг друга: обе позы сразу — кисти в двух местах.</remarks>
        /// <remarks>Лук наклоняется туда, куда уйдёт стрела, а не по взгляду: <see cref="BowLaunchPitch"/>.</remarks>
        private ActionPoses SampleActionPoses(
            CharacterView character,
            uint tick,
            float alpha,
            float deltaTime,
            in CharacterProportions body
        )
        {
            ActionPoses poses = new ActionPoses();
            poses.HasStrike = character.TryGetStrikeSample(tick, alpha, out poses.Strike, out poses.StrikeWeight);

            if (poses.HasStrike == false && character.TryGetBowSample(tick, alpha, out poses.Bow, out poses.BowWeight))
            {
                float pitch = character.AdvanceBowPitch(_world, _combatContent.Aim, _combatContent.IsValidated, deltaTime);
                poses.HasBow = true;
                poses.Bow = BowMotion.WithAimPitch(poses.Bow, pitch, body.Scale);
            }
            else
            {
                character.StopBowPitch();
            }

            return poses;
        }

        /// <remarks>
        /// Таз — до всего: он корень цепочки, и считается от покоя, иначе присед копился. Кисти — точками
        /// мира, локтя нет. Голова — последней: таз перезаписал бы её поворот.
        /// </remarks>
        private void DriveBody(
            CharacterView character,
            Transform rigTransform,
            in CharacterProportions body,
            uint tick,
            float deltaTime,
            float headPitchOffset,
            float stanceYaw
        )
        {
            CreatureRigView rig = character.Rig;
            float bodyYaw = MovementStep.YawOf(rigTransform.rotation);

            character.Body.Update(
                rigTransform.position,
                rigTransform.rotation,
                character.Look,
                character.IsCombatMode(tick),
                character.Feet.BodyVelocity,
                character.Feet.GaitPhase,
                IsAirborne(character),
                body,
                deltaTime,
                _settings,
                character.IsDodging(tick),
                character.DodgeYaw
            );

            PlaceHips(rig, rigTransform, character.Body, bodyYaw + stanceYaw);
            PlaceHands(character, rigTransform, bodyYaw);

            float headYaw = bodyYaw + character.Body.HeadYaw;
            float headPitch = character.Body.HeadPitch + headPitchOffset;
            TurnHead(rig, headYaw, headPitch);
        }

        /// <remarks>
        /// Кисть с оружием — в точку стойки оружия: процедурная стойка про оружие не знает и парковала бы её
        /// сбоку. Ставится всегда, даже в ударе: поза удара ляжет поверх с весом и уйдёт отсюда плавно.
        /// </remarks>
        private static void PlaceHands(CharacterView character, Transform rigTransform, float bodyYaw)
        {
            CreatureRigView rig = character.Rig;
            float3 leftHand = character.Body.LeftHand;
            float3 rightHand = character.Body.RightHand;

            if (character.TryGetGuard(out Vector3 guardLocal, out CreatureBone holdingBone))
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

        private static void PlaceActionPose(CharacterView character, Transform rigTransform, in ActionPoses poses, float stanceYaw)
        {
            CreatureBone posedHand = CreatureBone.RightHand;

            if (poses.HasStrike)
                posedHand = ActionPosePlacer.PlaceStrike(character, rigTransform, poses.Strike, poses.StrikeWeight);

            // Пока поза ведёт вторую кисть, она главнее хвата и ножен: иначе жест двумя руками — с одной рукой у бедра.
            bool drivesOffHand = poses.HasStrike && poses.Strike.UsesOffHand;

            if (drivesOffHand)
                ActionPosePlacer.PlaceOffHand(character, rigTransform, poses.Strike, poses.StrikeWeight, posedHand);
            else
                ActionPosePlacer.PlaceOffHandOnGrip(character);

            // Лук — последним: он ведёт обе кисти, и хват второй руки ему не нужен.
            if (poses.HasBow)
                ActionPosePlacer.PlaceBow(character, rigTransform, poses.Bow, poses.BowWeight, stanceYaw);
            else
                character.ResetBowPose();
        }

        /// <remarks>
        /// Курс стопы — от шагателя, а не от корпуса: опорная стопа держит курс, с которым встала, иначе
        /// выглядит приклеенной. В рывке стопы отлетают назад, в пинке одну забирает поза.
        /// </remarks>
        private void PlaceFeet(CharacterView character, Transform rigTransform, in CharacterProportions body, in ActionPoses poses)
        {
            FootPlacement feet = character.Feet;
            float dodgeShare = character.Body.DodgePoseShare;
            float dodgeTrail = _settings.Pose.DodgeFootTrail * body.Scale;
            float3 leftFoot = DodgePose.TrailingFoot(feet.LeftFoot, character.DodgeYaw, dodgeShare, dodgeTrail);
            float3 rightFoot = DodgePose.TrailingFoot(feet.RightFoot, character.DodgeYaw, dodgeShare, dodgeTrail);
            float leftPitch = feet.LeftPitch;
            float rightPitch = feet.RightPitch;

            if (poses.HasStrike)
            {
                DriveFootByPose(
                    character,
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

            BoneBlender.PlaceTowards(character.Rig, CreatureBone.LeftFoot, leftFoot, feet.LeftYaw, leftPitch, PROCEDURAL);
            BoneBlender.PlaceTowards(character.Rig, CreatureBone.RightFoot, rightFoot, feet.RightYaw, rightPitch, PROCEDURAL);
        }

        /// <summary>Забирает одну стопу у шагателя на время действия, которое бьёт ногой.</summary>
        /// <remarks>
        /// Вторая держит вес и остаётся у шагателя. Нога возвращается тем же весом, что кисть, и вместе с точкой
        /// приходит наклон стопы: без него пинок бьёт подъёмом, как по мячу.
        /// </remarks>
        private static void DriveFootByPose(
            CharacterView character,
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
                character.Feet.Hip,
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

        /// <summary>Наклоняет верх тела от источника удара, не прерывая игровое действие.</summary>
        private static void ApplyDamageReaction(CharacterView character, CreatureRigView rig, float now)
        {
            if (character.TryGetDamageReaction(now, out Vector3 direction, out float leanDegrees) == false)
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

        /// <summary>Позы действия на этот кадр: удар или лук, с весами против процедурной стойки.</summary>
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
