using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class WolfTailPoseTests
    {
        private const byte WOLF_RACE_ID = 3;
        private const int SETTLE_TICKS = 60;
        private const int TRANSITION_FRAMES = 120;
        private const float SHAPE_RADIUS = 0.4f;
        private const float GROUND_TOLERANCE = 0.001f;
        private const byte BUSHY_TAIL_INDEX = 1;
        private const float ACCEPTED_BUSHY_GROUND_OVERLAP = 0.014f;

        [TestCase((byte)0, (byte)0)]
        [TestCase((byte)0, (byte)1)]
        [TestCase((byte)1, (byte)0)]
        [TestCase((byte)1, (byte)1)]
        public void StaggerSeat_RespectsAcceptedTailGroundClearanceDuringEntryAndExit(byte gender, byte feature)
        {
            using (HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround()))
            {
                stand.AssembleBody(new AppearanceSet(WOLF_RACE_ID).WithGender(gender).WithFeature(feature));
                stand.RunTicks(SETTLE_TICKS, StandStill, null);
                Transform tail = stand.Pose.Rig.BoneOf(CreatureBone.Tail);
                MeshFilter[] meshes = tail.GetComponentsInChildren<MeshFilter>();
                Assert.That(meshes, Is.Not.Empty);

                float acceptedOverlap = feature == BUSHY_TAIL_INDEX ? ACCEPTED_BUSHY_GROUND_OVERLAP : 0f;
                CheckTransition(stand, meshes, true, acceptedOverlap);
                CheckTransition(stand, meshes, false, acceptedOverlap);
            }
        }

        private void CheckTransition(HumanoidPoseStand stand, MeshFilter[] meshes, bool isSeated, float acceptedOverlap)
        {
            for (int frame = 0; frame < TRANSITION_FRAMES; frame++)
            {
                stand.RunFrame((uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    input.IsStaggered = isSeated;
                }, null);

                foreach (MeshFilter mesh in meshes)
                {
                    foreach (Vector3 vertex in mesh.sharedMesh.vertices)
                    {
                        float height = mesh.transform.TransformPoint(vertex).y;
                        Assert.That(height, Is.GreaterThanOrEqualTo(-acceptedOverlap - GROUND_TOLERANCE),
                            "Tail exceeds accepted ground overlap at frame " + frame + ", seated: " + isSeated);
                    }
                }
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
