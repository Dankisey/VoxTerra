using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Стартовые дорожки копейщика: тычок, рывок с разбега и отскок после попадания рывка.</summary>
    /// <remarks>
    /// Точки — в обычном росте и в осях тела от ступней: X вправо, Y вверх, Z вперёд; арматура гоблина уменьшает их сама.
    /// Копьё двуручное: ведущая правая кисть держит его впереди, левая берёт древко ближе к торцу — её ведёт хват.
    /// Фазы дорожки идут за фазами действия: замах, удар, отход, фиксация. Мультяшность — в беге на месте и юзе:
    /// ноги крутятся колесом быстрее, чем бывает в жизни, а торможение пятками протаскивает тело.
    /// </remarks>
    public static class GoblinSpearTracks
    {
        public static readonly Vector3 HipsRest = new Vector3(0f, 0.5f, 0f);

        /// <summary>Стойка: копьё у пояса наконечником вперёд и чуть вверх — из каталога моделей оружия.</summary>
        public static readonly Vector3 GuardHand = new Vector3(0.25f, 0.85f, 0.45f);
        public static readonly Vector3 GuardSpear = new Vector3(0.05f, 0.25f, 1f);

        private const float RETURN_EASE = 0.7f;
        private const float STRIKE_EASE = 0.4f;
        private const float RETURN_START_SHARE = 0.7f;

        // Тычок: упреждение — копьё отведено к бедру, корпус скручен вправо, вес на задней ноге; удар — обе руки
        // выбрасывают копьё вперёд, левая нога шагает, корпус подаётся за ним; отход — назад в стойку.
        private const float THRUST_WIND_TWIST = 15f;
        private const float THRUST_WIND_HIPS_TWIST = 10f;
        private const float THRUST_STRIKE_TWIST = -10f;
        private const float THRUST_STRIKE_HIPS_TWIST = -8f;
        private const float THRUST_WIND_LEAN = -5f;
        private const float THRUST_STRIKE_LEAN = 12f;
        private static readonly Vector3 _thrustWindHand = new Vector3(0.3f, 0.85f, 0.05f);
        private static readonly Vector3 _thrustStrikeHand = new Vector3(0.15f, 0.9f, 0.95f);
        private static readonly Vector3 _thrustStrikeSpear = new Vector3(0f, 0.05f, 1f);
        private static readonly Vector3 _thrustStep = new Vector3(0f, 0f, 0.25f);
        private static readonly Vector3 _thrustArc = new Vector3(0.05f, 0.05f, 0f);

        // Разгон на месте: присел, наклонился вперёд, копьё взято наперевес, ноги крутятся колесом всё быстрее;
        // голова смотрит на цель. Рывок — тот же бег ещё быстрее и ниже, корпус лёг вперёд.
        private const float RUN_UP_LEAN = 20f;
        private const float DASH_LEAN = 30f;
        private const float RUN_UP_STEPS = 6f;
        private const float DASH_STEPS = 5f;
        private const float RUN_BOBS_PER_STEP = 2f;

        /// <summary>Вторая нога на полшага позади первой.</summary>
        private const float HALF_STEP_OFFSET = 0.5f;
        private static readonly Vector3 _runUpHips = new Vector3(0f, 0.42f, -0.05f);
        private static readonly Vector3 _dashHips = new Vector3(0f, 0.45f, 0.05f);
        private static readonly Vector3 _couchedHand = new Vector3(0.2f, 0.75f, 0.35f);
        private static readonly Vector3 _couchedSpear = new Vector3(0f, 0.05f, 1f);
        private static readonly Vector3 _dashHand = new Vector3(0.2f, 0.8f, 0.55f);
        private static readonly Vector3 _runUpStride = new Vector3(0f, 0f, 0.28f);
        private static readonly Vector3 _dashStride = new Vector3(0f, 0f, 0.42f);
        private static readonly Vector3 _runLift = new Vector3(0f, 0.25f, 0f);
        private static readonly Vector3 _runBob = new Vector3(0f, 0.04f, 0f);

        // Юз после промаха: откинулся назад, передняя нога пяткой вперёд, носок задран, задняя подогнута; тело
        // протаскивает по земле, оно трясётся, копьё задралось. Под конец — в стойку.
        private const float SKID_LEAN = -25f;
        private const float SKID_TORSO_LEAN = -10f;
        private const float SKID_HEAD_LEAN = -10f;
        private const float SKID_HEEL_LEAN = -30f;
        private const float SKID_JUDDERS = 8f;
        private static readonly Vector3 _skidHips = new Vector3(0f, 0.4f, -0.15f);
        private static readonly Vector3 _skidFrontFoot = new Vector3(0f, 0f, 0.4f);
        private static readonly Vector3 _skidBackFoot = new Vector3(0f, 0.05f, 0.05f);
        private static readonly Vector3 _skidHand = new Vector3(0.25f, 1f, 0.25f);
        private static readonly Vector3 _skidSpear = new Vector3(0f, 0.6f, 0.8f);
        private static readonly Vector3 _skidJudder = new Vector3(0.02f, 0.01f, 0f);

        // Отскок после попадания рывка: удар отбрасывает корпус назад, копьё вскидывается, голова мотается;
        // потом один подскок на месте — и в стойку.
        private const float BOUNCE_LEAN = -20f;
        private const float BOUNCE_HEAD_LEAN = -15f;
        private const float BOUNCE_HOP_SHARE = 0.6f;
        private static readonly Vector3 _bounceHips = new Vector3(0f, 0.5f, -0.12f);
        private static readonly Vector3 _bounceHop = new Vector3(0f, 0.12f, 0f);
        private static readonly Vector3 _bounceHand = new Vector3(0.25f, 1.1f, 0.25f);
        private static readonly Vector3 _bounceSpear = new Vector3(0f, 0.8f, 0.6f);

        public static PoseTrack Thrust()
        {
            PosePartKey windHips = PosePartKey.At(HipsRest).WithLean(THRUST_WIND_LEAN).WithTwist(THRUST_WIND_HIPS_TWIST);
            PosePartKey strikeHips = PosePartKey.At(HipsRest).WithLean(THRUST_STRIKE_LEAN).WithTwist(THRUST_STRIKE_HIPS_TWIST);
            PosePartKey windTorso = Twisted(THRUST_WIND_TWIST - THRUST_WIND_HIPS_TWIST);
            PosePartKey strikeTorso = Twisted(THRUST_STRIKE_TWIST - THRUST_STRIKE_HIPS_TWIST);

            PoseTrackPhase windup = PoseTrackPhase.Create(
                "Windup",
                Hips(PosePartKey.At(HipsRest), windHips),
                Torso(Twisted(0f), windTorso),
                Head(0f, 0f),
                Spear(GuardHand, GuardSpear, _thrustWindHand, GuardSpear, _thrustArc),
                Foot(PosePart.LeftFoot, PosePartKey.At(Vector3.zero), PosePartKey.At(Vector3.zero)).YieldingToWalking()
            );
            PoseTrackPhase active = PoseTrackPhase.Create(
                    "Active",
                    Hips(windHips, strikeHips),
                    Torso(windTorso, strikeTorso),
                    Head(0f, 0f),
                    Spear(_thrustWindHand, GuardSpear, _thrustStrikeHand, _thrustStrikeSpear, Vector3.zero),
                    Foot(PosePart.LeftFoot, PosePartKey.At(Vector3.zero), PosePartKey.At(_thrustStep)).YieldingToWalking()
                )
                .WithEase(STRIKE_EASE);
            PoseTrackPhase recovery = PoseTrackPhase.Create(
                    "Recovery",
                    Hips(strikeHips, PosePartKey.At(HipsRest)),
                    Torso(strikeTorso, Twisted(0f)),
                    Head(0f, 0f),
                    Spear(_thrustStrikeHand, _thrustStrikeSpear, GuardHand, GuardSpear, Vector3.zero),
                    Foot(PosePart.LeftFoot, PosePartKey.At(_thrustStep), PosePartKey.At(Vector3.zero)).YieldingToWalking()
                )
                .WithEase(RETURN_EASE);

            return PoseTrack.Create(windup, active, recovery, Guard("Finish"));
        }

        public static PoseTrack Charge()
        {
            PoseTrackPhase runUp = PoseTrackPhase.Create(
                "Windup",
                Hips(PosePartKey.At(_runUpHips).WithLean(RUN_UP_LEAN), PosePartKey.At(_runUpHips).WithLean(RUN_UP_LEAN))
                    .WithPointCycles(Bob(RUN_UP_STEPS)),
                Torso(Twisted(0f), Twisted(0f)),
                Head(-RUN_UP_LEAN, -RUN_UP_LEAN),
                Spear(_couchedHand, _couchedSpear, _couchedHand, _couchedSpear, Vector3.zero),
                RunningFoot(PosePart.LeftFoot, _runUpStride, RUN_UP_STEPS, 0f),
                RunningFoot(PosePart.RightFoot, _runUpStride, RUN_UP_STEPS, HALF_STEP_OFFSET)
            );
            PoseTrackPhase dash = PoseTrackPhase.Create(
                "Active",
                Hips(PosePartKey.At(_runUpHips).WithLean(RUN_UP_LEAN), PosePartKey.At(_dashHips).WithLean(DASH_LEAN))
                    .WithPointCycles(Bob(DASH_STEPS)),
                Torso(Twisted(0f), Twisted(0f)),
                Head(-RUN_UP_LEAN, -DASH_LEAN),
                Spear(_couchedHand, _couchedSpear, _dashHand, _couchedSpear, Vector3.zero),
                RunningFoot(PosePart.LeftFoot, _dashStride, DASH_STEPS, 0f),
                RunningFoot(PosePart.RightFoot, _dashStride, DASH_STEPS, HALF_STEP_OFFSET)
            );

            PoseProgress back = PoseProgress.From(PoseProgressSource.Phase).WithRange(RETURN_START_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PosePartKey skidHips = PosePartKey.At(_skidHips).WithLean(SKID_LEAN);
            PoseTrackPhase skid = PoseTrackPhase.Create(
                "Recovery",
                Paced(Hips(skidHips, PosePartKey.At(HipsRest)), back)
                    .WithPointCycles(PosePointCycle.Create(_skidJudder).WithFrequency(SKID_JUDDERS)),
                Paced(Torso(PosePartKey.At(Vector3.zero).WithLean(SKID_TORSO_LEAN), Twisted(0f)), back),
                Paced(Head(SKID_HEAD_LEAN, 0f), back),
                Paced(Spear(_skidHand, _skidSpear, GuardHand, GuardSpear, Vector3.zero), back),
                Paced(Foot(PosePart.RightFoot, PosePartKey.At(_skidFrontFoot).WithLean(SKID_HEEL_LEAN), PosePartKey.At(Vector3.zero)), back),
                Paced(Foot(PosePart.LeftFoot, PosePartKey.At(_skidBackFoot), PosePartKey.At(Vector3.zero)), back)
            );

            return PoseTrack.Create(runUp, dash, skid, Guard("Finish"));
        }

        public static PoseTrack Bounce()
        {
            PosePartKey bouncedHips = PosePartKey.At(_bounceHips).WithLean(BOUNCE_LEAN);
            PoseTrackPhase jolt = PoseTrackPhase.Create(
                "Windup",
                Hips(PosePartKey.At(_dashHips).WithLean(DASH_LEAN), bouncedHips),
                Torso(Twisted(0f), Twisted(0f)),
                Head(-DASH_LEAN, BOUNCE_HEAD_LEAN),
                Spear(_dashHand, _couchedSpear, _bounceHand, _bounceSpear, Vector3.zero)
            );
            PoseTrackPhase stunned = PoseTrackPhase.Create(
                "Active",
                Hips(bouncedHips, bouncedHips),
                Torso(Twisted(0f), Twisted(0f)),
                Head(BOUNCE_HEAD_LEAN, BOUNCE_HEAD_LEAN),
                Spear(_bounceHand, _bounceSpear, _bounceHand, _bounceSpear, Vector3.zero)
            );
            PoseTrackPhase recover = PoseTrackPhase.Create(
                    "Recovery",
                    Hips(bouncedHips, PosePartKey.At(HipsRest))
                        .WithPointCycles(PosePointCycle.Create(_bounceHop).WithNegativeAmplitude(Vector3.zero).WithPulse(BOUNCE_HOP_SHARE)),
                    Torso(Twisted(0f), Twisted(0f)),
                    Head(BOUNCE_HEAD_LEAN, 0f),
                    Spear(_bounceHand, _bounceSpear, GuardHand, GuardSpear, Vector3.zero)
                )
                .WithEase(RETURN_EASE);

            return PoseTrack.Create(jolt, stunned, recover, Guard("Finish"));
        }

        /// <summary>Стопа крутится колесом вокруг своего места в стойке: вперёд-назад синусом, вверх — только над землёй.</summary>
        private static PosePartMotion RunningFoot(PosePart foot, Vector3 stride, float steps, float offset)
        {
            PosePointCycle swing = PosePointCycle.Create(stride).WithFrequency(steps).WithOffset(offset);
            PosePointCycle lift = PosePointCycle.Create(_runLift).WithNegativeAmplitude(Vector3.zero)
                .WithWave(PoseCycleWave.Cosine)
                .WithFrequency(steps)
                .WithOffset(offset);

            return Foot(foot, PosePartKey.At(Vector3.zero), PosePartKey.At(Vector3.zero)).WithPointCycles(swing, lift);
        }

        private static PosePointCycle Bob(float steps)
        {
            return PosePointCycle.Create(_runBob).WithFrequency(steps * RUN_BOBS_PER_STEP);
        }

        private static PoseTrackPhase Guard(string name)
        {
            return PoseTrackPhase.Create(
                name,
                Hips(PosePartKey.At(HipsRest), PosePartKey.At(HipsRest)),
                Spear(GuardHand, GuardSpear, GuardHand, GuardSpear, Vector3.zero)
            );
        }

        private static PosePartMotion Paced(PosePartMotion motion, PoseProgress progress)
        {
            return motion.WithPointProgress(progress).WithAngleProgress(progress);
        }

        private static PosePartMotion Hips(PosePartKey from, PosePartKey to)
        {
            return PosePartMotion.Between(PosePart.Hips, from, to);
        }

        private static PosePartMotion Torso(PosePartKey from, PosePartKey to)
        {
            return PosePartMotion.Between(PosePart.Torso, from, to);
        }

        /// <summary>Голова следит за взглядом, ключи лишь добавляют наклон: минус — подбородок вверх.</summary>
        private static PosePartMotion Head(float fromLean, float toLean)
        {
            return PosePartMotion.Between(PosePart.Head, Twisted(0f).WithLean(fromLean), Twisted(0f).WithLean(toLean)).WithSpace(PoseSpace.Look);
        }

        private static PosePartMotion Spear(Vector3 fromHand, Vector3 fromSpear, Vector3 toHand, Vector3 toSpear, Vector3 handArc)
        {
            return PosePartMotion.Between(
                    PosePart.WeaponHand,
                    PosePartKey.At(fromHand).WithWeapon(fromSpear.normalized, 0f),
                    PosePartKey.At(toHand).WithWeapon(toSpear.normalized, 0f)
                )
                .WithArc(handArc);
        }

        /// <summary>Стопа смещением от своего места в стойке; наклон: плюс — носок вниз.</summary>
        private static PosePartMotion Foot(PosePart foot, PosePartKey from, PosePartKey to)
        {
            return PosePartMotion.Between(foot, from, to).WithSpace(PoseSpace.StanceFoot);
        }

        private static PosePartKey Twisted(float degrees)
        {
            return PosePartKey.At(Vector3.zero).WithTwist(degrees);
        }
    }
}
