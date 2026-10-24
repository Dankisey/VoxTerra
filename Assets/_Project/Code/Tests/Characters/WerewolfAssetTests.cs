using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class WerewolfAssetTests
    {
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/WerewolfRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/WerewolfRig.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_CATALOG_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string BITE_PATH = "Assets/_Project/Settings/Combat/Actions/WolfBite.asset";
        private const string HEAD_PART = "Head";
        private const string JAW_PART = "Lower jaw";
        private const string TORSO_PART = "Torso";

        private const float FRAME = 1f / 60f;
        private const int SETTLE_FRAMES = 4;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float ANGLE_TOLERANCE = 0.5f;
        private const uint PHASE_START_TICK = 100u;
        private const float PROGRESS_STEP = 0.1f;

        private const float MIN_OPEN_JAW_DEGREES = 20f;

        private const float MAX_SECTOR_OVER_REACH = 1.4f;

        private readonly CombatActionPhase[] _bitePhases =
        {
            CombatActionPhase.Windup,
            CombatActionPhase.Active,
            CombatActionPhase.Recovery,
            CombatActionPhase.Finish
        };

        private readonly List<GameObject> _created = new List<GameObject>();

        private MovementTestWorld _world;
        private CreatureSpecies _species;
        private GameObjectFactory _objects;
        private CombatActionDefinition _bite;
        private MobAttackPoser _poser;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly CreaturePoser _creaturePoser;
        private readonly CreatureRigBinder _creatureRigBinder;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public WerewolfAssetTests()
        {
            _actionPoseTiming = _testComposition.Get<ActionPoseTiming>();
            _creaturePoser = _testComposition.Get<CreaturePoser>();
            _creatureRigBinder = _testComposition.Get<CreatureRigBinder>();
        }

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _world = new MovementTestWorld();
            _species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            _bite = AssetDatabase.LoadAssetAtPath<CombatActionDefinition>(BITE_PATH);

            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);
            ActionPresentationCatalog presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_CATALOG_PATH);

            Assert.IsNotNull(_species, SPECIES_PATH);
            Assert.IsNotNull(_bite, BITE_PATH);
            Assert.IsNotNull(combat, COMBAT_CATALOG_PATH);
            Assert.IsNotNull(presentation, PRESENTATION_CATALOG_PATH);

            _poser = new MobAttackPoser(combat, presentation, null, new MobAttackPoseSettings(),
                actionPoseTimingDependency: _actionPoseTiming,
                creatureActionPoseBlenderDependency: _testComposition.Get<CreatureActionPoseBlender>(),
                creatureBiteMotionDependency: _testComposition.Get<CreatureBiteMotion>()
            );
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = 0; index < _created.Count; index++)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
            _objects.Dispose();
            _world.Dispose();
        }

        [Test]
        public void Rig_HangsTheJawFromTheHeadAtTheHinge()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RIG_MODEL_PATH));

            _created.Add(model);

            Transform[] bones = _creatureRigBinder.Bind(model.transform, rig);
            Transform head = _creatureRigBinder.BoneOf(bones, CreatureBone.Head);
            Transform jaw = _creatureRigBinder.BoneOf(bones, CreatureBone.Jaw);

            Assert.IsNotNull(head, "missing head bone");
            Assert.IsNotNull(jaw, "missing jaw bone");
            Assert.AreSame(head, jaw.parent, "jaw is not a child of head");

            Vector3 headJoint = model.transform.InverseTransformPoint(head.position);
            Vector3 hinge = model.transform.InverseTransformPoint(jaw.position);

            Assert.AreEqual(WerewolfRigConstants.HEAD_JOINT_FORWARD, headJoint.z, POSITION_TOLERANCE, "back of head forward");
            Assert.AreEqual(WerewolfRigConstants.HEAD_JOINT_HEIGHT, headJoint.y, POSITION_TOLERANCE, "back of head height");
            Assert.AreEqual(WerewolfRigConstants.JAW_HINGE_FORWARD, hinge.z, POSITION_TOLERANCE, "hinge forward");
            Assert.AreEqual(WerewolfRigConstants.JAW_HINGE_HEIGHT, hinge.y, POSITION_TOLERANCE, "hinge height");
            Assert.AreEqual(0f, hinge.x, POSITION_TOLERANCE, "hinge is not on centerline");
        }

        [Test]
        public void Species_HasTheLowerJawAsItsOwnPartAtTheHinge()
        {
            Mesh jaw = PartMeshOn(CreatureBone.Jaw);
            Mesh head = PartMeshOn(CreatureBone.Head);

            Assert.IsNotNull(jaw, "species has no part on jaw bone");
            Assert.IsNotNull(head, "species has no part on head bone");
            Assert.AreNotSame(head, jaw, "head and jaw share one mesh");
            Assert.AreEqual(0f, jaw.bounds.max.y, POSITION_TOLERANCE, "jaw top is not at hinge");
            Assert.AreEqual(0f, jaw.bounds.min.z, POSITION_TOLERANCE, "jaw does not start at hinge");
            Assert.AreEqual(0f, jaw.bounds.center.x, POSITION_TOLERANCE, "jaw is not on centerline");
        }

        [Test]
        public void Rig_HangsTheTailFromTheHipsAtTheCroup()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RIG_MODEL_PATH));

            _created.Add(model);

            Transform[] bones = _creatureRigBinder.Bind(model.transform, rig);
            Transform hips = _creatureRigBinder.BoneOf(bones, CreatureBone.Hips);
            Transform tail = _creatureRigBinder.BoneOf(bones, CreatureBone.Tail);

            Assert.IsNotNull(tail, "missing tail bone");
            Assert.AreSame(hips, tail.parent, "tail is not a child of pelvis");
            Assert.AreSame(_species.Rig, rig, "species has a different rig definition");
            Assert.IsNotNull(PartMeshOn(CreatureBone.Tail), "species has no part on tail bone");

            Vector3 root = model.transform.InverseTransformPoint(tail.position);

            Assert.AreEqual(-WerewolfRigConstants.TAIL_ROOT_BACK, root.z, POSITION_TOLERANCE, "tail root backward");
            Assert.AreEqual(WerewolfRigConstants.TAIL_ROOT_HEIGHT, root.y, POSITION_TOLERANCE, "tail root height");
            Assert.AreEqual(0f, root.x, POSITION_TOLERANCE, "tail root is not on centerline");
        }

        [Test]
        public void Tail_RelaxesWhileStandingAndLiftsOnTheRun()
        {
            const int STAND_FRAMES = 60;
            const int RUN_FRAMES = 240;

            TailAnimationSettings tail = _species.Tail;
            CreatureBody body = Assemble();
            Transform networkRoot = body.Root.transform.parent;

            for (int frame = 0; frame < STAND_FRAMES; frame++)
                _creaturePoser.Pose(body, true, FRAME, _world);

            float standingLift = TailTurnFromRestDegreesOf(body);

            for (int frame = 0; frame < RUN_FRAMES; frame++)
            {
                networkRoot.position += Vector3.forward * (tail.FullLiftSpeed * FRAME);
                _creaturePoser.Pose(body, true, FRAME, _world);
            }

            float runningLift = TailTurnFromRestDegreesOf(body);
            float runningSlack = tail.StrideBobDegrees + ANGLE_TOLERANCE;

            Assert.LessOrEqual(standingLift, _species.Idle.TailYawDegrees + ANGLE_TOLERANCE, "standing wolf swings tail beyond idle setting");
            Assert.AreEqual(tail.RunLiftDegrees, runningLift, runningSlack, "running wolf has wrong tail lift");
        }

        [Test]
        public void Bite_StartsAndEndsInTheStance()
        {
            Assert.IsTrue(PoseAt(CombatActionPhase.Windup, 0f).IsStance, "windup does not start in stance");
            Assert.IsTrue(PoseAt(CombatActionPhase.Finish, 1f).IsStance, "finish does not end in stance");
            Assert.IsTrue(PoseAt(CombatActionPhase.Stagger, 0.5f).IsStance, "stagger uses bite pose");
        }

        [Test]
        public void Bite_OpensTheMouthByTheEndOfTheWindup()
        {
            CreatureBody body = Assemble();

            Hold(body, PoseAt(CombatActionPhase.Windup, 1f));

            Assert.GreaterOrEqual(JawOpenFromRestDegreesOf(body), MIN_OPEN_JAW_DEGREES);
        }

        [Test]
        public void Bite_ShutsTheMouthInTheActivePhase()
        {
            CreatureBody body = Assemble();

            Hold(body, PoseAt(CombatActionPhase.Active, 1f));

            Assert.LessOrEqual(JawOpenFromRestDegreesOf(body), _species.JawBreathDegrees + ANGLE_TOLERANCE);
        }

        [Test]
        public void Rest_KeepsTheMouthShut()
        {
            const int FRAMES = 240;

            CreatureBody body = Assemble();

            for (int frame = 0; frame < FRAMES; frame++)
            {
                _creaturePoser.Pose(body, true, FRAME, _world);

                Assert.LessOrEqual(JawOpenFromRestDegreesOf(body), _species.JawBreathDegrees + ANGLE_TOLERANCE, "frame " + frame);
            }
        }

        [Test]
        public void Bite_KeepsTheHeadOutOfTheTorso()
        {
            CreatureBody body = Assemble();
            MeshFilter head = PartObject(body, HEAD_PART);
            MeshFilter torso = PartObject(body, TORSO_PART);

            ForEveryBitePose(body, (phase, progress) =>
            {
                Vector3 headCenter = head.transform.TransformPoint(head.sharedMesh.bounds.center);
                Vector3 headInTorso = torso.transform.InverseTransformPoint(headCenter);

                Assert.IsFalse(torso.sharedMesh.bounds.Contains(headInTorso), phase + " " + progress.ToString("F1") + ": head inside torso");
            });
        }

        [Test]
        public void Bite_SnoutReachMatchesTheJawsSector()
        {
            CreatureBody body = Assemble();
            float sectorReach = SectorReachOf(_bite);
            Transform networkRoot = body.Root.transform.parent;
            float farthest = 0f;

            ForEveryBitePose(body, (phase, progress) => farthest = math.max(farthest, SnoutReachOf(body, networkRoot)));

            Hold(body, PoseAt(CombatActionPhase.Active, 1f));

            float reachAtTheBite = SnoutReachOf(body, networkRoot);

            Assert.LessOrEqual(farthest, sectorReach + POSITION_TOLERANCE, "snout extends beyond bite sector");
            Assert.GreaterOrEqual(reachAtTheBite * MAX_SECTOR_OVER_REACH, sectorReach, "sector extends more than 40% beyond snout: " + reachAtTheBite.ToString("F2") + " m");
        }

        private CreatureActionPose PoseAt(CombatActionPhase phase, float progress)
        {
            int phaseTicks = math.max(_actionPoseTiming.PhaseTicksOf(_bite, phase), 1);
            float elapsed = progress * phaseTicks;
            uint wholeTicks = (uint)math.floor(elapsed);
            float alpha = elapsed - wholeTicks;

            return _poser.WantedPoseOf(default(CombatDefinitionIdReader).IdOf(_bite), phase, PHASE_START_TICK, PHASE_START_TICK + wholeTicks, alpha);
        }

        private void ForEveryBitePose(CreatureBody body, System.Action<CombatActionPhase, float> check)
        {
            foreach (CombatActionPhase phase in _bitePhases)
            {
                for (float progress = 0f; progress <= 1f + POSITION_TOLERANCE; progress += PROGRESS_STEP)
                {
                    Hold(body, PoseAt(phase, progress));
                    check(phase, progress);
                }
            }
        }

        private void Hold(CreatureBody body, CreatureActionPose pose)
        {
            body.IsPerformingAction = true;
            body.ActionPose = pose;
            body.Root.transform.localPosition = Vector3.forward * pose.BodyForward;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                _creaturePoser.Pose(body, true, FRAME, _world);
        }

        private CreatureBody Assemble()
        {
            Vector3 feet = new Vector3(0f, MovementTestWorld.GROUND_HEIGHT, 0f);
            GameObject networkRoot = new GameObject("Network root");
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

            _created.Add(networkRoot);
            networkRoot.transform.position = feet;
            body.Root.transform.SetParent(networkRoot.transform, false);
            body.Root.transform.localPosition = Vector3.zero;
            _creaturePoser.Pose(body, true, FRAME, _world);

            return body;
        }

        private Mesh PartMeshOn(CreatureBone bone)
        {
            foreach (CreaturePart part in _species.Parts)
            {
                bool isMain = part.Bone == bone && part.Tint == Color.white;

                if (isMain)
                    return part.Mesh;
            }

            return null;
        }

        private MeshFilter PartObject(CreatureBody body, string partName)
        {
            foreach (MeshFilter part in body.Root.GetComponentsInChildren<MeshFilter>())
            {
                if (part.name == partName)
                    return part;
            }

            Assert.Fail("missing part " + partName);

            return null;
        }

        private float SnoutReachOf(CreatureBody body, Transform networkRoot)
        {
            float farthest = float.MinValue;

            foreach (string partName in new[] { HEAD_PART, JAW_PART })
            {
                MeshFilter part = PartObject(body, partName);

                foreach (Vector3 vertex in part.sharedMesh.vertices)
                {
                    Vector3 offset = part.transform.TransformPoint(vertex) - networkRoot.position;

                    farthest = math.max(farthest, Vector3.Dot(offset, networkRoot.forward));
                }
            }

            return farthest;
        }

        private float TailTurnFromRestDegreesOf(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;
            Quaternion tailOnHips = Quaternion.Inverse(rig.BoneOf(CreatureBone.Hips).rotation) * rig.BoneOf(CreatureBone.Tail).rotation;
            Quaternion tailOnHipsAtRest = Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Hips)) * rig.RestRotationOf(CreatureBone.Tail);

            return Quaternion.Angle(tailOnHips, tailOnHipsAtRest);
        }

        private float JawOpenFromRestDegreesOf(CreatureBody body)
        {
            CreatureRigView rig = body.Rig;
            Quaternion jawOnHead = Quaternion.Inverse(rig.BoneOf(CreatureBone.Head).rotation) * rig.BoneOf(CreatureBone.Jaw).rotation;
            Quaternion jawOnHeadAtRest = Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Head)) * rig.RestRotationOf(CreatureBone.Jaw);

            return Quaternion.Angle(jawOnHead, jawOnHeadAtRest);
        }

        private float SectorReachOf(CombatActionDefinition bite)
        {
            foreach (ActionInstructionData instruction in bite.Instructions)
            {
                if (instruction.Targeting is TargetsInVolumeCombatTargetingData volume)
                    return volume.Volume.Radius;
            }

            Assert.Fail("bite has no target volume");

            return 0f;
        }
    }
}
