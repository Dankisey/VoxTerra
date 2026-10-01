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
            "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";

        [Test]
        public void Deduplicator_PredictedThenAuthoritative_PresentsOnce()
        {
            CombatFeedbackDeduplicator deduplicator = new CombatFeedbackDeduplicator();
            CombatFeedbackMessage message = Message(canMatchPrediction: true);

            Assert.That(deduplicator.Decide(message), Is.EqualTo(CombatFeedbackDecision.Present));
            Assert.That(deduplicator.Decide(message), Is.EqualTo(CombatFeedbackDecision.Skip));
        }

        /// <remarks>
        /// Предсказание могло не знать свежего бафа: множители едут зрителю с задержкой сети.
        /// Подтверждение с другим числом не рисует второе попадание, а правит уже показанную цифру.
        /// </remarks>
        [Test]
        public void Deduplicator_AuthoritativeWithDifferentAmount_CorrectsTheShownNumberOnce()
        {
            CombatFeedbackDeduplicator deduplicator = new CombatFeedbackDeduplicator();

            Assert.That(deduplicator.Decide(Message(amount: 20f)), Is.EqualTo(CombatFeedbackDecision.Present));
            Assert.That(deduplicator.Decide(Message(amount: 31.2f)), Is.EqualTo(CombatFeedbackDecision.CorrectAmount));
            Assert.That(deduplicator.Decide(Message(amount: 31.2f)), Is.EqualTo(CombatFeedbackDecision.Skip));
        }

        [Test]
        public void Deduplicator_DifferentTargetOrEffect_RemainsDistinct()
        {
            CombatFeedbackDeduplicator deduplicator = new CombatFeedbackDeduplicator();

            Assert.That(deduplicator.Decide(Message(targetNetworkId: 2u)), Is.EqualTo(CombatFeedbackDecision.Present));
            Assert.That(deduplicator.Decide(Message(targetNetworkId: 3u)), Is.EqualTo(CombatFeedbackDecision.Present));
            Assert.That(deduplicator.Decide(Message(targetNetworkId: 3u, effectId: 1)), Is.EqualTo(CombatFeedbackDecision.Present));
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
                deduplicator.Decide(Message(sourceKind: CombatSourceKind.Action)),
                Is.EqualTo(CombatFeedbackDecision.Present)
            );
            Assert.That(
                deduplicator.Decide(Message(sourceKind: CombatSourceKind.Projectile)),
                Is.EqualTo(CombatFeedbackDecision.Present)
            );
        }

        [Test]
        public void Deduplicator_NonPredictedPeriodicDamage_IsNeverCollapsed()
        {
            CombatFeedbackDeduplicator deduplicator = new CombatFeedbackDeduplicator();
            CombatFeedbackMessage message = Message(canMatchPrediction: false);

            Assert.That(deduplicator.Decide(message), Is.EqualTo(CombatFeedbackDecision.Present));
            Assert.That(deduplicator.Decide(message), Is.EqualTo(CombatFeedbackDecision.Present));
        }

        [Test]
        public void PresentationCatalog_RealAsset_HasUsableFeedbackTiming()
        {
            ActionPresentationCatalog catalog =
                AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);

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
            CombatSourceKind sourceKind = CombatSourceKind.Action,
            float amount = 12f
        )
        {
            return new CombatFeedbackMessage(
                1u,
                targetNetworkId,
                sourceKind,
                1,
                effectId,
                45u,
                amount,
                new Vector3(1f, 2f, 3f),
                Vector3.forward,
                canMatchPrediction
            );
        }
    }
}
