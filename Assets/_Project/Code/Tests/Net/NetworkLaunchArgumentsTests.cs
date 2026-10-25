using System;
using _Project.Code.Shared.Net.Launch;
using _Project.Code.Shared.Net.Session;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class NetworkLaunchArgumentsTests
    {
        private const string APPLICATION = "VoxTerra.exe";
        private const string REMOTE_ADDRESS = "example.com";

        private readonly NetworkLaunchArguments _arguments = new NetworkLaunchArguments();

        [Test]
        public void DesktopWithoutMode_WaitsForThePlayer()
        {
            NetworkLaunchRequest request = _arguments.Read(new[] { APPLICATION, "-batchmode" }, false);

            Assert.That(request.Mode, Is.EqualTo(NetworkLaunchMode.None));
        }

        [Test]
        public void HostBeforeConnect_StartsHost()
        {
            NetworkLaunchRequest request = _arguments.Read(new[] { APPLICATION, "-host", "-connect", REMOTE_ADDRESS }, false);

            Assert.That(request.Mode, Is.EqualTo(NetworkLaunchMode.Host));
        }

        [Test]
        public void ConnectBeforeHost_UsesTheRequestedAddress()
        {
            NetworkLaunchRequest request = _arguments.Read(new[] { APPLICATION, "-connect", REMOTE_ADDRESS, "-host" }, false);

            Assert.That(request.Mode, Is.EqualTo(NetworkLaunchMode.Client));
            Assert.That(request.Address, Is.EqualTo(REMOTE_ADDRESS));
        }

        [Test]
        public void ConnectWithoutAddress_UsesLocalhost()
        {
            NetworkLaunchRequest request = _arguments.Read(new[] { APPLICATION, "-connect" }, false);

            Assert.That(request.Mode, Is.EqualTo(NetworkLaunchMode.Client));
            Assert.That(request.Address, Is.EqualTo(NetworkLaunchArguments.LOCAL_ADDRESS));
        }

        [TestCase("-host")]
        [TestCase("-batchmode")]
        [TestCase("")]
        public void OptionAfterConnect_IsNotAnAddress(string nextArgument)
        {
            NetworkLaunchRequest request = _arguments.Read(new[] { APPLICATION, "-connect", nextArgument }, false);

            Assert.That(request.Mode, Is.EqualTo(NetworkLaunchMode.Client));
            Assert.That(request.Address, Is.EqualTo(NetworkLaunchArguments.LOCAL_ADDRESS));
        }

        [Test]
        public void DedicatedWithoutMode_StartsOnlyServer()
        {
            NetworkLaunchRequest request = _arguments.Read(new[] { APPLICATION, "-batchmode" }, true);

            Assert.That(request.Mode, Is.EqualTo(NetworkLaunchMode.Server));
        }

        [TestCase("-host")]
        [TestCase("-connect")]
        public void Dedicated_RejectsClientModes(string mode)
        {
            Assert.Throws<ArgumentException>(() => _arguments.Read(new[] { APPLICATION, mode }, true));
        }

        [Test]
        public void DedicatedWithBothClientModes_RejectsTheRequest()
        {
            Assert.Throws<ArgumentException>(() => _arguments.Read(new[] { APPLICATION, "-host", "-connect" }, true));
        }

        [Test]
        public void WithoutSessionValues_UsesDefaults()
        {
            NetworkLaunchRequest request = _arguments.Read(new[] { APPLICATION, "-host" }, false);

            Assert.That(request.Port, Is.EqualTo(SessionLimits.DEFAULT_PORT));
            Assert.That(request.MaxPlayers, Is.EqualTo(SessionLimits.DEFAULT_MAX_PLAYERS));
            Assert.That(request.SeedText, Is.Null);
        }

        [Test]
        public void DedicatedSessionValues_AreRead()
        {
            string[] arguments = { APPLICATION, "-batchmode", "-port", "7800", "-seed", "-42", "-maxplayers", "16" };

            NetworkLaunchRequest request = _arguments.Read(arguments, true);

            Assert.That(request.Mode, Is.EqualTo(NetworkLaunchMode.Server));
            Assert.That(request.Port, Is.EqualTo((ushort)7800));
            Assert.That(request.SeedText, Is.EqualTo("-42"));
            Assert.That(request.MaxPlayers, Is.EqualTo(16));
        }

        [Test]
        public void ConnectWithPort_KeepsAddressAndPort()
        {
            NetworkLaunchRequest request = _arguments.Read(new[] { APPLICATION, "-connect", REMOTE_ADDRESS, "-port", "7771" }, false);

            Assert.That(request.Address, Is.EqualTo(REMOTE_ADDRESS));
            Assert.That(request.Port, Is.EqualTo((ushort)7771));
        }

        [TestCase("-port", "0")]
        [TestCase("-port", "70000")]
        [TestCase("-port", "-host")]
        [TestCase("-maxplayers", "0")]
        [TestCase("-maxplayers", "33")]
        [TestCase("-seed", "-batchmode")]
        public void InvalidSessionValue_IsRefused(string argument, string value)
        {
            Assert.Throws<ArgumentException>(() => _arguments.Read(new[] { APPLICATION, argument, value }, true));
        }
    }
}
