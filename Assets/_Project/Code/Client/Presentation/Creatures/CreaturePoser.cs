using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Правит кости существа за кадр: ведёт шагатель, наклоняет и качает корпус, ведёт спокойную позу, крылья и хвост, ставит стопы.</summary>
    /// <remarks>
    /// Тот же процедурный слой, что у игрока: поза действия и спокойное движение накладываются на корпус и голову. Колена нет: кость
    /// стопы ставится прямо в точку, досягаемость держит шагатель. Считается всё в осях корня,
    /// который двигает водитель, — по его же смещению шагатель берёт скорость тела.
    /// </remarks>
    public static class CreaturePoser
    {
        private const float SPINE_WAVE_SHARE = 0.5f;
        private const float WAVE_FADE_TIME_CONSTANT = 0.1f;
        private const float FULL_TURN = 2f * math.PI;
        private const float QUARTER_TURN = 0.5f * math.PI;
        private const float WAVE_ON = 1f;
        private const float WAVE_OFF = 0f;
        private const float HALF = 0.5f;
        private const float WHOLE_TORSO = 1f;
        private const int FRONT_PAIR = 0;
        private const float SHUT_JAW_DEGREES = 0f;

        public static void Pose(
            CreatureBody body,
            bool isGrounded,
            float deltaTime,
            IWorld world,
            bool isStaggered = false,
            StaggerHeadSettings headSettings = null,
            bool isSwimming = false
        )
        {
            Transform root = body.Rig.transform;

            // Плывущий не стоит: шагатель не ищет дна, а таз и лапы ведёт слой плавания.
            isGrounded = isGrounded && isSwimming == false;
            body.Swim.Advance(isSwimming, root.position, deltaTime, body.Species.Swim);

            body.HeadStagger.RestoreHead(body.Rig);
            body.Idle.RestorePose(body.Rig);
            body.FlyingStagger.RestorePose(body.Rig);

            if (body.HasWings)
                body.GroundWings.RestoreFeet(body);

            body.Feet.Update(
                root.position,
                root.rotation,
                body.Pairs,
                isGrounded,
                deltaTime,
                world,
                body.Species.Animation
            );

            AdvanceIdle(body, isGrounded, isStaggered, deltaTime);

            // Корпус ставится до стоп: кости стоп — дети таза, и таз, сдвинутый после, унёс бы их.
            bool hasSeveralPairs = body.Feet.PairCount > 1;

            if (hasSeveralPairs && isGrounded)
            {
                PitchBody(body);
                WaveBody(body, deltaTime);
            }

            if (body.HasWings)
                FlapWings(body, isGrounded, isStaggered, deltaTime);

            if (body.HasTail)
                body.Tail.Apply(body, deltaTime);

            // Грудь ставится до стоп по той же причине, что таз: передние ноги растут из неё.
            if (body.HasJaw)
                PoseHead(body);

            body.Idle.Apply(body);
            PoseStaggeredHead(body, isStaggered, deltaTime, headSettings);

            // В полёте лапами крылатого правит полёт: они тянутся назад за перепонкой, а не поджимаются под таз.
            bool areLegsFlown = body.HasWings && (isGrounded == false || body.IsFlightRequested);

            if (body.HasWings)
                body.FlyingStagger.KeepAboveGround(body);

            if (areLegsFlown == false)
                PlaceFeet(body, world);

            body.Swim.Apply(body, body.Species.Swim);

            // Полная опора идёт после корпуса; смешанную позу ещё проверяем целиком против уровня блока.
            if (body.HasWings)
            {
                body.GroundWings.Apply(body, isGrounded);
                body.FlyingStagger.KeepTransitionAboveGround(body);
            }
        }

        private static void AdvanceIdle(CreatureBody body, bool isGrounded, bool isStaggered, float deltaTime)
        {
            float3 velocity = body.Feet.BodyVelocity;
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float breathSeconds = body.Species.BreathSeconds;

            body.BreathSeconds = (body.BreathSeconds + deltaTime) % breathSeconds;

            body.Idle.Advance(body.Species.Idle, speed, isGrounded, body.IsPerformingAction, isStaggered, deltaTime);
        }

        private static void PoseStaggeredHead(CreatureBody body, bool isStaggered, float deltaTime, StaggerHeadSettings settings)
        {
            // Отладочные существа не читают боевое состояние и вызывают Pose без этой настройки.
            if (settings == null)
            {
                body.HeadStagger.Reset(body.Rig);

                return;
            }

            body.HeadStagger.Advance(isStaggered, deltaTime, settings);
            body.HeadStagger.Apply(body.Rig);
        }

        /// <summary>Машет крыльями и держит корпус в полёте; на земле складывает крылья.</summary>
        /// <remarks>
        /// В воздухе корпусом правит полёт, на земле — пояса ног: существо, которое и летает, и ходит,
        /// меняет хозяина таза вместе с режимом, а крылья раскрываются и складываются вслед.
        /// </remarks>
        private static void FlapWings(CreatureBody body, bool isGrounded, bool isStaggered, float deltaTime)
        {
            FlyingCreatureStaggerSettings settings = body.Species.FlyingStagger;
            bool shouldFold = isStaggered || (isGrounded && body.IsFlightRequested == false);

            body.Flight.Measure(body.Rig.transform, deltaTime);
            body.Wings.Advance(body.Flight.Speed, shouldFold, deltaTime);
            body.FlyingStagger.Advance(isStaggered, isGrounded, deltaTime, settings);

            bool hasFlightPose = isGrounded == false || body.IsFlightRequested || body.FlyingStagger.Weight > 0f;

            if (hasFlightPose)
                body.Flight.Apply(body.Rig, body.Wings.Phase);

            body.Wings.Apply(body.Rig);
            body.FlyingStagger.Apply(body);
        }

        /// <summary>Ставит таз в сустав заднего пояса и наклоняет позвоночник к суставу переднего.</summary>
        /// <remarks>
        /// На уступе передний пояс выше заднего: ровный корпус висел бы передом в воздухе, и передние
        /// ноги не доставали бы до ступени. Шея, голова, хвост и торс едут за тазом по иерархии.
        /// </remarks>
        private static void PitchBody(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;
            Transform root = rig.transform;
            CreatureBone rootBone = rig.Definition.RootBone;
            Transform hips = rig.BoneOf(rootBone);

            if (hips == null)
                return;

            float3 front = body.Feet.HipOf(FRONT_PAIR);
            float3 rear = body.Feet.HipOf(RearPairOf(body));
            Vector3 frontFromRear = Quaternion.Inverse(root.rotation) * (Vector3)(front - rear);
            float pitchDegrees = math.degrees(math.atan2(frontFromRear.y, frontFromRear.z));
            Quaternion pitched = root.rotation * Quaternion.AngleAxis(-pitchDegrees, Vector3.right);
            Vector3 hipsFromRearJoint = rig.RestPositionOf(rootBone) - body.RearJointRest;

            hips.SetPositionAndRotation((Vector3)rear + pitched * hipsFromRearJoint, pitched * rig.RestRotationOf(rootBone));
        }

        /// <summary>Качает корпус волной, если её просит идущая походка.</summary>
        /// <remarks>
        /// Корпус качается вокруг середины между поясами, а позвоночник гнётся на четверть цикла
        /// позже: из двух сдвинутых движений складывается волна, а не кивание. На уступе волна
        /// гаснет — там зверь карабкается, а не скачет.
        /// </remarks>
        private static void WaveBody(CreatureBody body, float deltaTime)
        {
            float wantedWeight = IsAnyPairHopping(body.Feet) ? WAVE_OFF : WAVE_ON;
            body.WaveWeight = FootStepper.SmoothedScalar(body.WaveWeight, wantedWeight, deltaTime, WAVE_FADE_TIME_CONSTANT);

            float amplitude = body.Species.Gaits[body.Feet.GaitIndex].BodyWaveDegrees * body.WaveWeight;

            // Изгиб кладётся поверх позы покоя, а не прошлого кадра: иначе он копился и за пару
            // секунд сгибал корпус на 27°. Сбрасывается и без волны, чтобы изгиб не застыл.
            body.Rig.RestoreTorso(WHOLE_TORSO);

            if (amplitude <= 0f)
                return;

            CreatureRigView rig = body.Rig;
            Transform hips = rig.BoneOf(rig.Definition.RootBone);
            Transform spine = rig.BoneOf(CreatureBone.Spine);

            if (hips == null)
                return;

            float cycle = FULL_TURN * body.Feet.GaitPhase;
            Vector3 right = rig.transform.right;
            Vector3 middle = (Vector3)(body.Feet.HipOf(FRONT_PAIR) + body.Feet.HipOf(RearPairOf(body))) * HALF;
            Quaternion rock = Quaternion.AngleAxis(-amplitude * math.sin(cycle), right);

            hips.SetPositionAndRotation(middle + rock * (hips.position - middle), rock * hips.rotation);

            if (spine == null)
                return;

            float spineBendDegrees = amplitude * SPINE_WAVE_SHARE * math.sin(cycle - QUARTER_TURN);
            spine.rotation = Quaternion.AngleAxis(spineBendDegrees, right) * spine.rotation;
        }

        /// <summary>Ставит грудь, шею, голову и челюсть по позе действия и дышит пастью в покое.</summary>
        /// <remarks>
        /// Только у существа с пастью: прочие головы держит их хозяин — полёт крылатого, — и поза
        /// покоя, записанная поверх, его бы перебила. Повороты кладутся от покоя каждой кости, а не
        /// от прошлого кадра, поэтому не копятся. Челюсть не уходит внутрь черепа, что бы ни
        /// написали в позе.
        /// </remarks>
        private static void PoseHead(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;
            CreatureActionPose pose = body.ActionPose;
            float jawOpenDegrees = math.max(pose.JawOpenDegrees, SHUT_JAW_DEGREES) + BreathingJawDegrees(body);

            rig.TurnFromRest(CreatureBone.Chest, NoseDown(pose.ChestPitchDegrees));
            rig.TurnFromRest(CreatureBone.Neck, NoseDown(pose.NeckPitchDegrees));
            rig.TurnFromRest(CreatureBone.Head, NoseDown(pose.HeadPitchDegrees));
            rig.TurnFromRest(CreatureBone.Jaw, NoseDown(jawOpenDegrees));
        }

        /// <summary>Холостое дыхание пастью: приоткрыта на вдохе, закрыта на выдохе, без отрицательных углов.</summary>
        private static float BreathingJawDegrees(CreatureBody body)
        {
            CreatureSpecies species = body.Species;
            float cycle = FULL_TURN * body.BreathSeconds / species.BreathSeconds;
            float inhaleShare = HALF - HALF * math.cos(cycle);
            float idleWeight = species.Idle.IsEnabled ? body.Idle.Weight : WAVE_ON;

            return species.JawBreathDegrees * inhaleShare * idleWeight;
        }

        /// <summary>Поворот вокруг оси вправо в осях существа: плюс опускает нос, у челюсти — открывает пасть.</summary>
        private static Quaternion NoseDown(float degrees)
        {
            return Quaternion.AngleAxis(degrees, Vector3.right);
        }

        /// <remarks>Лапа, попавшая в стену, встаёт на её грань подошвой к стене (<see cref="WallPawPlacement"/>).</remarks>
        private static void PlaceFeet(CreatureBody body, IWorld world)
        {
            float bodyYaw = YawOf(body.Root.transform.rotation);

            for (int leg = 0; leg < body.FootBones.Length; leg++)
            {
                float3 foot = body.Feet.FootOf(leg);
                float pitch = body.Feet.FootPitchOf(leg);

                if (world != null && WallPawPlacement.TryLeanOnWall(world, foot, bodyYaw, out float3 onWall))
                {
                    foot = onWall;
                    pitch = WallPawPlacement.WALL_PITCH;
                }

                BonePlacement.PlaceInWorld(body.Rig, body.FootBones[leg], foot, body.Feet.FootYawOf(leg), pitch);
            }
        }

        private static float YawOf(quaternion rotation)
        {
            float3 forward = math.mul(rotation, math.forward());

            return math.atan2(forward.x, forward.z);
        }

        private static bool IsAnyPairHopping(FootPlacement feet)
        {
            for (int pair = 0; pair < feet.PairCount; pair++)
            {
                if (feet.IsPairHopping(pair))
                    return true;
            }

            return false;
        }

        private static int RearPairOf(CreatureBody body)
        {
            return body.Feet.PairCount - 1;
        }
    }
}
