using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Крылатое на настоящих ассетах: арматура совпадает со скриптом сборки, вид собирается
    /// без потерянных ссылок, крылья машут воспроизводимо, а полёт над сгенерированным
    /// рельефом держит высоту в коридоре.
    /// </summary>
    /// <remarks>
    /// Как и у волколака, читаются настоящие файлы: ловить тест должен правку ассета или
    /// скрипта Blender, разъехавшуюся с кодом. Мир для полёта — настоящий генератор рельефа.
    /// </remarks>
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

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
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

        /// <remarks>Числа живут в скрипте Blender и в <see cref="WingedRigConstants"/>, связи между ними нет.</remarks>
        [Test]
        public void Rig_MatchesItsConstants()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            GameObject model = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RIG_MODEL_PATH)));
            Transform[] bones = CreatureRigBinder.Bind(model.transform, rig);

            foreach (CreatureRigSlot slot in rig.Slots)
                Assert.IsNotNull(CreatureRigBinder.BoneOf(bones, slot.Slot), "нет кости " + slot.BoneName);

            Vector3 hips = PointOf(model, bones, CreatureBone.LeftUpperLeg);
            Vector3 ankle = PointOf(model, bones, CreatureBone.LeftFoot);
            Vector3 leftWingRoot = PointOf(model, bones, CreatureBone.LeftWingUpper);
            Vector3 rightWingRoot = PointOf(model, bones, CreatureBone.RightWingUpper);
            Vector3 leftWrist = PointOf(model, bones, CreatureBone.LeftWingTip);

            Assert.AreEqual(WingedRigConstants.HIP_HEIGHT, hips.y, POSITION_TOLERANCE, "таз");
            Assert.AreEqual(WingedRigConstants.ANKLE_HEIGHT, ankle.y, POSITION_TOLERANCE, "щиколотка");
            Assert.AreEqual(WingedRigConstants.WING_HEIGHT, leftWingRoot.y, POSITION_TOLERANCE, "плечо крыла");
            Assert.AreEqual(-WingedRigConstants.WING_ROOT_SIDE, leftWingRoot.x, POSITION_TOLERANCE, "левое крыло не слева");
            Assert.AreEqual(WingedRigConstants.WING_ROOT_SIDE, rightWingRoot.x, POSITION_TOLERANCE, "правое крыло не справа");
            Assert.Less(leftWrist.x, leftWingRoot.x, "кисть левого крыла не дальше от тела, чем плечо");
        }

        [Test]
        public void Species_IsValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(CreatureSpeciesValidator.TryValidate(_species, errors), string.Join("\n", errors));
        }

        /// <summary>Собранное существо нашло свои кости, получило крылья и одну пару лапок.</summary>
        [Test]
        public void Assembly_HasWingsAndLegs()
        {
            CreatureBody body = Assemble(new float3(0f, 20f, 0f));

            Assert.IsTrue(body.HasWings, "крыльев нет");
            Assert.AreEqual(2, body.FootBones.Length);
            Assert.AreEqual(1, body.Pairs.Length);

            foreach (CreaturePart part in _species.Parts)
                Assert.IsNotNull(body.Rig.BoneOf(part.Bone), "часть " + part.Name + " висит на отсутствующей кости");
        }

        /// <remarks>
        /// Главное отличие перепончатого крыла от птичьего по референсам: вниз оно идёт расправленным,
        /// вверх — сложенным в локте и запястье. Одинаковый сгиб в обе стороны пользователь прочёл птичьим.
        /// </remarks>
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
                CreaturePoser.Pose(body, false, period / 40f, world);

                float reach = WingSpanOf(body);
                float phase = body.Wings.Phase;
                bool isMiddleOfDownStroke = phase > 0.2f && phase < 0.3f;
                bool isMiddleOfUpStroke = phase > 0.7f && phase < 0.8f;

                if (isMiddleOfDownStroke)
                    downStrokeReach = math.max(downStrokeReach, reach);

                if (isMiddleOfUpStroke)
                    upStrokeReach = math.min(upStrokeReach, reach);
            }

            Assert.Less(upStrokeReach, downStrokeReach * 0.75f, "на взмахе вверх крыло не сложено: " + upStrokeReach.ToString("F2") + " против " + downStrokeReach.ToString("F2"));
        }

        /// <summary>Запястье крыла за взмах уходит и выше, и ниже плеча.</summary>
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
                CreaturePoser.Pose(body, false, FRAME, world);

                float wristAboveShoulder = WristOf(body, LEFT).y - body.Rig.BoneOf(CreatureBone.LeftWingUpper).position.y;

                highest = math.max(highest, wristAboveShoulder);
                lowest = math.min(lowest, wristAboveShoulder);
            }

            Assert.Greater(highest, ENOUGH, "запястье не поднимается выше плеча");
            Assert.Less(lowest, -ENOUGH, "запястье не опускается ниже плеча");
        }

        /// <remarks>Фаза идёт от времени, и тот же прогон обязан дать ту же позу побитово.</remarks>
        [Test]
        public void SameRun_GivesTheSamePose()
        {
            List<float3> first = RecordFlight();
            List<float3> second = RecordFlight();

            Assert.AreEqual(first.Count, second.Count);

            for (int index = 0; index < first.Count; index++)
                Assert.AreEqual(first[index], second[index], "точка " + index);
        }

        /// <summary>На земле крылья складываются: запястье оказывается у тела, а не в стороне.</summary>
        /// <remarks>Мышь не садится, но существо, которое и летает, и ходит, обязано уметь сложить крылья.</remarks>
        [Test]
        public void Grounded_FoldsTheWings()
        {
            CreatureBody body = Assemble(new float3(0f, 20f, 0f));
            TerrainSurfaceWorld world = new TerrainSurfaceWorld(SEED, Terrain());

            for (int frame = 0; frame < 60; frame++)
                CreaturePoser.Pose(body, true, FRAME, world);

            float reach = math.abs(body.Root.transform.InverseTransformPoint(WristOf(body, LEFT)).x);

            Assert.AreEqual(1f, body.Wings.FoldWeight, 0.01f, "крылья не сложились");
            Assert.Less(reach, WingedRigConstants.WING_TIP_SIDE * 0.5f, "сложенное крыло торчит в сторону");
        }

        /// <remarks>
        /// Критерий шага 5 вехи M6: над сгенерированным рельефом ступни ни на одном кадре не ниже зазора
        /// над землёй под собой и не выше высоты полёта над самой высокой землёй вокруг — то есть существо
        /// не врезается в холм и не улетает в небо.
        /// </remarks>
        [TestCase(2f, CreatureDebugMode.Line)]
        [TestCase(5f, CreatureDebugMode.Line)]
        [TestCase(5f, CreatureDebugMode.Circle)]
        public void Flight_StaysInTheHeightCorridor(float speed, CreatureDebugMode mode)
        {
            const float ABOVE_TOLERANCE = 0.25f;

            TerrainSurfaceWorld world = new TerrainSurfaceWorld(SEED, Terrain());
            CreatureDebugSettings settings = Track(ScriptableObject.CreateInstance<CreatureDebugSettings>());
            SetFloat(settings, "_lineLength", 60f);
            SetFloat(settings, "_circleRadius", 12f);

            float ground = world.SurfaceHeightAt(0, 0) + 1f;
            CreatureDebugMotion motion = new CreatureDebugMotion(new float3(0.5f, ground + settings.HoverHeight, 0.5f), 0f, true);
            float lowest = float.MaxValue;
            float highestOverSurroundings = float.MinValue;

            motion.Restart(settings);

            for (int frame = 0; frame < 1800; frame++)
            {
                motion.Step(mode, float3.zero, speed, FRAME, world, settings);

                float feet = motion.RenderedPosition.y;
                float surroundings = HighestGroundAround(world, motion.RenderedPosition, 2f * settings.FlightLookAhead);

                lowest = math.min(lowest, motion.HeightAboveGround(world, settings));
                highestOverSurroundings = math.max(highestOverSurroundings, feet - surroundings);
            }

            Assert.GreaterOrEqual(lowest, settings.MinClearance - POSITION_TOLERANCE, "ступни опустились к земле на " + lowest.ToString("F2") + " м");
            Assert.LessOrEqual(highestOverSurroundings, settings.HoverHeight + ABOVE_TOLERANCE, "поднялось над рельефом на " + highestOverSurroundings.ToString("F2") + " м");
        }

        private List<float3> RecordFlight()
        {
            List<float3> record = new List<float3>();
            TerrainSurfaceWorld world = new TerrainSurfaceWorld(SEED, Terrain());
            CreatureDebugSettings settings = Track(ScriptableObject.CreateInstance<CreatureDebugSettings>());
            float ground = world.SurfaceHeightAt(0, 0) + 1f;
            CreatureDebugMotion motion = new CreatureDebugMotion(new float3(0.5f, ground + settings.HoverHeight, 0.5f), 0f, true);
            CreatureBody body = Assemble(motion.RenderedPosition);

            motion.Restart(settings);

            for (int frame = 0; frame < 240; frame++)
            {
                motion.Step(CreatureDebugMode.Circle, float3.zero, 3.5f, FRAME, world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedPosition, motion.Rotation);
                CreaturePoser.Pose(body, false, FRAME, world);

                record.Add(WristOf(body, LEFT));
                record.Add(body.Rig.BoneOf(CreatureBone.Hips).position);
                record.Add(body.Rig.BoneOf(CreatureBone.LeftFoot).position);
            }

            return record;
        }

        /// <summary>Самая высокая поверхность в квадрате вокруг точки.</summary>
        private static float HighestGroundAround(TerrainSurfaceWorld world, float3 point, float radius)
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
            CreatureBody body = new CreatureAssembler(null, _objects).Assemble(_species, feet, Quaternion.identity);

            _created.Add(body.Root);

            return body;
        }

        /// <summary>Насколько далеко в сторону от тела выходит перепонка кисти левого крыла, в осях корня.</summary>
        private static float WingSpanOf(CreatureBody body)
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

        /// <summary>Запястье крыла — начало кости кисти, в 0.8 м от плеча.</summary>
        private static Vector3 WristOf(CreatureBody body, int side)
        {
            CreatureBone wrist = side == LEFT ? CreatureBone.LeftWingTip : CreatureBone.RightWingTip;

            return body.Rig.BoneOf(wrist).position;
        }

        private T Track<T>(T target) where T : Object
        {
            _created.Add(target);

            return target;
        }

        private static Vector3 PointOf(GameObject model, Transform[] bones, CreatureBone bone)
        {
            return model.transform.InverseTransformPoint(CreatureRigBinder.BoneOf(bones, bone).position);
        }

        private static TerrainParams Terrain()
        {
            return AssetDatabase.LoadAssetAtPath<TerrainSettings>(TERRAIN_PATH).Terrain;
        }

        private static void SetFloat(Object target, string field, float value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
