using _Project.Code.Client.Meta.Servers;
using _Project.Code.Shared.Net.Session;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class ServerAddressParserTests
    {
        private readonly ServerAddressParser _parser = new();

        [Test]
        public void AddressWithoutPort_UsesTheDefaultPort()
        {
            Assert.That(_parser.TryParse(" 26.12.0.5 ", out string address, out ushort port), Is.True);
            Assert.That(address, Is.EqualTo("26.12.0.5"));
            Assert.That(port, Is.EqualTo(SessionLimits.DEFAULT_PORT));
        }

        [Test]
        public void AddressWithPort_ReadsThePort()
        {
            Assert.That(_parser.TryParse("my-server.lan:7771", out string address, out ushort port), Is.True);
            Assert.That(address, Is.EqualTo("my-server.lan"));
            Assert.That(port, Is.EqualTo(7771));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase(":7770")]
        [TestCase("26.12.0.5:")]
        [TestCase("26.12.0.5:0")]
        [TestCase("26.12.0.5:70000")]
        [TestCase("26.12.0.5:port")]
        [TestCase("two words")]
        [TestCase("::1")]
        public void BrokenAddress_IsRejected(string text)
        {
            Assert.That(_parser.TryParse(text, out _, out _), Is.False);
        }

        [Test]
        public void FormattedAddress_ParsesBack()
        {
            string text = _parser.Format("192.168.0.7", 7790);

            Assert.That(_parser.TryParse(text, out string address, out ushort port), Is.True);
            Assert.That(address, Is.EqualTo("192.168.0.7"));
            Assert.That(port, Is.EqualTo(7790));
        }
    }
}
