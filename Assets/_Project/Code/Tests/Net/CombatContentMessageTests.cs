using System;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using FishNet.Serializing;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Net
{
    /// <summary>Боевой hash и параметры прицела обязаны доехать без потери байтов.</summary>
    [TestFixture]
    public sealed class CombatContentMessageTests
    {
        private const ulong HASH = 9876543210123456789UL;

        [Test]
        public void CombatContentMessage_SurvivesSerialization()
        {
            CombatAimParams aim = new CombatAimParams
            {
                MinZoom = 1.5f,
                MaxZoom = 7.5f,
                ShoulderOffset = new Vector3(0.4f, 0.8f, -0.2f),
                PivotOffset = new Vector3(-0.1f, 1.2f, 0.3f),
                CollisionMargin = 0.125f
            };

            CombatContentMessage received = RoundTrip(new CombatContentMessage(HASH, aim));

            Assert.That(received.Hash, Is.EqualTo(HASH));
            Assert.That(received.Aim.MinZoom, Is.EqualTo(aim.MinZoom));
            Assert.That(received.Aim.MaxZoom, Is.EqualTo(aim.MaxZoom));
            Assert.That(received.Aim.ShoulderOffset, Is.EqualTo(aim.ShoulderOffset));
            Assert.That(received.Aim.PivotOffset, Is.EqualTo(aim.PivotOffset));
            Assert.That(received.Aim.CollisionMargin, Is.EqualTo(aim.CollisionMargin));
        }

        [Test]
        public void CombatContentHandshake_MismatchedHashBlocksClient()
        {
            CombatCatalog catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            catalog.ApplyM5BaselineForAuthoring();

            ulong localHash = CombatContentHash.Compute(catalog.Definitions, catalog.Aim);
            CombatContentMessage message = new CombatContentMessage(localHash + 1UL, catalog.Aim);

            try
            {
                Assert.That(CombatContentHandshake.TryValidateClient(catalog, message, out string error), Is.False);
                Assert.That(error, Does.Contain("не совпал"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void ProjectileVisualMessage_SurvivesSerialization()
        {
            ProjectileVisualMessage message = new ProjectileVisualMessage(
                14u,
                91u,
                new Vector3(1.25f, 2.5f, -3.75f),
                new Vector3(-4.5f, 6.25f, 7.5f),
                -9.81f,
                2.75f);

            Writer writer = new Writer();
            writer.WriteProjectileVisualMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            ProjectileVisualMessage received = reader.ReadProjectileVisualMessage();

            Assert.That(received.SourceNetworkId, Is.EqualTo(message.SourceNetworkId));
            Assert.That(received.PredictionKey, Is.EqualTo(message.PredictionKey));
            Assert.That(received.Position, Is.EqualTo(message.Position));
            Assert.That(received.Velocity, Is.EqualTo(message.Velocity));
            Assert.That(received.Gravity, Is.EqualTo(message.Gravity));
            Assert.That(received.LifetimeSeconds, Is.EqualTo(message.LifetimeSeconds));
        }

        [Test]
        public void CombatFeedbackMessage_SurvivesSerialization()
        {
            CombatFeedbackMessage message = new CombatFeedbackMessage(
                14u,
                27u,
                CombatSourceKind.Projectile,
                3,
                2,
                91u,
                18.5f,
                new Vector3(1.25f, 2.5f, -3.75f),
                new Vector3(-0.5f, 0f, 0.75f),
                true);
            Writer writer = new Writer();
            writer.WriteCombatFeedbackMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            CombatFeedbackMessage received = reader.ReadCombatFeedbackMessage();

            Assert.That(received.SourceNetworkId, Is.EqualTo(message.SourceNetworkId));
            Assert.That(received.TargetNetworkId, Is.EqualTo(message.TargetNetworkId));
            Assert.That(received.SourceKind, Is.EqualTo(CombatSourceKind.Projectile));
            Assert.That(received.DefinitionId, Is.EqualTo(message.DefinitionId));
            Assert.That(received.EffectId, Is.EqualTo(message.EffectId));
            Assert.That(received.FeedbackId, Is.EqualTo(message.FeedbackId));
            Assert.That(received.Amount, Is.EqualTo(message.Amount));
            Assert.That(received.Position, Is.EqualTo(message.Position));
            Assert.That(received.Direction, Is.EqualTo(message.Direction));
            Assert.That(received.CanMatchPrediction, Is.True);
        }

        private static CombatContentMessage RoundTrip(CombatContentMessage message)
        {
            Writer writer = new Writer();
            writer.WriteCombatContentMessage(message);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);

            return reader.ReadCombatContentMessage();
        }
    }
}
