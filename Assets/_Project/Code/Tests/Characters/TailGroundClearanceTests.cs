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
    public sealed class TailGroundClearanceTests
    {
        private const byte WOLF_RACE_ID = 3;
        private const byte LIZARDFOLK_RACE_ID = 4;
        private const byte FLAME_TAIL_INDEX = 0;
        private const byte SHORT_TAIL_INDEX = 1;
        private const float ACCEPTED_SHORT_TAIL_SEAT_OVERLAP = 0.045f;
        private const int SETTLE_TICKS = 60;
        private const int TRANSITION_FRAMES = 120;
        private const int RUN_TICKS = 90;
        private const float TICKS_PER_SECOND = 30f;
        private const float RUN_SPEED = 6f;
        private const float SHAPE_RADIUS = 0.4f;
        private const float GROUND_TOLERANCE = 0.001f;

        private uint? _runStartTick;

        [TestCase(WOLF_RACE_ID, (byte)0, (byte)0)]
        [TestCase(WOLF_RACE_ID, (byte)0, (byte)1)]
        [TestCase(WOLF_RACE_ID, (byte)1, (byte)0)]
        [TestCase(WOLF_RACE_ID, (byte)1, (byte)1)]
        [TestCase(LIZARDFOLK_RACE_ID, (byte)0, (byte)0)]
        [TestCase(LIZARDFOLK_RACE_ID, (byte)1, (byte)0)]
        public void StaggerSeat_KeepsTheTailAboveTheGroundDuringEntryAndExit(byte race, byte gender, byte feature)
        {
            using (HumanoidPoseStand stand = Assembled(race, gender, feature))
            {
                stand.RunTicks(SETTLE_TICKS, StandStill, null);
                MeshFilter[] meshes = TailMeshesOf(stand);

                bool isShortWolfTail = race == WOLF_RACE_ID && feature == SHORT_TAIL_INDEX;
                float acceptedOverlap = isShortWolfTail ? ACCEPTED_SHORT_TAIL_SEAT_OVERLAP : 0f;

                CheckTransition(stand, meshes, true, acceptedOverlap);
                CheckTransition(stand, meshes, false, acceptedOverlap);
            }
        }

        [TestCase(WOLF_RACE_ID, (byte)0, (byte)0)]
        [TestCase(WOLF_RACE_ID, (byte)0, (byte)1)]
        [TestCase(WOLF_RACE_ID, (byte)1, (byte)0)]
        [TestCase(WOLF_RACE_ID, (byte)1, (byte)1)]
        [TestCase(LIZARDFOLK_RACE_ID, (byte)0, (byte)0)]
        [TestCase(LIZARDFOLK_RACE_ID, (byte)1, (byte)0)]
        public void StandingAndRunning_KeepTheRestingTailAboveTheGround(byte race, byte gender, byte feature)
        {
            _runStartTick = null;

            using (HumanoidPoseStand stand = Assembled(race, gender, feature))
            {
                stand.RunTicks(SETTLE_TICKS, StandStill, null);
                MeshFilter[] meshes = TailMeshesOf(stand);
                AssertAboveTheGround(meshes, 0f, "standing");

                for (int tick = 0; tick < RUN_TICKS; tick++)
                {
                    stand.RunFrame(Run, null);
                    AssertAboveTheGround(meshes, 0f, "running, tick " + tick);
                }
            }
        }

        [TestCase((byte)0)]
        [TestCase((byte)1)]
        public void FlameTail_HangsItsSectionsOnTheTailChain(byte gender)
        {
            using (HumanoidPoseStand stand = Assembled(WOLF_RACE_ID, gender, FLAME_TAIL_INDEX))
            {
                Assert.That(stand.Pose.Rig.HasTailChainParts, Is.True);
                Assert.That(stand.Pose.Rig.BoneOf(CreatureBone.TailMiddle).GetComponentsInChildren<MeshFilter>(), Is.Not.Empty);
                Assert.That(stand.Pose.Rig.BoneOf(CreatureBone.TailTip).GetComponentsInChildren<MeshFilter>(), Is.Not.Empty);
            }
        }

        private HumanoidPoseStand Assembled(byte race, byte gender, byte feature)
        {
            HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround());
            stand.AssembleBody(new AppearanceSet(race).WithGender(gender).WithFeature(feature));

            return stand;
        }

        private MeshFilter[] TailMeshesOf(HumanoidPoseStand stand)
        {
            MeshFilter[] meshes = stand.Pose.Rig.BoneOf(CreatureBone.Tail).GetComponentsInChildren<MeshFilter>();
            Assert.That(meshes, Is.Not.Empty);

            return meshes;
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

                AssertAboveTheGround(meshes, acceptedOverlap, "frame " + frame + ", seated: " + isSeated);
            }
        }

        private void AssertAboveTheGround(MeshFilter[] meshes, float acceptedOverlap, string moment)
        {
            foreach (MeshFilter mesh in meshes)
            {
                foreach (Vector3 vertex in mesh.sharedMesh.vertices)
                {
                    float height = mesh.transform.TransformPoint(vertex).y;
                    Assert.That(height, Is.GreaterThanOrEqualTo(-acceptedOverlap - GROUND_TOLERANCE), "Tail enters the ground: " + moment);
                }
            }
        }

        private void StandStill(uint tick, ref HumanoidPoseInput input)
        {
            input.RootRotation = Quaternion.identity;
            input.IsGrounded = true;
            input.Shape = new MovementBody { Radius = SHAPE_RADIUS, Height = CharacterRigConstants.SHAPE_HEIGHT };
        }

        private void Run(uint tick, ref HumanoidPoseInput input)
        {
            StandStill(tick, ref input);
            _runStartTick ??= tick;
            uint runTicks = tick - _runStartTick.Value;
            input.IsRunning = true;
            input.RootPosition = Vector3.forward * (RUN_SPEED * runTicks / TICKS_PER_SECOND);
        }
    }
}
