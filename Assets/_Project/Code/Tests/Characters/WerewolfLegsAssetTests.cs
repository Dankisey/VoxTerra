using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class WerewolfLegsAssetTests
    {
        private const string RIG_MODEL_PATH = "Assets/_Project/Art/Rigs/WerewolfRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/WerewolfRig.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string TAIL_PART = "Tail";
        private const float FRAME = 1f / 60f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float HALVES_OF_THE_STANCE = 2f;

        private const int STEP_FROM_Z = 4;
        private const int STEP_TO_Z = 8;
        private const float STEP_TOP = MovementTestWorld.GROUND_HEIGHT + 1f;

        private const float ON_THE_STEP_Z = 6.5f;

        private const float PAST_THE_STEP_Z = 12f;

        private readonly List<GameObject> _created = new List<GameObject>();

        private MovementTestWorld _world;
        private CreatureSpecies _species;
        private GameObjectFactory _objects;
        private readonly CreaturePoser _creaturePoser;
        private readonly CreatureRigBinder _creatureRigBinder;
        private readonly CreatureSpeciesValidator _creatureSpeciesValidator;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public WerewolfLegsAssetTests()
        {
            _creaturePoser = _testComposition.Get<CreaturePoser>();
            _creatureRigBinder = _testComposition.Get<CreatureRigBinder>();
            _creatureSpeciesValidator = _testComposition.Get<CreatureSpeciesValidator>();
            _footGroundQuery = _testComposition.Get<FootGroundQuery>();
        }

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _world = new MovementTestWorld();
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
            _world.Dispose();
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
            GameObject model = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RIG_MODEL_PATH));
            Transform[] bones = _creatureRigBinder.Bind(model.transform, rig);

            foreach (CreatureRigSlot slot in rig.Slots)
                Assert.IsNotNull(_creatureRigBinder.BoneOf(bones, slot.Slot), "missing bone " + slot.BoneName);

            AssertJoint(model, bones, CreatureBone.LeftFrontUpperLeg, -1f, 1f);
            AssertJoint(model, bones, CreatureBone.RightFrontUpperLeg, 1f, 1f);
            AssertJoint(model, bones, CreatureBone.LeftUpperLeg, -1f, -1f);
            AssertJoint(model, bones, CreatureBone.RightUpperLeg, 1f, -1f);

            Vector3 ankle = model.transform.InverseTransformPoint(_creatureRigBinder.BoneOf(bones, CreatureBone.LeftFrontFoot).position);

            Assert.AreEqual(WerewolfRigConstants.ANKLE_HEIGHT, ankle.y, POSITION_TOLERANCE, "ankle");
        }

        [Test]
        public void Species_IsValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(_creatureSpeciesValidator.TryValidate(_species, errors), string.Join("\n", errors));
        }

        [Test]
        public void Assembly_FindsEveryBoneAndBothGirdles()
        {
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));

            Assert.AreEqual(4, body.FootBones.Length);

            foreach (CreatureBone foot in body.FootBones)
                Assert.IsNotNull(body.Rig.BoneOf(foot), "missing foot bone " + foot);

            foreach (CreaturePart part in _species.Parts)
                Assert.IsNotNull(body.Rig.BoneOf(part.Bone), "part " + part.Name + " hangs on a missing bone");

            Assert.AreEqual(2, body.Pairs.Length);
            Assert.AreEqual(WerewolfRigConstants.GIRDLE_OFFSET, body.Pairs[0].ForwardOffset, POSITION_TOLERANCE, "front girdle");
            Assert.AreEqual(-WerewolfRigConstants.GIRDLE_OFFSET, body.Pairs[1].ForwardOffset, POSITION_TOLERANCE, "rear girdle");
            Assert.AreEqual(WerewolfRigConstants.JOINT_HEIGHT, body.Pairs[0].Body.HipHeight, POSITION_TOLERANCE, "joint height");
            Assert.AreEqual(WerewolfRigConstants.ANKLE_HEIGHT, body.Pairs[0].Body.AnkleHeight, POSITION_TOLERANCE, "ankle height");
        }

        [TestCase(1.5f, "walk")]
        [TestCase(4f, "trot")]
        public void WalkingOverAStep_KeepsTheLegRules(float speed, string gait)
        {
            PlaceStep();

            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));

            Run(body, speed, PAST_THE_STEP_Z, (frame, feet) => AssertLegRules(body, gait + ", frame " + frame));
        }

        [TestCase(1.2f, "walk")]
        [TestCase(4f, "trot")]
        public void WalkingOverAStep_KeepsTheBodyOutOfTheGround(float speed, string gait)
        {
            PlaceStep();

            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            HashSet<Transform> feet = new HashSet<Transform>();

            foreach (CreatureBone foot in body.FootBones)
                feet.Add(body.Rig.BoneOf(foot));

            Run(body, speed, PAST_THE_STEP_Z, (frame, placement) =>
            {
                foreach (MeshFilter part in body.Root.GetComponentsInChildren<MeshFilter>())
                {
                    bool isFoot = feet.Contains(part.transform.parent);
                    bool isTail = part.name == TAIL_PART;

                    if (isFoot || isTail)
                        continue;

                    AssertOutsideBlocks(part, gait + ", frame " + frame);
                }
            });
        }

        [Test]
        public void StandingOnTheStep_PutsAllFeetOnItsTop()
        {
            PlaceStep();

            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));

            Run(body, 1.5f, ON_THE_STEP_Z, (frame, feet) => { });

            for (int leg = 0; leg < body.FootBones.Length; leg++)
            {
                float footY = body.Rig.BoneOf(body.FootBones[leg]).position.y;

                Assert.AreEqual(STEP_TOP + WerewolfRigConstants.ANKLE_HEIGHT, footY, 0.02f, "foot " + leg + " is not on step");
            }
        }

        [Test]
        public void SameRun_GivesTheSamePose()
        {
            PlaceStep();

            List<float3> first = RecordRun();
            List<float3> second = RecordRun();

            Assert.AreEqual(first.Count, second.Count);

            for (int index = 0; index < first.Count; index++)
                Assert.IsTrue(first[index].Equals(second[index]), "pose differs at recording " + index);
        }

        [TestCase(1.2f, false)]
        [TestCase(2f, false)]
        [TestCase(3.5f, false)]
        [TestCase(5f, false)]
        [TestCase(1.2f, true)]
        [TestCase(2f, true)]
        [TestCase(3.5f, true)]
        [TestCase(5f, true)]
        public void Walking_DoesNotDragPlantedFeet(float speed, bool isCircling)
        {
            const float ALLOWED_SLIDE = 0.01f;
            const float CIRCLE_RADIUS = 6f;

            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            float3 root = new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f);
            float3[] before = new float3[body.FootBones.Length];
            bool[] wasPlanted = new bool[body.FootBones.Length];
            float yaw = 0f;
            float worst = 0f;
            string worstAt = string.Empty;

            for (int frame = 0; frame <= 360; frame++)
            {
                if (isCircling)
                    yaw += speed / CIRCLE_RADIUS * FRAME;

                root += new float3(math.sin(yaw), 0f, math.cos(yaw)) * (speed * FRAME);

                for (int leg = 0; leg < before.Length; leg++)
                    before[leg] = body.Feet.FootOf(leg);

                body.Root.transform.SetPositionAndRotation(root, quaternion.RotateY(yaw));
                _creaturePoser.Pose(body, true, FRAME, _world);

                for (int leg = 0; leg < before.Length; leg++)
                {
                    float slide = math.distance(before[leg].xz, body.Feet.FootOf(leg).xz);

                    if (frame > 0 && wasPlanted[leg] && body.Feet.IsPlanted(leg) && slide > worst)
                    {
                        worst = slide;
                        worstAt = "frame " + frame + ", leg " + leg;
                    }

                    wasPlanted[leg] = body.Feet.IsPlanted(leg);
                }
            }

            Assert.LessOrEqual(worst, ALLOWED_SLIDE, "planted foot slid by " + worst.ToString("F3") + " m per frame: " + worstAt);
        }

        [Test]
        public void WalkingBackwardsAfterRunning_KeepsTrotAndPlantedPaws()
        {
            const int RUN_FRAMES = 120;
            const int FRAMES = 720;
            const int STEADY_FROM_FRAME = 210;
            const int STEADY_TO_FRAME = 510;
            const int MIN_PLANTED_PAWS = 2;
            const int MIN_LIFTS_PER_PAW = 4;
            const int ALLOWED_RHYTHM_SPREAD_FRAMES = 4;
            const float BACKWARD_SPEED = 2f;
            const float ALLOWED_SLIDE = 0.01f;
            const float ALLOWED_PAW_HEIGHT = 0.5f;
            const int WALL_FROM_Z = -5;
            const int WALL_TO_Z = -4;
            const int WALL_BLOCKS = 3;

            MobSpeciesDefinition wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);

            Assert.IsNotNull(wolf, WOLF_PATH);

            int ground = (int)MovementTestWorld.GROUND_HEIGHT;
            _world.PlaceBlocksInBox(new int3(-4, ground, WALL_FROM_Z), new int3(4, ground + WALL_BLOCKS - 1, WALL_TO_Z), BlockType.Stone);

            float wallStop = WALL_TO_Z + 1f + wolf.Radius;
            float3 root = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 0.5f);
            CreatureBody body = Assemble(root);
            float3[] before = new float3[body.FootBones.Length];
            bool[] wasPlanted = new bool[body.FootBones.Length];
            int[] lifts = new int[body.FootBones.Length];
            LiftRhythm rhythm = new LiftRhythm(body.FootBones.Length);
            float speed = wolf.MoveSpeed;
            float worstSlide = 0f;

            for (int frame = 0; frame < FRAMES; frame++)
            {
                bool isAfterRun = frame >= RUN_FRAMES;
                bool isSteady = frame >= STEADY_FROM_FRAME && frame < STEADY_TO_FRAME;

                if (isAfterRun)
                    speed = math.max(speed - wolf.Acceleration * FRAME, -BACKWARD_SPEED);

                root.z = math.max(root.z + speed * FRAME, wallStop);

                for (int leg = 0; leg < before.Length; leg++)
                    before[leg] = body.Feet.FootOf(leg);

                body.Root.transform.SetPositionAndRotation(root, Quaternion.identity);
                _creaturePoser.Pose(body, true, FRAME, _world);

                if (frame == RUN_FRAMES - 1)
                    Assert.AreEqual(1, body.Feet.GaitIndex, "wolf did not reach gallop before retreat");

                if (isAfterRun)
                    AssertLegRules(body, "frame " + frame);

                int planted = 0;

                for (int leg = 0; leg < before.Length; leg++)
                {
                    bool isPlanted = body.Feet.IsPlanted(leg);
                    bool hasLifted = wasPlanted[leg] && isPlanted == false;
                    bool hasKeptSupport = wasPlanted[leg] && isPlanted;

                    if (isPlanted)
                        planted++;

                    if (isSteady && hasLifted)
                        lifts[leg]++;

                    if (isAfterRun && hasKeptSupport)
                        worstSlide = math.max(worstSlide, math.distance(before[leg].xz, body.Feet.FootOf(leg).xz));

                    Vector3 paw = body.Rig.BoneOf(body.FootBones[leg]).position;

                    Assert.Less(paw.y - root.y, ALLOWED_PAW_HEIGHT, "frame " + frame + ": paw " + leg + " raised at rear wall");
                    wasPlanted[leg] = isPlanted;
                }

                if (isSteady)
                {
                    Assert.AreEqual(-BACKWARD_SPEED, body.Feet.BodyVelocity.z, 0.001f, "steady retreat segment ended early");
                    Assert.AreEqual(0, body.Feet.GaitIndex, "gallop remained during retreat at 2 m/s");
                    Assert.GreaterOrEqual(planted, MIN_PLANTED_PAWS, "frame " + frame + ": retreat lost two supports");
                }

                rhythm.Record(body.Feet, frame, isSteady);
            }

            for (int leg = 0; leg < lifts.Length; leg++)
                Assert.GreaterOrEqual(lifts[leg], MIN_LIFTS_PER_PAW, "paw " + leg + " barely stepped backward");

            Assert.LessOrEqual(rhythm.Spread, ALLOWED_RHYTHM_SPREAD_FRAMES, "retreat rhythm differs by " + rhythm.Spread + " frames");
            Assert.LessOrEqual(worstSlide, ALLOWED_SLIDE, "planted retreat paw slid by " + worstSlide.ToString("F3") + " m per frame");
            Assert.AreEqual(wallStop, root.z, POSITION_TOLERANCE, "wolf did not reach wall with rear girdle");
        }

        [Test]
        public void FastGait_LiftsTheFrontLegsTogether()
        {
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            float3 root = new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f);
            int pairedLifts = 0;
            bool wasFrontInAir = false;

            for (int frame = 0; frame <= 360; frame++)
            {
                root.z += 5f * FRAME;
                body.Root.transform.position = root;
                _creaturePoser.Pose(body, true, FRAME, _world);

                bool isFrontInAir = body.Feet.IsPlanted(0) == false && body.Feet.IsPlanted(1) == false;

                if (frame > 120)
                {
                    Assert.AreEqual(1, body.Feet.GaitIndex, "not using fast gait at 5 m/s");

                    if (isFrontInAir && wasFrontInAir == false)
                        pairedLifts++;
                }

                wasFrontInAir = isFrontInAir;
            }

            Assert.GreaterOrEqual(pairedLifts, 5, "front paws barely lifted in pairs");
        }

        [TestCase(1.2f)]
        [TestCase(2f)]
        [TestCase(3.5f)]
        [TestCase(5f)]
        public void HindPaw_NeverOvertakesTheFrontPaw(float speed)
        {
            CreatureTestMotionSettings settings = new CreatureTestMotionSettings();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            CreatureTestMotion motion = new CreatureTestMotion(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f), 0f);

            motion.Restart(settings);

            for (int frame = 0; frame <= 900; frame++)
            {
                motion.Step(CreatureTestRoute.Line, float3.zero, speed, FRAME, _world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedFeetPosition, motion.Rotation);
                _creaturePoser.Pose(body, true, FRAME, _world);

                float3 forward = math.mul(motion.Rotation, math.forward());

                for (int side = 0; side < 2; side++)
                {
                    int hind = side + 2;

                    if (body.Feet.IsPlanted(side) && body.Feet.IsPlanted(hind))
                        continue;

                    float gap = math.dot(body.Feet.FootOf(side) - body.Feet.FootOf(hind), forward);

                    Assert.GreaterOrEqual(gap, body.Pairs[1].Body.MinFootSeparation - 0.001f, "frame " + frame + ", side " + side + ": rear paw is " + gap.ToString("F2") + " m from front paw");
                }
            }

        }

        [Test]
        public void AfterAGaitChange_PairsLiftTogether()
        {
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            float3 root = new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f);
            int splitFrames = 0;

            for (int frame = 0; frame <= 360; frame++)
            {
                root.z += (frame < 180 ? 2f : 5f) * FRAME;
                body.Root.transform.position = root;
                _creaturePoser.Pose(body, true, FRAME, _world);

                if (frame < 270)
                    continue;

                Assert.AreEqual(1, body.Feet.GaitIndex, "not using fast gait at 5 m/s");

                if (body.Feet.IsPlanted(0) != body.Feet.IsPlanted(1) || body.Feet.IsPlanted(2) != body.Feet.IsPlanted(3))
                    splitFrames++;
            }

            Assert.AreEqual(0, splitFrames, "pairs still broken one and a half seconds after gait change");
        }

        [TestCase(1.2f, 0.05f)]
        [TestCase(2f, 0.15f)]
        [TestCase(3.5f, 0.3f)]
        [TestCase(5f, 0.6f)]
        public void Stairs_FeetKeepLanding(float speed, float allowedAllInAir)
        {
            const int DEPTH = 2;

            int z = 4;

            for (int step = 1; step <= 5; step++, z += DEPTH)
                _world.PlaceBlocksInBox(new int3(-4, 11, z), new int3(4, 10 + step, z + DEPTH - 1), BlockType.Stone);

            _world.PlaceBlocksInBox(new int3(-4, 11, z), new int3(4, 15, z + 3), BlockType.Stone);
            z += 4;

            for (int step = 4; step >= 1; step--, z += DEPTH)
                _world.PlaceBlocksInBox(new int3(-4, 11, z), new int3(4, 10 + step, z + DEPTH - 1), BlockType.Stone);

            CreatureBody body = Assemble(new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 0f));
            float3 root = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 0f);
            int frames = 0;
            int allInAir = 0;

            while (root.z < z + 2f)
            {
                root.z += speed * FRAME;

                if (_footGroundQuery.TryFindGround(_world, root, 1.05f, 3f, out float ground))
                    root.y = ground;

                body.Root.transform.position = root;
                _creaturePoser.Pose(body, true, FRAME, _world);

                bool isAnyPlanted = false;

                for (int leg = 0; leg < body.FootBones.Length; leg++)
                {
                    isAnyPlanted |= body.Feet.IsPlanted(leg);

                    Assert.IsFalse(_world.IsSolid((int3)math.floor(body.Feet.FootOf(leg))), "frame " + frames + ": foot " + leg + " in block");
                }

                frames++;

                if (isAnyPlanted == false)
                    allInAir++;
            }

            float share = allInAir / (float)frames;

            Assert.LessOrEqual(share, allowedAllInAir, "all paws airborne over " + (share * 100f).ToString("F0") + "% of route");
        }

        [TestCase(1.2f)]
        [TestCase(2f)]
        public void TurningOnTheSpot_KeepsPawsUnderTheirGirdle(float speed)
        {
            const float WIDE = 0.4f;
            const int ALLOWED_WIDE_FRAMES = 20;

            CreatureTestMotionSettings settings = new CreatureTestMotionSettings();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            CreatureTestMotion motion = new CreatureTestMotion(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f), 0f);
            int wideFrames = 0;

            motion.Restart(settings);

            for (int frame = 0; frame <= 900; frame++)
            {
                motion.Step(CreatureTestRoute.Line, float3.zero, speed, FRAME, _world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedFeetPosition, motion.Rotation);
                _creaturePoser.Pose(body, true, FRAME, _world);

                if (IsAnyPawWide(body, motion.Rotation, WIDE))
                    wideFrames++;
            }

            Assert.LessOrEqual(wideFrames, ALLOWED_WIDE_FRAMES, "paws wider than " + WIDE + " m in " + wideFrames + " frames");
        }

        [TestCase(5f)]
        [TestCase(2f)]
        public void FollowingASlowlyWalkingPlayer_DoesNotStutter(float speed)
        {
            const int ALLOWED_STARTS_AND_STOPS = 20;
            const int ALLOWED_GAIT_SWITCHES = 2;
            const float MOVING_SPEED = 0.05f;

            CreatureTestMotionSettings settings = new CreatureTestMotionSettings();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            CreatureTestMotion motion = new CreatureTestMotion(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f), 0f);
            float3 previous = motion.RenderedFeetPosition;
            float playerWalked = 0f;
            bool wasMoving = false;
            int lastGait = 0;
            int startsAndStops = 0;
            int gaitSwitches = 0;

            motion.Restart(settings);

            for (int frame = 0; frame < 900; frame++)
            {
                bool isPlayerWalking = frame >= 180 && ((frame - 180) / 30) % 2 == 0;

                if (isPlayerWalking)
                    playerWalked += FRAME;

                float3 player = new float3(0f, MovementTestWorld.GROUND_HEIGHT, 8f + playerWalked);

                motion.Step(CreatureTestRoute.FollowPlayer, player, speed, FRAME, _world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedFeetPosition, motion.Rotation);
                _creaturePoser.Pose(body, true, FRAME, _world);

                bool isMoving = math.length((motion.RenderedFeetPosition - previous).xz) / FRAME > MOVING_SPEED;
                bool isWatched = frame >= 180;

                if (isWatched && isMoving != wasMoving)
                    startsAndStops++;

                if (isWatched && body.Feet.GaitIndex != lastGait)
                    gaitSwitches++;

                previous = motion.RenderedFeetPosition;
                wasMoving = isMoving;
                lastGait = body.Feet.GaitIndex;
            }

            Assert.LessOrEqual(startsAndStops, ALLOWED_STARTS_AND_STOPS, "creature jerks; starts and stops: " + startsAndStops);
            Assert.LessOrEqual(gaitSwitches, ALLOWED_GAIT_SWITCHES, "gait switches on every burst: " + gaitSwitches);
        }

        [TestCase(1.5f)]
        [TestCase(3f)]
        public void GallopWithSmallCourseCorrections_KeepsStanceAndRhythm(float correctionDegrees)
        {
            const int FRAMES = 540;
            const int SETTLED_FROM_FRAME = 150;
            const int FRAMES_PER_CORRECTION = 30;
            const float AIM_DISTANCE = 50f;
            const float SPLAYED_STANCE_SHARE = 4f / 3f;
            const int ALLOWED_SPLAYED_FRAMES = 5;
            const int ALLOWED_RHYTHM_SPREAD_FRAMES = 4;

            MobSpeciesDefinition wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
            CreatureTestMotionSettings settings = new CreatureTestMotionSettings();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            CreatureTestMotion motion = new CreatureTestMotion(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f), 0f);
            LiftRhythm rhythm = new LiftRhythm(body.FootBones.Length);
            int splayedFrames = 0;

            Assert.IsNotNull(wolf, WOLF_PATH);
            motion.Restart(settings);

            for (int frame = 0; frame < FRAMES; frame++)
            {
                bool isAimedRight = (frame / FRAMES_PER_CORRECTION) % 2 == 0;
                float aim = math.radians(isAimedRight ? correctionDegrees : -correctionDegrees);
                float3 target = motion.FeetPosition + new float3(math.sin(aim), 0f, math.cos(aim)) * AIM_DISTANCE;

                motion.Step(CreatureTestRoute.ToCrosshair, target, wolf.MoveSpeed, FRAME, _world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedFeetPosition, motion.Rotation);
                _creaturePoser.Pose(body, true, FRAME, _world);

                bool isSettled = frame >= SETTLED_FROM_FRAME;

                if (isSettled && IsAnyGirdleSplayed(body, motion.Rotation, SPLAYED_STANCE_SHARE))
                    splayedFrames++;

                rhythm.Record(body.Feet, frame, isSettled);
            }

            Assert.AreEqual(1, body.Feet.GaitIndex, "not galloping at wolf speed");
            Assert.LessOrEqual(splayedFrames, ALLOWED_SPLAYED_FRAMES, "paws splayed in " + splayedFrames + " frames");
            Assert.LessOrEqual(rhythm.Spread, ALLOWED_RHYTHM_SPREAD_FRAMES, "intervals between one paw's takeoffs differ by " + rhythm.Spread + " frames");
        }

        [Test]
        public void DebugMotion_ClimbsAStepButNotAWall()
        {
            CreatureTestMotionSettings settings = new CreatureTestMotionSettings();

            PlaceStep();
            _world.PlaceBlocksInBox(new int3(-3, 12, 12), new int3(3, 13, 12), BlockType.Stone);

            CreatureTestMotion motion = new CreatureTestMotion(new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 0.5f), 0f);
            float3 target = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 30f);
            bool wasOnStep = false;

            for (int frame = 0; frame < 600; frame++)
            {
                motion.Step(CreatureTestRoute.ToCrosshair, target, 3f, FRAME, _world, settings);

                if (motion.FeetPosition.z > STEP_FROM_Z + 0.5f && motion.FeetPosition.z < STEP_TO_Z)
                    wasOnStep |= math.abs(motion.FeetPosition.y - STEP_TOP) < POSITION_TOLERANCE;
            }

            Assert.IsTrue(wasOnStep, "creature did not climb one-block step");
            Assert.IsTrue(motion.IsBlocked, "two-block wall did not stop creature");
            Assert.Less(motion.FeetPosition.z, 12f, "creature passed through wall");
        }

        private void PlaceStep()
        {
            _world.PlaceBlocksInBox(
                new int3(-3, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, STEP_FROM_Z),
                new int3(3, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, STEP_TO_Z),
                BlockType.Stone
            );
        }

        [TestCase(2)]
        [TestCase(3)]
        public void AtAWall_PawsStayDownAndOutOfIt_EvenWhileTurning(int wallBlocks)
        {
            const float RADIUS = 0.45f;
            const float RAISED = 0.5f;
            int ground = (int)MovementTestWorld.GROUND_HEIGHT;
            _world.PlaceBlocksInBox(new int3(-4, ground, 2), new int3(4, ground + wallBlocks - 1, 4), BlockType.Stone);
            float wallFace = 2f - RADIUS;
            float3 root = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, wallFace - 3f);
            CreatureBody body = Assemble(root);

            for (int frame = 0; frame < 360; frame++)
            {
                root.z = math.min(root.z + 3f * FRAME, wallFace);
                float yaw = frame < 180 ? 0f : math.radians((frame - 180) * 1.5f);
                body.Root.transform.SetPositionAndRotation(root, Quaternion.Euler(0f, math.degrees(yaw), 0f));
                _creaturePoser.Pose(body, true, FRAME, _world);

                for (int leg = 0; leg < body.FootBones.Length; leg++)
                {
                    Vector3 paw = body.Rig.BoneOf(body.FootBones[leg]).position;
                    float3 probe = (float3)paw + new float3(0f, 0.02f, 0f);

                    Assert.IsFalse(_world.IsSolid((int3)math.floor(probe)), "frame " + frame + ": paw " + leg + " in wall");
                    Assert.That(paw.y - root.y, Is.LessThan(RAISED), "frame " + frame + ": paw " + leg + " lifted onto wall");
                }
            }
        }

        private CreatureBody Assemble(float3 feet)
        {
            CreatureBody body = new CreatureAssembler(null, _objects,
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                creatureLayerOrderFactoryDependency: _testComposition.Get<CreatureLayerOrderFactory>(),
                creatureLegLayoutDependency: _testComposition.Get<CreatureLegLayout>(),
                creatureWingFinderDependency: _testComposition.Get<CreatureWingFinder>(),
                footCadenceDependency: _testComposition.Get<FootCadence>(),
                footGroundQueryDependency: _footGroundQuery,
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

        private GameObject Instantiate(GameObject asset)
        {
            GameObject instance = Object.Instantiate(asset);

            _created.Add(instance);

            return instance;
        }

        private void Run(CreatureBody body, float speed, float stopZ, System.Action<int, FootPlacement> check)
        {
            const int STAND_FRAMES = 120;

            int moveFrames = (int)(stopZ / (speed * FRAME));

            for (int frame = 0; frame <= moveFrames + STAND_FRAMES; frame++)
            {
                float z = math.min(frame, moveFrames) * speed * FRAME;
                float3 root = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, z);

                if (_footGroundQuery.TryFindGround(_world, root, 1.05f, 3f, out float ground))
                    root.y = ground;

                body.Root.transform.position = root;
                _creaturePoser.Pose(body, true, FRAME, _world);

                check(frame, body.Feet);
            }
        }

        private List<float3> RecordRun()
        {
            List<float3> record = new List<float3>();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));

            Run(body, 4f, PAST_THE_STEP_Z, (frame, feet) =>
            {
                foreach (CreatureBone foot in body.FootBones)
                    record.Add(body.Rig.BoneOf(foot).position);
            });

            return record;
        }

        private bool IsAnyPawWide(CreatureBody body, quaternion rotation, float wide)
        {
            quaternion inverse = math.inverse(rotation);

            for (int leg = 0; leg < body.FootBones.Length; leg++)
            {
                float3 fromGirdle = body.Feet.FootOf(leg) - body.Feet.HipOf(leg / 2);
                float side = math.abs(math.mul(inverse, fromGirdle).x);

                if (side > wide)
                    return true;
            }

            return false;
        }

        private bool IsAnyGirdleSplayed(CreatureBody body, quaternion rotation, float stanceShare)
        {
            quaternion inverse = math.inverse(rotation);

            for (int pair = 0; pair < body.Pairs.Length; pair++)
            {
                float3 hip = body.Feet.HipOf(pair);
                float left = math.mul(inverse, body.Feet.FootOf(pair * 2) - hip).x;
                float right = math.mul(inverse, body.Feet.FootOf(pair * 2 + 1) - hip).x;
                float stanceWidth = body.Pairs[pair].Body.StanceHalfWidth * HALVES_OF_THE_STANCE;

                if (right - left > stanceWidth * stanceShare)
                    return true;
            }

            return false;
        }

        private void AssertLegRules(CreatureBody body, string message)
        {
            for (int leg = 0; leg < body.FootBones.Length; leg++)
            {
                CharacterProportions proportions = body.Pairs[leg / 2].Body;
                float3 hip = body.Feet.HipOf(leg / 2);
                float3 foot = body.Rig.BoneOf(body.FootBones[leg]).position;
                float limit = proportions.LegReach + proportions.MinFootSeparation * 0.5f + 0.001f;
                int3 block = (int3)math.floor(foot);

                Assert.LessOrEqual(foot.y, hip.y - proportions.FootClearance + 0.001f, message + ": foot " + leg + " above joint");
                Assert.LessOrEqual(math.distance(hip, foot), limit, message + ": foot " + leg + " beyond leg length");
                Assert.IsFalse(_world.IsSolid(block), message + ": foot " + leg + " in block " + block);
            }
        }

        private void AssertOutsideBlocks(MeshFilter part, string message)
        {
            const float INSET = 0.03f;
            const float STEP = 0.0625f;

            Bounds bounds = part.sharedMesh.bounds;
            Matrix4x4 toWorld = part.transform.localToWorldMatrix;

            for (float x = bounds.min.x + INSET; x < bounds.max.x; x += STEP)
            {
                for (float y = bounds.min.y + INSET; y < bounds.max.y; y += STEP)
                {
                    for (float z = bounds.min.z + INSET; z < bounds.max.z; z += STEP)
                    {
                        float3 point = toWorld.MultiplyPoint3x4(new Vector3(x, y, z));
                        int3 block = (int3)math.floor(point);

                        Assert.IsFalse(_world.IsSolid(block), message + ": part " + part.name + " in block " + block);
                    }
                }
            }
        }

        private void AssertJoint(GameObject model, Transform[] bones, CreatureBone bone, float side, float girdle)
        {
            Vector3 joint = model.transform.InverseTransformPoint(_testComposition.Get<CreatureRigBinder>().BoneOf(bones, bone).position);

            Assert.AreEqual(side * WerewolfRigConstants.LEG_SIDE, joint.x, POSITION_TOLERANCE, bone + ": side");
            Assert.AreEqual(WerewolfRigConstants.JOINT_HEIGHT, joint.y, POSITION_TOLERANCE, bone + ": height");
            Assert.AreEqual(girdle * WerewolfRigConstants.GIRDLE_OFFSET, joint.z, POSITION_TOLERANCE, bone + ": girdle");
        }

        private sealed class LiftRhythm
        {
            private const int NO_LIFT = -1;

            private readonly bool[] _wasPlanted;
            private readonly int[] _lastLiftFrames;
            private readonly int[] _shortestGaps;
            private readonly int[] _longestGaps;

            public LiftRhythm(int legCount)
            {
                _wasPlanted = new bool[legCount];
                _lastLiftFrames = new int[legCount];
                _shortestGaps = new int[legCount];
                _longestGaps = new int[legCount];

                for (int leg = 0; leg < legCount; leg++)
                {
                    _lastLiftFrames[leg] = NO_LIFT;
                    _shortestGaps[leg] = int.MaxValue;
                }
            }

            public int Spread
            {
                get
                {
                    int spread = 0;

                    for (int leg = 0; leg < _longestGaps.Length; leg++)
                    {
                        bool hasGaps = _longestGaps[leg] > 0;

                        if (hasGaps)
                            spread = math.max(spread, _longestGaps[leg] - _shortestGaps[leg]);
                    }

                    return spread;
                }
            }

            public void Record(FootPlacement feet, int frame, bool isWatched)
            {
                for (int leg = 0; leg < _wasPlanted.Length; leg++)
                {
                    bool isPlanted = feet.IsPlanted(leg);
                    bool hasLifted = isWatched && _wasPlanted[leg] && isPlanted == false;

                    _wasPlanted[leg] = isPlanted;

                    if (hasLifted == false)
                        continue;

                    if (_lastLiftFrames[leg] != NO_LIFT)
                    {
                        int gap = frame - _lastLiftFrames[leg];
                        _shortestGaps[leg] = math.min(_shortestGaps[leg], gap);
                        _longestGaps[leg] = math.max(_longestGaps[leg], gap);
                    }

                    _lastLiftFrames[leg] = frame;
                }
            }
        }
    }
}
