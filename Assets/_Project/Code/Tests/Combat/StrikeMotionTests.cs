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
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatPresentationCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        private const ushort KATANA_WEAPON_ID = 1;
        private const int SAMPLES = 120;
        private const float SCALE = 1f;

        /// <summary>Насколько глубоко клинку позволено задеть тело. Это уже незаметно на глаз.</summary>
        private const float ALLOWED_PENETRATION = 0.03f;

        [Test]
        public void Evaluate_StartsAtFromPoseAndEndsAtToPose()
        {
            StrikePhaseMotion phase = new StrikePhaseMotion(
                new StrikePose(new Vector3(0.2f, 1f, 0.3f), Vector3.up),
                new StrikePose(new Vector3(-0.2f, 0.6f, 0.5f), Vector3.forward),
                new Vector3(0f, 0.3f, 0f),
                new Vector3(0f, 0.4f, 0f));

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
                Vector3.zero);
            StrikePhaseMotion bent = new StrikePhaseMotion(
                new StrikePose(from, Vector3.up),
                new StrikePose(to, Vector3.up),
                new Vector3(0f, 0f, 0.5f),
                Vector3.zero);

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
            CombatPresentationCatalog presentation = LoadPresentation();

            for (int index = 0; index < presentation.Cues.Count; index++)
            {
                CombatPresentationCue cue = presentation.Cues[index];

                if (cue.HasMotion == false)
                    continue;

                AssertPhaseIsClear(cue, CombatActionPhase.Windup);
                AssertPhaseIsClear(cue, CombatActionPhase.Active);
                AssertPhaseIsClear(cue, CombatActionPhase.Recovery);
            }
        }

        /// <remarks>
        /// Удар обязан идти <b>перед</b> персонажем: конус попадания смотрит вперёд, и клинок,
        /// уехавший вбок, означает расхождение видимого удара с реальным.
        /// </remarks>
        [Test]
        public void Asset_ActivePhasePointsForward()
        {
            CombatPresentationCatalog presentation = LoadPresentation();

            for (int index = 0; index < presentation.Cues.Count; index++)
            {
                CombatPresentationCue cue = presentation.Cues[index];

                if (cue.HasMotion == false)
                    continue;

                float3 middle = StrikeMotion.TipOf(StrikeMotion.Evaluate(cue.Motion, CombatActionPhase.Active, 0.5f));

                Assert.That(middle.z, Is.GreaterThan(0.8f), "Cue " + cue.Id + ": середина удара не перед персонажем");
                Assert.That(
                    math.abs(math.degrees(math.atan2(middle.x, middle.z))),
                    Is.LessThan(45f),
                    "Cue " + cue.Id + ": середина удара уехала вбок");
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
            CombatPresentationCatalog presentation = LoadPresentation();
            CombatCatalog combat = LoadCombat();
            WeaponDefinition katana = combat.Definitions.WeaponById(KATANA_WEAPON_ID);

            for (int index = 0; index < katana.Actions.Count; index++)
            {
                CombatActionTiming action = katana.Actions[index];

                Assert.That(presentation.TryGetCue(action.CueId, out CombatPresentationCue cue), Is.True);
                Assert.That(cue.HasMotion, Is.True, "Удар " + index + " остался без движения");

                float reach = ReachOf(cue.Motion);

                Assert.That(
                    action.HitShape.Radius,
                    Is.EqualTo(reach).Within(0.06f),
                    "Удар " + index + ": конус " + action.HitShape.Radius + " против досягаемости " + reach);
            }
        }

        /// <summary>Самый дальний вынос кончика вперёд за активную фазу.</summary>
        private static float ReachOf(StrikeMotionData motion)
        {
            float reach = 0f;

            for (int index = 0; index <= SAMPLES; index++)
            {
                float3 tip = StrikeMotion.TipOf(
                    StrikeMotion.Evaluate(motion, CombatActionPhase.Active, (float)index / SAMPLES));

                if (tip.z <= 0f || math.abs(math.degrees(math.atan2(tip.x, tip.z))) > 60f)
                    continue;

                reach = math.max(reach, math.length(new float2(tip.x, tip.z)));
            }

            return reach;
        }

        private static void AssertPhaseIsClear(CombatPresentationCue cue, CombatActionPhase phase)
        {
            float worst = 0f;
            float worstAt = 0f;

            for (int index = 0; index <= SAMPLES; index++)
            {
                float t = (float)index / SAMPLES;
                float depth = StrikeMotion.BodyPenetration(StrikeMotion.Evaluate(cue.Motion, phase, t), SCALE);

                if (depth > worst)
                {
                    worst = depth;
                    worstAt = t;
                }
            }

            Assert.That(
                worst,
                Is.LessThan(ALLOWED_PENETRATION),
                "Cue " + cue.Id + ", фаза " + phase + ": клинок в теле на " + worst + " м при t=" + worstAt);
        }

        private static CombatPresentationCatalog LoadPresentation()
        {
            CombatPresentationCatalog catalog =
                AssetDatabase.LoadAssetAtPath<CombatPresentationCatalog>(PRESENTATION_CATALOG_PATH);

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
