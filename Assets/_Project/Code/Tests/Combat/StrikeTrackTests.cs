using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class StrikeTrackTests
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
                if (animation.HasMotion == false || ActionTrackPoses.TryGetDrivenFoot(animation.Track, out PosePart drivenFoot) == false)
                    continue;

                foreach (CombatActionPhase phase in PHASE_ORDER)
                {
                    for (int index = 0; index <= SAMPLES; index++)
                    {
                        float3 foot = ActionTrackPoses.SampleStrike(animation.Track, phase, (float)index / SAMPLES)[(int)drivenFoot].Point;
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
            PosePartSample previous = default(PosePartSample);
            string previousName = null;

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                CombatActionDefinition action = katana.StrikeActionAt(index);

                StrikeAnimation animation = StrikeOf(presentation, katana, index);
                Assert.That(animation.HasMotion, Is.True, "Удар " + index + " остался без движения");

                foreach (CombatActionPhase phase in PHASE_ORDER)
                {
                    string name = "удар " + (index + 1) + ", " + phase;

                    if (previous.IsPosed)
                        AssertSamePose(previous, StartOf(animation, phase), previousName + " -> " + name);

                    previous = EndOf(animation, phase);
                    previousName = name;
                }
            }

            // Связка начинается заново: замах первого удара обязан стартовать там, где кончился последний.
            StrikeAnimation first = StrikeOf(presentation, katana, 0);
            AssertSamePose(previous, StartOf(first, CombatActionPhase.Windup), previousName + " -> связка заново");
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

                blades[index] = EndOf(animation, CombatActionPhase.Finish).WeaponDirection;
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

                PoseTrackPhase finish = ActionTrackPoses.StrikePhaseOf(animation.Track, CombatActionPhase.Finish);

                if (animation.SheathesOnFinish)
                {
                    Assert.That(
                        finish.HoldShare,
                        Is.GreaterThan(MIN_SHEATHE_HOLD_SHARE),
                        "Поза " + animation.name + ": ното начинается раньше, чем поза успевает постоять"
                    );

                    continue;
                }

                PosePartSample from = StartOf(animation, CombatActionPhase.Finish);
                PosePartSample to = EndOf(animation, CombatActionPhase.Finish);
                float hand = math.distance(from.Point, to.Point);
                float blade = DegreesBetween(from.WeaponDirection, to.WeaponDirection);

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

                float heldTicks = action.FinishTicks * ActionTrackPoses.StrikePhaseOf(animation.Track, CombatActionPhase.Finish).HoldShare;

                Assert.That(heldTicks, Is.GreaterThan(MIN_SHEATHE_HOLD_TICKS), "удар " + (index + 1) + ": поза стоит слишком мало");
            }
        }

        [Test]
        public void Asset_FirstStrikeEndsHighWithTheBladeUp()
        {
            ActionPresentationCatalog presentation = LoadPresentation();

            StrikeAnimation animation = FirstKatanaStrike(presentation);

            PosePartSample finish = EndOf(animation, CombatActionPhase.Finish);
            PosePartSample start = StartOf(animation, CombatActionPhase.Windup);

            Assert.That(finish.Point.y, Is.GreaterThan(start.Point.y + 0.3f), "первый удар кончается не выше, чем начался");
            Assert.That(finish.WeaponDirection.y, Is.GreaterThan(0.95f), "катана в финальной позе не смотрит вверх");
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

            PosePartSample guard = StartOf(first, CombatActionPhase.Windup);
            IReadOnlyList<AbilityDefinition> abilities = combat.Definitions.Abilities;

            for (int index = 0; index < abilities.Count; index++)
            {
                AbilityDefinition ability = abilities[index];

                StrikeAnimation animation = StrikeOf(presentation, ability);

                string name = "способность " + ability.Id;

                AssertSamePose(guard, StartOf(animation, CombatActionPhase.Windup), name + ": вход в способность");
                AssertSamePose(EndOf(animation, CombatActionPhase.Windup), StartOf(animation, CombatActionPhase.Active), name + ", замах -> активная");
                AssertSamePose(EndOf(animation, CombatActionPhase.Active), StartOf(animation, CombatActionPhase.Recovery), name + ", активная -> отход");
                AssertSamePose(EndOf(animation, CombatActionPhase.Recovery), guard, name + ": выход из способности");
                AssertSamePose(EndOf(animation, CombatActionPhase.Recovery), StartOf(animation, CombatActionPhase.Finish), name + ", отход -> фиксация");
                AssertSamePose(StartOf(animation, CombatActionPhase.Finish), EndOf(animation, CombatActionPhase.Finish), name + ", фиксация");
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
            Assert.That(ActionTrackPoses.PosesFreeHand(animation.Track), Is.True, "вторая кисть не придерживает лезвие");

            for (int index = 0; index <= SAMPLES; index++)
            {
                PosePartSample[] samples = ActionTrackPoses.SampleStrike(animation.Track, CombatActionPhase.Active, (float)index / SAMPLES);
                PosePartSample hand = samples[(int)PosePart.WeaponHand];
                PosePartSample freeHand = samples[(int)PosePart.FreeHand];
                string where = "парирование, t=" + (float)index / SAMPLES;

                Assert.That(math.abs(hand.WeaponDirection.y), Is.LessThan(0.2f), where + ": клинок не горизонтален");
                Assert.That(math.abs(hand.WeaponDirection.x), Is.GreaterThan(0.9f), where + ": клинок не лежит поперёк");
                Assert.That(hand.Point.z, Is.GreaterThan(0.3f), where + ": кисть с рукоятью не вынесена вперёд");
                Assert.That(freeHand.Point.z, Is.GreaterThan(0.3f), where + ": вторая кисть не вынесена вперёд");
                Assert.That(
                    DistanceToBlade(hand, freeHand.Point),
                    Is.LessThan(0.12f),
                    where + ": вторая кисть не лежит на лезвии"
                );
            }
        }

        private static float DistanceToBlade(in PosePartSample hand, float3 point)
        {
            float3 blade = ActionTrackPoses.TipOf(hand) - hand.Point;
            float length = math.lengthsq(blade);

            if (length < math.EPSILON)
                return math.distance(point, hand.Point);

            float t = math.saturate(math.dot(point - hand.Point, blade) / length);

            return math.distance(point, hand.Point + blade * t);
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

                if (animation.HasMotion == false || ActionTrackPoses.HasDrivenFoot(animation.Track) == false)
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

        private static void AssertSamePose(in PosePartSample left, in PosePartSample right, string where)
        {
            Assert.That(
                math.distance(left.Point, right.Point),
                Is.LessThan(MAX_CHAIN_HAND_GAP),
                where + ": кисть прыгает между фазами"
            );

            float degrees = DegreesBetween(left.WeaponDirection, right.WeaponDirection);

            Assert.That(degrees, Is.LessThan(MAX_CHAIN_BLADE_DEGREES), where + ": клинок прыгает между фазами");
        }

        /// <summary>Ведущая кисть в начале фазы — её ключ «от».</summary>
        private static PosePartSample StartOf(StrikeAnimation animation, CombatActionPhase phase)
        {
            return ActionTrackPoses.SampleStrike(animation.Track, phase, 0f)[(int)PosePart.WeaponHand];
        }

        /// <summary>Ведущая кисть в конце фазы — её ключ «до».</summary>
        private static PosePartSample EndOf(StrikeAnimation animation, CombatActionPhase phase)
        {
            return ActionTrackPoses.SampleStrike(animation.Track, phase, 1f)[(int)PosePart.WeaponHand];
        }

        private static float DegreesBetween(float3 left, float3 right)
        {
            return math.degrees(math.acos(math.clamp(math.dot(left, right), -1f, 1f)));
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
                bool hasDrivenFoot = ActionTrackPoses.TryGetDrivenFoot(animation.Track, out PosePart drivenFoot);

                for (int index = 0; index <= SAMPLES; index++)
                {
                    PosePartSample[] samples = ActionTrackPoses.SampleStrike(animation.Track, CombatActionPhase.Active, (float)index / SAMPLES);
                    float3 point = hasDrivenFoot
                        ? samples[(int)drivenFoot].Point
                        : ActionTrackPoses.TipOf(samples[(int)PosePart.WeaponHand]);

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

                if (hasDrivenFoot == false)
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

                float reach = ForwardTipReachInActivePhaseOf(animation.Track);
                float coneRadius = StrikeVolumeFinder.Find(action).Radius;

                Assert.That(
                    coneRadius,
                    Is.EqualTo(reach).Within(0.06f),
                    "Удар " + index + ": конус " + coneRadius + " против досягаемости " + reach
                );
            }
        }

        private static float ForwardTipReachInActivePhaseOf(PoseTrack track)
        {
            float reach = 0f;

            for (int index = 0; index <= SAMPLES; index++)
            {
                PosePartSample[] samples = ActionTrackPoses.SampleStrike(track, CombatActionPhase.Active, (float)index / SAMPLES);
                float3 tip = ActionTrackPoses.TipOf(samples[(int)PosePart.WeaponHand]);

                if (tip.z <= 0f || math.abs(math.degrees(math.atan2(tip.x, tip.z))) > 60f)
                    continue;

                reach = math.max(reach, math.length(new float2(tip.x, tip.z)));
            }

            return reach;
        }

        /// <remarks>
        /// Только удары игрока: числа тестов — тело человека. Удар существа играет его собственное тело,
        /// его проверяют на настоящей модели (<c>TrollPresentationTests</c>).
        /// </remarks>
        private static IEnumerable<StrikeAnimation> AllStrikes(ActionPresentationCatalog presentation)
        {
            CombatCatalog combat = LoadCombat();

            for (int index = 0; index < presentation.Actions.Count; index++)
            {
                ActionPresentation entry = presentation.Actions[index];
                bool isPlayerStrike = entry?.Pose is StrikeAnimation && IsPlayerAction(combat, entry.Action);

                if (isPlayerStrike)
                    yield return (StrikeAnimation)entry.Pose;
            }
        }

        private static bool IsPlayerAction(CombatCatalog combat, CombatActionDefinition action)
        {
            if (action is AbilityDefinition)
                return true;

            foreach (WeaponDefinition weapon in combat.Definitions.Weapons)
            {
                if (weapon is MeleeWeaponDefinition melee == false)
                    continue;

                for (int index = 0; index < melee.Strikes.Count; index++)
                {
                    if (melee.StrikeActionAt(index) == action)
                        return true;
                }
            }

            return false;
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
                float depth = ActionTrackPoses.StrikePenetration(
                    ActionTrackPoses.SampleStrike(animation.Track, phase, t),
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
