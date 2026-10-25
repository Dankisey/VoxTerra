using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.UI.Menu.Nickname;
using _Project.Code.Tests.UI.Screens;
using NUnit.Framework;
using R3;

namespace _Project.Code.Tests.UI.Menu.Nickname
{
    [TestFixture]
    public sealed class NicknameViewModelTests
    {
        private const string VALID_NICKNAME = "Builder_7";
        private const string INVALID_NICKNAME = "no";

        private TemporaryProfileFolder _folder;
        private PlayerProfileStore _profile;
        private NicknameViewModel _viewModel;

        [SetUp]
        public void SetUp()
        {
            _folder = new TemporaryProfileFolder();
            _profile = _folder.CreateProfile();
            _viewModel = new NicknameViewModel(_profile);
        }

        [TearDown]
        public void TearDown()
        {
            _folder.Dispose();
        }

        [Test]
        public void Reset_ShowsTheCurrentNickname()
        {
            _viewModel.Reset();

            Assert.That(_viewModel.Nickname.Value, Is.EqualTo(_profile.Nickname.CurrentValue));
            Assert.That(_viewModel.Error.CurrentValue, Is.Empty);
        }

        [Test]
        public void ValidNickname_RenamesTheProfile()
        {
            string shownNickname = string.Empty;
            _profile.Nickname.Subscribe(nickname => shownNickname = nickname);
            _viewModel.Reset();
            _viewModel.Nickname.Value = "  " + VALID_NICKNAME + " ";

            bool isSaved = _viewModel.TrySave();

            Assert.That(isSaved, Is.True);
            Assert.That(_profile.Nickname.CurrentValue, Is.EqualTo(VALID_NICKNAME));
            Assert.That(shownNickname, Is.EqualTo(VALID_NICKNAME));
        }

        [Test]
        public void InvalidNickname_ShowsErrorAndKeepsTheOldOne()
        {
            _viewModel.Reset();
            string oldNickname = _profile.Nickname.CurrentValue;
            _viewModel.Nickname.Value = INVALID_NICKNAME;

            bool isSaved = _viewModel.TrySave();

            Assert.That(isSaved, Is.False);
            Assert.That(_viewModel.Error.CurrentValue, Is.Not.Empty);
            Assert.That(_profile.Nickname.CurrentValue, Is.EqualTo(oldNickname));
        }

        [Test]
        public void ResetAfterError_ClearsTheError()
        {
            _viewModel.Nickname.Value = INVALID_NICKNAME;
            _viewModel.TrySave();

            _viewModel.Reset();

            Assert.That(_viewModel.Error.CurrentValue, Is.Empty);
        }
    }
}
