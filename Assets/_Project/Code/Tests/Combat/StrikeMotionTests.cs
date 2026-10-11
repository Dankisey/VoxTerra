using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StrikeMotionTests
    {
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        private const ushort KATANA_WEAPON_ID = 1;
        private const int SAMPLES = 120;
        private const float SCALE = 1f;

        /// <summary>Мельче этого задевание тела незаметно на глаз.</summary>
        private const float ALLOWED_PENETRATION = 0.03f;

        private const float MAX_CHAIN_HAND_GAP = 0.01f;
        private const float MAX_CHAIN_BLADE_DEGREES = 1f;

        private const float MAX_FINISH_HAND_DRIFT = 0.05f;
        private const float MAX_FINISH_BLADE_DEGREES = 5f;

        private const ushort FIRST_STRIKE_ANIMATION_ID = 1;

        private const ushort PARRY_ABILITY_ID = 9;

        private const float MIN_FINISH_SPREAD_DEGREES = 30f;

        /// <remarks>
        /// Те же числа, что <c>CharacterProportions</c> выводит из позы покоя арматуры штатного персонажа:
        /// арматуры в edit-mode тесте нет, поэтому они продублированы здесь.
        /// </remarks>
        private const float HIP_HEIGHT = 0.5f;
        private const float LEG_REACH = HIP_HEIGHT * 1.85f;
        private const float FOOT_CLEARANCE = HIP_HEIGHT * 0.35f;

        /// <remarks>
        /// Не единица: конус меряется от центра персонажа, а конечность выходит из плеча или таза.
        /// Точное совпадение у оружия проверяет <see cref="Asset_HitConeMatchesBladeReach"/>.
        /// </remarks>
        private const float MIN_REACH_SHARE = 0.6f;

        private const float MIN_SHEATHE_HOLD_SHARE = 0.25f;
        private const float MIN_SHEATHE_HOLD_TICKS = 9f;

        private static readonly CombatActionPhase[] PHASE_ORDER =
        {
            CombatActionPhase.Windup,
            CombatActionPhase.Active,
            CombatActionPhase.Recovery,
            CombatActionPhase.Finish
        };

        [Test]
        public void Evaluate_StartsAtFromPoseAndEndsAtToPose()
        {
            StrikePhaseMotion phase = new StrikePhaseMotion(
                new StrikePose(new Vector3(0.2f, 1f, 0.3f), Vector3.up),
                new StrikePose(new Vector3(-0.2f, 0.6f, 0.5f), Vector3.forward),
                new Vector3(0f, 0.3f, 0f),
                new Vector3(0f, 0.4f, 0f)
            );

            StrikeSample start = StrikeMotion.EvaluatePhase(phase, 0f);
            StrikeSample end = StrikeMotion.EvaluatePhase(phase, 1f);

            Assert.That(math.distance(start.Hand, new float3(0.2f, 1f, 0.3f)), Is.LessThan(0.001f));
            Assert.That(math.distance(end.Hand, new float3(-0.2f, 0.6f, 0.5f)), Is.LessThan(0.001f));
            Assert.That(math.dot(end.BladeDirection, new float3(0f, 0f, 1f)), Is.GreaterThan(0.999f));
        }

        /// <remarks>Прямая между началом и концом читается как джеб вместо реза.</remarks>
        [Test]
        public void Evaluate_ArcBendsPathAwayFromStraightLine()
        {
            Vector3 from = new Vector3(0.4f, 1.2f, 0f);
            Vector3 to = new Vector3(-0.4f, 0.8f, 0.4f);

            StrikePhaseMotion straight = new StrikePhaseMotion(
                new StrikePose(from, Vector3.up),
                new StrikePose(to, Vector3.up),
                Vector3.zero,
                Vector3.zero
            );
            StrikePhaseMotion bent = new StrikePhaseMotion(
                new StrikePose(from, Vector3.up),
                new StrikePose(to, Vector3.up),
                new Vector3(0f, 0f, 0.5f),
                Vector3.zero
            );

            float3 middleOfStraight = StrikeMotion.EvaluatePhase(straight, 0.5f).Hand;
            float3 middleOfBent = StrikeMotion.EvaluatePhase(bent, 0.5f).Hand;

            Assert.That(math.distance(middleOfStraight, math.lerp((float3)from, (float3)to, 0.5f)), Is.LessThan(0.001f));

            // Смещение задаёт контрольную точку, а середина кривой отходит на половину:
            // у квадратичной Безье середина это P0/4 + P1/2 + P2/4.
            Assert.That(math.distance(middleOfBent, middleOfStraight), Is.EqualTo(0.25f).Within(0.01f));
        }

        [Test]
        public void Asset_BladeNeverEntersBodyAlongWholeStrike()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            HashSet<StrikeAnimation> armed = ArmedStrikes(LoadCombat(), presentation);

            foreach (StrikeAnimation animation in AllStrikes(presentation))
            {
                if (animation.HasMotion == false)
                    continue;

                bool withBlade = armed.Contains(animation);

                AssertPhaseIsClear(animation, CombatActionPhase.Windup, withBlade);
                AssertPhaseIsClear(animation, CombatActionPhase.Active, withBlade);
                AssertPhaseIsClear(animation, CombatActionPhase.Recovery, withBlade);
                AssertPhaseIsClear(animation, CombatActionPhase.Finish, withBlade);
            }
        }

        /// <remarks>
        /// Драйвер и так обрезает ногу, но поза, которая в предел не помещается, рисуется не так, как задумана.
        /// Правила «стопа ниже таза» здесь нет: оно для ходьбы, а пинок законно заходит за таз.
        /// </remarks>
        [Test]
        public void Asset_DrivenFootStaysWithinTheLeg()
        {
            ActionPresentationCatalog presentation = LoadPresentation();

            foreach (StrikeAnimation animation in AllStrikes(presentation))
            {
                if (animation.HasMotion == false || animation.Motion.FootSide == StrikeFootSide.None)
                    continue;

                foreach (CombatActionPhase phase in PHASE_ORDER)
                {
                    for (int index = 0; index <= SAMPLES; index++)
                    {
                        float3 foot = StrikeMotion.Evaluate(animation.Motion, phase, (float)index / SAMPLES).Foot;
                        string where = "Поза " + animation.name + ", " + phase;

                        Assert.That(
                            math.distance(foot, new float3(0f, HIP_HEIGHT, 0f)),
                            Is.LessThanOrEqualTo(LEG_REACH),
                            where + ": стопа ушла от таза дальше длины ноги"
                        );
                    }
                }
            }
        }

        /// <remarks>Расхождение видно на экране прыжком кисти за кадр, и связка перестаёт читаться одним движением.</remarks>
        [Test]
        public void Asset_PhasesChainWithoutJumps()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);
            StrikePose previous = null;
            string previousName = null;

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                CombatActionDefinition action = katana.StrikeActionAt(index);

                StrikeAnimation animation = StrikeOf(presentation, katana, index);
                Assert.That(animation.HasMotion, Is.True, "Удар " + index + " остался без движения");

                foreach (CombatActionPhase phase in PHASE_ORDER)
                {
                    StrikePhaseMotion motion = StrikeMotion.PhaseOf(animation.Motion, phase);
                    string name = "удар " + (index + 1) + ", " + phase;

                    if (previous != null)
                        AssertSamePose(previous, motion.From, previousName + " -> " + name);

                    previous = motion.To;
                    previousName = name;
                }
            }

            // Связка начинается заново: замах первого удара обязан стартовать там, где кончился последний.
            StrikeAnimation first = StrikeOf(presentation, katana, 0);
            AssertSamePose(previous, first.Motion.Windup.From, previousName + " -> связка заново");
        }

        /// <remarks>
        /// Перезапуск связки открыт уже в фиксации последнего удара, а первый начинается из ножен:
        /// не убранный заранее клинок телепортируется в ножны на первом кадре нового замаха.
        /// </remarks>
        [Test]
        public void Asset_OnlyTheLastStrikeSheathesTheBlade()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);
            int last = katana.Strikes.Count - 1;

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                StrikeAnimation animation = StrikeOf(presentation, katana, index);
                Assert.That(animation.SheathesOnFinish, Is.EqualTo(index == last), "удар " + (index + 1) + ": ното не на своём месте");
                Assert.That(animation.DrawsFromSheath, Is.EqualTo(index == 0), "удар " + (index + 1) + ": вынимание не на своём месте");
            }
        }

        /// <remarks>Одинаковые финальные позы превращают связку в три одинаковых взмаха.</remarks>
        [Test]
        public void Asset_EveryStrikeFinishesInItsOwnPose()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);
            float3[] blades = new float3[katana.Strikes.Count];

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                StrikeAnimation animation = StrikeOf(presentation, katana, index);

                blades[index] = animation.Motion.Finish.To.BladeDirection;
            }

            for (int left = 0; left < blades.Length; left++)
            {
                for (int right = left + 1; right < blades.Length; right++)
                {
                    float degrees = math.degrees(math.acos(math.clamp(math.dot(blades[left], blades[right]), -1f, 1f)));

                    Assert.That(
                        degrees,
                        Is.GreaterThan(MIN_FINISH_SPREAD_DEGREES),
                        "удары " + (left + 1) + " и " + (right + 1) + " кончаются одной позой"
                    );
                }
            }
        }

        /// <remarks>
        /// У удара с ното фиксация движется законно; у него проверяется, что поза сперва стоит:
        /// клинок, убранный сразу, гасит удар раньше, чем тот успевает прочитаться.
        /// </remarks>
        [Test]
        public void Asset_FinishHoldsThePoseBeforeAnythingMoves()
        {
            ActionPresentationCatalog presentation = LoadPresentation();

            foreach (StrikeAnimation animation in AllStrikes(presentation))
            {
                if (animation.HasMotion == false)
                    continue;

                StrikePhaseMotion finish = animation.Motion.Finish;

                if (animation.SheathesOnFinish)
                {
                    Assert.That(
                        finish.HoldShare,
                        Is.GreaterThan(MIN_SHEATHE_HOLD_SHARE),
                        "Поза " + animation.name + ": ното начинается раньше, чем поза успевает постоять"
                    );

                    continue;
                }

                float hand = math.distance((float3)finish.From.Hand, (float3)finish.To.Hand);
                float blade = math.degrees(math.acos(math.clamp(
                    math.dot((float3)finish.From.BladeDirection, (float3)finish.To.BladeDirection), -1f, 1f
                )));

                Assert.That(hand, Is.LessThan(MAX_FINISH_HAND_DRIFT), "Поза " + animation.name + ": кисть уехала за фиксацию");
                Assert.That(blade, Is.LessThan(MAX_FINISH_BLADE_DEGREES), "Поза " + animation.name + ": клинок повернулся за фиксацию");
            }
        }

        /// <remarks>Доля стояния проверяется в тиках при длине фиксации из каталога: меньше трети секунды поза не читается.</remarks>
        [Test]
        public void Asset_SheathingStrikeHoldsItsPoseLongEnough()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                CombatActionDefinition action = katana.StrikeActionAt(index);

                StrikeAnimation animation = StrikeOf(presentation, katana, index);

                if (animation.SheathesOnFinish == false)
                    continue;

                float heldTicks = action.FinishTicks * animation.Motion.Finish.HoldShare;

                Assert.That(heldTicks, Is.GreaterThan(MIN_SHEATHE_HOLD_TICKS), "удар " + (index + 1) + ": поза стоит слишком мало");
            }
        }

        [Test]
        public void Asset_FirstStrikeEndsHighWithTheBladeUp()
        {
            ActionPresentationCatalog presentation = LoadPresentation();

            StrikeAnimation animation = FirstKatanaStrike(presentation);

            StrikePose finish = animation.Motion.Finish.To;
            StrikePose start = animation.Motion.Windup.From;

            Assert.That(finish.Hand.y, Is.GreaterThan(start.Hand.y + 0.3f), "первый удар кончается не выше, чем начался");
            Assert.That(finish.BladeDirection.y, Is.GreaterThan(0.95f), "катана в финальной позе не смотрит вверх");
        }

        /// <remarks>
        /// Пустая анимация — тихая ошибка данных: способность игралась бы стойкой, и применение
        /// снаружи не отличалось бы от бездействия.
        /// </remarks>
        [Test]
        public void Asset_EveryAbilityHasItsOwnMotion()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            Assert.That(abilities.Count, Is.GreaterThan(0), "в каталоге нет ни одной способности");

            for (int index = 0; index < abilities.Count; index++)
            {
                AbilityDefinition ability = abilities[index];

                StrikeAnimation animation = StrikeOf(presentation, ability);
                Assert.That(animation.HasMotion, Is.True, "способность " + ability.Id + " осталась без движения");
            }
        }

        /// <remarks>
        /// Иначе кисть прыгает на входе в способность и на выходе: возврат к стойке короткий.
        /// Фиксацию способности никто не играет, но её данные проходят проверку тела, поэтому повторяют конец отхода.
        /// </remarks>
        [Test]
        public void Asset_AbilityStartsAndEndsInTheGuardPose()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();

            StrikeAnimation first = FirstKatanaStrike(presentation);

            StrikePose guard = first.Motion.Windup.From;
            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            for (int index = 0; index < abilities.Count; index++)
            {
                AbilityDefinition ability = abilities[index];

                StrikeAnimation animation = StrikeOf(presentation, ability);

                string name = "способность " + ability.Id;
                StrikeMotionData motion = animation.Motion;

                AssertSamePose(guard, motion.Windup.From, name + ": вход в способность");
                AssertSamePose(motion.Windup.To, motion.Active.From, name + ", замах -> активная");
                AssertSamePose(motion.Active.To, motion.Recovery.From, name + ", активная -> отход");
                AssertSamePose(motion.Recovery.To, guard, name + ": выход из способности");
                AssertSamePose(motion.Recovery.To, motion.Finish.From, name + ", отход -> фиксация");
                AssertSamePose(motion.Finish.From, motion.Finish.To, name + ", фиксация");
            }
        }

        /// <remarks>Проверяется вся активная фаза: это окно парирования, и стойка обязана читаться каждый его тик.</remarks>
        [Test]
        public void Asset_ParryHoldsTheBladeAcrossTheFrontWithBothHands()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            AbilityDefinition parry = LoadCombat().Definitions.AbilityById(PARRY_ABILITY_ID);

            StrikeAnimation animation = StrikeOf(presentation, parry);

            Assert.That(animation.DrawsFromSheath, Is.True, "парирование ловит удар без клинка в руке");
            Assert.That(animation.Motion.UsesOffHand, Is.True, "вторая кисть не придерживает лезвие");

            for (int index = 0; index <= SAMPLES; index++)
            {
                StrikeSample sample = StrikeMotion.Evaluate(
                    animation.Motion,
                    CombatActionPhase.Active,
                    (float)index / SAMPLES
                );
                string where = "парирование, t=" + (float)index / SAMPLES;

                Assert.That(math.abs(sample.BladeDirection.y), Is.LessThan(0.2f), where + ": клинок не горизонтален");
                Assert.That(math.abs(sample.BladeDirection.x), Is.GreaterThan(0.9f), where + ": клинок не лежит поперёк");
                Assert.That(sample.Hand.z, Is.GreaterThan(0.3f), where + ": кисть с рукоятью не вынесена вперёд");
                Assert.That(sample.OffHand.z, Is.GreaterThan(0.3f), where + ": вторая кисть не вынесена вперёд");
                Assert.That(
                    DistanceToBlade(sample, sample.OffHand),
                    Is.LessThan(0.12f),
                    where + ": вторая кисть не лежит на лезвии"
                );
            }
        }

        private static float DistanceToBlade(in StrikeSample sample, float3 point)
        {
            float3 blade = StrikeMotion.TipOf(sample) - sample.Hand;
            float length = math.lengthsq(blade);

            if (length < math.EPSILON)
                return math.distance(point, sample.Hand);

            float t = math.saturate(math.dot(point - sample.Hand, blade) / length);

            return math.distance(point, sample.Hand + blade * t);
        }

        /// <remarks>
        /// Направленный объём метки — дальность выбора цели взглядом, а не вынос руки, поэтому
        /// берутся только удары оружия и способности, которые бьют ведомой ногой.
        /// </remarks>
        private static Dictionary<StrikeAnimation, float> ConeRadiiOfDirectedStrikes(
            CombatCatalog combat,
            ActionPresentationCatalog presentation
        )
        {
            Dictionary<StrikeAnimation, float> strikes = new Dictionary<StrikeAnimation, float>();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
                strikes[StrikeOf(presentation, katana, index)] = StrikeVolumeFinder.Find(katana.StrikeActionAt(index)).Radius;

            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            for (int index = 0; index < abilities.Count; index++)
            {
                AbilityDefinition ability = abilities[index];
                StrikeAnimation animation = StrikeOf(presentation, ability);

                if (animation.HasMotion == false || animation.Motion.FootSide == StrikeFootSide.None)
                    continue;

                if (ability.Instructions[0].Targeting is TargetsInVolumeCombatTargetingData volume && volume.Volume != null)
                    strikes[animation] = volume.Volume.Radius;
            }

            return strikes;
        }

        private static HashSet<StrikeAnimation> ArmedStrikes(CombatCatalog combat, ActionPresentationCatalog presentation)
        {
            HashSet<StrikeAnimation> armed = new HashSet<StrikeAnimation>();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
                armed.Add(StrikeOf(presentation, katana, index));

            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            for (int index = 0; index < abilities.Count; index++)
            {
                StrikeAnimation animation = StrikeOf(presentation, abilities[index]);

                if (animation.DrawsFromSheath)
                    armed.Add(animation);
            }

            return armed;
        }

        private static void AssertSamePose(StrikePose left, StrikePose right, string where)
        {
            Assert.That(
                math.distance((float3)left.Hand, (float3)right.Hand),
                Is.LessThan(MAX_CHAIN_HAND_GAP),
                where + ": кисть прыгает между фазами"
            );

            float degrees = math.degrees(math.acos(math.clamp(
                math.dot((float3)left.BladeDirection, (float3)right.BladeDirection), -1f, 1f
            )));

            Assert.That(degrees, Is.LessThan(MAX_CHAIN_BLADE_DEGREES), where + ": клинок прыгает между фазами");
        }

        /// <remarks>
        /// Клинок, уехавший вбок от конуса, — расхождение видимого удара с реальным. У волны вокруг себя
        /// и лечения передней стороны нет, поэтому берутся только направленные объёмы.
        /// </remarks>
        [Test]
        public void Asset_ActivePhasePointsForward()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            Dictionary<StrikeAnimation, float> directed = ConeRadiiOfDirectedStrikes(LoadCombat(), presentation);

            foreach (KeyValuePair<StrikeAnimation, float> pair in directed)
            {
                StrikeAnimation animation = pair.Key;

                if (animation.HasMotion == false)
                    continue;

                float reach = 0f;

                for (int index = 0; index <= SAMPLES; index++)
                {
                    StrikeSample sample = StrikeMotion.Evaluate(
                        animation.Motion,
                        CombatActionPhase.Active,
                        (float)index / SAMPLES
                    );
                    float3 point = animation.Motion.FootSide == StrikeFootSide.None
                        ? StrikeMotion.TipOf(sample)
                        : sample.Foot;

                    if (point.z <= 0f)
                        continue;

                    if (math.abs(math.degrees(math.atan2(point.x, point.z))) > 45f)
                        continue;

                    reach = math.max(reach, math.length(new float2(point.x, point.z)));
                }

                Assert.That(
                    reach,
                    Is.GreaterThanOrEqualTo(pair.Value * MIN_REACH_SHARE),
                    "Поза " + animation.name + ": удар не уходит вперёд по своему конусу " + pair.Value
                );

                if (animation.Motion.FootSide == StrikeFootSide.None)
                    continue;

                // Нога, торчащая за свой конус, — пинок сквозь цель без урона.
                Assert.That(
                    pair.Value,
                    Is.GreaterThanOrEqualTo(reach),
                    "Поза " + animation.name + ": движение уходит за свой конус " + pair.Value
                );
            }
        }

        /// <remarks>Конус короче — меч проходит сквозь цель без урона; длиннее — цель получает урон от воздуха.</remarks>
        [Test]
        public void Asset_HitConeMatchesBladeReach()
        {
            ActionPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                CombatActionDefinition action = katana.StrikeActionAt(index);

                StrikeAnimation animation = StrikeOf(presentation, katana, index);
                Assert.That(animation.HasMotion, Is.True, "Удар " + index + " остался без движения");

                float reach = ForwardTipReachInActivePhaseOf(animation.Motion);
                float coneRadius = StrikeVolumeFinder.Find(action).Radius;

                Assert.That(
                    coneRadius,
                    Is.EqualTo(reach).Within(0.06f),
                    "Удар " + index + ": конус " + coneRadius + " против досягаемости " + reach
                );
            }
        }

        private static float ForwardTipReachInActivePhaseOf(StrikeMotionData motion)
        {
            float reach = 0f;

            for (int index = 0; index <= SAMPLES; index++)
            {
                float3 tip = StrikeMotion.TipOf(
                    StrikeMotion.Evaluate(motion, CombatActionPhase.Active, (float)index / SAMPLES)
                );

                if (tip.z <= 0f || math.abs(math.degrees(math.atan2(tip.x, tip.z))) > 60f)
                    continue;

                reach = math.max(reach, math.length(new float2(tip.x, tip.z)));
            }

            return reach;
        }

        private static IEnumerable<StrikeAnimation> AllStrikes(ActionPresentationCatalog presentation)
        {
            for (int index = 0; index < presentation.Actions.Count; index++)
            {
                if (presentation.Actions[index]?.Pose is StrikeAnimation strike)
                    yield return strike;
            }
        }

        private static StrikeAnimation StrikeOf(ActionPresentationCatalog presentation, MeleeWeaponDefinition weapon, int comboIndex)
        {
            Assert.That(
                presentation.TryGetStrike(weapon, comboIndex, out StrikeAnimation strike),
                Is.True,
                "у удара " + comboIndex + " нет ответа отображения"
            );

            return strike;
        }

        private static StrikeAnimation StrikeOf(ActionPresentationCatalog presentation, AbilityDefinition ability)
        {
            Assert.That(
                presentation.TryGetAbility(ability, out StrikeAnimation strike),
                Is.True,
                "способность " + ability.Id + ": нет ответа отображения"
            );

            return strike;
        }

        private static StrikeAnimation FirstKatanaStrike(ActionPresentationCatalog presentation)
        {
            return StrikeOf(presentation, LoadCombat().Definitions.MeleeWeaponById(KATANA_WEAPON_ID), 0);
        }

        private static void AssertPhaseIsClear(StrikeAnimation animation, CombatActionPhase phase, bool withBlade)
        {
            float worst = 0f;
            float worstAt = 0f;

            for (int index = 0; index <= SAMPLES; index++)
            {
                float t = (float)index / SAMPLES;
                float depth = StrikeMotion.BodyPenetration(
                    StrikeMotion.Evaluate(animation.Motion, phase, t),
                    SCALE,
                    withBlade
                );

                if (depth > worst)
                {
                    worst = depth;
                    worstAt = t;
                }
            }

            Assert.That(
                worst,
                Is.LessThan(ALLOWED_PENETRATION),
                "Поза " + animation.name + ", фаза " + phase + ": клинок в теле на " + worst + " м при t=" + worstAt
            );
        }

        private static ActionPresentationCatalog LoadPresentation()
        {
            ActionPresentationCatalog catalog =
                AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, PRESENTATION_CATALOG_PATH);

            return catalog;
        }

        private static CombatCatalog LoadCombat()
        {
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, COMBAT_CATALOG_PATH);

            return catalog;
        }
    }
}
