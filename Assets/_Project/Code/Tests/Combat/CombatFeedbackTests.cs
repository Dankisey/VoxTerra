using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatFeedbackTests
    {
        private const string PRESENTATION_CATALOG_PATH =
            "Assets/_Project/Settings/Combat/CombatPresentationCatalog.asset";

        [Test]
        public void Deduplicator_PredictedThenAuthoritative_PresentsOnce()
        {
            CombatFeedbackDeduplicator deduplicator = new CombatFeedbackDeduplicator();
            CombatFeedbackMessage message = Message(canMatchPrediction: true);

            Assert.That(deduplicator.ShouldPresent(message), Is.True);
            Assert.That(deduplicator.ShouldPresent(message), Is.False);
        }

        [Test]
        public void Deduplicator_DifferentTargetOrEffect_RemainsDistinct()
        {
            CombatFeedbackDeduplicator deduplicator = new CombatFeedbackDeduplicator();

            Assert.That(deduplicator.ShouldPresent(Message(targetNetworkId: 2u)), Is.True);
            Assert.That(deduplicator.ShouldPresent(Message(targetNetworkId: 3u)), Is.True);
            Assert.That(deduplicator.ShouldPresent(Message(targetNetworkId: 3u, effectId: 1)), Is.True);
        }

        /// <remarks>
        /// Номера действий и снарядов живут в разных пространствах и пересекаются: у катаны
        /// и у стрелы это одна и та же единица. Без вида источника попадание стрелой в тот же
        /// тик по той же цели схлопнулось бы с ударом катаны и не показалось бы вовсе.
        /// </remarks>
        [Test]
        public void Deduplicator_SameIdFromActionAndProjectile_RemainsDistinct()
        {
            CombatFeedbackDeduplicator deduplicator = new CombatFeedbackDeduplicator();

            Assert.That(
                deduplicator.ShouldPresent(Message(sourceKind: CombatSourceKind.Action)),
                Is.True);
            Assert.That(
                deduplicator.ShouldPresent(Message(sourceKind: CombatSourceKind.Projectile)),
                Is.True);
        }

        [Test]
        public void Deduplicator_NonPredictedPeriodicDamage_IsNeverCollapsed()
        {
            CombatFeedbackDeduplicator deduplicator = new CombatFeedbackDeduplicator();
            CombatFeedbackMessage message = Message(canMatchPrediction: false);

            Assert.That(deduplicator.ShouldPresent(message), Is.True);
            Assert.That(deduplicator.ShouldPresent(message), Is.True);
        }

        [Test]
        public void PresentationCatalog_RealAsset_HasUsableFeedbackTiming()
        {
            CombatPresentationCatalog catalog =
                AssetDatabase.LoadAssetAtPath<CombatPresentationCatalog>(PRESENTATION_CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Feedback, Is.Not.Null);
            Assert.That(catalog.Feedback.HitStopSeconds, Is.EqualTo(0.05f).Within(0.001f));
            Assert.That(catalog.Feedback.CameraKickDegrees, Is.EqualTo(1.75f).Within(0.001f));
            Assert.That(catalog.Feedback.CameraKickSeconds, Is.EqualTo(0.14f).Within(0.001f));
            Assert.That(catalog.Feedback.DamageNumberLifetimeSeconds, Is.EqualTo(0.9f).Within(0.001f));
            Assert.That(catalog.Feedback.ReactionSeconds, Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(catalog.Feedback.FlashPeak, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void CharacterShader_HasDamageFlashProperties()
        {
            Shader shader = Shader.Find("CubePG/Character Vertex Color");

            Assert.That(shader, Is.Not.Null);

            Material material = new Material(shader);

            try
            {
                Assert.That(material.HasProperty("_DamageFlash"), Is.True);
                Assert.That(material.HasProperty("_DamageFlashColor"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        private static CombatFeedbackMessage Message(
            uint targetNetworkId = 2u,
            ushort effectId = 0,
            bool canMatchPrediction = true,
            CombatSourceKind sourceKind = CombatSourceKind.Action)
        {
            return new CombatFeedbackMessage(
                1u,
                targetNetworkId,
                sourceKind,
                1,
                effectId,
                45u,
                12f,
                new Vector3(1f, 2f, 3f),
                Vector3.forward,
                canMatchPrediction);
        }
    }
}
