using System;
using System.Text.RegularExpressions;
using _Project.Code.EntryPoint.Session;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.RuntimeSupport;
using LiteNetLib;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class NetworkConnectionStarterTests
    {
        private const string LOCAL_ADDRESS = "127.0.0.1";
        private const ushort PORT = 7770;
        private const string SOCKET_ERROR_LOG = @"\[Session\] The local client could not open a network socket: System\.InvalidOperationException";

        private readonly NetworkConnectionStarter _starter = new();
        private readonly PreviewObjectCreator _previewObjectCreator = new();
        private Scene _preview;

        [SetUp]
        public void SetUp()
        {
            _preview = EditorSceneManager.NewPreviewScene();
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.ClosePreviewScene(_preview);
        }

        [Test]
        public void LiteNetLibConnect_WithoutStartedSocket_ThrowsInvalidOperation()
        {
            NetManager socket = new NetManager(new EventBasedNetListener(), null, false);

            Assert.Throws<InvalidOperationException>(() => socket.Connect(LOCAL_ADDRESS, PORT, string.Empty));
        }

        [Test]
        public void TryStartClient_WhenTransportCannotOpenSocket_ReturnsFalseAndLogsError()
        {
            SocketFailingTugboat transport = CreateTransport();
            LogAssert.Expect(LogType.Error, new Regex(SOCKET_ERROR_LOG));

            bool hasStarted = _starter.TryStartClient(transport, LOCAL_ADDRESS, PORT);

            Assert.That(hasStarted, Is.False);
        }

        [Test]
        public void TryStartClient_PassesAddressAndPortToTransport()
        {
            SocketFailingTugboat transport = CreateTransport();
            LogAssert.Expect(LogType.Error, new Regex(SOCKET_ERROR_LOG));

            _starter.TryStartClient(transport, LOCAL_ADDRESS, PORT);

            Assert.That(transport.GetClientAddress(), Is.EqualTo(LOCAL_ADDRESS));
            Assert.That(transport.GetPort(), Is.EqualTo(PORT));
        }

        private SocketFailingTugboat CreateTransport()
        {
            return _previewObjectCreator.CreateIn(_preview, () =>
            {
                GameObject root = new GameObject("Socket failing transport");
                root.SetActive(false);

                return root.AddComponent<SocketFailingTugboat>();
            });
        }
    }
}
