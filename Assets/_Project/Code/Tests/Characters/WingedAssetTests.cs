using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class WingedAssetTests
    {
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/WingedRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/WingedRig.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Winged/Winged.asset";
        private const string TERRAIN_PATH = "Assets/_Project/Settings/World/TerrainSettings.asset";
        private const float FRAME = 1f / 60f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const int SEED = 1337;
        private const int LEFT = 0;

        private readonly List<Object> _created = new List<Object>();
        private CreatureSpecies _species;
        private GameObjectFactory _objects;
        private readonly CreaturePoser _creaturePoser;
        private readonly CreatureRigBinder _creatureRigBinder;
        private readonly CreatureSpeciesValidator _creatureSpeciesValidator;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public WingedAssetTests()
        {
            _creaturePoser = _testComposition.Get<CreaturePoser>();
            _creatureRigBinder = _testComposition.Get<CreatureRigBinder>();
            _creatureSpeciesValidator = _testComposition.Get<CreatureSpeciesValidator>();
        }

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);

            Assert.IsNotNull(_species, SPECIES_PATH);
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = 0; index < _created.Count; index++)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
            _objects.Dispose();
        }

        [Test]
        public void Rig_ImportsWithoutAnAnimator()
        {
            ModelImporter importer = AssetImporter.GetAtPath(RIG_MODEL_PATH) as ModelImporter;

            Assert.IsNotNull(importer, RIG_MODEL_PATH);
            Assert.AreEqual(ModelImporterAnimationType.None, importer.animationType);
        }

        [Test]
        public void Rig_MatchesItsConstants()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            GameObject model = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RIG_MODEL_PATH)));
            Transform[] bones = _creatureRigBinder.Bind(model.transform, rig);

            foreach (CreatureRigSlot slot in rig.Slots)
                Assert.IsNotNull(_creatureRigBinder.BoneOf(bones, slot.Slot), "missing bone " + slot.BoneName);

            Vector3 hips = PointOf(model, bones, CreatureBone.LeftUpperLeg);
            Vector3 ankle = PointOf(model, bones, CreatureBone.LeftFoot);
            Vector3 leftWingRoot = PointOf(model, bones, CreatureBone.LeftWingUpper);
            Vector3 rightWingRoot = PointOf(model, bones, CreatureBone.RightWingUpper);
            Vector3 leftWrist = PointOf(model, bones, CreatureBone.LeftWingTip);

            Assert.AreEqual(WingedRigConstants.HIP_HEIGHT, hips.y, POSITION_TOLERANCE, "pelvis");
            Assert.AreEqual(WingedRigConstants.ANKLE_HEIGHT, ankle.y, POSITION_TOLERANCE, "ankle");
            Assert.AreEqual(WingedRigConstants.WING_HEIGHT, leftWingRoot.y, POSITION_TOLERANCE, "wing shoulder");
            Assert.AreEqual(-WingedRigConstants.WING_ROOT_SIDE, leftWingRoot.x, POSITION_TOLERANCE, "left wing is not on left");
            Assert.AreEqual(WingedRigConstants.WING_ROOT_SIDE, rightWingRoot.x, POSITION_TOLERANCE, "right wing is not on right");
            Assert.Less(leftWrist.x, leftWingRoot.x, "left wing wrist is not farther from body than shoulder");
        }

        [Test]
        public void Species_IsValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(_creatureSpeciesValidator.TryValidate(_species, errors), string.Join("\n", errors));
        }

        [Test]
        public void Assembly_HasWingsAndLegs()
        {
            CreatureBody body = Assemble(new float3(0f, 20f, 0f));

            Assert.IsTrue(body.HasWings, "no wings");
            Assert.AreEqual(2, body.FootBones.Length);
            Assert.AreEqual(1, body.Pairs.Length);

            foreach (CreaturePart part in _species.Parts)
                Assert.IsNotNull(body.Rig.BoneOf(part.Bone), "part " + part.Name + " hangs on a missing bone");
        }

        [Test]
        public void UpStroke_FoldsTheWingCloserThanDownStroke()
        {
            CreatureBody body = Assemble(new float3(0f, 20f, 0f));
            TerrainSurfaceWorld world = new TerrainSurfaceWorld(SEED, Terrain());
            float period = 1f / _species.Wings.FlapsPerSecond;
            float downStrokeReach = float.MinValue;
            float upStrokeReach = float.MaxValue;

            for (int frame = 0; frame < 240; frame++)
            {
                _creaturePoser.Pose(body, false, period / 40f, world);

                float reach = LeftWingSpanOf(body);
                float phase = body.Wings.Phase;
                bool isMiddleOfDownStroke = phase > 0.2f && phase < 0.3f;
                bool isMiddleOfUpStroke = phase > 0.7f && phase < 0.8f;

                if (isMiddleOfDownStroke)
                    downStrokeReach = math.max(downStrokeReach, reach);

                if (isMiddleOfUpStroke)
                    upStrokeReach = math.min(upStrokeReach, reach);
            }

            Assert.Less(upStrokeReach, downStrokeReach * 0.75f, "wing not folded on upstroke: " + upStrokeReach.ToString("F2") + " versus " + downStrokeReach.ToString("F2"));
        }

        [Test]
        public void Flapping_SwingsTheWristAboveAndBelowTheShoulder()
        {
            const float ENOUGH = 0.3f;

            CreatureBody body = Assemble(new float3(0f, 20f, 0f));
            TerrainSurfaceWorld world = new TerrainSurfaceWorld(SEED, Terrain());
            float highest = float.MinValue;
            float lowest = float.MaxValue;

            for (int frame = 0; frame < 120; frame++)
            {
                _creaturePoser.Pose(body, false, FRAME, world);

                float wristAboveShoulder = WristOf(body, LEFT).y - body.Rig.BoneOf(CreatureBone.LeftWingUpper).position.y;

                highest = math.max(highest, wristAboveShoulder);
                lowest = math.min(lowest, wristAboveShoulder);
            }

            Assert.Greater(highest, ENOUGH, "wrist does not rise above shoulder");
            Assert.Less(lowest, -ENOUGH, "wrist does not fall below shoulder");
        }

        [Test]
        public void SameRun_GivesTheSamePose()
        {
            List<float3> first = RecordFlight();
            List<float3> second = RecordFlight();

            Assert.AreEqual(first.Count, second.Count);

            for (int index = 0; index < first.Count; index++)
                Assert.AreEqual(first[index], second[index], "point " + index);
        }

        [Test]
        public void Grounded_FoldsTheWings()
        {
            CreatureBody body = Assemble(new float3(0f, 20f, 0f));
            TerrainSurfaceWorld world = new TerrainSurfaceWorld(SEED, Terrain());

            for (int frame = 0; frame < 60; frame++)
                _creaturePoser.Pose(body, true, FRAME, world);

            float reach = math.abs(body.Root.transform.InverseTransformPoint(WristOf(body, LEFT)).x);

            Assert.AreEqual(1f, body.Wings.FoldWeight, 0.01f, "wings did not fold");
            Assert.Less(reach, WingedRigConstants.WING_TIP_SIDE * 0.5f, "folded wing sticks out sideways");
        }

        [TestCase(2f, CreatureTestRoute.Line)]
        [TestCase(5f, CreatureTestRoute.Line)]
        [TestCase(5f, CreatureTestRoute.Circle)]
        public void Flight_StaysInTheHeightCorridor(float speed, CreatureTestRoute mode)
        {
            const float ABOVE_TOLERANCE = 0.25f;

            TerrainSurfaceWorld world = new TerrainSurfaceWorld(SEED, Terrain());
            CreatureTestMotionSettings settings = new CreatureTestMotionSettings()
                .WithLineLength(60f)
                .WithCircleRadius(12f);

            float ground = world.SurfaceHeightAt(0, 0) + 1f;
            CreatureTestMotion motion = new CreatureTestMotion(new float3(0.5f, ground + settings.HoverHeight, 0.5f), 0f, true);
            float lowest = float.MaxValue;
            float highestOverSurroundings = float.MinValue;

            motion.Restart(settings);

            for (int frame = 0; frame < 1800; frame++)
            {
                motion.Step(mode, float3.zero, speed, FRAME, world, settings);

                float feet = motion.RenderedFeetPosition.y;
                float surroundings = HighestGroundAround(world, motion.RenderedFeetPosition, 2f * settings.FlightLookAhead);

                lowest = math.min(lowest, motion.HeightAboveGround(world, settings));
                highestOverSurroundings = math.max(highestOverSurroundings, feet - surroundings);
            }

            Assert.GreaterOrEqual(lowest, settings.MinClearance - POSITION_TOLERANCE, "feet lowered toward ground by " + lowest.ToString("F2") + " m");
            Assert.LessOrEqual(highestOverSurroundings, settings.HoverHeight + ABOVE_TOLERANCE, "rose above terrain by " + highestOverSurroundings.ToString("F2") + " m");
        }

        private List<float3> RecordFlight()
        {
            List<float3> record = new List<float3>();
            TerrainSurfaceWorld world = new TerrainSurfaceWorld(SEED, Terrain());
            CreatureTestMotionSettings settings = new CreatureTestMotionSettings();
            float ground = world.SurfaceHeightAt(0, 0) + 1f;
            CreatureTestMotion motion = new CreatureTestMotion(new float3(0.5f, ground + settings.HoverHeight, 0.5f), 0f, true);
            CreatureBody body = Assemble(motion.RenderedFeetPosition);

            motion.Restart(settings);

            for (int frame = 0; frame < 240; frame++)
            {
                motion.Step(CreatureTestRoute.Circle, float3.zero, 3.5f, FRAME, world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedFeetPosition, motion.Rotation);
                _creaturePoser.Pose(body, false, FRAME, world);

                record.Add(WristOf(body, LEFT));
                record.Add(body.Rig.BoneOf(CreatureBone.Hips).position);
                record.Add(body.Rig.BoneOf(CreatureBone.LeftFoot).position);
            }

            return record;
        }

        private float HighestGroundAround(TerrainSurfaceWorld world, float3 point, float radius)
        {
            int reach = (int)math.ceil(radius);
            int centerX = (int)math.floor(point.x);
            int centerZ = (int)math.floor(point.z);
            float highest = float.MinValue;

            for (int x = centerX - reach; x <= centerX + reach; x++)
            {
                for (int z = centerZ - reach; z <= centerZ + reach; z++)
                    highest = math.max(highest, math.max(world.SurfaceHeightAt(x, z), Terrain().SeaLevel) + 1f);
            }

            return highest;
        }

        private CreatureBody Assemble(float3 feet)
        {
            CreatureBody body = new CreatureAssembler(null, _objects,
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                creatureLayerOrderFactoryDependency: _testComposition.Get<CreatureLayerOrderFactory>(),
                creatureLegLayoutDependency: _testComposition.Get<CreatureLegLayout>(),
                creatureWingFinderDependency: _testComposition.Get<CreatureWingFinder>(),
                footCadenceDependency: _testComposition.Get<FootCadence>(),
                footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                footMotionDependency: _testComposition.Get<FootMotion>(),
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                footStepperDependency: _testComposition.Get<FootStepper>(),
                footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                genericPoseLayerOrderDependency: _testComposition.Get<GenericPoseLayerOrder>(),
                groundWingSupportPoseDependency: _testComposition.Get<GroundWingSupportPose>(),
                humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                wallPawPlacementDependency: _testComposition.Get<WallPawPlacement>(),
                boneBlenderDependency: _testComposition.Get<BoneBlender>(),
                dodgePoseDependency: _dodgePose,
                container: new AuthoringComposition().Container
            ).Assemble(_species, feet, Quaternion.identity);

            _created.Add(body.Root);

            return body;
        }

        private float LeftWingSpanOf(CreatureBody body)
        {
            Transform hand = body.Rig.BoneOf(CreatureBone.LeftWingTip);
            Transform root = body.Root.transform;
            float widest = 0f;

            foreach (MeshFilter part in hand.GetComponentsInChildren<MeshFilter>())
            {
                foreach (Vector3 vertex in part.sharedMesh.vertices)
                {
                    Vector3 local = root.InverseTransformPoint(part.transform.TransformPoint(vertex));

                    widest = math.max(widest, math.abs(local.x));
                }
            }

            return widest;
        }

        private Vector3 WristOf(CreatureBody body, int side)
        {
            CreatureBone wrist = side == LEFT ? CreatureBone.LeftWingTip : CreatureBone.RightWingTip;

            return body.Rig.BoneOf(wrist).position;
        }

        private T Track<T>(T target) where T : Object
        {
            _created.Add(target);

            return target;
        }

        private Vector3 PointOf(GameObject model, Transform[] bones, CreatureBone bone)
        {
            return model.transform.InverseTransformPoint(_testComposition.Get<CreatureRigBinder>().BoneOf(bones, bone).position);
        }

        private TerrainParams Terrain()
        {
            return AssetDatabase.LoadAssetAtPath<TerrainSettings>(TERRAIN_PATH).Terrain;
        }
    }
}
