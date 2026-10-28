using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class LizardTailPoseTests
    {
        private const byte LIZARD_RACE = 4;
        private const int SETTLE_TICKS = 60;
        private const float MIN_ALIGNMENT = 0.97f;
        private const float MIN_REAR_REACH = 0.5f;
        private const float SHAPE_RADIUS = 0.4f;
        private const int TRANSITION_FRAMES = 120;
        private const float MAX_FRAME_TURN = 25f;
        private const float POSITION_TOLERANCE = 0.00001f;

        [TestCase((byte)0, 0f, 0f)]
        [TestCase((byte)1, 0f, 0f)]
        [TestCase((byte)0, 0.25f, 0.3f)]
        [TestCase((byte)1, -0.2f, -0.3f)]
        public void Glide_TailContinuesThePlacedTorsoAxis(byte gender, float pitch, float bank)
        {
            using (HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround()))
            {
                stand.AssembleBody(new AppearanceSet(LIZARD_RACE).WithGender(gender));
                stand.RunTicks(SETTLE_TICKS, (uint tick, ref HumanoidPoseInput input) =>
                {
                    SetBody(ref input);
                    input.RootPosition = Vector3.up * 4f;
                    input.IsGrounded = false;
                    input.Glide = new GlideState { IsOpen = true, Pitch = pitch, Bank = bank };
                }, null);
                Vector3 torso = stand.Pose.Rig.BoneOf(CreatureBone.UpperChest).position
                    - stand.Pose.Rig.BoneOf(CreatureBone.Hips).position;
                MeshFilter[] sections = stand.Pose.Rig.BoneOf(CreatureBone.Tail).GetComponentsInChildren<MeshFilter>();

                foreach (MeshFilter section in sections)
                {
                    Vector3 direction = section.transform.TransformDirection(Vector3.back).normalized;
                    Assert.That(Vector3.Dot(direction, -torso.normalized), Is.GreaterThan(MIN_ALIGNMENT), section.name);
                }
            }
        }

        [TestCase((byte)0)]
        [TestCase((byte)1)]
        public void Seated_TailExtendsBehindTheBodyInsteadOfFoldingIntoIt(byte gender)
        {
            using (HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround()))
            {
                stand.AssembleBody(new AppearanceSet(LIZARD_RACE).WithGender(gender));
                stand.RunTicks(SETTLE_TICKS, (uint tick, ref HumanoidPoseInput input) =>
                {
                    SetBody(ref input);
                    input.IsStaggered = true;
                }, null);
                Transform root = stand.Pose.Rig.BoneOf(CreatureBone.Tail);
                Transform tip = stand.Pose.Rig.BoneOf(CreatureBone.TailTip);
                MeshFilter tipPart = tip.GetComponentInChildren<MeshFilter>();
                Vector3 end = tipPart.transform.TransformPoint(new Vector3(0f, 0f, tipPart.sharedMesh.bounds.min.z));
                Vector3 back = -stand.Pose.Rig.transform.forward;
                Assert.That(Vector3.Dot(end - root.position, back), Is.GreaterThan(MIN_REAR_REACH));
                Assert.That(Vector3.Dot(tipPart.transform.TransformDirection(Vector3.back), back), Is.GreaterThan(MIN_ALIGNMENT));
                MeshFilter torso = System.Array.Find(stand.Root.GetComponentsInChildren<MeshFilter>(), part => part.name.Contains("Torso"));

                foreach (CreatureBone bone in new[] { CreatureBone.TailMiddle, CreatureBone.TailTip })
                {
                    MeshFilter section = stand.Pose.Rig.BoneOf(bone).GetComponentInChildren<MeshFilter>();
                    Vector3 center = section.transform.TransformPoint(section.sharedMesh.bounds.center);
                    Assert.That(torso.sharedMesh.bounds.Contains(torso.transform.InverseTransformPoint(center)), Is.False, section.name);
                }
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SpecialPose_EntersAndReturnsWithoutSnappingOrMovingTheJoints(bool isGliding)
        {
            using (HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround()))
            {
                stand.AssembleBody(new AppearanceSet(LIZARD_RACE));
                stand.RunTicks(SETTLE_TICKS, (uint tick, ref HumanoidPoseInput input) => SetBody(ref input), null);
                Transform root = stand.Pose.Rig.BoneOf(CreatureBone.Tail);
                Transform middle = stand.Pose.Rig.BoneOf(CreatureBone.TailMiddle);
                Transform tip = stand.Pose.Rig.BoneOf(CreatureBone.TailTip);
                Vector3 rootRest = root.localPosition;
                Vector3 middleRest = middle.localPosition;
                Vector3 tipRest = tip.localPosition;
                Quaternion previous = root.rotation;

                for (int frame = 0; frame < TRANSITION_FRAMES * 2; frame++)
                {
                    bool active = frame < TRANSITION_FRAMES;
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) =>
                    {
                        SetBody(ref input);
                        input.IsStaggered = active && isGliding == false;
                        input.Glide = new GlideState { IsOpen = active && isGliding };
                        input.IsGrounded = input.Glide.IsOpen == false;
                    }, null);
                    Assert.That(Quaternion.Angle(previous, root.rotation), Is.LessThan(MAX_FRAME_TURN));
                    Assert.That(middle.localPosition, Is.EqualTo(middleRest));
                    Assert.That(tip.localPosition, Is.EqualTo(tipRest));
                    previous = root.rotation;
                }

                Assert.That(Vector3.Distance(root.localPosition, rootRest), Is.LessThan(POSITION_TOLERANCE));
            }
        }

        private void SetBody(ref HumanoidPoseInput input)
        {
            input.RootRotation = Quaternion.identity;
            input.IsGrounded = true;
            input.Shape = new MovementBody { Radius = SHAPE_RADIUS, Height = CharacterRigConstants.SHAPE_HEIGHT };
        }
    }
}
