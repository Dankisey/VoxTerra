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
        private const int FIXED_PART_COUNT = 3;
        private const int EXTRA_PART_COUNT = 1;
        private const int SETTLE_TICKS = 60;
        private const float SHAPE_RADIUS = 0.4f;
        private const float GROUND_TOLERANCE = 0.001f;

        [Test]
        public void EveryAcceptedAppearance_PicksTheSameThreeTailParts()
        {
            CharacterPartCatalog catalog = new TestContentFinder().LoadGameplayAssets().CharacterCatalog;
            Assert.That(catalog.TryGetRace(LIZARD_RACE_ID, out CharacterRace race), Is.True);
            Assert.That(race.SkinColors.Length, Is.EqualTo(32));
            Assert.That(race.EyeColors.Length, Is.EqualTo(6));
            AppearancePartPicker picker = new AppearancePartPicker();
            PickedAppearance picked = new PickedAppearance();

            for (byte gender = 0; gender < race.Genders.Length; gender++)
            {
                Assert.That(race.Genders[gender].Faces.Length, Is.EqualTo(2));
                Assert.That(race.Genders[gender].Features.Length, Is.EqualTo(3));
                Assert.That(race.Genders[gender].BodyAttachments.Length, Is.EqualTo(FIXED_PART_COUNT));

                for (byte face = 0; face < 2; face++)
                for (byte feature = 0; feature < 3; feature++)
                for (byte skin = 0; skin < 32; skin++)
                for (byte eye = 0; eye < 6; eye++)
                {
                    AppearanceSet appearance = new AppearanceSet(LIZARD_RACE_ID).WithGender(gender)
                        .WithFace(face).WithFeature(feature).WithSkinColor(skin).WithEyeColor(eye);
                    Assert.That(picker.TryPick(appearance, catalog, picked), Is.True);
                    Assert.That(picked.Attachments.Count, Is.EqualTo(FIXED_PART_COUNT + EXTRA_PART_COUNT));

                    for (int index = 0; index < FIXED_PART_COUNT; index++)
                        Assert.That(picked.Attachments[index], Is.EqualTo(race.Genders[gender].BodyAttachments[index]));
                }
            }

            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithFace(2), catalog, picked), Is.False);
            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithFeature(3), catalog, picked), Is.False);
            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithSkinColor(32), catalog, picked), Is.False);
            Assert.That(picker.TryPick(new AppearanceSet(LIZARD_RACE_ID).WithEyeColor(6), catalog, picked), Is.False);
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
                Assert.That(parts.Length, Is.EqualTo(FIXED_PART_COUNT));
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

        private void StandStill(uint tick, ref HumanoidPoseInput input)
        {
            input.RootRotation = Quaternion.identity;
            input.IsGrounded = true;
            input.Shape = new MovementBody { Radius = SHAPE_RADIUS, Height = CharacterRigConstants.SHAPE_HEIGHT };
        }
    }
}
