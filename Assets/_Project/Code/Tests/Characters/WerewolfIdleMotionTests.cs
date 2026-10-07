using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>Спокойная поза настоящего волколака: видимое движение тела без скольжения лап и помех укусу.</summary>
    [TestFixture]
    public sealed class WerewolfIdleMotionTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
        private const float FRAME = 1f / 60f;
        private const int SETTLE_FRAMES = 120;
        private const int OBSERVE_FRAMES = 600;
        private const int RELEASE_FRAMES = 30;
        private const float POSITION_TOLERANCE = 0.0002f;
        private const float ANGLE_TOLERANCE = 0.1f;
        private const float RUN_SPEED = 5f;

        private readonly List<GameObject> _created = new List<GameObject>();

        private CreatureSpecies _species;
        private GameObjectFactory _objects;
        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
            _species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            _world = new MovementTestWorld();

            Assert.IsNotNull(_species, SPECIES_PATH);
            Assert.IsTrue(_species.Idle.IsEnabled, "idle должен быть включён в ассете волколака");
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
        public void Species_KeepsIdleSmallAndSlowerThanTheGait()
        {
            CreatureIdleAnimationSettings settings = _species.Idle;

            Assert.That(settings.BreathHeight, Is.InRange(0.005f, 0.04f));
            Assert.That(settings.WeightShiftDistance, Is.InRange(0.01f, 0.06f));
            Assert.That(settings.HeadYawDegrees, Is.InRange(2f, 12f));
            Assert.That(settings.TailYawDegrees, Is.InRange(2f, 12f));
            Assert.Greater(settings.WeightShiftSeconds, _species.BreathSeconds);
            Assert.Greater(settings.HeadLookSeconds, settings.WeightShiftSeconds);
            Assert.Less(settings.FadeOutSeconds, settings.FadeInSeconds);
        }

        [Test]
        public void Standing_MovesBodyHeadAndTailWithoutSlidingPlantedFeet()
        {
            CreatureBody body = Assemble();

            PoseFrames(body, SETTLE_FRAMES);

            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            Transform tail = body.Rig.BoneOf(CreatureBone.Tail);
            Vector3[] plantedFeet = FootPositionsOf(body);
            Vector3 rootPosition = body.Root.transform.position;
            Quaternion headAtStart = head.localRotation;
            Quaternion tailAtStart = tail.localRotation;
            float minimumX = float.MaxValue;
            float maximumX = float.MinValue;
            float minimumY = float.MaxValue;
            float maximumY = float.MinValue;
            float headTurn = 0f;
            float tailTurn = 0f;

            for (int frame = 0; frame < OBSERVE_FRAMES; frame++)
            {
                CreaturePoser.Pose(body, true, FRAME, _world);

                minimumX = Mathf.Min(minimumX, hips.position.x);
                maximumX = Mathf.Max(maximumX, hips.position.x);
                minimumY = Mathf.Min(minimumY, hips.position.y);
                maximumY = Mathf.Max(maximumY, hips.position.y);
                headTurn = Mathf.Max(headTurn, Quaternion.Angle(headAtStart, head.localRotation));
                tailTurn = Mathf.Max(tailTurn, Quaternion.Angle(tailAtStart, tail.localRotation));

                Assert.LessOrEqual(Vector3.Distance(rootPosition, body.Root.transform.position), POSITION_TOLERANCE, "idle сдвигает корень");
                AssertPlantedFeet(body, plantedFeet);
            }

            Assert.Greater(maximumX - minimumX, _species.Idle.WeightShiftDistance, "перенос веса не виден");
            Assert.Greater(maximumY - minimumY, _species.Idle.BreathHeight * 0.5f, "тело не дышит");
            Assert.Greater(headTurn, _species.Idle.HeadYawDegrees * 0.5f, "голова не оглядывается");
            Assert.Greater(tailTurn, _species.Idle.TailYawDegrees * 0.5f, "хвост замер");
        }

        [Test]
        public void Attack_FadesIdleAndKeepsTheAuthoredBonePose()
        {
            CreatureBody body = Assemble();
            CreatureBody reference = Assemble();

            PoseFrames(body, SETTLE_FRAMES);

            CreatureActionPose bite = new CreatureActionPose(0f, 11f, -8f, 13f, 24f);
            body.ActionPose = bite;
            reference.ActionPose = bite;
            body.IsPerformingAction = true;
            reference.IsPerformingAction = true;

            CreaturePoser.Pose(body, true, FRAME, _world);

            Assert.That(body.Idle.Weight, Is.InRange(0.1f, 0.99f), "idle должен гаснуть плавно");

            PoseFrames(body, RELEASE_FRAMES);
            PoseFrames(reference, RELEASE_FRAMES);

            Assert.AreEqual(0f, body.Idle.Weight, "idle остался в атаке");

            foreach (CreatureBone bone in new[] { CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head, CreatureBone.Jaw, CreatureBone.Tail })
            {
                float difference = Quaternion.Angle(body.Rig.BoneOf(bone).localRotation, reference.Rig.BoneOf(bone).localRotation);

                Assert.LessOrEqual(difference, ANGLE_TOLERANCE, "idle изменяет боевую кость " + bone);
            }

            body.IsPerformingAction = false;
            body.ActionPose = CreatureActionPose.Stance;
            PoseFrames(body, SETTLE_FRAMES);

            Assert.AreEqual(1f, body.Idle.Weight, "idle не вернулся после атаки");
        }

        [Test]
        public void Running_FadesIdleAndStoppingRestoresIt()
        {
            CreatureBody body = Assemble();

            PoseFrames(body, SETTLE_FRAMES);

            Transform networkRoot = body.Root.transform.parent;

            for (int frame = 0; frame < RELEASE_FRAMES; frame++)
            {
                networkRoot.position += Vector3.forward * (RUN_SPEED * FRAME);
                CreaturePoser.Pose(body, true, FRAME, _world);
            }

            Assert.AreEqual(0f, body.Idle.Weight, "idle остался на бегу");

            PoseFrames(body, SETTLE_FRAMES);

            Assert.AreEqual(1f, body.Idle.Weight, "idle не вернулся после остановки");
        }

        [Test]
        public void Stagger_UsesItsOwnHeadMotionAndIdleReturnsAfterIt()
        {
            CreatureBody body = Assemble();
            StaggerHeadSettings settings = new StaggerHeadSettings();

            PoseFrames(body, SETTLE_FRAMES);

            for (int frame = 0; frame < RELEASE_FRAMES; frame++)
                CreaturePoser.Pose(body, true, FRAME, _world, true, settings);

            Assert.AreEqual(0f, body.Idle.Weight, "idle спорит с ошеломлением");
            Assert.Greater(body.HeadStagger.Weight, 0f, "голова не показывает ошеломление");

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                CreaturePoser.Pose(body, true, FRAME, _world, false, settings);

            Assert.AreEqual(1f, body.Idle.Weight, "idle не вернулся после ошеломления");
            Assert.AreEqual(0f, body.HeadStagger.Weight, "ошеломление осталось после своей фазы");
        }

        [Test]
        public void Airborne_FadesTheStandingPose()
        {
            CreatureIdleMotion motion = new CreatureIdleMotion();

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                motion.Advance(_species.Idle, 0f, true, false, false, FRAME);

            for (int frame = 0; frame < RELEASE_FRAMES; frame++)
                motion.Advance(_species.Idle, 0f, false, false, false, FRAME);

            Assert.AreEqual(0f, motion.Weight);
        }

        [Test]
        public void DisabledSpecies_PreservesItsExistingPose()
        {
            CreatureIdleAnimationSettings disabled = new CreatureIdleAnimationSettings();
            CreatureIdleMotion motion = new CreatureIdleMotion();

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
                motion.Advance(disabled, 0f, true, false, false, FRAME);

            Assert.AreEqual(0f, motion.Weight);
        }

        [Test]
        public void Restore_RemovesThePreviousLayerWithoutAccumulatingTurns()
        {
            CreatureBody body = Assemble();

            PoseFrames(body, SETTLE_FRAMES);
            body.HeadStagger.RestoreHead(body.Rig);
            body.Idle.RestorePose(body.Rig);

            Transform hips = body.Rig.BoneOf(body.Rig.Definition.RootBone);
            Transform head = body.Rig.BoneOf(CreatureBone.Head);
            Vector3 hipsAtRest = hips.localPosition;
            Quaternion headAtRest = head.localRotation;

            for (int frame = 0; frame < OBSERVE_FRAMES; frame++)
            {
                body.Idle.Advance(_species.Idle, 0f, true, false, false, FRAME);
                body.Idle.Apply(body);
                body.Idle.RestorePose(body.Rig);
            }

            Assert.LessOrEqual(Vector3.Distance(hipsAtRest, hips.localPosition), POSITION_TOLERANCE);
            Assert.LessOrEqual(Quaternion.Angle(headAtRest, head.localRotation), ANGLE_TOLERANCE);
        }

        private CreatureBody Assemble()
        {
            Vector3 feet = new Vector3(0f, MovementTestWorld.GROUND_HEIGHT, 0f);
            GameObject networkRoot = new GameObject("Idle test network root");
            CreatureBody body = new CreatureAssembler(null, _objects).Assemble(_species, feet, Quaternion.identity);

            _created.Add(networkRoot);
            networkRoot.transform.position = feet;
            body.Root.transform.SetParent(networkRoot.transform, false);
            body.Root.transform.localPosition = Vector3.zero;

            return body;
        }

        private void PoseFrames(CreatureBody body, int frameCount)
        {
            for (int frame = 0; frame < frameCount; frame++)
                CreaturePoser.Pose(body, true, FRAME, _world);
        }

        private static Vector3[] FootPositionsOf(CreatureBody body)
        {
            Vector3[] positions = new Vector3[body.FootBones.Length];

            for (int index = 0; index < positions.Length; index++)
                positions[index] = body.Rig.BoneOf(body.FootBones[index]).position;

            return positions;
        }

        private static void AssertPlantedFeet(CreatureBody body, Vector3[] plantedFeet)
        {
            for (int index = 0; index < plantedFeet.Length; index++)
            {
                Vector3 foot = body.Rig.BoneOf(body.FootBones[index]).position;

                Assert.LessOrEqual(Vector3.Distance(plantedFeet[index], foot), POSITION_TOLERANCE, "idle сдвигает лапу " + index);
            }
        }
    }
}
