using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Net.Messages;
using FishNet.Serializing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Признак слабого места проходит от попадания до цифры над целью.</summary>
    [TestFixture]
    public sealed class WeakSpotFeedbackTests
    {
        private const uint SOURCE_ID = 3u;
        private const uint TARGET_ID = 9u;
        private const ushort DEFINITION_ID = 10;
        private const uint TICK = 50u;
        private const uint BATCH_ID = 1u;

        [TestCase(1.5f, true)]
        [TestCase(1f, false)]
        public void WeakSpot_IsAMultiplierAboveOne(float zoneMultiplier, bool expected)
        {
            Assert.That(BodyHitbox.IsWeakSpot(zoneMultiplier), Is.EqualTo(expected));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DamageRequest_KeepsTheWeakSpotOfItsContext(bool isAtWeakSpot)
        {
            Contexts contexts = new Contexts();
            CombatEffectContext context = new CombatEffectContext(
                SOURCE_ID,
                CombatSourceKind.Action,
                DEFINITION_ID,
                BATCH_ID,
                TICK,
                1.5f,
                float3.zero,
                new float3(0f, 0f, 1f)
            )
                .WithWeakSpot(isAtWeakSpot);

            CombatEffectEmitter.Emit(contexts.game, new CombatCatalogData(), new CombatEffectData[] { new DamageCombatEffectData(10f, null) }, context, TARGET_ID);

            GameEntity[] requests = contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();
            Assert.That(requests.Length, Is.EqualTo(1));
            Assert.That(requests[0].isDamageAtWeakSpot, Is.EqualTo(isAtWeakSpot));
            Assert.That(requests[0].damageRequest.Amount, Is.EqualTo(15f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FeedbackMessage_CarriesTheWeakSpotOverTheNetwork(bool isAtWeakSpot)
        {
            CombatFeedbackMessage message = new CombatFeedbackMessage(
                SOURCE_ID,
                TARGET_ID,
                CombatSourceKind.Action,
                DEFINITION_ID,
                0,
                TICK,
                45f,
                new Vector3(1f, 2f, 3f),
                Vector3.forward,
                true
            )
                .WithWeakSpot(isAtWeakSpot);

            Writer writer = new Writer();
            writer.WriteCombatFeedbackMessage(message);
            ArraySegment<byte> bytes = writer.GetArraySegment();
            CombatFeedbackMessage received = new Reader(bytes, null).ReadCombatFeedbackMessage();

            Assert.That(received.IsAtWeakSpot, Is.EqualTo(isAtWeakSpot));
            Assert.That(received.Amount, Is.EqualTo(message.Amount));
            Assert.That(received.CanMatchPrediction, Is.True);
        }
    }
}
