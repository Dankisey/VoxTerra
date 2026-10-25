using System.Globalization;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.GameplayMenus.InviteFriends;
using _Project.Code.Shared.Net.Session;
using _Project.Code.Tests.UI.Screens;
using NUnit.Framework;

namespace _Project.Code.Tests.UI.GameplayMenus.InviteFriends
{
    [TestFixture]
    public sealed class InviteFriendsViewModelTests
    {
        private TestHostedSession _session;
        private InviteFriendsViewModel _viewModel;

        [SetUp]
        public void SetUp()
        {
            _session = new TestHostedSession();
            _viewModel = new InviteFriendsViewModel(_session, new LocalAddressFinder(), new ServerAddressParser());
        }

        [Test]
        public void ToggleOpen_OpensAClosedSession()
        {
            _viewModel.ToggleOpen();

            Assert.That(_session.IsOpen, Is.True);
            Assert.That(_viewModel.IsOpen.CurrentValue, Is.True);
            Assert.That(_viewModel.OpenButtonText.CurrentValue, Is.EqualTo("Open to network: On"));
        }

        [Test]
        public void ToggleOpenTwice_ClosesTheSessionAgain()
        {
            _viewModel.ToggleOpen();
            _viewModel.ToggleOpen();

            Assert.That(_session.IsOpen, Is.False);
            Assert.That(_viewModel.OpenButtonText.CurrentValue, Is.EqualTo("Open to network: Off"));
        }

        [Test]
        public void RaiseLimit_ShowsTheNewLimit()
        {
            bool isRaised = _viewModel.TryRaiseLimit();

            Assert.That(isRaised, Is.True);
            Assert.That(_viewModel.Limit.CurrentValue, Is.EqualTo(LimitText(SessionLimits.DEFAULT_MAX_PLAYERS + 1)));
        }

        [Test]
        public void RaiseLimitAtMaximum_KeepsTheMaximum()
        {
            _session.TryChangeMaxPlayers(SessionLimits.MAX_PLAYERS);

            bool isRaised = _viewModel.TryRaiseLimit();

            Assert.That(isRaised, Is.False);
            Assert.That(_session.MaxPlayers, Is.EqualTo(SessionLimits.MAX_PLAYERS));
            Assert.That(_viewModel.Limit.CurrentValue, Is.EqualTo(LimitText(SessionLimits.MAX_PLAYERS)));
        }

        [Test]
        public void LowerLimitAtMinimum_KeepsTheMinimum()
        {
            _session.TryChangeMaxPlayers(SessionLimits.MIN_PLAYERS);

            bool isLowered = _viewModel.TryLowerLimit();

            Assert.That(isLowered, Is.False);
            Assert.That(_session.MaxPlayers, Is.EqualTo(SessionLimits.MIN_PLAYERS));
            Assert.That(_viewModel.Limit.CurrentValue, Is.EqualTo(LimitText(SessionLimits.MIN_PLAYERS)));
        }

        private string LimitText(int limit)
        {
            return limit.ToString(CultureInfo.InvariantCulture);
        }
    }
}
