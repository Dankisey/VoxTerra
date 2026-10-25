using _Project.Code.Shared.Net.Session;
using _Project.Code.Shared.World;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class SessionTextRulesTests
    {
        private readonly NicknameRules _nicknames = new();
        private readonly WorldSeedTextReader _seeds = new();
        private readonly ProfileIdRules _profileIds = new();

        [TestCase("Bob")]
        [TestCase("Player_0042")]
        [TestCase("Ёжик")]
        [TestCase("abcdefghijklmnop")]
        public void Nickname_FromAllowedSymbols_IsValid(string nickname)
        {
            Assert.That(_nicknames.IsValid(nickname), Is.True);
        }

        [TestCase(null)]
        [TestCase("ab")]
        [TestCase("abcdefghijklmnopq")]
        [TestCase("two words")]
        [TestCase("dash-name")]
        [TestCase("Ångström")]
        public void Nickname_WithWrongLengthOrSymbols_IsInvalid(string nickname)
        {
            Assert.That(_nicknames.IsValid(nickname), Is.False);
        }

        [TestCase("12345", 12345)]
        [TestCase(" -7 ", -7)]
        public void NumberSeed_IsUsedAsIs(string text, int expected)
        {
            Assert.That(_seeds.TryRead(text, out int seed), Is.True);
            Assert.That(seed, Is.EqualTo(expected));
        }

        [Test]
        public void TextSeed_GivesTheSameNumberEveryTime()
        {
            _seeds.TryRead("Green valley", out int first);
            _seeds.TryRead("Green valley", out int second);
            _seeds.TryRead("Green Valley", out int other);

            Assert.That(first, Is.EqualTo(second));
            Assert.That(first, Is.Not.EqualTo(other));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void EmptySeed_AsksForARandomOne(string text)
        {
            Assert.That(_seeds.TryRead(text, out int _), Is.False);
        }

        [Test]
        public void CreatedProfileId_IsValid_AndUnique()
        {
            string first = _profileIds.Create();
            string second = _profileIds.Create();

            Assert.That(_profileIds.IsValid(first), Is.True);
            Assert.That(first, Is.Not.EqualTo(second));
        }
    }
}
