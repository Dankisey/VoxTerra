using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.UI.GameplayMenus.CharacterEditor;
using _Project.Code.Shared.Characters;
using _Project.Code.Tests.Characters;
using _Project.Code.Tests.UI.Screens;
using NUnit.Framework;

namespace _Project.Code.Tests.UI.GameplayMenus
{
    [TestFixture]
    public sealed class AppearanceChoicesTests
    {
        private const int PREVIOUS = -1;
        private const int NEXT = 1;
        private const int RANDOM_ROLLS = 200;
        private const int RANDOM_SEED = 7;

        private readonly AppearancePartPicker _picker = new AppearancePartPicker();
        private readonly PickedAppearance _picked = new PickedAppearance();
        private TestCharacterCatalog _content;
        private AppearanceChoices _choices;

        [SetUp]
        public void SetUp()
        {
            _content = new TestCharacterCatalog();
            _choices = new AppearanceChoices(_content.Catalog);
        }

        [TearDown]
        public void TearDown()
        {
            _content.Dispose();
        }

        [Test]
        public void Step_WrapsAroundBothEnds()
        {
            AppearanceSet first = new AppearanceSet(TestCharacterCatalog.FIRST_RACE);

            AppearanceSet last = _choices.Step(first, AppearanceRow.Hairstyle, PREVIOUS);
            AppearanceSet backToFirst = _choices.Step(last, AppearanceRow.Hairstyle, NEXT);

            Assert.AreEqual(2, last.Hairstyle);
            Assert.AreEqual(0, backToFirst.Hairstyle);
        }

        [Test]
        public void EmptyRow_IsHidden_AndCannotBeStepped()
        {
            AppearanceSet appearance = new AppearanceSet(TestCharacterCatalog.FIRST_RACE).WithGender(1);

            Assert.IsFalse(_choices.IsShown(appearance, AppearanceRow.Feature));
            Assert.IsTrue(_choices.IsShown(appearance, AppearanceRow.Hairstyle));
            Assert.AreEqual(0, _choices.Step(appearance, AppearanceRow.Feature, NEXT).Feature);
        }

        [Test]
        public void RowNames_ComeFromTheRace()
        {
            AppearanceSet appearance = new AppearanceSet(TestCharacterCatalog.FIRST_RACE).WithGender(1).WithHairstyle(1);

            Assert.AreEqual("First", _choices.ValueOf(appearance, AppearanceRow.Race));
            Assert.AreEqual("Female", _choices.ValueOf(appearance, AppearanceRow.Gender));
            Assert.AreEqual("Short", _choices.ValueOf(appearance, AppearanceRow.Hairstyle));
            Assert.AreEqual(_content.FirstRace.HairstyleTitle, _choices.TitleOf(appearance, AppearanceRow.Hairstyle));
        }

        [Test]
        public void ChangingRace_KeepsTheAppearanceInsideTheNewRace()
        {
            AppearanceSet full = _content.FullFirstRaceAppearance;

            AppearanceSet second = _choices.Step(full, AppearanceRow.Race, NEXT);

            Assert.AreEqual(TestCharacterCatalog.SECOND_RACE, second.RaceId);
            Assert.IsTrue(_picker.TryPick(second, _content.Catalog, _picked));
        }

        [Test]
        public void ChangingGender_ResetsAFeatureTheNewGenderLacks()
        {
            AppearanceSet bearded = new AppearanceSet(TestCharacterCatalog.FIRST_RACE).WithFeature(1);

            AppearanceSet female = _choices.Step(bearded, AppearanceRow.Gender, NEXT);

            Assert.AreEqual(1, female.Gender);
            Assert.AreEqual(0, female.Feature);
            Assert.IsFalse(_choices.IsShown(female, AppearanceRow.Feature));
            Assert.IsTrue(_picker.TryPick(female, _content.Catalog, _picked));
        }

        [Test]
        public void ChangingGender_KeepsTheFace_WhenTheNewGenderHasIt()
        {
            CharacterRaceOption[] twoFaces =
            {
                new CharacterRaceOption("Calm", TestCharacterCatalog.FACE),
                new CharacterRaceOption("Bright", TestCharacterCatalog.FACE)
            };

            foreach (CharacterGender gender in _content.FirstRace.Genders)
                gender.WithFaces(twoFaces);

            AppearanceSet bright = new AppearanceSet(TestCharacterCatalog.FIRST_RACE).WithFace(1);

            AppearanceSet female = _choices.Step(bright, AppearanceRow.Gender, NEXT);

            Assert.AreEqual(1, female.Face);
            Assert.AreEqual("Bright", _choices.ValueOf(female, AppearanceRow.Face));
        }

        [Test]
        public void PickColor_OutsideThePalette_ChangesNothing()
        {
            AppearanceSet appearance = new AppearanceSet(TestCharacterCatalog.FIRST_RACE);

            AppearanceSet picked = _choices.WithColor(appearance, AppearancePalette.Clothing, 3);
            AppearanceSet outside = _choices.WithColor(appearance, AppearancePalette.Eyes, 2);

            Assert.AreEqual(3, picked.ClothingColor);
            Assert.IsTrue(outside.SameAs(appearance));
        }

        [Test]
        public void HairAndClothingColors_AreHidden_ForARaceWithoutThem()
        {
            AppearanceSet appearance = new AppearanceSet(TestCharacterCatalog.FIRST_RACE);

            Assert.IsTrue(_choices.IsShown(appearance, AppearancePalette.Hair));
            Assert.IsTrue(_choices.IsShown(appearance, AppearancePalette.Clothing));

            _content.FirstRace.ApplyHairForAuthoring(false);
            _content.FirstRace.ApplyClothingForAuthoring(false);

            Assert.IsFalse(_choices.IsShown(appearance, AppearancePalette.Hair));
            Assert.IsFalse(_choices.IsShown(appearance, AppearancePalette.Clothing));
            Assert.IsTrue(_choices.IsShown(appearance, AppearancePalette.Skin));
            Assert.IsTrue(_choices.IsShown(appearance, AppearancePalette.Eyes));
        }

        [Test]
        public void Random_AlwaysGivesABuildableAppearance()
        {
            System.Random random = new System.Random(RANDOM_SEED);

            for (int roll = 0; roll < RANDOM_ROLLS; roll++)
                Assert.IsTrue(_picker.TryPick(_choices.Random(random), _content.Catalog, _picked), "roll " + roll);
        }

        [Test]
        public void Profile_RemembersTheLastAppearance_AcrossLoads()
        {
            using TemporaryProfileFolder folder = new TemporaryProfileFolder();
            AppearanceSet appearance = _content.FullFirstRaceAppearance;

            folder.CreateProfile().RememberAppearance(appearance);
            PlayerProfileStore reloaded = folder.CreateProfile();

            Assert.IsTrue(reloaded.LastAppearance.SameAs(appearance));
        }
    }
}
