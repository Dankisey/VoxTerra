using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.UI.Menu.ServerList;
using _Project.Code.Tests.UI.Screens;
using NUnit.Framework;

namespace _Project.Code.Tests.UI.Menu.ServerList
{
    [TestFixture]
    public sealed class ServerListViewModelTests
    {
        private const string FIRST_NAME = "Home";
        private const string FIRST_ADDRESS = "26.12.0.5";
        private const ushort FIRST_PORT = 7770;
        private const string SECOND_NAME = "Friend";
        private const string SECOND_ADDRESS = "26.12.0.9";
        private const ushort SECOND_PORT = 7771;
        private const int FIRST = 0;
        private const int SECOND = 1;

        private TemporaryProfileFolder _folder;
        private SavedServerStore _servers;
        private RecordingSessionControl _session;
        private ServerListViewModel _viewModel;

        [SetUp]
        public void SetUp()
        {
            _folder = new TemporaryProfileFolder();
            _servers = _folder.CreateServerList();
            _servers.Add(new SavedServer(FIRST_NAME, FIRST_ADDRESS, FIRST_PORT));
            _servers.Add(new SavedServer(SECOND_NAME, SECOND_ADDRESS, SECOND_PORT));
            _session = new RecordingSessionControl();
            _viewModel = new ServerListViewModel(_servers, new ServerAddressParser(), _session);
        }

        [TearDown]
        public void TearDown()
        {
            _viewModel.Dispose();
            _folder.Dispose();
        }

        [Test]
        public void NewList_ShowsEveryServerWithNothingSelected()
        {
            Assert.That(_viewModel.Rows.CurrentValue.Count, Is.EqualTo(2));
            Assert.That(_viewModel.Rows.CurrentValue[FIRST], Is.EqualTo(FIRST_NAME + "\n" + FIRST_ADDRESS + ":" + FIRST_PORT));
            Assert.That(_viewModel.HasSelection.CurrentValue, Is.False);
        }

        [Test]
        public void Select_MakesServerActionsAvailable()
        {
            _viewModel.Select(SECOND);

            Assert.That(_viewModel.HasSelection.CurrentValue, Is.True);
            Assert.That(_viewModel.SelectedIndex.CurrentValue, Is.EqualTo(SECOND));
        }

        [Test]
        public void Select_DoesNotJoin()
        {
            _viewModel.Select(SECOND);

            Assert.That(_session.JoinCount, Is.Zero);
            Assert.That(_viewModel.IsJoining.CurrentValue, Is.False);
        }

        [Test]
        public void JoinServerAt_JoinsThatServer()
        {
            _viewModel.JoinServerAt(SECOND);

            Assert.That(_session.JoinCount, Is.EqualTo(1));
            Assert.That(_session.JoinedAddress, Is.EqualTo(SECOND_ADDRESS));
            Assert.That(_session.JoinedPort, Is.EqualTo(SECOND_PORT));
            Assert.That(_viewModel.IsJoining.CurrentValue, Is.True);
        }

        [Test]
        public void JoinWithoutSelection_DoesNothing()
        {
            _viewModel.JoinIfSelected();

            Assert.That(_session.JoinCount, Is.Zero);
            Assert.That(_viewModel.IsJoining.CurrentValue, Is.False);
        }

        [Test]
        public void RemoveWithoutSelection_KeepsEveryServer()
        {
            bool hasQuestion = _viewModel.TryGetRemoveQuestion(out _);
            _viewModel.RemoveIfSelected();

            Assert.That(hasQuestion, Is.False);
            Assert.That(_servers.Servers.Count, Is.EqualTo(2));
        }

        [Test]
        public void RemoveSelected_AsksByNameThenRemovesThatServer()
        {
            _viewModel.Select(FIRST);

            bool hasQuestion = _viewModel.TryGetRemoveQuestion(out string question);
            _viewModel.RemoveIfSelected();

            Assert.That(hasQuestion, Is.True);
            Assert.That(question, Does.Contain(FIRST_NAME));
            Assert.That(_servers.Servers.Count, Is.EqualTo(1));
            Assert.That(_servers.Servers[FIRST].Name, Is.EqualTo(SECOND_NAME));
        }

        [Test]
        public void ChangedServerList_RebuildsRowsAndClearsSelection()
        {
            _viewModel.Select(FIRST);

            _servers.Add(new SavedServer("Third", "26.12.0.10", FIRST_PORT));

            Assert.That(_viewModel.Rows.CurrentValue.Count, Is.EqualTo(3));
            Assert.That(_viewModel.HasSelection.CurrentValue, Is.False);
        }
    }
}
