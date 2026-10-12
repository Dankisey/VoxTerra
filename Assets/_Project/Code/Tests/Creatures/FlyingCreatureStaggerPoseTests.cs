using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Editor.Poses;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Creatures
{
    [TestFixture]
    public sealed class FlyingCreatureStaggerPoseTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Winged/Winged.asset";
        private const float FRAME_SECONDS = 1f / 60f;
        private const float FLIGHT_HEIGHT = 4f;
        private const int SETTLE_FRAMES = 120;
        private const int OBSERVE_FRAMES = 240;
        private const int WARMUP_FRAMES = 5;
        private const float POSITION_TOLERANCE = 0.0002f;
        private const float ANGLE_TOLERANCE = 0.1f;
        private const float FOLDED_SHARE = 0.99f;
        private const float OPEN_SHARE = 0.01f;

        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly StaggerHeadSettings _headSettings = new StaggerHeadSettings();

        private CreatureSpecies _species;
        private GameObjectFactory _objects;
        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            Assert.That(_species, Is.Not.Null);
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
            _objects.Dispose();
            _world.Dispose();
        }

        [Test]
        public void AirborneStagger_StopsTheBeatImmediatelyAndFoldsBothWingsGradually()
        {
            CreatureBody body = Assemble(true);
            PoseFrames(body, false, false, WARMUP_FRAMES);
            float phase = body.Wings.Phase;
            Quaternion leftBefore = body.Rig.BoneOf(CreatureBone.LeftWingUpper).localRotation;
            Quaternion rightBefore = body.Rig.BoneOf(CreatureBone.RightWingUpper).localRotation;
            Vector3 networkPosition = body.Root.transform.parent.position;

            PoseFrames(body, false, true, 1);

            Assert.That(body.Wings.Phase, Is.EqualTo(phase));
            Assert.That(body.Wings.FoldWeight, Is.GreaterThan(0f).And.LessThan(FOLDED_SHARE));
            PoseFrames(body, false, true, SETTLE_FRAMES);

            Assert.That(body.Wings.Phase, Is.EqualTo(phase));
            Assert.That(body.Wings.FoldWeight, Is.GreaterThan(FOLDED_SHARE));
            Assert.That(Quaternion.Angle(leftBefore, body.Rig.BoneOf(CreatureBone.LeftWingUpper).localRotation), Is.GreaterThan(ANGLE_TOLERANCE));
            Assert.That(Quaternion.Angle(rightBefore, body.Rig.BoneOf(CreatureBone.RightWingUpper).localRotation), Is.GreaterThan(ANGLE_TOLERANCE));
            Assert.That(Vector3.Distance(networkPosition, body.Root.transform.parent.position), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(body.Root.transform.localPosition, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void LandingStagger_LowersTheBodyWithoutBuryingItsPartsAndKeepsTheHeadMoving()
        {
            CreatureBody body = Assemble(false);
            PoseFrames(body, true, true, SETTLE_FRAMES);
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            float restHeight = body.Rig.RestPositionOf(body.Rig.Definition.RootBone).y;
            Vector3 networkPosition = body.Root.transform.parent.position;
            Quaternion headAtStart = head.localRotation;
            float largestHeadTurn = 0f;

            for (int frame = 0; frame < OBSERVE_FRAMES; frame++)
            {
                PoseFrames(body, true, true, 1);
                float hipHeight = body.Root.transform.InverseTransformPoint(hips.position).y;
                largestHeadTurn = Mathf.Max(largestHeadTurn, Quaternion.Angle(headAtStart, head.localRotation));

                Assert.That(hipHeight, Is.LessThan(restHeight));
                AssertGroundContacts(body, networkPosition.y);
                Assert.That(LowestPartOf(body), Is.GreaterThanOrEqualTo(networkPosition.y - POSITION_TOLERANCE));
                Assert.That(Vector3.Distance(networkPosition, body.Root.transform.parent.position), Is.LessThan(POSITION_TOLERANCE));
            }

            Assert.That(body.HeadStagger.Weight, Is.EqualTo(1f));
            Assert.That(largestHeadTurn, Is.GreaterThan(ANGLE_TOLERANCE));
            Assert.That(body.Root.transform.localPosition, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void GroundedWingSupports_StayOutsideTheBodyWithElbowsUpAndUnchangedBoneLengths()
        {
            const int OBSERVATIONS = 12;
            const int FRAMES_BETWEEN_OBSERVATIONS = 20;
            CreatureBody body = Assemble(false);
            Dictionary<CreatureBone, Vector3> offsets = LimbOffsetsOf(body);
            PoseFrames(body, true, true, SETTLE_FRAMES);

            for (int observation = 0; observation < OBSERVATIONS; observation++)
            {
                PoseFrames(body, true, true, FRAMES_BETWEEN_OBSERVATIONS);
                AssertWingOnItsSide(body, CreatureBone.LeftWingUpper, CreatureBone.LeftWingLower, CreatureBone.LeftWingTip, false);
                AssertWingOnItsSide(body, CreatureBone.RightWingUpper, CreatureBone.RightWingLower, CreatureBone.RightWingTip, true);
                AssertGroundContacts(body, body.Root.transform.parent.position.y);

                foreach (CreatureLimb wing in body.Rig.Definition.Limbs)
                {
                    if (wing.Kind == CreatureLimbKind.Wing)
                    {
                        foreach (CreatureBone bone in wing.Bones)
                            Assert.That(Vector3.Distance(offsets[bone], body.Rig.BoneOf(bone).localPosition), Is.LessThan(POSITION_TOLERANCE));
                    }
                }
            }
        }

        [Test]
        public void RepeatedLandings_RestoreTheOriginalFootOffsetsBeforeFlight()
        {
            const int LANDINGS = 3;
            CreatureBody body = Assemble(false);
            Dictionary<CreatureBone, Vector3> offsets = LimbOffsetsOf(body);
            Dictionary<CreatureBone, Quaternion> footRotations = new Dictionary<CreatureBone, Quaternion>();

            foreach (CreatureBone foot in body.FootBones)
                footRotations.Add(foot, body.Rig.BoneOf(foot).localRotation);

            for (int landing = 0; landing < LANDINGS; landing++)
            {
                PoseFrames(body, true, true, SETTLE_FRAMES);
                AssertGroundContacts(body, body.Root.transform.parent.position.y);
                PoseFrames(body, false, false, SETTLE_FRAMES);

                foreach (CreatureBone foot in body.FootBones)
                {
                    Transform bone = body.Rig.BoneOf(foot);
                    Assert.That(Vector3.Distance(offsets[foot], bone.localPosition), Is.LessThan(POSITION_TOLERANCE));
                    Assert.That(Quaternion.Angle(footRotations[foot], bone.localRotation), Is.LessThan(ANGLE_TOLERANCE));
                }

                Assert.That(body.FlyingStagger.Weight, Is.EqualTo(0f));
                Assert.That(body.FlyingStagger.GroundWeight, Is.EqualTo(0f));
                Assert.That(body.Root.transform.localPosition, Is.EqualTo(Vector3.zero));
            }
        }

        [Test]
        public void LandingAndInterruptedTakeoff_KeepPartsAboveGroundAndRestoreAirborneFootOffsets()
        {
            const int LANDINGS = 3;
            const int AIRBORNE_FRAMES = 24;
            const int REINTERRUPT_FRAME = 3;
            const float LIFT_PER_FRAME = 0.013f;
            CreatureBody body = Assemble(true);
            Dictionary<CreatureBone, Vector3> offsets = LimbOffsetsOf(body);
            Transform networkRoot = body.Root.transform.parent;
            float floor = MovementTestWorld.GROUND_HEIGHT;

            for (int landing = 0; landing < LANDINGS; landing++)
            {
                PoseFrames(body, false, true, SETTLE_FRAMES);
                networkRoot.position = new Vector3(networkRoot.position.x, floor, networkRoot.position.z);

                for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                {
                    PoseFrames(body, true, true, 1);
                    Assert.That(LowestPartOf(body), Is.GreaterThanOrEqualTo(floor - POSITION_TOLERANCE));
                }

                AssertGroundContacts(body, floor);
                networkRoot.position += Vector3.up * LIFT_PER_FRAME;
                PoseFrames(body, true, false, 1);
                Assert.That(LowestPartOf(body), Is.GreaterThanOrEqualTo(floor - POSITION_TOLERANCE));

                for (int frame = 0; frame < AIRBORNE_FRAMES; frame++)
                {
                    networkRoot.position += Vector3.up * LIFT_PER_FRAME;
                    bool isStaggered = frame >= REINTERRUPT_FRAME;
                    PoseFrames(body, false, isStaggered, 1);
                    Assert.That(LowestPartOf(body), Is.GreaterThanOrEqualTo(floor - POSITION_TOLERANCE));

                    foreach (CreatureBone foot in body.FootBones)
                    {
                        Vector3 offset = body.Rig.BoneOf(foot).localPosition;
                        Assert.That(Vector3.Distance(offsets[foot], offset), Is.LessThan(POSITION_TOLERANCE));
                    }
                }

                Assert.That(body.Root.transform.localPosition, Is.EqualTo(Vector3.zero));
            }

            PoseFrames(body, false, false, SETTLE_FRAMES);
            Assert.That(body.FlyingStagger.Weight, Is.EqualTo(0f));
            Assert.That(body.FlyingStagger.GroundWeight, Is.EqualTo(0f));
        }

        [Test]
        public void StaggerExpiry_StartsOpeningOnTheLastGroundedFrameAndReturnsToOrdinaryFlight()
        {
            CreatureBody body = Assemble(false);
            PoseFrames(body, true, true, SETTLE_FRAMES);
            float stoppedPhase = body.Wings.Phase;
            body.IsFlightRequested = true;

            CreaturePoser.Pose(body, true, FRAME_SECONDS, _world, false, _headSettings);

            Assert.That(body.Wings.Phase, Is.Not.EqualTo(stoppedPhase));
            Assert.That(body.Wings.FoldWeight, Is.LessThan(FOLDED_SHARE));
            Assert.That(body.FlyingStagger.Weight, Is.GreaterThan(0f).And.LessThan(1f));
            body.Root.transform.parent.position += Vector3.up * FLIGHT_HEIGHT;
            PoseFrames(body, false, false, SETTLE_FRAMES);

            Assert.That(body.Wings.FoldWeight, Is.LessThan(OPEN_SHARE));
            Assert.That(body.FlyingStagger.Weight, Is.EqualTo(0f));
            Assert.That(body.HeadStagger.Weight, Is.EqualTo(0f));
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Vector3 basePosition = hips.localPosition;
            Quaternion baseRotation = hips.localRotation;

            body.FlyingStagger.RestorePose(body.Rig);
            CreaturePoser.Pose(body, false, 0f, _world, false, _headSettings);

            Assert.That(Vector3.Distance(basePosition, hips.localPosition), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(Quaternion.Angle(baseRotation, hips.localRotation), Is.LessThan(ANGLE_TOLERANCE));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Restore_RemovesTheWholeLayerIncludingGroundClearanceWithoutAccumulation(bool isGrounded)
        {
            CreatureBody body = Assemble(isGrounded == false);
            PoseFrames(body, false, false, WARMUP_FRAMES);
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Vector3 basePosition = hips.localPosition;
            Quaternion baseRotation = hips.localRotation;
            body.FlyingStagger.Advance(true, isGrounded, _species.FlyingStagger.FadeInSeconds, _species.FlyingStagger);

            for (int frame = 0; frame < OBSERVE_FRAMES; frame++)
            {
                body.FlyingStagger.Apply(body);
                body.FlyingStagger.KeepAboveGround(body);
                Assert.That(Quaternion.Angle(baseRotation, hips.localRotation), Is.GreaterThan(ANGLE_TOLERANCE));
                body.FlyingStagger.RestorePose(body.Rig);
                body.FlyingStagger.RestorePose(body.Rig);

                Assert.That(Vector3.Distance(basePosition, hips.localPosition), Is.LessThan(POSITION_TOLERANCE));
                Assert.That(Quaternion.Angle(baseRotation, hips.localRotation), Is.LessThan(ANGLE_TOLERANCE));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DeathReset_RemovesTheWholeLivingStaggerPoseBeforeTheExistingSideFall(bool isGrounded)
        {
            CreatureBody body = Assemble(isGrounded == false);
            PoseFrames(body, false, false, WARMUP_FRAMES);
            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            Vector3 basePosition = hips.localPosition;
            Quaternion baseRotation = hips.localRotation;
            Quaternion baseHead = head.localRotation;
            Dictionary<CreatureBone, Vector3> limbPositions = LimbOffsetsOf(body);
            Dictionary<CreatureBone, Quaternion> limbRotations = new Dictionary<CreatureBone, Quaternion>();

            foreach (CreatureBone bone in limbPositions.Keys)
                limbRotations.Add(bone, body.Rig.BoneOf(bone).localRotation);

            float settleSeconds = Mathf.Max(_species.FlyingStagger.FadeInSeconds, _species.FlyingStagger.GroundSettleSeconds);
            body.IsFlightRequested = false;
            body.FlyingStagger.Advance(true, isGrounded, settleSeconds, _species.FlyingStagger);
            body.FlyingStagger.Apply(body);
            body.HeadStagger.Advance(true, _headSettings.FadeInSeconds, _headSettings);
            body.HeadStagger.Apply(body.Rig);
            body.FlyingStagger.KeepAboveGround(body);
            body.GroundWings.Apply(body, isGrounded);

            if (isGrounded)
                AssertGroundContacts(body, body.Root.transform.parent.position.y);

            body.ResetStaggerPose();
            body.ResetStaggerPose();

            Assert.That(body.FlyingStagger.Weight, Is.EqualTo(0f));
            Assert.That(body.FlyingStagger.GroundWeight, Is.EqualTo(0f));
            Assert.That(body.HeadStagger.Weight, Is.EqualTo(0f));
            Assert.That(Vector3.Distance(basePosition, hips.localPosition), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(Quaternion.Angle(baseRotation, hips.localRotation), Is.LessThan(ANGLE_TOLERANCE));
            Assert.That(Quaternion.Angle(baseHead, head.localRotation), Is.LessThan(ANGLE_TOLERANCE));

            foreach (CreatureBone bone in limbPositions.Keys)
            {
                Transform limb = body.Rig.BoneOf(bone);
                Assert.That(Vector3.Distance(limbPositions[bone], limb.localPosition), Is.LessThan(POSITION_TOLERANCE));
                Assert.That(Quaternion.Angle(limbRotations[bone], limb.localRotation), Is.LessThan(ANGLE_TOLERANCE));
            }
        }

        private CreatureBody Assemble(bool isAirborne)
        {
            Vector3 feet = new Vector3(0f, MovementTestWorld.GROUND_HEIGHT + (isAirborne ? FLIGHT_HEIGHT : 0f), 0f);
            GameObject networkRoot = new GameObject("Flying stagger network root");
            networkRoot.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, 35f, 0f));
            CreatureBody body = new CreatureAssembler(null, _objects).Assemble(_species, feet, networkRoot.transform.rotation);
            body.Root.transform.SetParent(networkRoot.transform, false);
            body.Root.transform.localPosition = Vector3.zero;
            body.Root.transform.localRotation = Quaternion.identity;
            body.IsFlightRequested = true;
            _created.Add(networkRoot);
            Assert.That(body.HasWings, Is.True);

            return body;
        }

        private void PoseFrames(CreatureBody body, bool isGrounded, bool isStaggered, int frames)
        {
            body.IsFlightRequested = isStaggered == false;

            for (int frame = 0; frame < frames; frame++)
                CreaturePoser.Pose(body, isGrounded, FRAME_SECONDS, _world, isStaggered, _headSettings);
        }

        private static Dictionary<CreatureBone, Vector3> LimbOffsetsOf(CreatureBody body)
        {
            Dictionary<CreatureBone, Vector3> offsets = new Dictionary<CreatureBone, Vector3>();

            foreach (CreatureLimb limb in body.Rig.Definition.Limbs)
            {
                foreach (CreatureBone bone in limb.Bones)
                    offsets[bone] = body.Rig.BoneOf(bone).localPosition;
            }

            return offsets;
        }

        private static void AssertGroundContacts(CreatureBody body, float floor)
        {
            Assert.That(LowestPartBelow(body, CreatureBone.LeftWingTip), Is.EqualTo(floor).Within(POSITION_TOLERANCE));
            Assert.That(LowestPartBelow(body, CreatureBone.RightWingTip), Is.EqualTo(floor).Within(POSITION_TOLERANCE));

            foreach (CreatureBone foot in body.FootBones)
                Assert.That(LowestPartBelow(body, foot), Is.EqualTo(floor).Within(POSITION_TOLERANCE));
        }

        private static float LowestPartBelow(CreatureBody body, CreatureBone bone)
        {
            Transform anchor = body.Rig.BoneOf(bone);
            float lowest = float.MaxValue;

            foreach (MeshRenderer renderer in body.Renderers)
            {
                if (renderer.transform.IsChildOf(anchor))
                    lowest = Mathf.Min(lowest, renderer.bounds.min.y);
            }

            Assert.That(lowest, Is.Not.EqualTo(float.MaxValue));

            return lowest;
        }

        private static void AssertWingOnItsSide(CreatureBody body, CreatureBone shoulderBone, CreatureBone elbowBone, CreatureBone wristBone, bool isRight)
        {
            const float CENTER_CLEARANCE = 0.2f;
            Transform shoulder = body.Rig.BoneOf(shoulderBone);
            Transform elbow = body.Rig.BoneOf(elbowBone);
            Transform wrist = body.Rig.BoneOf(wristBone);
            float side = isRight ? 1f : -1f;
            float wristSide = body.Root.transform.InverseTransformPoint(wrist.position).x * side;

            Assert.That(elbow.position.y, Is.GreaterThan(shoulder.position.y));
            Assert.That(elbow.position.y, Is.GreaterThan(wrist.position.y));
            Assert.That(wristSide, Is.EqualTo(body.Species.FlyingStagger.GroundWristHalfSpan).Within(POSITION_TOLERANCE));

            foreach (MeshRenderer renderer in body.Renderers)
            {
                if (renderer.transform.IsChildOf(elbow) == false)
                    continue;

                Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;

                foreach (Vector3 vertex in mesh.vertices)
                {
                    Vector3 local = body.Root.transform.InverseTransformPoint(renderer.transform.TransformPoint(vertex));
                    Assert.That(local.x * side, Is.GreaterThan(CENTER_CLEARANCE));
                    Assert.That(renderer.transform.TransformPoint(vertex).y, Is.GreaterThanOrEqualTo(body.Root.transform.parent.position.y - POSITION_TOLERANCE));
                }
            }
        }

        private static float LowestPartOf(CreatureBody body)
        {
            float lowest = float.MaxValue;

            foreach (MeshRenderer renderer in body.Renderers)
                lowest = Mathf.Min(lowest, renderer.bounds.min.y);

            return lowest;
        }
    }
}
