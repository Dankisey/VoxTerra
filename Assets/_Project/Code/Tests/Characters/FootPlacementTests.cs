using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Постановка стоп: опорная нога стоит намертво, шаг случается там, где должен, стопы
    /// не заходят на чужую половину и никуда не телепортируются.
    /// </summary>
    /// <remarks>
    /// Проверяется без сцены и без арматуры — шагатель знает только точки в мире. Мир при
    /// этом настоящий, тот же <see cref="MovementTestWorld"/>, что и у тестов движения:
    /// «стопа встала в стену» надо ловить на настоящих блоках, а не на выдуманном интерфейсе.
    ///
    /// Числа настроек берутся из класса, а не из ассета: тест обязан проверять алгоритм,
    /// а не содержимое файла в <c>Settings/</c>, иначе правка порога шага в инспекторе
    /// красила бы тесты.
    ///
    /// Скорость персонажа в игре — 6 м/с, и это бег. Тесты гоняют и её, и спокойные 2 м/с:
    /// первая версия шагателя работала только на медленном шаге, а на бегу ноги уезжали
    /// от тела на метр.
    /// </remarks>
    [TestFixture]
    public sealed class FootPlacementTests
    {
        private const float ANKLE_HEIGHT = 0.125f;
        private const float FRAME = 1f / 60f;
        private const float WALK_SPEED = 2f;
        private const float RUN_SPEED = 6f;

        private MovementTestWorld _world;
        private CharacterAnimationSettings _settings;
        private FootPlacement _feet;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = ScriptableObject.CreateInstance<CharacterAnimationSettings>();
            _feet = new FootPlacement();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void FirstFrame_PlantsBothFeetOnTheGround()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT, _feet.LeftFoot.y, 0.0001f);
            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT, _feet.RightFoot.y, 0.0001f);
            Assert.AreEqual(-_settings.StanceHalfWidth, _feet.LeftFoot.x, 0.0001f);
            Assert.AreEqual(_settings.StanceHalfWidth, _feet.RightFoot.x, 0.0001f);
        }

        /// <remarks>
        /// Главное свойство всей затеи: пока нога опорная, её точка не двигается ни на сколько.
        /// Не «почти не двигается» — ровно ноль, потому что точка просто лежит в поле и никем
        /// не пересчитывается. Проскальзывание при таком построении невозможно.
        /// </remarks>
        [Test]
        public void PlantedFoot_DoesNotMoveAtAll()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            float3 plantedLeft = _feet.LeftFoot;
            float3 plantedRight = _feet.RightFoot;

            for (int frame = 1; frame <= 5; frame++)
                Step(MovementTestWorld.GroundPosition(0f, frame * 0.01f), 0f);

            Assert.IsTrue(math.all(plantedLeft == _feet.LeftFoot), "левая стопа сдвинулась");
            Assert.IsTrue(math.all(plantedRight == _feet.RightFoot), "правая стопа сдвинулась");
        }

        /// <remarks>
        /// Курс опорной стопы тоже не меняется: стопы, крутящиеся на земле вместе с корпусом,
        /// выглядят приклеенными к телу.
        /// </remarks>
        [Test]
        public void PlantedFoot_KeepsItsYaw()
        {
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);

            Step(root, 0f);

            float plantedYaw = _feet.LeftYaw;

            Assert.IsTrue(_feet.IsLeftPlanted);

            Step(root, 20f);

            if (_feet.IsLeftPlanted)
                Assert.AreEqual(plantedYaw, _feet.LeftYaw, 0.0001f);
        }

        [Test]
        public void WalkingPastTheThreshold_StartsAStep()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            float3 plantedLeft = _feet.LeftFoot;
            float3 plantedRight = _feet.RightFoot;

            Walk(WALK_SPEED, 1.5f);

            bool leftMoved = math.any(plantedLeft != _feet.LeftFoot);
            bool rightMoved = math.any(plantedRight != _feet.RightFoot);

            Assert.IsTrue(leftMoved || rightMoved, "ни одна стопа не шагнула");
        }

        /// <remarks>
        /// На спокойном шаге обе ноги одновременно в переносе быть не могут: персонаж
        /// не подпрыгивает на каждом шаге. На бегу это правило сознательно отпускается —
        /// см. соседний тест.
        /// </remarks>
        [Test]
        public void Walking_NeverSwingsBothFeetAtOnce()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(MovementTestWorld.GroundPosition(0f, frame * FRAME * WALK_SPEED), 0f);

                Assert.IsTrue(_feet.IsLeftPlanted || _feet.IsRightPlanted, "кадр " + frame + ": обе стопы в переносе");
            }
        }

        /// <remarks>
        /// Ровно тот изъян, который пользователь увидел глазами: на бегу стопы уезжали
        /// от тела. Причина была в фиксированной длительности переноса — нога ждала очереди,
        /// пока тело уходило вперёд. Теперь перенос укорачивается со скоростью, и отставание
        /// остаётся в пределах порога с запасом.
        /// </remarks>
        [Test]
        public void Running_KeepsFeetNearTheBody()
        {
            float halfStep = FootStepper.HalfStepLengthOf(RUN_SPEED, _settings);
            float limit = halfStep * _settings.FlightThresholdShare + _settings.MaxStepReach;

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            for (int frame = 1; frame <= 300; frame++)
            {
                float3 root = MovementTestWorld.GroundPosition(0f, frame * FRAME * RUN_SPEED);

                Step(root, 0f);

                AssertNear(root, _feet.LeftFoot, limit, "левая, кадр " + frame);
                AssertNear(root, _feet.RightFoot, limit, "правая, кадр " + frame);
            }
        }

        /// <remarks>
        /// Жалоба с приёмки: ноги семенят. Причина была в том, что от скорости зависела
        /// частота шагов, а длина шага оставалась фиксированной. Теперь наоборот: частота
        /// задана числом, а со скоростью растёт длина шага — до предела вылета, дальше
        /// которого короткие ноги персонажа шагать не могут.
        /// </remarks>
        [Test]
        public void StepLength_GrowsWithSpeed()
        {
            float walk = FootStepper.HalfStepLengthOf(WALK_SPEED, _settings);
            float run = FootStepper.HalfStepLengthOf(RUN_SPEED, _settings);

            Assert.Greater(run, walk, "на бегу шаг обязан быть длиннее");
            Assert.LessOrEqual(run, _settings.MaxStepReach + 0.0001f, "шаг вышел за предел вылета");
            Assert.GreaterOrEqual(FootStepper.HalfStepLengthOf(0f, _settings), _settings.MinStepLength - 0.0001f);
        }

        /// <remarks>
        /// Частота шагов на ходу обязана держаться около заданной, а не улетать в семенение.
        /// Считается по числу постановок за две секунды.
        /// </remarks>
        [Test]
        public void Cadence_StaysCloseToTheSetting()
        {
            const float SECONDS = 2f;

            int frames = (int)(SECONDS / FRAME);
            int plantings = 0;

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int frame = 1; frame <= frames; frame++)
            {
                Step(MovementTestWorld.GroundPosition(0f, frame * FRAME * WALK_SPEED), 0f);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                    plantings++;

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                    plantings++;

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            float cadence = plantings / SECONDS;

            Assert.Greater(cadence, _settings.StepsPerSecond * 0.5f, "шагов вышло заметно меньше заданного");
            Assert.Less(cadence, _settings.StepsPerSecond * 1.6f, "шагов вышло заметно больше заданного — семенение");
        }

        /// <remarks>
        /// Баг с приёмки: на скорости и в падении стопа уезжала на уровень головы. Щуп опоры
        /// смотрел вверх на метр с лишним и находил <b>потолок</b>, принимая его за землю.
        /// </remarks>
        [Test]
        public void CeilingAboveTheHead_NeverBecomesGround()
        {
            // Потолок в двух блоках над персонажем, во всю окрестность.
            _world.PlaceWall(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, -4),
                new int3(4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, 4),
                BlockType.Stone);

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            for (int frame = 1; frame <= 120; frame++)
            {
                float3 root = MovementTestWorld.GroundPosition(0f, frame * FRAME * RUN_SPEED * 0.2f);

                Step(root, 0f);

                // В пределе учтена дуга переноса: в середине шага стопа законно выше опоры.
                // Ловится тут не она, а заезд на потолок — это метр с лишним, не сантиметры.
                float limit = root.y + _settings.MaxFootRise + ANKLE_HEIGHT + _settings.SwingArcHeight;

                Assert.LessOrEqual(_feet.LeftFoot.y, limit + 0.0001f, "кадр " + frame + ": левая стопа заехала выше тела");
            }
        }

        /// <remarks>
        /// Второй баг с приёмки: одна стопа на блоке выше, другая на блок ниже и дёргается
        /// вверх-вниз. Дом тянул стопу на верхний блок, а цель шага искала опору сама
        /// и находила нижний.
        /// </remarks>
        [Test]
        public void StandingOnAStepEdge_DoesNotOscillate()
        {
            // Уступ вплотную к персонажу: половина тела над верхним блоком, половина — над нижним.
            _world.PlaceWall(
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, -4),
                new int3(4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 4),
                BlockType.Stone);

            float3 root = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 1f, 0.5f);

            Step(root, 0f);

            float3 settledLeft = _feet.LeftFoot;
            float3 settledRight = _feet.RightFoot;

            for (int frame = 1; frame <= 120; frame++)
            {
                Step(root, 0f);

                Assert.AreEqual(settledLeft.y, _feet.LeftFoot.y, 0.0001f, "кадр " + frame + ": левая стопа дёрнулась по высоте");
                Assert.AreEqual(settledRight.y, _feet.RightFoot.y, 0.0001f, "кадр " + frame + ": правая стопа дёрнулась по высоте");
            }
        }

        /// <remarks>
        /// Вторая жалоба с приёмки: при развороте стопы складывались в одну прямую. Каждой
        /// стопе отведена своя половина под телом, и цель шага в чужую половину не заходит.
        /// </remarks>
        [Test]
        public void Feet_NeverCrossTheBodyMidline()
        {
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);

            Step(root, 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;
            int checkedPlantings = 0;

            for (int frame = 1; frame <= 240; frame++)
            {
                float yaw = frame * 3f;

                Step(root, yaw);

                quaternion rotation = quaternion.RotateY(math.radians(yaw));
                float3 localLeft = math.mul(math.inverse(rotation), _feet.LeftFoot - root);
                float3 localRight = math.mul(math.inverse(rotation), _feet.RightFoot - root);

                // Проверяется момент постановки: опорная стопа стоит в мире намертво,
                // и пока тело крутится, она честно уезжает на чужую половину — ровно
                // это и вызывает перешаг. А вот встать на чужую половину нельзя.
                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                {
                    Assert.LessOrEqual(localLeft.x, -_settings.MinFootSeparation + 0.001f, "кадр " + frame + ": левая стопа встала на правую половину");
                    checkedPlantings++;
                }

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                {
                    Assert.GreaterOrEqual(localRight.x, _settings.MinFootSeparation - 0.001f, "кадр " + frame + ": правая стопа встала на левую половину");
                    checkedPlantings++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.Greater(checkedPlantings, 0, "за 240 кадров разворота ни одна стопа не переставилась");
        }

        /// <remarks>
        /// Третья жалоба: вертикальные скачки. Прыжок дёргал стопы к телу, приземление —
        /// к полу. Ни один кадр не имеет права сдвинуть стопу дальше, чем она успевает пройти
        /// в переносе; телепорт корня — единственное исключение, и он тут не случается.
        /// </remarks>
        [Test]
        public void JumpAndLanding_MoveFeetSmoothly()
        {
            float limit = _settings.MaxStepReach + _settings.SwingArcHeight;

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            float3 previousLeft = _feet.LeftFoot;
            float3 previousRight = _feet.RightFoot;

            for (int frame = 1; frame <= 120; frame++)
            {
                // Подъём на два блока и обратно: та самая дуга прыжка, на которой стопы дёргались.
                float height = math.sin(frame * FRAME * 3f) * 2f;

                Step(MovementTestWorld.GroundPosition(0f, 0f) + new float3(0f, math.max(0f, height), 0f), 0f);

                Assert.LessOrEqual(math.distance(previousLeft, _feet.LeftFoot), limit, "левая, кадр " + frame);
                Assert.LessOrEqual(math.distance(previousRight, _feet.RightFoot), limit, "правая, кадр " + frame);

                previousLeft = _feet.LeftFoot;
                previousRight = _feet.RightFoot;
            }
        }

        /// <remarks>
        /// Поворот на месте обязан вызывать перешаг: без него персонаж, развернувшийся кругом,
        /// остаётся с перекрещенными ногами. Ровно поэтому две полуширины стойки больше
        /// порога шага — числа связаны, и связь эта записана в настройках.
        /// </remarks>
        [Test]
        public void TurningInPlace_StepsOver()
        {
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);

            Step(root, 0f);

            float3 plantedLeft = _feet.LeftFoot;

            for (int frame = 1; frame <= 90; frame++)
                Step(root, 180f);

            Assert.IsTrue(math.any(plantedLeft != _feet.LeftFoot), "после разворота кругом стопа осталась на месте");
            Assert.Greater(_feet.LeftFoot.x, 0f, "стопа не перешла на свою сторону");
        }

        /// <remarks>
        /// Коррекция предсказания, телепорт и респавн для отображения выглядят одинаково:
        /// тело оказалось не там, где было. Без сброса стопы остаются в старой точке
        /// и растягиваются за телом на весь экран.
        /// </remarks>
        [Test]
        public void RootJump_ResetsPlacement()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            float3 jumped = MovementTestWorld.GroundPosition(20f, 20f);

            Step(jumped, 0f);

            Assert.AreEqual(jumped.x - _settings.StanceHalfWidth, _feet.LeftFoot.x, 0.0001f);
            Assert.AreEqual(jumped.z, _feet.LeftFoot.z, 0.0001f);
            Assert.AreEqual(jumped.x + _settings.StanceHalfWidth, _feet.RightFoot.x, 0.0001f);
        }

        [Test]
        public void Running_NeverPutsAFootInsideASolidBlock()
        {
            _world.PlaceWall(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 1),
                new int3(20, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, 1),
                BlockType.Stone);

            Step(MovementTestWorld.GroundPosition(-3f, 0.5f), 90f);

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(MovementTestWorld.GroundPosition(-3f + frame * FRAME * RUN_SPEED, 0.5f), 90f);

                AssertOutsideSolid(_feet.LeftFoot, "левая, кадр " + frame);
                AssertOutsideSolid(_feet.RightFoot, "правая, кадр " + frame);
            }
        }

        /// <remarks>
        /// Над пропастью опоры нет ни под одной стопой, и шага быть не должно вовсе:
        /// в воздухе стопы сглаженно подтягиваются к телу и поджимаются.
        /// </remarks>
        [Test]
        public void WithoutGround_TucksFeetAndDoesNotStep()
        {
            float3 high = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 10f, 0f);

            Step(high, 0f);

            for (int frame = 1; frame <= 30; frame++)
            {
                Step(high, 0f);

                Assert.IsFalse(_feet.IsStepping, "кадр " + frame + ": в воздухе начался перенос");
            }

            Assert.IsTrue(_feet.IsAirborne);
            Assert.AreEqual(high.y + ANKLE_HEIGHT + _settings.AirTuck, _feet.LeftFoot.y, 0.01f);
        }

        /// <remarks>
        /// Приземление доводит стопы до земли переносом и там их ставит: скачок к полу
        /// в момент касания был самым заметным изъяном первой версии.
        /// </remarks>
        [Test]
        public void Landing_SettlesFeetOnTheGround()
        {
            float3 high = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 10f, 0f);

            Step(high, 0f);

            for (int frame = 1; frame <= 30; frame++)
                Step(high, 0f);

            for (int frame = 1; frame <= 30; frame++)
                Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            Assert.IsFalse(_feet.IsAirborne, "приземление не завершилось");
            Assert.IsTrue(_feet.IsLeftPlanted && _feet.IsRightPlanted, "стопы не встали на землю");
            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT, _feet.LeftFoot.y, 0.0001f);
        }

        /// <remarks>
        /// Баг с приёмки: не отпуская кнопку вперёд, прыгнуть — и после приземления ноги
        /// перестают шагать, персонаж скользит. Причина была в том, что режим воздуха
        /// снимался по близости стопы к дому, а на бегу дом убегает быстрее, чем догон его
        /// закрывает: шагатель оставался в догоне навсегда.
        /// </remarks>
        [Test]
        public void JumpWhileRunning_KeepsSteppingAfterLanding()
        {
            int frame = 0;

            Step(RunPosition(frame), 0f);

            // Полёт: тело поднимается на два блока, не переставая двигаться вперёд.
            for (int air = 1; air <= 20; air++)
            {
                frame++;
                Step(RunPosition(frame) + new float3(0f, 2f, 0f), 0f);
            }

            Assert.IsTrue(_feet.IsAirborne, "полёт не начался");

            // Приземление и дальше бег: ноги обязаны снова шагать.
            int plantings = 0;
            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int ground = 1; ground <= 90; ground++)
            {
                frame++;
                Step(RunPosition(frame), 0f);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                    plantings++;

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                    plantings++;

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.IsFalse(_feet.IsAirborne, "режим воздуха не снялся после приземления");
            Assert.GreaterOrEqual(plantings, 2, "после приземления стопы перестали шагать");
        }

        /// <remarks>
        /// Просьба с приёмки: в воздухе ноги не должны растягиваться за телом. Сглаживание
        /// тут не помогает — оно сглаживает путь, а не длину, — поэтому расстояние ограничено
        /// прямо.
        /// </remarks>
        [Test]
        public void Airborne_KeepsFeetWithinReachOfTheBody()
        {
            int frame = 0;

            Step(RunPosition(frame), 0f);

            for (int air = 1; air <= 40; air++)
            {
                frame++;

                float3 root = RunPosition(frame) + new float3(0f, 3f, 0f);

                Step(root, 0f);

                Assert.LessOrEqual(
                    math.distance(root, _feet.LeftFoot),
                    _settings.MaxAirFootDistance + 0.001f,
                    "левая, кадр " + air);
            }
        }

        /// <remarks>
        /// Носок вниз в полёте и мягкий возврат при приземлении — просьба с приёмки.
        /// Стопа, висящая в воздухе плашмя, выглядит отключённой от тела.
        /// </remarks>
        [Test]
        public void Airborne_PointsToesDownAndReturnsOnLanding()
        {
            float3 high = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 10f, 0f);

            Step(high, 0f);

            for (int frame = 1; frame <= 30; frame++)
                Step(high, 0f);

            float airPitch = math.degrees(_feet.LeftPitch);

            Assert.Greater(airPitch, _settings.AirToePitchDegrees * 0.8f, "в воздухе носок не опустился");

            for (int frame = 1; frame <= 60; frame++)
                Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            Assert.Less(math.degrees(_feet.LeftPitch), 2f, "после приземления носок не вернулся");
        }

        /// <remarks>
        /// Просьба с приёмки: стоя на краю блока, персонаж стоит на нём обеими стопами.
        /// Без этого дом стопы, вынесенный в сторону, находит опору уступом ниже, и получается
        /// шпагат — на склоне на каждом шагу, потому что соседние колонки рельефа отличаются
        /// на блок.
        /// </remarks>
        [Test]
        public void StandingOnAnEdge_KeepsBothFeetOnTheSupportingBlock()
        {
            // Столб на одну колонку: персонаж стоит на его краю, слева и справа — обрыв.
            _world.PlaceWall(
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 0),
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 2, 0),
                BlockType.Stone);

            float3 onTop = new float3(0.5f, MovementTestWorld.GROUND_HEIGHT + 2f, 0.5f);

            Step(onTop, 0f);

            float expected = MovementTestWorld.GROUND_HEIGHT + 2f + ANKLE_HEIGHT;

            Assert.AreEqual(expected, _feet.LeftFoot.y, 0.0001f, "левая стопа провалилась мимо блока");
            Assert.AreEqual(expected, _feet.RightFoot.y, 0.0001f, "правая стопа провалилась мимо блока");
        }

        /// <remarks>
        /// Ступенька в целый блок — обычное дело в воксельном мире. Щуп идёт сверху вниз
        /// и обязан найти верх ступеньки, а не её подножие.
        /// </remarks>
        [Test]
        public void StepUp_FindsTheTopOfTheBlock()
        {
            _world.PlaceWall(
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 0),
                new int3(4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 4),
                BlockType.Stone);

            float3 onStep = new float3(2f, MovementTestWorld.GROUND_HEIGHT + 1f, 2f);

            Step(onStep, 0f);

            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + 1f + ANKLE_HEIGHT, _feet.LeftFoot.y, 0.0001f);
        }

        private void Step(float3 root, float yawDegrees)
        {
            _feet.Update(
                root,
                quaternion.RotateY(math.radians(yawDegrees)),
                ANKLE_HEIGHT,
                FRAME,
                _world,
                _settings);
        }

        /// <summary>Положение тела на кадре бега: ровное движение вперёд.</summary>
        private static float3 RunPosition(int frame)
        {
            return MovementTestWorld.GroundPosition(0f, frame * FRAME * RUN_SPEED);
        }

        private void Walk(float speed, float seconds)
        {
            int frames = (int)(seconds / FRAME);

            for (int frame = 1; frame <= frames; frame++)
                Step(MovementTestWorld.GroundPosition(0f, frame * FRAME * speed), 0f);
        }

        private static void AssertNear(float3 root, float3 foot, float limit, string message)
        {
            float distance = math.length(new float3(foot.x - root.x, 0f, foot.z - root.z));

            Assert.LessOrEqual(distance, limit, message + ": стопа в " + distance.ToString("F2") + " м от тела");
        }

        private void AssertOutsideSolid(float3 point, string message)
        {
            int3 block = new int3(
                (int)math.floor(point.x),
                (int)math.floor(point.y),
                (int)math.floor(point.z));

            Assert.IsFalse(_world.IsSolid(block), message + ": стопа в блоке " + block);
        }
    }
}
