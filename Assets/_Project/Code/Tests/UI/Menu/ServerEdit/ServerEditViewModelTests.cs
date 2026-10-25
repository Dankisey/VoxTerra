using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.UI.Menu.ServerEdit;
using _Project.Code.Shared.Net.Session;
using _Project.Code.Tests.UI.Screens;
using NUnit.Framework;

namespace _Project.Code.Tests.UI.Menu.ServerEdit
{
    [TestFixture]
    public sealed class ServerEditViewModelTests
    {
        private const string DEFAULT_NAME = "VoxTerra server";
        private const string NAME = "Home";
        private const string ADDRESS = "26.12.0.5";
        private const string ADDRESS_WITH_PORT = "26.12.0.5:7771";
        private const ushort PORT = 7771;
        private const string INVALID_ADDRESS = "26.12.0.5:port";
        private const int FIRST = 0;

        private TemporaryProfileFolder _folder;
        private SavedServerStore _servers;
        private ServerEditViewModel _viewModel;

        [SetUp]
        public void SetUp()
        {
            _folder = new TemporaryProfileFolder();
            _servers = _folder.CreateServerList();
            _viewModel = new ServerEditViewModel(_servers, new ServerAddressParser());
        }

        [TearDown]
        public void TearDown()
        {
            _folder.Dispose();
        }

        [Test]
        public void NewServer_StartsWithDefaultNameAndEmptyAddress()
        {
            _viewModel.BeginNewServer();

            Assert.That(_viewModel.Title.CurrentValue, Is.EqualTo("Add server"));
            Assert.That(_viewModel.Name.Value, Is.EqualTo(DEFAULT_NAME));
            Assert.That(_viewModel.Address.Value, Is.Empty);
        }

        [Test]
        public void InvalidAddress_ShowsErrorAndSavesNothing()
        {
            _viewModel.BeginNewServer();
            _viewModel.Address.Value = INVALID_ADDRESS;

            bool isSaved = _viewModel.TrySave();

            Assert.That(isSaved, Is.False);
            Assert.That(_viewModel.Error.CurrentValue, Is.EqualTo(ServerAddressParser.INVALID_ADDRESS_TEXT));
            Assert.That(_servers.Servers, Is.Empty);
        }

        [Test]
        public void NewServerWithEmptyName_IsSavedWithDefaultName()
        {
            _viewModel.BeginNewServer();
            _viewModel.Name.Value = "  ";
            _viewModel.Address.Value = ADDRESS;

            bool isSaved = _viewModel.TrySave();

            Assert.That(isSaved, Is.True);
            Assert.That(_servers.Servers[FIRST].Name, Is.EqualTo(DEFAULT_NAME));
            Assert.That(_servers.Servers[FIRST].Port, Is.EqualTo(SessionLimits.DEFAULT_PORT));
        }

        [Test]
        public void EditedServer_ReplacesTheSameEntry()
        {
            _servers.Add(new SavedServer("Old", ADDRESS, SessionLimits.DEFAULT_PORT));
            _viewModel.BeginEdit(FIRST);
            _viewModel.Name.Value = NAME;
            _viewModel.Address.Value = ADDRESS_WITH_PORT;

            bool isSaved = _viewModel.TrySave();

            Assert.That(isSaved, Is.True);
            Assert.That(_servers.Servers.Count, Is.EqualTo(1));
            Assert.That(_servers.Servers[FIRST].Name, Is.EqualTo(NAME));
            Assert.That(_servers.Servers[FIRST].Port, Is.EqualTo(PORT));
        }

        [Test]
        public void BeginEdit_FillsTheFieldsAndClearsTheError()
        {
            _servers.Add(new SavedServer(NAME, ADDRESS, PORT));
            _viewModel.BeginNewServer();
            _viewModel.Address.Value = INVALID_ADDRESS;
            _viewModel.TrySave();

            _viewModel.BeginEdit(FIRST);

            Assert.That(_viewModel.Title.CurrentValue, Is.EqualTo("Edit server"));
            Assert.That(_viewModel.Name.Value, Is.EqualTo(NAME));
            Assert.That(_viewModel.Address.Value, Is.EqualTo(ADDRESS_WITH_PORT));
            Assert.That(_viewModel.Error.CurrentValue, Is.Empty);
        }
    }
}
