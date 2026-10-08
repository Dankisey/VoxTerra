using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Сторона лука у стрелы снята с настоящей позы полного натяжения и не разошлась с ней.</summary>
    /// <remarks>
    /// Стрела вылетает из груди плюс <see cref="ProjectileDefinition.LaunchOffset"/>; видимая стрела лежит между
    /// кистями (<c>CharacterView.VisibleLaunchPoint</c>). Поменял позу лука — запусти этот тест: сообщение
    /// покажет новые числа для <c>Arrow.asset</c> (поле <c>_launchOffset</c>) и <c>CombatCatalogDefaults</c>.
    /// Поза авторится горизонтальной в осях персонажа штатного роста, поэтому её оси и есть оси прицела.
    /// </remarks>
    [TestFixture]
    public sealed class BowLaunchOffsetMeasurementTests
    {
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string ARROW_PATH = "Assets/_Project/Settings/Combat/Projectiles/Arrow.asset";
        private const ushort BOW_WEAPON_ID = 2;
        private const ushort ARROW_ID = 1;
        private const float BETWEEN_HANDS = 0.5f;
        private const float FULL_DRAW = 0f;

        /// <summary>Расхождение, которое уже видно глазом на вылете стрелы из кистей.</summary>
        private const float MAX_DIFFERENCE = 0.005f;

        /// <summary>Середина кистей в начале удержания — на полном натяжении — от точки груди штатного персонажа.</summary>
        public static float3 MeasureBowSide(BowMotionData motion)
        {
            BowSample fullDraw = BowMotion.Evaluate(motion, CombatActionPhase.Hold, FULL_DRAW);
            float3 nock = BowMotion.ArrowNock(fullDraw);
            float3 betweenHands = math.lerp(fullDraw.BowHand, nock, BETWEEN_HANDS);
            float3 chest = ProjectileLaunchPoint.AtChestOf(float3.zero, CharacterRigConstants.SHAPE_HEIGHT);

            return betweenHands - chest;
        }

        [Test]
        public void ArrowAsset_LaunchOffsetMatchesTheFullDrawBowPose()
        {
            ProjectileDefinition arrow = AssetDatabase.LoadAssetAtPath<ProjectileDefinition>(ARROW_PATH);

            Assert.That(arrow, Is.Not.Null, "ассет стрелы не найден");
            AssertMatches(arrow.LaunchOffset, "Arrow.asset");
        }

        [Test]
        public void Defaults_LaunchOffsetMatchesTheFullDrawBowPose()
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();

            try
            {
                catalog.ApplyM5BaselineForAuthoring();
                AssertMatches(catalog.Definitions.ProjectileById(ARROW_ID).LaunchOffset, "CombatCatalogDefaults");
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        private static void AssertMatches(float3 offset, string owner)
        {
            float3 measured = MeasureBowSide(LoadBowMotion());
            float difference = math.distance(offset, measured);
            string measuredText = measured.x.ToString("F4") + ", " + measured.y.ToString("F4") + ", " + measured.z.ToString("F4");
            TestContext.WriteLine("Сторона лука по позе: (" + measuredText + ")");

            Assert.That(
                difference,
                Is.LessThan(MAX_DIFFERENCE),
                owner + ": сторона лука " + offset + ", а поза даёт (" + measuredText + ") — перенеси числа в Arrow.asset и CombatCatalogDefaults"
            );
        }

        private static BowMotionData LoadBowMotion()
        {
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(presentation, Is.Not.Null, "каталог отображения не найден");
            Assert.That(combat, Is.Not.Null, "боевой каталог не найден");

            BowWeaponDefinition bow = combat.Definitions.BowWeaponById(BOW_WEAPON_ID);
            bool hasBow = presentation.TryGetBow(bow, out BowAnimation animation);

            Assert.That(hasBow, Is.True, "у лука нет позы");

            return animation.Motion;
        }
    }
}
