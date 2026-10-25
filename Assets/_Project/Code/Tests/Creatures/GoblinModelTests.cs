using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Mobs;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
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

namespace _Project.Code.Tests.Creatures
{
    [TestFixture]
    public sealed class GoblinModelTests
    {
        private const float EPSILON = 0.0001f;
        private const float EYE_BOTTOM = 0.3f;
        private const int HEAD_VOXELS_HIGH = 12;
        private const float HEAD_WIDTH_SHARE = 1.2f;
        private readonly CreaturePoser _creaturePoser;
        private readonly GoblinVoxelParts _goblinVoxelParts;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public GoblinModelTests()
        {
            _creaturePoser = _testComposition.Get<CreaturePoser>();
            _goblinVoxelParts = _testComposition.Get<GoblinVoxelParts>();
        }

        [Test]
        public void Head_IsWiderThanTall_WithNoWhiteFangsBelowItsEyes()
        {
            Mesh head = _goblinVoxelParts.Head();

            try
            {
                Assert.That(head.bounds.size.x, Is.GreaterThan(head.bounds.size.y * HEAD_WIDTH_SHARE));
                Assert.That(head.bounds.size.y, Is.EqualTo(HEAD_VOXELS_HIGH * CharacterCatalogLimits.ART_VOXEL_SIZE).Within(EPSILON), "The goblin uses the player's art voxel.");
                Color32 eyeWhite = new Color32(240, 230, 188, 255);
                Color32[] colors = head.colors32;
                Vector3[] vertices = head.vertices;
                int whiteVertices = 0;

                for (int index = 0; index < colors.Length; index++)
                {
                    if (colors[index].Equals(eyeWhite) == false)
                        continue;

                    whiteVertices++;
                    Assert.That(vertices[index].y, Is.GreaterThanOrEqualTo(EYE_BOTTOM - EPSILON), "White voxels belong to eyes, never to lower fangs.");
                }

                Assert.That(whiteVertices, Is.GreaterThan(0));
            }
            finally
            {
                Object.DestroyImmediate(head);
            }
        }

        [Test]
        public void CompleteBody_HasSixMainParts_AndClothesShareTheTorsoBinding()
        {
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(GoblinContentBuilder.SPECIES_PATH);
            Assert.That(species, Is.Not.Null);
            Assert.That(species.Parts.Count, Is.EqualTo(CharacterCatalogLimits.MAIN_SLOT_COUNT));
            int torsos = 0;

            foreach (CreaturePart part in species.Parts)
            {
                if (part.Binding != CreaturePartBinding.FittedHumanoidTorso)
                    continue;

                torsos++;
                Assert.That(part.Bone, Is.EqualTo(CreatureBone.Hips));
                Assert.That(part.Mesh.bounds.size.y, Is.EqualTo(0.75f).Within(EPSILON));
            }

            Assert.That(torsos, Is.EqualTo(1));
        }

        [Test]
        public void GenericStandingPose_FitsWholeTorsoAfterIdleMovesTheRig()
        {
            const float FRAME_SECONDS = 1f / 60f;
            const int FRAMES = 60;
            const float MINIMUM_MOVE = 0.01f;
            CreatureSpecies source = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(GoblinContentBuilder.SPECIES_PATH);
            Assert.That(source, Is.Not.Null);
            CreatureSpecies species = Object.Instantiate(source);

            try
            {
                SerializedObject authoring = new SerializedObject(species);
                SerializedProperty enabled = authoring.FindProperty(CreatureSpecies.IDLE_FIELD + "." + CreatureIdleAnimationSettings.IS_ENABLED_FIELD);
                Assert.That(enabled, Is.Not.Null);
                enabled.boolValue = true;
                authoring.ApplyModifiedPropertiesWithoutUndo();

                using (GameObjectFactory objects = new GameObjectFactory(new PreloadedAssetsLoader()))
                {
                    CreatureBody body = new CreatureAssembler(null, objects,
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
                    ).Assemble(species, Vector3.zero, Quaternion.identity);

                    try
                    {
                        Transform torso = body.Renderers[1].transform;
                        Transform hips = body.Rig.BoneOf(CreatureBone.Hips);
                        Transform chest = body.Rig.BoneOf(CreatureBone.UpperChest);
                        Vector3 initialHips = hips.position;
                        GroundWorld world = new GroundWorld();

                        for (int frame = 0; frame < FRAMES; frame++)
                            _creaturePoser.Pose(body, true, FRAME_SECONDS, world);

                        Assert.That(Vector3.Distance(hips.position, initialHips), Is.GreaterThan(MINIMUM_MOVE), "The ordinary pose must really move the skeleton.");
                        Assert.That(Vector3.Distance(torso.position, hips.position), Is.LessThan(EPSILON), "The whole torso and its belt must follow the final Hips pose.");
                        Vector3 wantedUp = (chest.position - hips.position).normalized;
                        Assert.That(Vector3.Distance(torso.up, wantedUp), Is.LessThan(EPSILON), "Fit after the final pose, including idle spine and chest rotation.");
                    }
                    finally
                    {
                        body.Destroy();
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(species);
            }
        }

        private sealed class GroundWorld : IWorld
        {
            public bool IsResident(int3 chunkCoordinate) => true;
            public BlockType GetBlock(int3 position) => position.y < 0 ? BlockType.Stone : BlockType.Air;
            public bool IsSolid(int3 position) => position.y < 0;
        }
    }
}
