using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Creatures;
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

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Ноги волколака на настоящих ассетах: арматура совпадает со скриптом сборки, вид собирается
    /// без потерянных ссылок, а стопы на ровном, на ступеньке и на лестнице держат правила ног.
    /// </summary>
    /// <remarks>
    /// Тест намеренно читает настоящие файлы, а не выдуманные данные: ловить он должен
    /// правку ассета или скрипта Blender, которая разъехалась с кодом. Сцена при этом
    /// не нужна — существо собирается кодом так же, как его собирает отладочный водитель,
    /// а мир тот же тестовый, что у тестов движения.
    ///
    /// До 2026-10-02 гонялся ещё и на отладочном четвероногом вехи M6. Его убрали — волк пришёл на его
    /// место, — а жалобы, закрытые на нём, остались жалобами на шагатель и проверяются здесь же.
    /// Пасть и укус волколака проверяет <see cref="WerewolfAssetTests"/>.
    /// </remarks>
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

        /// <summary>Ступенька в один блок: от z = 4 до z = 8 включительно, верх на 12.</summary>
        private const int STEP_FROM_Z = 4;
        private const int STEP_TO_Z = 8;
        private const float STEP_TOP = MovementTestWorld.GROUND_HEIGHT + 1f;

        /// <summary>Середина ступеньки: оба пояса стоят на её верху.</summary>
        private const float ON_THE_STEP_Z = 6.5f;

        /// <summary>За ступенькой: существо поднялось на неё и спустилось обратно.</summary>
        private const float PAST_THE_STEP_Z = 12f;

        private readonly List<GameObject> _created = new List<GameObject>();

        private MovementTestWorld _world;
        private CreatureSpecies _species;
        private GameObjectFactory _objects;

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedTestAssetsLoader());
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

        /// <remarks>
        /// Числа живут в двух местах — в скрипте Blender и в <see cref="WerewolfRigConstants"/>, —
        /// и связи между ними нет. Проверяются они по настоящему FBX, а не по скрипту:
        /// в игру едет именно он.
        /// </remarks>
        [Test]
        public void Rig_MatchesItsConstants()
        {
            CreatureRigDefinition rig = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            GameObject model = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RIG_MODEL_PATH));
            Transform[] bones = CreatureRigBinder.Bind(model.transform, rig);

            foreach (CreatureRigSlot slot in rig.Slots)
                Assert.IsNotNull(CreatureRigBinder.BoneOf(bones, slot.Slot), "нет кости " + slot.BoneName);

            AssertJoint(model, bones, CreatureBone.LeftFrontUpperLeg, -1f, 1f);
            AssertJoint(model, bones, CreatureBone.RightFrontUpperLeg, 1f, 1f);
            AssertJoint(model, bones, CreatureBone.LeftUpperLeg, -1f, -1f);
            AssertJoint(model, bones, CreatureBone.RightUpperLeg, 1f, -1f);

            Vector3 ankle = model.transform.InverseTransformPoint(CreatureRigBinder.BoneOf(bones, CreatureBone.LeftFrontFoot).position);

            Assert.AreEqual(WerewolfRigConstants.ANKLE_HEIGHT, ankle.y, POSITION_TOLERANCE, "щиколотка");
        }

        [Test]
        public void Species_IsValid()
        {
            List<string> errors = new List<string>();

            Assert.IsTrue(CreatureSpeciesValidator.TryValidate(_species, errors), string.Join("\n", errors));
        }

        /// <summary>Собранное существо нашло все свои кости и разложило ноги на два пояса.</summary>
        [Test]
        public void Assembly_FindsEveryBoneAndBothGirdles()
        {
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));

            Assert.AreEqual(4, body.FootBones.Length);

            foreach (CreatureBone foot in body.FootBones)
                Assert.IsNotNull(body.Rig.BoneOf(foot), "нет кости стопы " + foot);

            foreach (CreaturePart part in _species.Parts)
                Assert.IsNotNull(body.Rig.BoneOf(part.Bone), "часть " + part.Name + " висит на отсутствующей кости");

            Assert.AreEqual(2, body.Pairs.Length);
            Assert.AreEqual(WerewolfRigConstants.GIRDLE_OFFSET, body.Pairs[0].ForwardOffset, POSITION_TOLERANCE, "передний пояс");
            Assert.AreEqual(-WerewolfRigConstants.GIRDLE_OFFSET, body.Pairs[1].ForwardOffset, POSITION_TOLERANCE, "задний пояс");
            Assert.AreEqual(WerewolfRigConstants.JOINT_HEIGHT, body.Pairs[0].Body.HipHeight, POSITION_TOLERANCE, "высота сустава");
            Assert.AreEqual(WerewolfRigConstants.ANKLE_HEIGHT, body.Pairs[0].Body.AnkleHeight, POSITION_TOLERANCE, "высота щиколотки");
        }

        /// <remarks>
        /// Главное правило ног — то же, что у персонажа: стопа ниже своего сустава, не дальше
        /// длины ноги и не внутри блока. Проверяется по костям стоп, то есть по тому, что
        /// на самом деле нарисовано, после наклона корпуса.
        ///
        /// Существо проходит ступеньку целиком — вверх и вниз. Без прыжка пояса этот тест
        /// падал: цель шага прижималась к опоре пояса, который ещё не поднялся, и передние
        /// стопы на шаге стояли в уступе на 18 см около полусекунды.
        /// </remarks>
        [TestCase(1.5f, "шаг")]
        [TestCase(4f, "рысь")]
        public void WalkingOverAStep_KeepsTheLegRules(float speed, string gait)
        {
            PlaceStep();

            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));

            Run(body, speed, PAST_THE_STEP_Z, (frame, feet) => AssertLegRules(body, gait + ", кадр " + frame));
        }

        /// <remarks>
        /// Жалоба с приёмки: на подъёме существо почти наполовину входило мордой в уступ.
        /// Пояс прыгал, только дойдя до края сам, а голова торчит на полметра впереди него.
        /// Теперь пояс берёт опору под всей своей половиной тела. Проверяется объём частей
        /// в их собственных осях, а не габарит в мировых: у наклонённого торса мировой
        /// габарит намного больше самого торса, и такой замер уже однажды соврал.
        ///
        /// Хвост не проверяется — решение пользователя 2026-10-02: хвост висячий и пушистый, и пусть
        /// лучше задевает уступ, чем торчит вверх ради теста. Остальные части — как раньше.
        /// </remarks>
        [TestCase(1.2f, "шаг")]
        [TestCase(4f, "рысь")]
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

                    AssertOutsideBlocks(part, gait + ", кадр " + frame);
                }
            });
        }

        /// <remarks>
        /// Встав на ступеньку целиком, существо обязано стоять на ней всеми четырьмя стопами:
        /// корпус наклоняется по поясам, и передние стопы не висят над уступом, а задние
        /// не остаются внизу.
        /// </remarks>
        [Test]
        public void StandingOnTheStep_PutsAllFeetOnItsTop()
        {
            PlaceStep();

            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));

            Run(body, 1.5f, ON_THE_STEP_Z, (frame, feet) => { });

            for (int leg = 0; leg < body.FootBones.Length; leg++)
            {
                float footY = body.Rig.BoneOf(body.FootBones[leg]).position.y;

                Assert.AreEqual(STEP_TOP + WerewolfRigConstants.ANKLE_HEIGHT, footY, 0.02f, "стопа " + leg + " не на ступеньке");
            }
        }

        /// <remarks>
        /// Поза существа — функция от входов шагателя и ничего больше: тот же путь корня
        /// обязан дать ту же позу побитово. Иначе внутри сидит скрытое состояние, которое
        /// переживает пересборку, и поза двух одинаковых существ разъедется.
        /// </remarks>
        [Test]
        public void SameRun_GivesTheSamePose()
        {
            PlaceStep();

            List<float3> first = RecordRun();
            List<float3> second = RecordRun();

            Assert.AreEqual(first.Count, second.Count);

            for (int index = 0; index < first.Count; index++)
                Assert.IsTrue(first[index].Equals(second[index]), "поза разошлась на записи " + index);
        }

        /// <remarks>
        /// Опорная стопа на ровном не едет: ни на старте с места, ни на ходу, ни на повороте.
        /// Сдвиг меньше сантиметра за кадр разрешён — это подтяжка к пределу ноги в кадре
        /// перед шагом, на глаз она не видна. Жалобы с приёмки были про скольжение со скоростью
        /// тела: 2–8 см за кадр.
        /// </remarks>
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
                CreaturePoser.Pose(body, true, FRAME, _world);

                for (int leg = 0; leg < before.Length; leg++)
                {
                    float slide = math.distance(before[leg].xz, body.Feet.FootOf(leg).xz);

                    if (frame > 0 && wasPlanted[leg] && body.Feet.IsPlanted(leg) && slide > worst)
                    {
                        worst = slide;
                        worstAt = "кадр " + frame + ", нога " + leg;
                    }

                    wasPlanted[leg] = body.Feet.IsPlanted(leg);
                }
            }

            Assert.LessOrEqual(worst, ALLOWED_SLIDE, "опорная стопа уехала на " + worst.ToString("F3") + " м за кадр: " + worstAt);
        }

        /// <remarks>
        /// Ждущий очереди волк отступает от врага, сохраняя курс корпуса. Скорость проходит через ноль после
        /// галопа: лапы должны сменить рисунок и направление шага, а у стены сзади сохранить обычную опору.
        /// </remarks>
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
            _world.PlaceWall(new int3(-4, ground, WALL_FROM_Z), new int3(4, ground + WALL_BLOCKS - 1, WALL_TO_Z), BlockType.Stone);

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

                // Как в проверке передней стены: корень останавливается у грани, здесь проверяются лапы.
                root.z = math.max(root.z + speed * FRAME, wallStop);

                for (int leg = 0; leg < before.Length; leg++)
                    before[leg] = body.Feet.FootOf(leg);

                body.Root.transform.SetPositionAndRotation(root, Quaternion.identity);
                CreaturePoser.Pose(body, true, FRAME, _world);

                if (frame == RUN_FRAMES - 1)
                    Assert.AreEqual(1, body.Feet.GaitIndex, "до отхода волк не успел перейти в галоп");

                if (isAfterRun)
                    AssertLegRules(body, "кадр " + frame);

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

                    Assert.Less(paw.y - root.y, ALLOWED_PAW_HEIGHT, "кадр " + frame + ": лапа " + leg + " задрана у задней стены");
                    wasPlanted[leg] = isPlanted;
                }

                if (isSteady)
                {
                    Assert.AreEqual(-BACKWARD_SPEED, body.Feet.BodyVelocity.z, 0.001f, "ровный участок отхода оборвался");
                    Assert.AreEqual(0, body.Feet.GaitIndex, "на отходе 2 м/с остался галоп");
                    Assert.GreaterOrEqual(planted, MIN_PLANTED_PAWS, "кадр " + frame + ": на отходе потеряны две опоры");
                }

                rhythm.Record(body.Feet, frame, isSteady);
            }

            for (int leg = 0; leg < lifts.Length; leg++)
                Assert.GreaterOrEqual(lifts[leg], MIN_LIFTS_PER_PAW, "лапа " + leg + " почти не шагала назад");

            Assert.LessOrEqual(rhythm.Spread, ALLOWED_RHYTHM_SPREAD_FRAMES, "ритм отхода разошёлся на " + rhythm.Spread + " кадров");
            Assert.LessOrEqual(worstSlide, ALLOWED_SLIDE, "опорная лапа на отходе уехала на " + worstSlide.ToString("F3") + " м за кадр");
            Assert.AreEqual(wallStop, root.z, POSITION_TOLERANCE, "волк не дошёл задним поясом до стены");
        }

        /// <remarks>
        /// Быстрая походка четвероногого — передние лапы вместе, потом задние вместе.
        /// Правило двуногого «соседки по поясу не отрываются разом» её бы разорвало.
        /// </remarks>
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
                CreaturePoser.Pose(body, true, FRAME, _world);

                bool isFrontInAir = body.Feet.IsPlanted(0) == false && body.Feet.IsPlanted(1) == false;

                if (frame > 120)
                {
                    Assert.AreEqual(1, body.Feet.GaitIndex, "на 5 м/с идёт не быстрая походка");

                    if (isFrontInAir && wasFrontInAir == false)
                        pairedLifts++;
                }

                wasFrontInAir = isFrontInAir;
            }

            Assert.GreaterOrEqual(pairedLifts, 5, "передние лапы почти не отрывались парой");
        }

        /// <remarks>
        /// Правило пользователя: задняя лапа не бывает впереди передней той же стороны
        /// и не подходит к ней ближе наименьшего разведения стоп. Гоняется режимом «прямая»
        /// отладочного водителя — с разворотами почти на месте, где порядок ломается проще всего.
        /// </remarks>
        [TestCase(1.2f)]
        [TestCase(2f)]
        [TestCase(3.5f)]
        [TestCase(5f)]
        public void HindPaw_NeverOvertakesTheFrontPaw(float speed)
        {
            CreatureDebugSettings settings = ScriptableObject.CreateInstance<CreatureDebugSettings>();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            CreatureDebugMotion motion = new CreatureDebugMotion(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f), 0f);

            motion.Restart(settings);

            for (int frame = 0; frame <= 900; frame++)
            {
                motion.Step(CreatureDebugMode.Line, float3.zero, speed, FRAME, _world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedPosition, motion.Rotation);
                CreaturePoser.Pose(body, true, FRAME, _world);

                float3 forward = math.mul(motion.Rotation, math.forward());

                for (int side = 0; side < 2; side++)
                {
                    int hind = side + 2;

                    if (body.Feet.IsPlanted(side) && body.Feet.IsPlanted(hind))
                        continue;

                    float gap = math.dot(body.Feet.FootOf(side) - body.Feet.FootOf(hind), forward);

                    Assert.GreaterOrEqual(gap, body.Pairs[1].Body.MinFootSeparation - 0.001f, "кадр " + frame + ", сторона " + side + ": задняя лапа в " + gap.ToString("F2") + " м от передней");
                }
            }

            Object.DestroyImmediate(settings);
        }

        /// <remarks>
        /// Жалоба с приёмки: на 5 м/с быстрая походка почти не видна — после разворота
        /// внутри неё шла рысь. Ноги одной фазы теперь отрываются вместе, и после смены
        /// походки пары собираются за цикл.
        /// </remarks>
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
                CreaturePoser.Pose(body, true, FRAME, _world);

                if (frame < 270)
                    continue;

                Assert.AreEqual(1, body.Feet.GaitIndex, "на 5 м/с идёт не быстрая походка");

                if (body.Feet.IsPlanted(0) != body.Feet.IsPlanted(1) || body.Feet.IsPlanted(2) != body.Feet.IsPlanted(3))
                    splitFrames++;
            }

            Assert.AreEqual(0, splitFrames, "через полторы секунды после смены походки пары всё ещё рваные");
        }

        /// <remarks>
        /// Жалоба с приёмки: на лестнице лапы не приземлялись ни разу — пояс висел над нижней
        /// ступенью, поднятый к верхней, и лапы были поджаты. Теперь они встают на край
        /// ступени своего уровня, а прыжок пояса кончается, как только лапы над новой ступенью.
        /// Лестница — пять ступеней вверх глубиной в два блока, площадка и четыре вниз.
        /// Доли — замер после починки с запасом: до неё на 1.2 м/с все лапы висели 9% кадров,
        /// на 2 м/с — 20%, и падало это на скорости до 77%.
        /// </remarks>
        [TestCase(1.2f, 0.05f)]
        [TestCase(2f, 0.15f)]
        [TestCase(3.5f, 0.3f)]
        [TestCase(5f, 0.6f)]
        public void Stairs_FeetKeepLanding(float speed, float allowedAllInAir)
        {
            const int DEPTH = 2;

            int z = 4;

            for (int step = 1; step <= 5; step++, z += DEPTH)
                _world.PlaceWall(new int3(-4, 11, z), new int3(4, 10 + step, z + DEPTH - 1), BlockType.Stone);

            _world.PlaceWall(new int3(-4, 11, z), new int3(4, 15, z + 3), BlockType.Stone);
            z += 4;

            for (int step = 4; step >= 1; step--, z += DEPTH)
                _world.PlaceWall(new int3(-4, 11, z), new int3(4, 10 + step, z + DEPTH - 1), BlockType.Stone);

            CreatureBody body = Assemble(new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 0f));
            float3 root = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 0f);
            int frames = 0;
            int allInAir = 0;

            while (root.z < z + 2f)
            {
                root.z += speed * FRAME;

                if (FootStepper.TryFindGround(_world, root, 1.05f, 3f, out float ground))
                    root.y = ground;

                body.Root.transform.position = root;
                CreaturePoser.Pose(body, true, FRAME, _world);

                bool isAnyPlanted = false;

                for (int leg = 0; leg < body.FootBones.Length; leg++)
                {
                    isAnyPlanted |= body.Feet.IsPlanted(leg);

                    Assert.IsFalse(_world.IsSolid((int3)math.floor(body.Feet.FootOf(leg))), "кадр " + frames + ": стопа " + leg + " в блоке");
                }

                frames++;

                if (isAnyPlanted == false)
                    allInAir++;
            }

            float share = allInAir / (float)frames;

            Assert.LessOrEqual(share, allowedAllInAir, "все лапы в воздухе " + (share * 100f).ToString("F0") + "% пути");
        }

        /// <remarks>
        /// Жалоба с приёмки 2026-09-28: на развороте медленной походкой лапы разъезжаются, «будто его четвертуют».
        /// Режим «прямая» разворачивается почти на месте. Замер до починки — 58–65 кадров из 900, где лапа дальше
        /// 0.4 м от средней линии своего пояса при стойке 0.19; после — 1–12. Разбор — в <c>locomotion-debug-log.md</c>.
        /// </remarks>
        [TestCase(1.2f)]
        [TestCase(2f)]
        public void TurningOnTheSpot_KeepsPawsUnderTheirGirdle(float speed)
        {
            const float WIDE = 0.4f;
            const int ALLOWED_WIDE_FRAMES = 20;

            CreatureDebugSettings settings = ScriptableObject.CreateInstance<CreatureDebugSettings>();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            CreatureDebugMotion motion = new CreatureDebugMotion(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f), 0f);
            int wideFrames = 0;

            motion.Restart(settings);

            for (int frame = 0; frame <= 900; frame++)
            {
                motion.Step(CreatureDebugMode.Line, float3.zero, speed, FRAME, _world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedPosition, motion.Rotation);
                CreaturePoser.Pose(body, true, FRAME, _world);

                if (IsAnyPawWide(body, motion.Rotation, WIDE))
                    wideFrames++;
            }

            Object.DestroyImmediate(settings);

            Assert.LessOrEqual(wideFrames, ALLOWED_WIDE_FRAMES, "лапы шире " + WIDE + " м в " + wideFrames + " кадрах");
        }

        /// <remarks>
        /// Жалоба с приёмки 2026-09-29: в режиме «за игроком» на большой скорости, когда игрок чуть
        /// двигается рядом, существо колбасит. Водитель тогда шёл по правилу «дальше остановки —
        /// полная скорость, иначе стоять»: игрок, отходящий на 1 м/с, давал 146 стартов и остановок
        /// и 146 смен походки за 12 секунд. Теперь разгон ограничен, у цели торможение, а тронуться
        /// снова можно, только когда цель отошла дальше зазора.
        /// </remarks>
        [TestCase(5f)]
        [TestCase(2f)]
        public void FollowingASlowlyWalkingPlayer_DoesNotStutter(float speed)
        {
            const int ALLOWED_STARTS_AND_STOPS = 20;
            const int ALLOWED_GAIT_SWITCHES = 2;
            const float MOVING_SPEED = 0.05f;

            CreatureDebugSettings settings = ScriptableObject.CreateInstance<CreatureDebugSettings>();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            CreatureDebugMotion motion = new CreatureDebugMotion(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f), 0f);
            float3 previous = motion.RenderedPosition;
            float playerWalked = 0f;
            bool wasMoving = false;
            int lastGait = 0;
            int startsAndStops = 0;
            int gaitSwitches = 0;

            motion.Restart(settings);

            for (int frame = 0; frame < 900; frame++)
            {
                // Первые 3 с игрок стоит в 8 м, потом отходит: полсекунды идёт 1 м/с, полсекунды стоит.
                bool isPlayerWalking = frame >= 180 && ((frame - 180) / 30) % 2 == 0;

                if (isPlayerWalking)
                    playerWalked += FRAME;

                float3 player = new float3(0f, MovementTestWorld.GROUND_HEIGHT, 8f + playerWalked);

                motion.Step(CreatureDebugMode.FollowPlayer, player, speed, FRAME, _world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedPosition, motion.Rotation);
                CreaturePoser.Pose(body, true, FRAME, _world);

                bool isMoving = math.length((motion.RenderedPosition - previous).xz) / FRAME > MOVING_SPEED;
                bool isWatched = frame >= 180;

                if (isWatched && isMoving != wasMoving)
                    startsAndStops++;

                if (isWatched && body.Feet.GaitIndex != lastGait)
                    gaitSwitches++;

                previous = motion.RenderedPosition;
                wasMoving = isMoving;
                lastGait = body.Feet.GaitIndex;
            }

            Object.DestroyImmediate(settings);

            Assert.LessOrEqual(startsAndStops, ALLOWED_STARTS_AND_STOPS, "существо дёргается: стартов и остановок " + startsAndStops);
            Assert.LessOrEqual(gaitSwitches, ALLOWED_GAIT_SWITCHES, "походка переключается на каждом рывке: " + gaitSwitches);
        }

        /// <remarks>
        /// Жалоба 2026-10-02: «при беге галопом по прямой всё норм, но при малейшем отклонении — как будто волк
        /// хромает: лапы в стороны съехали, и семенить странно начинает». Отладочный водитель доворачивает курс
        /// рывками: поправка на два градуса — один кадр на 120°/с. Шагатель продлевал эту мгновенную скорость
        /// до середины опоры, планировал лапы под разворот на 36° и ставил их враскоряку, а сам рывок на кадр
        /// укорачивал период. Здесь водитель гонит волка на его игровой скорости к цели, которая каждые
        /// полсекунды уходит на несколько градусов то влево, то вправо от курса.
        ///
        /// Раскоряка — пояс, чьи лапы разошлись поперёк корпуса больше чем на треть шире стойки; ритм —
        /// разброс промежутков между отрывами одной лапы. Замер вне Unity тем же кодом шагателя
        /// (<c>locomotion-debug-log.md</c>): до починки на 1.5° — 57 кадров раскоряки и разброс 12 кадров,
        /// на 3° — 20 и 8; после — 0 и 2 в обоих случаях. По прямой разброс — ноль.
        /// </remarks>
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
            CreatureDebugSettings settings = ScriptableObject.CreateInstance<CreatureDebugSettings>();
            CreatureBody body = Assemble(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f));
            CreatureDebugMotion motion = new CreatureDebugMotion(new float3(0f, MovementTestWorld.GROUND_HEIGHT, 0f), 0f);
            LiftRhythm rhythm = new LiftRhythm(body.FootBones.Length);
            int splayedFrames = 0;

            Assert.IsNotNull(wolf, WOLF_PATH);
            motion.Restart(settings);

            for (int frame = 0; frame < FRAMES; frame++)
            {
                bool isAimedRight = (frame / FRAMES_PER_CORRECTION) % 2 == 0;
                float aim = math.radians(isAimedRight ? correctionDegrees : -correctionDegrees);
                float3 target = motion.Position + new float3(math.sin(aim), 0f, math.cos(aim)) * AIM_DISTANCE;

                motion.Step(CreatureDebugMode.ToCrosshair, target, wolf.MoveSpeed, FRAME, _world, settings);
                body.Root.transform.SetPositionAndRotation(motion.RenderedPosition, motion.Rotation);
                CreaturePoser.Pose(body, true, FRAME, _world);

                bool isSettled = frame >= SETTLED_FROM_FRAME;

                if (isSettled && IsAnyGirdleSplayed(body, motion.Rotation, SPLAYED_STANCE_SHARE))
                    splayedFrames++;

                rhythm.Record(body.Feet, frame, isSettled);
            }

            Object.DestroyImmediate(settings);

            Assert.AreEqual(1, body.Feet.GaitIndex, "на скорости волка идёт не галоп");
            Assert.LessOrEqual(splayedFrames, ALLOWED_SPLAYED_FRAMES, "лапы враскоряку в " + splayedFrames + " кадрах");
            Assert.LessOrEqual(rhythm.Spread, ALLOWED_RHYTHM_SPREAD_FRAMES, "промежутки между отрывами одной лапы разошлись на " + rhythm.Spread + " кадров");
        }

        [Test]
        public void DebugMotion_ClimbsAStepButNotAWall()
        {
            CreatureDebugSettings settings = ScriptableObject.CreateInstance<CreatureDebugSettings>();

            PlaceStep();
            _world.PlaceWall(new int3(-3, 12, 12), new int3(3, 13, 12), BlockType.Stone);

            CreatureDebugMotion motion = new CreatureDebugMotion(new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 0.5f), 0f);
            float3 target = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, 30f);
            bool wasOnStep = false;

            for (int frame = 0; frame < 600; frame++)
            {
                motion.Step(CreatureDebugMode.ToCrosshair, target, 3f, FRAME, _world, settings);

                if (motion.Position.z > STEP_FROM_Z + 0.5f && motion.Position.z < STEP_TO_Z)
                    wasOnStep |= math.abs(motion.Position.y - STEP_TOP) < POSITION_TOLERANCE;
            }

            Object.DestroyImmediate(settings);

            Assert.IsTrue(wasOnStep, "на ступеньку в один блок существо не поднялось");
            Assert.IsTrue(motion.IsBlocked, "стена в два блока существо не остановила");
            Assert.Less(motion.Position.z, 12f, "существо прошло сквозь стену");
        }

        private void PlaceStep()
        {
            _world.PlaceWall(
                new int3(-3, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, STEP_FROM_Z),
                new int3(3, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, STEP_TO_Z),
                BlockType.Stone
            );
        }

        /// <remarks>
        /// Отзыв 2026-10-05: у стены и на развороте рядом с ней волколак закидывал лапы «непонятно куда» — пояс
        /// искал опору вверх и находил верх стены в 2 блока или грань в толще стены в 3. Тело длиннее капсулы движения,
        /// поэтому корень стоит в 0.45 м от стены, а передний пояс уже в ней.
        /// </remarks>
        [TestCase(2)]
        [TestCase(3)]
        public void AtAWall_PawsStayDownAndOutOfIt_EvenWhileTurning(int wallBlocks)
        {
            const float RADIUS = 0.45f;
            const float RAISED = 0.5f;
            int ground = (int)MovementTestWorld.GROUND_HEIGHT;
            _world.PlaceWall(new int3(-4, ground, 2), new int3(4, ground + wallBlocks - 1, 4), BlockType.Stone);
            float wallFace = 2f - RADIUS;
            float3 root = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, wallFace - 3f);
            CreatureBody body = Assemble(root);

            // Подбегает на 3 м/с и упирается, как упирается в стену движение, затем разворачивается у стены.
            for (int frame = 0; frame < 360; frame++)
            {
                root.z = math.min(root.z + 3f * FRAME, wallFace);
                float yaw = frame < 180 ? 0f : math.radians((frame - 180) * 1.5f);
                body.Root.transform.SetPositionAndRotation(root, Quaternion.Euler(0f, math.degrees(yaw), 0f));
                CreaturePoser.Pose(body, true, FRAME, _world);

                for (int leg = 0; leg < body.FootBones.Length; leg++)
                {
                    Vector3 paw = body.Rig.BoneOf(body.FootBones[leg]).position;
                    float3 probe = (float3)paw + new float3(0f, 0.02f, 0f);

                    Assert.IsFalse(_world.IsSolid((int3)math.floor(probe)), "кадр " + frame + ": лапа " + leg + " в стене");
                    Assert.That(paw.y - root.y, Is.LessThan(RAISED), "кадр " + frame + ": лапа " + leg + " закинута на стену");
                }
            }
        }

        private CreatureBody Assemble(float3 feet)
        {
            CreatureBody body = new CreatureAssembler(null, _objects).Assemble(_species, feet, Quaternion.identity);

            _created.Add(body.Root);

            return body;
        }

        private GameObject Instantiate(GameObject asset)
        {
            GameObject instance = Object.Instantiate(asset);

            _created.Add(instance);

            return instance;
        }

        /// <summary>
        /// Ведёт корень вперёд до заданной точки и даёт постоять. Высота корня — опора
        /// под ним, как у отладочного водителя, но без сглаживания: проверяются ноги, а не он.
        /// </summary>
        private void Run(CreatureBody body, float speed, float stopZ, System.Action<int, FootPlacement> check)
        {
            const int STAND_FRAMES = 120;

            int moveFrames = (int)(stopZ / (speed * FRAME));

            for (int frame = 0; frame <= moveFrames + STAND_FRAMES; frame++)
            {
                float z = math.min(frame, moveFrames) * speed * FRAME;
                float3 root = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT, z);

                if (FootStepper.TryFindGround(_world, root, 1.05f, 3f, out float ground))
                    root.y = ground;

                body.Root.transform.position = root;
                CreaturePoser.Pose(body, true, FRAME, _world);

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

        private static bool IsAnyPawWide(CreatureBody body, quaternion rotation, float wide)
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

        /// <summary>Разошлись ли лапы какого-то пояса поперёк корпуса шире стойки больше, чем на заданную долю.</summary>
        private static bool IsAnyGirdleSplayed(CreatureBody body, quaternion rotation, float stanceShare)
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

                Assert.LessOrEqual(foot.y, hip.y - proportions.FootClearance + 0.001f, message + ": стопа " + leg + " выше сустава");
                Assert.LessOrEqual(math.distance(hip, foot), limit, message + ": стопа " + leg + " дальше длины ноги");
                Assert.IsFalse(_world.IsSolid(block), message + ": стопа " + leg + " в блоке " + block);
            }
        }

        /// <summary>Ни одна внутренняя точка меша части не лежит в твёрдом блоке.</summary>
        /// <remarks>
        /// Точки берутся с отступом от граней внутрь: грань, лежащая ровно на верхней
        /// плоскости блока, — это касание, а не заход.
        /// </remarks>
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

                        Assert.IsFalse(_world.IsSolid(block), message + ": часть " + part.name + " в блоке " + block);
                    }
                }
            }
        }

        private static void AssertJoint(GameObject model, Transform[] bones, CreatureBone bone, float side, float girdle)
        {
            Vector3 joint = model.transform.InverseTransformPoint(CreatureRigBinder.BoneOf(bones, bone).position);

            Assert.AreEqual(side * WerewolfRigConstants.LEG_SIDE, joint.x, POSITION_TOLERANCE, bone + ": сторона");
            Assert.AreEqual(WerewolfRigConstants.JOINT_HEIGHT, joint.y, POSITION_TOLERANCE, bone + ": высота");
            Assert.AreEqual(girdle * WerewolfRigConstants.GIRDLE_OFFSET, joint.z, POSITION_TOLERANCE, bone + ": пояс");
        }

        /// <summary>Промежутки между отрывами каждой лапы: ровный галоп отрывает её через одно и то же число кадров.</summary>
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

            /// <summary>Наибольший разброс промежутков среди всех лап, кадры.</summary>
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

            /// <param name="isWatched">Пока ложь, отрывы не считаются: разгон и смена походки ровными не бывают.</param>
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
