using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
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
    public sealed class CreatureAssemblyContentTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";

        private GameObjectFactory _objects;
        private CreatureBody _body;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            Assert.That(species, Is.Not.Null);
            _body = new CreatureAssembler(null, _objects,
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
        }

        [TearDown]
        public void TearDown()
        {
            _body?.Destroy();
            _objects.Dispose();
        }

        [Test]
        public void BodyDestroy_RemovesItsFactoryModelAndProceduralRoot()
        {
            GameObject root = _body.Root;
            GameObject model = root.transform.GetChild(0).gameObject;
            _body.Destroy();

            Assert.That(root == null, Is.True);
            Assert.That(model == null, Is.True);
            Assert.DoesNotThrow(_body.Destroy);
        }

        [Test]
        public void ExternalRootDestroy_ThenBodyAndFactoryCleanupIsSafe()
        {
            Object.DestroyImmediate(_body.Root);

            Assert.DoesNotThrow(_body.Destroy);
            Assert.DoesNotThrow(_objects.Dispose);
        }
    }
}
