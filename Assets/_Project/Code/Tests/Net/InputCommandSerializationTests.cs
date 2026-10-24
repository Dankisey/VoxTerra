using System;
using _Project.Code.Shared.Net.Input;
using FishNet.Serializing;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class InputCommandSerializationTests
    {
        private const int INPUT_COMMAND_SAMPLE_BYTES = 49;

        [Test]
        public void InputCommand_SurvivesSerialization()
        {
            InputCommand source = new InputCommand(
                123u,
                new float2(-0.25f, 0.75f),
                1.2f,
                -0.4f,
                true,
                PlayerInputButtons.PrimaryAttack | PlayerInputButtons.AbilityOne,
                PlayerInputButtons.Dodge | PlayerInputButtons.AbilityOne,
                180,
                42,
                121u,
                new float3(2.5f, 1.75f, -3.25f),
                new float3(4f, 1.5f, 12.25f),
                7u
            );

            Writer writer = new Writer();
            writer.WriteInputCommand(source);

            ArraySegment<byte> bytes = writer.GetArraySegment();
            Reader reader = new Reader(bytes, null);
            InputCommand received = reader.ReadInputCommand();

            Assert.That(InputCommandSerializer.CompareInputCommand(source, received), Is.True);
            Assert.That(received.CameraPosition, Is.EqualTo(source.CameraPosition));
            Assert.That(received.AimPoint, Is.EqualTo(source.AimPoint));
            Assert.That(received.AimTargetNetworkId, Is.EqualTo(source.AimTargetNetworkId));
            Assert.That(bytes.Count, Is.EqualTo(INPUT_COMMAND_SAMPLE_BYTES));
        }
    }
}
