using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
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
    /// <summary>Позы плавания: игрок ложится вдоль движения и гребёт, на месте держится стоя; волколак гребёт лапами.</summary>
    [TestFixture]
    public sealed class SwimPoseTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string WEREWOLF_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
        private const float FRAME = 1f / 60f;
        private const int SETTLE_FRAMES = 120;
        private const float SWIM_SPEED = 4.8f;
        private const float LEAN_TOLERANCE_DEGREES = 6f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float STROKE_TRAVEL = 0.2f;

        /// <summary>Насколько ниже таза стопы лежащего пловца: в воде, а не над ней.</summary>
        private const float FEET_BELOW_HIPS = 0.1f;

        /// <summary>Стопа пловца от таза не дальше этой доли длины ноги: ноги поджаты, как в прыжке.</summary>
        private const float CLOSE_FEET_SHARE = 0.8f;

        /// <summary>Ниже этой доли длины ноги под тазом стопы лежащего пловца быть не должны: не висят ко дну.</summary>
        private const float LOWEST_FEET_SHARE = 0.6f;
        private const float FULL_ACTION = 1f;
        private const float NO_ACTION = 0f;
        private const bool IS_SWIMMING = true;
        private const bool IS_ALIVE = false;
        private const bool AT_SURFACE = false;
        private const bool UNDER_WATER = true;

        private static readonly CreatureBone[] _posedBones =
        {
            CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head,
            CreatureBone.LeftHand, CreatureBone.RightHand, CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private readonly List<GameObject> _created = new List<GameObject>();

        private CreatureRigView _rig;
        private GameObjectFactory _objects;
        private CharacterAnimationSettings _animation;
        private CharacterSwimPoseSettings _settings;
        private CharacterSwimPose _pose;
        private CharacterProportions _body;
        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
            GameObject root = new GameObject("Swim pose test");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            _animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            Assert.IsNotNull(model, MODEL_PATH);
            Assert.IsNotNull(definition, RIG_PATH);
            Assert.IsNotNull(_animation, ANIMATION_PATH);

            _created.Add(root);
            Object.Instantiate(model, root.transform, false);
            _rig = root.AddComponent<CreatureRigView>();
            _rig.Bind(definition);
            _body = CharacterProportions.Of(_rig, 1f, _animation);
            _settings = _animation.Body.SwimPose;
            _pose = new CharacterSwimPose();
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
        public void SwimmingAtTheSurface_LeansToTheSurfaceLimitWithTheHeadAboveTheBody()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);

            Assert.That(TorsoLeanDegrees(), Is.EqualTo(_settings.SurfaceMaxLeanDegrees).Within(LEAN_TOLERANCE_DEGREES));
            Assert.That(Bone(CreatureBone.Head).position.y, Is.GreaterThan(Bone(CreatureBone.Hips).position.y));
        }

        [Test]
        public void DivingStraightDown_GoesHeadFirst()
        {
            SwimFrames(Vector3.down * _animation.Body.SwimPose.FullStrokeSpeed, UNDER_WATER, NO_ACTION, SETTLE_FRAMES);

            Assert.That(TorsoLeanDegrees(), Is.GreaterThan(180f - LEAN_TOLERANCE_DEGREES * 2f));
            Assert.That(Bone(CreatureBone.Neck).position.y, Is.LessThan(Bone(CreatureBone.Hips).position.y));
        }

        [Test]
        public void TreadingInPlace_StaysUprightWithHandsInFrontOfTheChest()
        {
            SwimFrames(Vector3.zero, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);

            float chestZ = Bone(CreatureBone.Chest).position.z;
            Assert.That(TorsoLeanDegrees(), Is.EqualTo(_settings.TreadLeanDegrees).Within(LEAN_TOLERANCE_DEGREES));
            Assert.That(Bone(CreatureBone.LeftHand).position.z, Is.GreaterThan(chestZ));
            Assert.That(Bone(CreatureBone.RightHand).position.z, Is.GreaterThan(chestZ));
        }

        [Test]
        public void Strokes_MoveTheArmsInTurnAlongTheBody()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            float leftBefore = AlongTorso(CreatureBone.LeftHand);
            float rightBefore = AlongTorso(CreatureBone.RightHand);

            int halfStrokeFrames = Mathf.RoundToInt(_settings.StrokeSeconds * 0.5f / FRAME);
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, halfStrokeFrames);
            float leftAfter = AlongTorso(CreatureBone.LeftHand);

            Assert.That(Mathf.Abs(leftAfter - leftBefore), Is.GreaterThan(STROKE_TRAVEL), "рука гребёт вдоль тела");
            Assert.That(Mathf.Abs(rightBefore - leftBefore), Is.GreaterThan(STROKE_TRAVEL), "руки в противофазе");
        }

        [Test]
        public void Strike_TakesTheSwimmerOutOfTheSwimmingPose()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, FULL_ACTION, SETTLE_FRAMES);

            Assert.That(_pose.Weight, Is.EqualTo(0f));
            Assert.That(_pose.IsStroking, Is.False);
        }

        [Test]
        public void Strike_KeepsTheLegsKicking()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, FULL_ACTION, SETTLE_FRAMES);
            Quaternion first = Bone(CreatureBone.LeftFoot).localRotation;
            float widestTurn = 0f;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, FULL_ACTION, 1);
                widestTurn = Mathf.Max(widestTurn, Quaternion.Angle(first, Bone(CreatureBone.LeftFoot).localRotation));
            }

            Assert.That(_pose.LegsWeight, Is.EqualTo(1f));
            Assert.That(widestTurn, Is.GreaterThan(_settings.KickDegrees), "стопа бьёт поворотом и во время удара");
        }

        [Test]
        public void LyingSwimmer_KeepsTheFeetBelowTheHipsInTheWater()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);

            float hips = Bone(CreatureBone.Hips).position.y;
            float lowestAllowed = hips - _body.LegReach * LOWEST_FEET_SHARE;

            Assert.That(Bone(CreatureBone.LeftFoot).position.y, Is.InRange(lowestAllowed, hips - FEET_BELOW_HIPS));
            Assert.That(Bone(CreatureBone.RightFoot).position.y, Is.InRange(lowestAllowed, hips - FEET_BELOW_HIPS));
        }

        [TestCase(0f)]
        [TestCase(SWIM_SPEED)]
        public void Swimmer_KeepsTheFeetCloseToTheBody(float speed)
        {
            SwimFrames(Vector3.forward * speed, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);

            Vector3 hips = Bone(CreatureBone.Hips).position;

            Assert.That(Vector3.Distance(Bone(CreatureBone.LeftFoot).position, hips), Is.LessThan(_body.LegReach * CLOSE_FEET_SHARE));
            Assert.That(Vector3.Distance(Bone(CreatureBone.RightFoot).position, hips), Is.LessThan(_body.LegReach * CLOSE_FEET_SHARE));
        }

        [Test]
        public void Swimmer_BobsUpAndDownOnTheWater()
        {
            SwimFrames(Vector3.zero, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            float lowest = float.MaxValue;
            float highest = float.MinValue;
            int bobFrames = Mathf.CeilToInt(_settings.BobSeconds / FRAME);

            for (int frame = 0; frame < bobFrames; frame++)
            {
                SwimFrames(Vector3.zero, AT_SURFACE, NO_ACTION, 1);
                float height = Bone(CreatureBone.Hips).position.y;
                lowest = Mathf.Min(lowest, height);
                highest = Mathf.Max(highest, height);
            }

            Assert.That(highest - lowest, Is.GreaterThan(_settings.BobHeight), "тело не стоит в воде столбом");
        }

        [Test]
        public void Kick_MovesTheFootAlongTheBodyAsWellAsTurningIt()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            float lowest = float.MaxValue;
            float highest = float.MinValue;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, 1);
                float height = Bone(CreatureBone.LeftFoot).position.y;
                lowest = Mathf.Min(lowest, height);
                highest = Mathf.Max(highest, height);
            }

            Assert.That(highest - lowest, Is.GreaterThan(_settings.KickTravel), "стопа ходит, а не только поворачивается");
        }

        /// <remarks>Лучник стоит боком: таз повёрнут на четверть оборота, и удар ногой обязан идти вдоль таза, а не корня.</remarks>
        [Test]
        public void TurnedHips_KickAlongTheHipsNotTheRoot()
        {
            Transform hips = Bone(CreatureBone.Hips);
            Quaternion turned = Quaternion.Euler(0f, 90f, 0f) * hips.rotation;
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                _pose.RestorePose(_rig);
                hips.rotation = turned;
                _pose.Advance(IS_SWIMMING, IS_ALIVE, FULL_ACTION, _rig.transform.position, _rig.transform.rotation, AT_SURFACE, FRAME, _settings);
                _pose.Apply(_rig, _body, _settings);

                Vector3 foot = Bone(CreatureBone.LeftFoot).position - hips.position;
                minX = Mathf.Min(minX, foot.x);
                maxX = Mathf.Max(maxX, foot.x);
                minZ = Mathf.Min(minZ, foot.z);
                maxZ = Mathf.Max(maxZ, foot.z);
            }

            Assert.That(maxX - minX, Is.GreaterThan(maxZ - minZ), "не приставной шаг вдоль корня");
        }

        [Test]
        public void StrikeStart_StraightensTheBodyGradually()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            float before = _pose.Weight;

            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, FULL_ACTION, 1);

            Assert.That(before, Is.EqualTo(1f));
            Assert.That(_pose.Weight, Is.GreaterThan(0.9f), "за один кадр корпус почти не выпрямляется");
        }

        [Test]
        public void RestorePose_LeavesNoTrace()
        {
            Transform root = _rig.transform;
            Vector3[] positions = new Vector3[_posedBones.Length];
            Quaternion[] rotations = new Quaternion[_posedBones.Length];

            for (int index = 0; index < _posedBones.Length; index++)
            {
                positions[index] = Bone(_posedBones[index]).localPosition;
                rotations[index] = Bone(_posedBones[index]).localRotation;
            }

            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            _pose.RestorePose(_rig);

            for (int index = 0; index < _posedBones.Length; index++)
            {
                Assert.That(Vector3.Distance(Bone(_posedBones[index]).localPosition, positions[index]), Is.LessThan(POSITION_TOLERANCE), _posedBones[index].ToString());
                Assert.That(Quaternion.Angle(Bone(_posedBones[index]).localRotation, rotations[index]), Is.LessThan(0.01f), _posedBones[index].ToString());
            }

            Assert.That(root.position.y, Is.EqualTo(0f).Within(POSITION_TOLERANCE), "корень слой не двигает");
        }

        [Test]
        public void Werewolf_PaddlesWithItsPawsWhileSwimming()
        {
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(WEREWOLF_PATH);
            Assert.IsNotNull(species, WEREWOLF_PATH);

            Vector3 feet = new Vector3(0f, MovementTestWorld.GROUND_HEIGHT + 3f, 0f);
            CreatureBody wolf = new CreatureAssembler(null, _objects).Assemble(species, feet, Quaternion.identity);
            _created.Add(wolf.Root);
            Transform frontPaw = wolf.Rig.BoneOf(wolf.FootBones[0]);
            float lowest = float.MaxValue;
            float highest = float.MinValue;
            Vector3 previous = Vector3.zero;
            int forwardWhileHigh = 0;
            int backwardWhileHigh = 0;

            for (int frame = 0; frame < SETTLE_FRAMES * 2; frame++)
            {
                CreaturePoser.Pose(wolf, true, FRAME, _world, isSwimming: true);

                // От таза, а не от корня: тело ещё и покачивается на воде, и его ход смешался бы с гребком.
                Transform wolfHips = wolf.Rig.BoneOf(wolf.Rig.Definition.RootBone);
                Vector3 local = wolf.Root.transform.InverseTransformPoint(frontPaw.position) - wolf.Root.transform.InverseTransformPoint(wolfHips.position);
                bool isSettled = frame >= SETTLE_FRAMES;

                if (isSettled)
                {
                    lowest = Mathf.Min(lowest, local.y);
                    highest = Mathf.Max(highest, local.y);
                    bool isHigh = local.y > (lowest + highest) * 0.5f;
                    float forwardStep = local.z - previous.z;

                    if (isHigh && forwardStep > 0f)
                        forwardWhileHigh++;
                    else if (isHigh && forwardStep < 0f)
                        backwardWhileHigh++;
                }

                previous = local;
            }

            Assert.That(wolf.Swim.Weight, Is.EqualTo(1f));
            Assert.That(highest - lowest, Is.GreaterThan(species.Swim.FrontLift), "передняя лапа гребёт вверх-вниз");
            Assert.That(highest - lowest, Is.LessThan(species.Swim.FrontReach), "но в основном вперёд-назад, почти на одной высоте");
            Assert.That(forwardWhileHigh, Is.GreaterThan(backwardWhileHigh * 2), "вверху лапа идёт вперёд, гребок — внизу назад");

            Vector3 toes = frontPaw.rotation * Quaternion.Inverse(wolf.Rig.RestRotationOf(wolf.FootBones[0])) * Vector3.forward;
            Assert.That(toes.y, Is.LessThan(-0.3f), "в воде лапа смотрит носком вниз");
        }

        private void SwimFrames(Vector3 velocity, bool isHeadUnderWater, float actionWeight, int frames)
        {
            Transform root = _rig.transform;

            for (int frame = 0; frame < frames; frame++)
            {
                _pose.RestorePose(_rig);
                root.position += velocity * FRAME;
                _pose.Advance(IS_SWIMMING, IS_ALIVE, actionWeight, root.position, root.rotation, isHeadUnderWater, FRAME, _settings);
                _pose.Apply(_rig, _body, _settings);
            }
        }

        /// <summary>Где кость вдоль корпуса: от таза к шее, в метрах.</summary>
        private float AlongTorso(CreatureBone bone)
        {
            Vector3 hips = Bone(CreatureBone.Hips).position;
            Vector3 torso = (Bone(CreatureBone.Neck).position - hips).normalized;

            return Vector3.Dot(Bone(bone).position - hips, torso);
        }

        /// <summary>Наклон корпуса от вертикали: от таза к шее, без поворота головы.</summary>
        private float TorsoLeanDegrees()
        {
            Vector3 torso = Bone(CreatureBone.Neck).position - Bone(CreatureBone.Hips).position;

            return Vector3.Angle(Vector3.up, torso);
        }

        private Transform Bone(CreatureBone bone)
        {
            return _rig.BoneOf(bone);
        }
    }
}
