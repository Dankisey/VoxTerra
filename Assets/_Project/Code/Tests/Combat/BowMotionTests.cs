using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Процедурная поза лука: правила расчёта и настоящие числа из каталога.
    /// </summary>
    /// <remarks>
    /// Проверяется то же, что у ударов катаны, и по той же причине: поза — чистая функция
    /// от фазы и доли внутри неё, поэтому её можно прогнать целиком, а не смотреть глазами.
    /// Отличие в том, что кистей две и обе видны, поэтому из тела не должна выходить ни одна.
    /// </remarks>
    [TestFixture]
    public sealed class BowMotionTests
    {
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        private const ushort BOW_WEAPON_ID = 2;
        private const int SAMPLES = 120;
        private const float SCALE = 1f;

        /// <summary>Насколько глубоко кисти позволено задеть тело. Это уже незаметно на глаз.</summary>
        private const float ALLOWED_PENETRATION = 0.03f;

        /// <summary>Насколько далеко вперёд обязана быть вынесена рука с луком.</summary>
        private const float MIN_BOW_HAND_FORWARD = 0.3f;

        /// <summary>Наибольшее горизонтальное смещение кисти с луком.</summary>
        private const float MAX_BOW_HAND_HORIZONTAL = 0.45f;

        private static readonly CombatActionPhase[] PHASES =
        {
            CombatActionPhase.Draw,
            CombatActionPhase.Hold,
            CombatActionPhase.Release,
            CombatActionPhase.Recovery
        };

        [Test]
        public void EvaluatePhase_StartsAtFromAndEndsAtTo()
        {
            BowPose from = new BowPose(new Vector3(0f, 1.1f, 0.5f), new Vector3(0.2f, 1.1f, 0.4f), Vector3.up);
            BowPose to = new BowPose(new Vector3(0f, 1.2f, 0.6f), new Vector3(0.5f, 1f, 0.1f), Vector3.up);
            BowPhaseMotion phase = new BowPhaseMotion(from, to);

            BowSample start = BowMotion.EvaluatePhase(phase, 0f);
            BowSample end = BowMotion.EvaluatePhase(phase, 1f);

            Assert.That(math.distance(start.BowHand, (float3)from.BowHand), Is.LessThan(1e-4f));
            Assert.That(math.distance(start.StringHand, (float3)from.StringHand), Is.LessThan(1e-4f));
            Assert.That(math.distance(end.BowHand, (float3)to.BowHand), Is.LessThan(1e-4f));
            Assert.That(math.distance(end.StringHand, (float3)to.StringHand), Is.LessThan(1e-4f));
        }

        [Test]
        public void PhaseOf_GivesEveryBowPhaseItsOwnMotion()
        {
            BowMotionData motion = new BowMotionData(
                new BowPhaseMotion(), new BowPhaseMotion(), new BowPhaseMotion(), new BowPhaseMotion()
            );

            Assert.That(BowMotion.PhaseOf(motion, CombatActionPhase.Draw), Is.SameAs(motion.Draw));
            Assert.That(BowMotion.PhaseOf(motion, CombatActionPhase.Hold), Is.SameAs(motion.Hold));
            Assert.That(BowMotion.PhaseOf(motion, CombatActionPhase.Release), Is.SameAs(motion.Release));
            Assert.That(BowMotion.PhaseOf(motion, CombatActionPhase.Recovery), Is.SameAs(motion.Recovery));
        }

        /// <remarks>
        /// Неизвестная фаза считается отходом: действие уже кончилось, и поза обязана быть
        /// какой-то, а не нулевой в центре персонажа.
        /// </remarks>
        [Test]
        public void PhaseOf_UnknownPhase_FallsBackToRecovery()
        {
            BowMotionData motion = new BowMotionData(
                new BowPhaseMotion(), new BowPhaseMotion(), new BowPhaseMotion(), new BowPhaseMotion()
            );

            Assert.That(BowMotion.PhaseOf(motion, CombatActionPhase.Windup), Is.SameAs(motion.Recovery));
        }

        [Test]
        public void WithAimPitch_Zero_KeepsThePose()
        {
            BowSample sample = new BowSample(
                new float3(0f, 1.2f, 0.6f), new float3(0.4f, 1.05f, 0.1f), math.up(), 0f, 0f, 0f, 0f
            );

            BowSample aimed = BowMotion.WithAimPitch(sample, 0f, SCALE);

            Assert.That(math.distance(aimed.BowHand, sample.BowHand), Is.LessThan(1e-5f));
        }

        /// <remarks>
        /// Положительный питч смотрит вниз, значит вынесенная вперёд рука с луком обязана
        /// опуститься, а не подняться. Ошибка знака здесь означает лук, целящийся ровно
        /// в противоположную от прицела сторону.
        /// </remarks>
        [Test]
        public void WithAimPitch_LookingDown_LowersTheBowHand()
        {
            BowSample sample = new BowSample(
                new float3(0f, BowMotion.AIM_PIVOT_HEIGHT, 0.6f), float3.zero, math.up(), 0f, 0f, 0f, 0f
            );

            BowSample aimed = BowMotion.WithAimPitch(sample, math.radians(30f), SCALE);

            Assert.That(aimed.BowHand.y, Is.LessThan(sample.BowHand.y));

            // Поза поворачивается целиком, поэтому у лука, целящего вниз, верх уходит вперёд.
            Assert.That(aimed.BowUp.z, Is.GreaterThan(0f), "ось лука не наклонилась вслед за взглядом");
            float3 pivot = new float3(0f, BowMotion.AIM_PIVOT_HEIGHT * SCALE, 0f);
            float3 expectedNock = pivot
                + math.mul(quaternion.RotateX(math.radians(30f)), BowMotion.ArrowNock(sample) - pivot);

            Assert.That(math.distance(BowMotion.ArrowNock(aimed), expectedNock), Is.LessThan(1e-4f),
                "хвост стрелы и тянущая кисть не повернулись вслед за взглядом"
            );
        }

        [Test]
        public void ArrowNock_PutsArrowThroughTheMiddleOfTheBow()
        {
            BowSample sample = new BowSample(
                new float3(0.54f, 1.22f, 0.55f),
                new float3(0.4f, 1.05f, 0.06f),
                math.up(),
                -10f,
                0f,
                0f,
                0f
            );

            float3 aim = BowMotion.AimDirection(sample);
            float3 fromNockToBow = sample.BowHand - BowMotion.ArrowNock(sample);

            Assert.That(math.length(math.cross(fromNockToBow, aim)), Is.LessThan(1e-4f),
                "стрела не проходит через середину лука"
            );
            Assert.That(math.dot(fromNockToBow, aim), Is.GreaterThan(0f), "стрела направлена от лука назад");
            Assert.That(math.length(fromNockToBow), Is.EqualTo(BowMotion.DrawLength(sample)).Within(1e-4f));
        }

        [Test]
        public void Asset_BowHasAnimationWithMotion()
        {
            BowWeaponDefinition bow = LoadBow();

            Assert.That(LoadPresentation().TryGetBow(bow, out BowAnimation animation), Is.True, "у лука нет ответа отображения");
            Assert.That(animation.HasMotion, Is.True, "поза лука без движения");
        }

        /// <remarks>
        /// Кисти у персонажа — отдельные кубики, и заехавшая в грудь кисть видна сразу.
        /// Голова при этом шириной 0.75 м, поэтому тянущая рука уходит не к щеке, а ниже,
        /// вдоль корпуса: иначе она обязана была бы пройти сквозь голову.
        /// </remarks>
        [Test]
        public void Asset_HandsStayOutOfTheBody()
        {
            BowMotionData motion = LoadBowMotion();

            for (int index = 0; index < PHASES.Length; index++)
            {
                float worst = 0f;

                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    worst = math.max(
                        worst,
                        BowMotion.BodyPenetration(
                            BowMotion.Evaluate(motion, PHASES[index], (float)sample / SAMPLES),
                            SCALE
                        )
                    );
                }

                Assert.That(worst, Is.LessThan(ALLOWED_PENETRATION), PHASES[index] + ": кисть в теле");
            }
        }

        /// <remarks>
        /// Натяжение обязано быть видно: кисти расходятся, пока лук тянут. Без этой проверки
        /// поза может «натягивать» лук, не двигая руками вовсе.
        /// </remarks>
        [Test]
        public void Asset_DrawPullsTheStringBack()
        {
            BowMotionData motion = LoadBowMotion();

            float start = BowMotion.DrawLength(BowMotion.Evaluate(motion, CombatActionPhase.Draw, 0f));
            float full = BowMotion.DrawLength(BowMotion.Evaluate(motion, CombatActionPhase.Draw, 1f));

            Assert.That(full, Is.GreaterThan(start + 0.2f), "натяжение не читается");
        }

        /// <remarks>
        /// Знак здесь задаёт сторону наклона вокруг собственной оси лука. Положительный
        /// наклон разворачивал верхнее плечо в неверную сторону относительно головы.
        /// </remarks>
        [Test]
        public void Asset_FullDrawTiltsBowTowardNegativeLocalZ()
        {
            BowMotionData motion = LoadBowMotion();

            Assert.That(motion.Draw.To.BowRollDegrees, Is.LessThan(0f));
            Assert.That(motion.Hold.From.BowRollDegrees, Is.LessThan(0f));
            Assert.That(motion.Hold.To.BowRollDegrees, Is.LessThan(0f));
            Assert.That(motion.Release.From.BowRollDegrees, Is.LessThan(0f));
        }

        /// <remarks>
        /// Тетиву тянут в плоскости лука, поэтому лук обязан довернуться на тянущую кисть.
        /// В стойке кисти сомкнуты, и доворачивать не на что: там лук смотрит вперёд.
        /// </remarks>
        [Test]
        public void Asset_BowTurnsFromCharacterTowardAimOnlyWhileDrawn()
        {
            BowMotionData motion = LoadBowMotion();

            float3 guard = BowMotion.AimDirection(BowMotion.Evaluate(motion, CombatActionPhase.Draw, 0f));
            float3 full = BowMotion.AimDirection(BowMotion.Evaluate(motion, CombatActionPhase.Draw, 1f));

            Assert.That(math.abs(math.degrees(math.atan2(guard.x, guard.z))), Is.LessThan(5f), "в стойке лук уже развёрнут");
            Assert.That(math.degrees(math.atan2(full.x, full.z)), Is.GreaterThan(2f),
                "линия стрелы не довернулась от персонажа к центру прицела"
            );
        }

        [Test]
        public void Asset_BowHandStaysInFrontOfTheBody()
        {
            BowMotionData motion = LoadBowMotion();

            for (int index = 0; index < PHASES.Length; index++)
            {
                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    float3 hand = BowMotion.Evaluate(motion, PHASES[index], (float)sample / SAMPLES).BowHand;

                    Assert.That(hand.z, Is.GreaterThan(MIN_BOW_HAND_FORWARD), PHASES[index] + ": лук ушёл за корпус");
                }
            }
        }

        [Test]
        public void Asset_BowHandNeverPassesItsSideLimit()
        {
            BowMotionData motion = LoadBowMotion();

            for (int index = 0; index < PHASES.Length; index++)
            {
                for (int sample = 0; sample <= SAMPLES; sample++)
                {
                    BowSample pose = BowMotion.Evaluate(motion, PHASES[index], (float)sample / SAMPLES);

                    Assert.That(pose.BowHand.x, Is.LessThanOrEqualTo(MAX_BOW_HAND_HORIZONTAL),
                        PHASES[index] + ": кисть с луком ушла вправо дальше предела"
                    );
                }
            }
        }

        /// <remarks>Эта линия ведёт стрелу от персонажа слева к центру прицела.</remarks>
        [Test]
        public void Asset_StringHandStaysLeftOfTheBowHandAtFullDraw()
        {
            BowSample fullDraw = BowMotion.Evaluate(LoadBowMotion(), CombatActionPhase.Draw, 1f);

            Assert.That(BowMotion.ArrowNock(fullDraw).x, Is.LessThan(fullDraw.BowHand.x - 0.02f),
                "на полном натяжении правая кисть должна оставаться левее левой"
            );
        }

        /// <remarks>Тянущая кисть следует за хвостом стрелы и не должна уезжать от авторской точки.</remarks>
        [Test]
        public void Asset_StringHandKeepsItsAuthoredSidePosition()
        {
            BowMotionData motion = LoadBowMotion();
            BowSample fullDraw = BowMotion.Evaluate(motion, CombatActionPhase.Draw, 1f);

            Assert.That(BowMotion.ArrowNock(fullDraw).x, Is.EqualTo(motion.Draw.To.StringHand.x).Within(0.03f),
                "фактическая правая кисть уехала от авторской точки"
            );
        }

        /// <remarks>
        /// Конец отхода — ровно начало натяжения: следующий выстрел начинается из той же позы,
        /// в которой кончился прошлый, и на повторе не видно скачка.
        /// </remarks>
        [Test]
        public void Asset_RecoveryReturnsToTheStartOfTheDraw()
        {
            BowMotionData motion = LoadBowMotion();

            BowSample end = BowMotion.Evaluate(motion, CombatActionPhase.Recovery, 1f);
            BowSample start = BowMotion.Evaluate(motion, CombatActionPhase.Draw, 0f);

            Assert.That(math.distance(end.BowHand, start.BowHand), Is.LessThan(0.01f));
            Assert.That(math.distance(end.StringHand, start.StringHand), Is.LessThan(0.01f));
        }

        private static BowMotionData LoadBowMotion()
        {
            LoadPresentation().TryGetBow(LoadBow(), out BowAnimation animation);

            return animation.Motion;
        }

        private static BowWeaponDefinition LoadBow()
        {
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(combat, Is.Not.Null, "боевой каталог не найден");

            return combat.Definitions.BowWeaponById(BOW_WEAPON_ID);
        }

        private static ActionPresentationCatalog LoadPresentation()
        {
            ActionPresentationCatalog presentation =
                AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);

            Assert.That(presentation, Is.Not.Null, "каталог отображения не найден");

            return presentation;
        }
    }
}
