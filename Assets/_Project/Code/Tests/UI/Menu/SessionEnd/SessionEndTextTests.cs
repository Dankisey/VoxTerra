using System;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.Menu.SessionEnd;
using NUnit.Framework;
using EndedSession = _Project.Code.Client.Meta.Session.SessionEnd;

namespace _Project.Code.Tests.UI.Menu.SessionEnd
{
    [TestFixture]
    public sealed class SessionEndTextTests
    {
        private const string LOCAL_BUILD_VERSION = "1.0";

        private readonly SessionEndText _texts = new();

        [Test]
        public void EveryReasonExceptNoneAndLeft_HasText()
        {
            foreach (SessionEndReason reason in Enum.GetValues(typeof(SessionEndReason)))
            {
                bool isSilent = reason == SessionEndReason.None || reason == SessionEndReason.Left;
                string text = _texts.Describe(new EndedSession(reason), LOCAL_BUILD_VERSION);

                Assert.That(text.Length > 0, Is.EqualTo(isSilent == false), $"Reason {reason}: \"{text}\"");
            }
        }

        [Test]
        public void LocalConnectionFailed_PointsAtThisComputer()
        {
            string text = _texts.Describe(new EndedSession(SessionEndReason.LocalConnectionFailed), LOCAL_BUILD_VERSION);

            Assert.That(text, Is.EqualTo("Could not open a network connection on this PC. See the log."));
        }

        [Test]
        public void StartError_IsGeneralAndDoesNotBlameThePort()
        {
            string text = _texts.Describe(new EndedSession(SessionEndReason.StartError), LOCAL_BUILD_VERSION);

            Assert.That(text, Is.EqualTo("Could not start the session. See the log."));
        }

        [Test]
        public void StartFailed_KeepsTheServerPortText()
        {
            string text = _texts.Describe(new EndedSession(SessionEndReason.StartFailed), LOCAL_BUILD_VERSION);

            Assert.That(text, Is.EqualTo("The server could not start. Is the port already in use?"));
        }
    }
}
