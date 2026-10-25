using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class BowLaunchOffsetMeasurementTests
    {
        private const ushort BOW_WEAPON_ID = 2;
        private const ushort ARROW_ID = 1;
        private const float BETWEEN_HANDS = 0.5f;
        private const float FULL_DRAW = 0f;

        private const float MAX_DIFFERENCE = 0.005f;
        private readonly CombatCatalogTestFactory _combatCatalogTestFactory;
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BowLaunchOffsetMeasurementTests()
        {
            _combatCatalogTestFactory = _testComposition.Get<CombatCatalogTestFactory>();
        }

        public float3 MeasureBowSide(PoseTrack track)
        {
            BowSample fullDraw = new AuthoringComposition().Get<ActionTrackPoses>().SampleBow(track, CombatActionPhase.Hold, FULL_DRAW);
            float3 nock = new AuthoringComposition().Get<BowMotion>().ArrowNock(fullDraw);
            float3 betweenHands = math.lerp(fullDraw.BowHand, nock, BETWEEN_HANDS);
            float3 chest = new AuthoringComposition().Get<ProjectileLaunchPoint>().AtChestOf(float3.zero, CharacterRigConstants.SHAPE_HEIGHT);

            return betweenHands - chest;
        }

        [Test]
        public void ArrowAsset_LaunchOffsetMatchesTheFullDrawBowPose()
        {
            ProjectileDefinition arrow = _contentFinder.LoadGameplayAssets().CombatCatalog.Definitions.ProjectileById(ARROW_ID);

            Assert.That(arrow, Is.Not.Null, "Arrow asset not found");
            AssertMatches(arrow.LaunchOffset, "Arrow.asset");
        }

        [Test]
        public void Defaults_LaunchOffsetMatchesTheFullDrawBowPose()
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();

            try
            {
                _combatCatalogTestFactory.ApplyBaseline(catalog);
                AssertMatches(catalog.Definitions.ProjectileById(ARROW_ID).LaunchOffset, "CombatCatalogDefaults");
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        private void AssertMatches(float3 offset, string owner)
        {
            float3 measured = MeasureBowSide(LoadBowTrack());
            float difference = math.distance(offset, measured);
            string measuredText = measured.x.ToString("F4") + ", " + measured.y.ToString("F4") + ", " + measured.z.ToString("F4");
            TestContext.WriteLine("Bow side from pose: (" + measuredText + ")");

            Assert.That(
                difference,
                Is.LessThan(MAX_DIFFERENCE),
                owner + ": bow side " + offset + ", but pose gives (" + measuredText + "); update LaunchOffset in the checked definition"
            );
        }

        private PoseTrack LoadBowTrack()
        {
            ActionPresentationCatalog presentation = _contentFinder.LoadGameplayAssets().ActionPresentationCatalog;
            CombatCatalog combat = _contentFinder.LoadGameplayAssets().CombatCatalog;

            Assert.That(presentation, Is.Not.Null, "Presentation catalog not found");
            Assert.That(combat, Is.Not.Null, "Combat catalog not found");

            BowWeaponDefinition bow = combat.Definitions.BowWeaponById(BOW_WEAPON_ID);
            bool hasBow = presentation.TryGetBow(bow, out BowAnimation animation);

            Assert.That(hasBow, Is.True, "Bow has no pose");

            return animation.Track;
        }
    }
}
