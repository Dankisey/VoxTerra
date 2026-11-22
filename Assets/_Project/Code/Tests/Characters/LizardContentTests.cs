using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class LizardContentTests
    {
        private const byte LIZARD_RACE_ID = 4;
        private const int EXTRA_COUNT = 4;
        private const int SCALE_COLOR_COUNT = 32;
        private const int EYE_COLOR_COUNT = 32;
        private const int HAIR_COLOR_COUNT = 1;
        private const int CLOTHING_COLOR_COUNT = 8;
        private const int TAIL_PART_COUNT = 1;
        private const int TAIL_SECTION_COUNT = 3;
        private const int EXTRA_PART_COUNT = 1;
        private const int SETTLE_TICKS = 60;
        private const float SHAPE_RADIUS = 0.4f;
        private const float GROUND_TOLERANCE = 0.001f;

        [Test]
        public void Race_HasOneHeadPerGender_FourExtras_AndNoHairColor()
        {
            CharacterRace race = LizardRace(out CharacterPartCatalog catalog);

            Assert.That(race.SkinColors.Length, Is.EqualTo(SCALE_COLOR_COUNT));
            Assert.That(race.EyeColors.Length, Is.EqualTo(EYE_COLOR_COUNT));
            Assert.That(race.HairColors.Length, Is.EqualTo(HAIR_COLOR_COUNT));
            Assert.That(race.ClothingColors.Length, Is.EqualTo(CLOTHING_COLOR_COUNT));
            Assert.That(race.Hairstyles, Is.Empty);
            Assert.That(race.HasHair, Is.False);
            Assert.That(race.HasClothing, Is.True);

            foreach (CharacterGender gender in race.Genders)
            {
                Assert.That(gender.Faces, Is.Empty, gender.Name);
                Assert.That(gender.Features.Length, Is.EqualTo(EXTRA_COUNT), gender.Name);
                Assert.That(System.Array.TrueForAll(gender.Features, option => option.Part != CharacterRaceOption.NO_PART), Is.True, gender.Name);
            }
        }

        [Test]
        public void Tail_IsOnePermanentPart_WithSectionsOnTheChildTailBones()
        {
            CharacterRace race = LizardRace(out CharacterPartCatalog catalog);

            foreach (CharacterGender gender in race.Genders)
            {
                Assert.That(gender.BodyAttachments.Length, Is.EqualTo(TAIL_PART_COUNT), gender.Name);
                Assert.That(catalog.TryGetPart(gender.BodyAttachments[0], out CharacterPart tail), Is.True, gender.Name);
                Assert.That(tail.Bone, Is.EqualTo(CreatureBone.Tail));
                Assert.That(tail.Pieces.Length, Is.EqualTo(TAIL_SECTION_COUNT - 1));
                Assert.That(tail.Pieces[0].Bone, Is.EqualTo(CreatureBone.TailMiddle));
                Assert.That(tail.Pieces[1].Bone, Is.EqualTo(CreatureBone.TailTip));
            }
        }

        [Test]
        public void EveryAcceptedAppearance_PicksTheTailAndOneExtra()
        {
            CharacterRace race = LizardRace(out CharacterPartCatalog catalog);
            AppearancePartPicker picker = new AppearancePartPicker();
            PickedAppearance picked = new PickedAppearance();

            for (byte gender = 0; gender < race.Genders.Length; gender++)
            for (byte feature = 0; feature < EXTRA_COUNT; feature++)
            for (byte skin = 0; skin < SCALE_COLOR_COUNT; skin++)
            for (byte eye = 0; eye < EYE_COLOR_COUNT; eye++)
            {
                AppearanceSet appearance = new AppearanceSet(LIZARD_RACE_ID).WithGender(gender)
                    .WithFeature(feature).WithSkinColor(skin).WithEyeColor(eye);
                Assert.That(picker.TryPick(appearance, catalog, picked), Is.True);
                Assert.That(picked.Attachments.Count, Is.EqualTo(TAIL_PART_COUNT + EXTRA_PART_COUNT));
                Assert.That(picked.Attachments[0], Is.EqualTo(race.Genders[gender].BodyAttachments[0]));
            }

            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithFace(1), catalog, picked), Is.False);
            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithFeature(EXTRA_COUNT), catalog, picked), Is.False);
            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithSkinColor(SCALE_COLOR_COUNT), catalog, picked), Is.False);
            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithEyeColor(EYE_COLOR_COUNT), catalog, picked), Is.False);
            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithHairColor(HAIR_COLOR_COUNT), catalog, picked), Is.False);
            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithClothingColor(CLOTHING_COLOR_COUNT), catalog, picked), Is.False);
        }

        [TestCase((byte)0)]
        [TestCase((byte)1)]
        public void TailChain_IsAttachedAndAboveGroundThroughSeatedTransition(byte gender)
        {
            using (HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround()))
            {
                stand.AssembleBody(new AppearanceSet(LIZARD_RACE_ID).WithGender(gender));
                stand.RunTicks(SETTLE_TICKS, StandStill, null);
                Transform middle = stand.Pose.Rig.BoneOf(CreatureBone.TailMiddle);
                Transform tip = stand.Pose.Rig.BoneOf(CreatureBone.TailTip);
                Assert.That(middle.parent, Is.EqualTo(stand.Pose.Rig.BoneOf(CreatureBone.Tail)));
                Assert.That(tip.parent, Is.EqualTo(middle));
                MeshFilter[] parts = stand.Pose.Rig.BoneOf(CreatureBone.Tail).GetComponentsInChildren<MeshFilter>();
                Assert.That(parts.Length, Is.EqualTo(TAIL_SECTION_COUNT));
                Vector3 middleRest = middle.localPosition;
                Vector3 tipRest = tip.localPosition;

                for (int frame = 0; frame < SETTLE_TICKS * 4; frame++)
                {
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) =>
                    {
                        StandStill(tick, ref input);
                        input.IsStaggered = frame < SETTLE_TICKS * 2;
                    }, null);
                    Assert.That(middle.localPosition, Is.EqualTo(middleRest));
                    Assert.That(tip.localPosition, Is.EqualTo(tipRest));

                    foreach (MeshFilter part in parts)
                    foreach (Vector3 vertex in part.sharedMesh.vertices)
                        Assert.That(part.transform.TransformPoint(vertex).y, Is.GreaterThanOrEqualTo(-GROUND_TOLERANCE));
                }
            }
        }

        [Test]
        public void PermanentAttachment_MustExistAndUseAttachmentSlot()
        {
            using (TestCharacterCatalog content = new TestCharacterCatalog())
            {
                AppearancePartPicker picker = new AppearancePartPicker();
                PickedAppearance picked = new PickedAppearance();
                List<string> errors = new List<string>();
                content.FirstRace.Genders[content.FullFirstRaceAppearance.Gender].WithBodyAttachments(new[] { TestCharacterCatalog.HEAD });
                Assert.That(picker.TryPick(content.FullFirstRaceAppearance, content.Catalog, picked), Is.False);
                Assert.That(new CharacterCatalogValidator().TryValidateRaces(content.Catalog, errors), Is.False);
                content.FirstRace.Genders[content.FullFirstRaceAppearance.Gender].WithBodyAttachments(new byte[] { 255 });
                Assert.That(picker.TryPick(content.FullFirstRaceAppearance, content.Catalog, picked), Is.False);
            }
        }

        private CharacterRace LizardRace(out CharacterPartCatalog catalog)
        {
            catalog = new TestContentFinder().LoadGameplayAssets().CharacterCatalog;
            Assert.That(catalog.TryGetRace(LIZARD_RACE_ID, out CharacterRace race), Is.True);

            return race;
        }

        private void StandStill(uint tick, ref HumanoidPoseInput input)
        {
            input.RootRotation = Quaternion.identity;
            input.IsGrounded = true;
            input.Shape = new MovementBody { Radius = SHAPE_RADIUS, Height = CharacterRigConstants.SHAPE_HEIGHT };
        }
    }
}
