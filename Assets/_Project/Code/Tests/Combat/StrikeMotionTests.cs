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
    /// <summary>
    /// Процедурное движение ударов катаны: правила расчёта и настоящие числа из каталога.
    /// </summary>
    /// <remarks>
    /// Ради этих проверок удары и переехали из клипов в код. Клип задаёт позу только
    /// в ключевых кадрах, между ними Unity интерполирует углы суставов, и траектория клинка
    /// получается какая получится — проверить её можно было только глазами, а чинить
    /// доставлением ключей вслед за замером. Движение, посчитанное кодом, — чистая функция,
    /// и вся траектория целиком проверяется здесь.
    /// </remarks>
    [TestFixture]
    public sealed class StrikeMotionTests
    {
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatAnimationCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        private const ushort KATANA_WEAPON_ID = 1;
        private const int SAMPLES = 120;
        private const float SCALE = 1f;

        /// <summary>Насколько глубоко клинку позволено задеть тело. Это уже незаметно на глаз.</summary>
        private const float ALLOWED_PENETRATION = 0.03f;

        /// <summary>Насколько поза начала фазы может отличаться от позы конца предыдущей.</summary>
        private const float MAX_CHAIN_GAP = 0.01f;
        private const float MAX_CHAIN_BLADE_DEGREES = 1f;

        /// <summary>Сколько позволено «осесть» позе за всю фиксацию.</summary>
        private const float MAX_FINISH_DRIFT = 0.05f;
        private const float MAX_FINISH_BLADE_DEGREES = 5f;

        private const ushort FIRST_STRIKE_ANIMATION_ID = 1;

        /// <summary>Парирование. Единственная способность, которая держит оружие в руке.</summary>
        private const ushort PARRY_ABILITY_ID = 9;

        /// <summary>Насколько финальные позы разных ударов обязаны отличаться.</summary>
        private const float MIN_FINISH_SPREAD_DEGREES = 30f;

        /// <summary>Высота таза, длина ноги и обязательный зазор под тазом у штатного персонажа.</summary>
        /// <remarks>
        /// Те же числа, что выводит <c>CharacterProportions</c> из позы покоя арматуры и долей
        /// настроек: таз на 0.5 м, вылет ноги 1.85 её высоты, зазор 0.35. Арматуры в edit-mode
        /// тесте нет, а правило проверять надо, поэтому числа продублированы здесь.
        /// </remarks>
        private const float HIP_HEIGHT = 0.5f;
        private const float LEG_REACH = HIP_HEIGHT * 1.85f;
        private const float FOOT_CLEARANCE = HIP_HEIGHT * 0.35f;

        /// <summary>Какую долю конуса попадания обязано покрывать видимое движение.</summary>
        /// <remarks>
        /// Не единица, потому что конус меряется от центра персонажа, а конечность выходит
        /// из плеча или таза: требовать полного совпадения значило бы требовать, чтобы нога
        /// росла из середины груди. Точное совпадение проверяется отдельно и только у ударов
        /// оружия, где вынос клинка и есть радиус конуса.
        ///
        /// У телесных способностей совпадения не требуется вовсе — требуется, чтобы конус
        /// был не меньше видимого движения и не больше него в полтора с лишним раза. Так
        /// решено пользователем: цель засчитывается своим объёмом, и конус, обрезанный
        /// по самой стопе, дал бы пинок сквозь стоящего вплотную.
        /// </remarks>
        private const float MIN_REACH_SHARE = 0.6f;

        /// <summary>Сколько фиксации обязано простоять до начала ното.</summary>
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

        /// <remarks>
        /// Дуга обязана уводить траекторию с прямой — прямая между началом и концом и давала
        /// «джеб вместо реза».
        /// </remarks>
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

        /// <remarks>
        /// Главная проверка всего захода: клинок не заходит в тело <b>ни в одной точке</b>
        /// траектории. В клипах это ловилось только глазами и лечилось ключами вслед
        /// за жалобой; здесь движение — функция, и её можно просто прогнать целиком.
        /// </remarks>
        [Test]
        public void Asset_BladeNeverEntersBodyAlongWholeStrike()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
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
        /// Нога — единственная часть тела, которую поза действия забирает у шагателя, и предел
        /// длины ноги обязан держаться и в ней: стопа, ушедшая дальше, отрывается от тела.
        /// Драйвер это ограничение накладывает, но авторская поза, которая в него не
        /// помещается, означает, что нарисовано будет не то, что задумано, — поэтому число
        /// проверяется здесь, а не молча обрезается в кадре.
        ///
        /// <b>Правила «стопа ниже таза» здесь больше нет.</b> Оно про ходьбу и держит шагатель
        /// от поз, в которых нога подламывается под себя; на ударе ногой оно запрещало ровно
        /// то, ради чего удар и рисуют. Снято пользователем 2026-09-05: «пинок не ходьба, тут
        /// за таз заходить можно».
        /// </remarks>
        [Test]
        public void Asset_DrivenFootStaysWithinTheLeg()
        {
            CombatAnimationCatalog presentation = LoadPresentation();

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

        /// <remarks>
        /// <b>Фазы обязаны стыковаться позами, а не «примерно».</b> Конец одной фазы — это
        /// начало следующей, и конец фиксации одного удара — начало замаха следующего:
        /// именно из этого получается связка, которая читается как одно движение, а не как
        /// три отдельных взмаха. Расхождение здесь видно на экране прыжком кисти за кадр,
        /// а в цифрах не видно вовсе — поэтому его и проверяет тест.
        /// </remarks>
        [Test]
        public void Asset_PhasesChainWithoutJumps()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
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

            // Круг обязан замкнуться: после последнего удара связка начинается заново,
            // и если её первый замах стартует не оттуда, где кончился третий удар,
            // перезапуск выглядит рывком.
            StrikeAnimation first = StrikeOf(presentation, katana, 0);
            AssertSamePose(previous, first.Motion.Windup.From, previousName + " -> связка заново");
        }

        /// <remarks>
        /// Последний удар связки убирает клинок сам, и это не косметика: перезапуск связки
        /// открыт уже в его фиксации, а первый удар начинается из ножен. Не убери клинок
        /// заранее — и он телепортируется в ножны на первом же кадре нового замаха.
        /// </remarks>
        [Test]
        public void Asset_OnlyTheLastStrikeSheathesTheBlade()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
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

        /// <remarks>
        /// У каждого удара своя финальная поза, и это требование к рисунку: одинаковые позы
        /// превращают связку в три одинаковых взмаха, а поза «клинок вертикально» после реза
        /// вниз читается как чужая — она не продолжает линию удара.
        /// </remarks>
        [Test]
        public void Asset_EveryStrikeFinishesInItsOwnPose()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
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
        /// Фиксация — это удержание позы, а не ещё одно движение: за неё кисть имеет право
        /// осесть на пару сантиметров, но не уехать. Исключение одно — последний удар связки,
        /// у которого в фиксацию входит ното; там проверяется другое: что поза сперва стоит,
        /// и только потом клинок уезжает в ножны. Убирать сразу нельзя — импакт не успевает
        /// возникнуть, а его уже глушат.
        /// </remarks>
        [Test]
        public void Asset_FinishHoldsThePoseBeforeAnythingMoves()
        {
            CombatAnimationCatalog presentation = LoadPresentation();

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

                Assert.That(hand, Is.LessThan(MAX_FINISH_DRIFT), "Поза " + animation.name + ": кисть уехала за фиксацию");
                Assert.That(blade, Is.LessThan(MAX_FINISH_BLADE_DEGREES), "Поза " + animation.name + ": клинок повернулся за фиксацию");
            }
        }

        /// <remarks>
        /// Доля стояния — это тики, за которые поза читается, а не абстрактное число: при
        /// длине фиксации из каталога она обязана давать хотя бы треть секунды. Меньше —
        /// и удар гасится раньше, чем от него остаётся впечатление.
        /// </remarks>
        [Test]
        public void Asset_SheathingStrikeHoldsItsPoseLongEnough()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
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

        /// <remarks>
        /// Требование к рисунку первого удара, заданное словами: он кончается <b>выше</b>,
        /// чем начинался, и персонаж держит катану вертикально вверх. Числа тут проверяются
        /// не ради самих чисел, а ради того, чтобы правка поз не съела эту позу молча.
        /// </remarks>
        [Test]
        public void Asset_FirstStrikeEndsHighWithTheBladeUp()
        {
            CombatAnimationCatalog presentation = LoadPresentation();

            StrikeAnimation animation = FirstKatanaStrike(presentation);

            StrikePose finish = animation.Motion.Finish.To;
            StrikePose start = animation.Motion.Windup.From;

            Assert.That(finish.Hand.y, Is.GreaterThan(start.Hand.y + 0.3f), "первый удар кончается не выше, чем начался");
            Assert.That(finish.BladeDirection.y, Is.GreaterThan(0.95f), "катана в финальной позе не смотрит вверх");
        }

        /// <remarks>
        /// У способностей рисунка не было вовсе: три временные способности игрались телом
        /// в стойке, и снаружи применение отличалось от бездействия только кулдауном в HUD.
        /// Проверка держит то, что каждая из них осталась с движением: пустая анимация тут снова
        /// был бы тихой ошибкой данных, а не отказом.
        /// </remarks>
        [Test]
        public void Asset_EveryAbilityHasItsOwnMotion()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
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
        /// Способность начинается и кончается <b>боевой стойкой</b> — той же позой, из которой
        /// уходит первый удар связки. Иначе кисть прыгает на входе в способность и на выходе
        /// из неё: между действием и процедурной стойкой лежит короткий возврат, а не пустое
        /// место, и уводить его некуда, если поза кончилась не там, где стойка.
        ///
        /// Фиксации у способности нет: её последняя фаза — отход, и данные фиксации обязаны
        /// просто повторять его конец. Играть их некому, но проверку тела они проходят
        /// наравне со всеми.
        /// </remarks>
        [Test]
        public void Asset_AbilityStartsAndEndsInTheGuardPose()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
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

        /// <remarks>
        /// Требование к рисунку парирования, заданное словами: персонаж держит меч перед собой
        /// <b>горизонтально</b> и придерживает лезвие второй рукой. Из этого видно, чем он
        /// собирается ловить удар, — а из позы, в которой клинок смотрит куда попало, не видно
        /// ничего, и защита выглядит случайной.
        ///
        /// Проверяется вся активная фаза, а не одна поза: это окно парирования целиком, и
        /// стойка обязана означать состояние каждый его тик.
        /// </remarks>
        [Test]
        public void Asset_ParryHoldsTheBladeAcrossTheFrontWithBothHands()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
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

        /// <summary>Насколько точка отстоит от отрезка клинка.</summary>
        private static float DistanceToBlade(in StrikeSample sample, float3 point)
        {
            float3 blade = StrikeMotion.TipOf(sample) - sample.Hand;
            float length = math.lengthsq(blade);

            if (length < math.EPSILON)
                return math.distance(point, sample.Hand);

            float t = math.saturate(math.dot(point - sample.Hand, blade) / length);

            return math.distance(point, sample.Hand + blade * t);
        }

        /// <summary>Позы действий, которые бьют: удар оружия или удар конечностью.</summary>
        /// <remarks>
        /// Направленный объём попадания сам по себе признаком удара не является. У метки он
        /// описывает, как далеко можно выбрать цель взглядом, а не куда выносится рука, —
        /// требовать от неё выноса на двенадцать метров бессмысленно. Поэтому берутся удары
        /// оружия и те способности, которые бьют ведомой ногой.
        /// </remarks>
        private static Dictionary<StrikeAnimation, float> DirectedStrikes(
            CombatCatalog combat,
            CombatAnimationCatalog presentation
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

        /// <summary>Позы, во время которых клинок действительно в руке.</summary>
        /// <remarks>
        /// У ударов оружия он в руке всегда. У способности — только если она сама его вынимает:
        /// связки у способности нет, она начинается из стойки, а в стойке катана лежит
        /// в ножнах. Проверять траекторию невынутого клинка значит проверять то, чего на
        /// экране нет, — и запрещать телесной позе совершенно законные точки кисти.
        /// </remarks>
        private static HashSet<StrikeAnimation> ArmedStrikes(CombatCatalog combat, CombatAnimationCatalog presentation)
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
                Is.LessThan(MAX_CHAIN_GAP),
                where + ": кисть прыгает между фазами"
            );

            float degrees = math.degrees(math.acos(math.clamp(
                math.dot((float3)left.BladeDirection, (float3)right.BladeDirection), -1f, 1f
            )));

            Assert.That(degrees, Is.LessThan(MAX_CHAIN_BLADE_DEGREES), where + ": клинок прыгает между фазами");
        }

        /// <remarks>
        /// Удар обязан идти <b>перед</b> персонажем: конус попадания смотрит вперёд, и клинок,
        /// уехавший вбок, означает расхождение видимого удара с реальным.
        ///
        /// Проверяются только действия с направленным объёмом попадания. У волны вокруг себя
        /// и у лечения передней стороны нет вовсе: требовать от них клинок вперёд значило бы
        /// проверять не совпадение с фигурой попадания, а собственную привычку.
        /// </remarks>
        [Test]
        public void Asset_ActivePhasePointsForward()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
            Dictionary<StrikeAnimation, float> directed = DirectedStrikes(LoadCombat(), presentation);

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

                // У телесной способности конус и видимое движение имеют право разойтись
                // только в одну сторону: накрывать конус обязан больше, чем видно. Нога,
                // торчащая за пределы своего конуса, — это пинок сквозь цель без урона.
                // Оружия это не касается: там совпадение проверяет отдельный тест, и у него
                // есть допуск в обе стороны.
                Assert.That(
                    pair.Value,
                    Is.GreaterThanOrEqualTo(reach),
                    "Поза " + animation.name + ": движение уходит за свой конус " + pair.Value
                );
            }
        }

        /// <remarks>
        /// Радиус конуса попадания обязан отвечать тому, куда реально дотягивается клинок.
        /// Конус короче — меч проходит сквозь цель без урона; длиннее — цель получает урон
        /// от воздуха.
        /// </remarks>
        [Test]
        public void Asset_HitConeMatchesBladeReach()
        {
            CombatAnimationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            MeleeWeaponDefinition katana = combat.Definitions.MeleeWeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Strikes.Count; index++)
            {
                CombatActionDefinition action = katana.StrikeActionAt(index);

                StrikeAnimation animation = StrikeOf(presentation, katana, index);
                Assert.That(animation.HasMotion, Is.True, "Удар " + index + " остался без движения");

                float reach = ReachOf(animation.Motion);
                float coneRadius = StrikeVolumeFinder.Find(action).Radius;

                Assert.That(
                    coneRadius,
                    Is.EqualTo(reach).Within(0.06f),
                    "Удар " + index + ": конус " + coneRadius + " против досягаемости " + reach
                );
            }
        }

        /// <summary>Самый дальний вынос кончика вперёд за активную фазу.</summary>
        private static float ReachOf(StrikeMotionData motion)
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

        /// <summary>Все позы ударов каталога: удары оружия плюс способности.</summary>
        private static IEnumerable<StrikeAnimation> AllStrikes(CombatAnimationCatalog presentation)
        {
            for (int index = 0; index < presentation.Weapons.Count; index++)
            {
                IReadOnlyList<StrikeAnimation> strikes = presentation.Weapons[index].Strikes;

                for (int strike = 0; strike < strikes.Count; strike++)
                {
                    if (strikes[strike] != null)
                        yield return strikes[strike];
                }
            }

            for (int index = 0; index < presentation.Abilities.Count; index++)
            {
                if (presentation.Abilities[index].Animation != null)
                    yield return presentation.Abilities[index].Animation;
            }
        }

        private static StrikeAnimation StrikeOf(CombatAnimationCatalog presentation, MeleeWeaponDefinition weapon, int comboIndex)
        {
            Assert.That(
                presentation.TryGetStrike(weapon, comboIndex, out StrikeAnimation strike),
                Is.True,
                "у удара " + comboIndex + " нет ответа отображения"
            );

            return strike;
        }

        private static StrikeAnimation StrikeOf(CombatAnimationCatalog presentation, AbilityDefinition ability)
        {
            Assert.That(
                presentation.TryGetAbility(ability, out StrikeAnimation strike),
                Is.True,
                "способность " + ability.Id + ": нет ответа отображения"
            );

            return strike;
        }

        private static StrikeAnimation FirstKatanaStrike(CombatAnimationCatalog presentation)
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

        private static CombatAnimationCatalog LoadPresentation()
        {
            CombatAnimationCatalog catalog =
                AssetDatabase.LoadAssetAtPath<CombatAnimationCatalog>(PRESENTATION_CATALOG_PATH);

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
