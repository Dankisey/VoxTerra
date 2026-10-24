using System;
using _Project.Code.Shared.Net.Launch;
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
    }
}
