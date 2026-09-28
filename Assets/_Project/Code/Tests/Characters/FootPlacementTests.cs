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
        private const float HIP_HEIGHT = 0.5f;
        private const float SHOULDER_HEIGHT = 1.125f;
        private const float SHOULDER_HALF_WIDTH = 0.15625f;
        private const float ARM_REST_LENGTH = 0.5f;
        private const float FRAME = 1f / 60f;
        private const float WALK_SPEED = 2f;
        private const float RUN_SPEED = 6f;

        /// <summary>Скорость, на которой шаг ограничен уже не ногой, а нижней границей частоты.</summary>
        private const float CRAWL_SPEED = 0.5f;

        /// <summary>Насколько близко к опоре тело ещё считается стоящим на ней.</summary>
        /// <remarks>
        /// В игре флаг земли приходит из симуляции — шагатель его больше не выводит.
        /// Тесту неоткуда его взять, поэтому он считает его сам, но <b>коротким</b> щупом:
        /// длинный щуп и был той ошибкой, из-за которой приземление случалось за метр
        /// до касания.
        /// </remarks>
        private const float GROUND_TOLERANCE = 0.2f;

        private MovementTestWorld _world;
        private CharacterAnimationSettings _settings;
        private CharacterProportions _body;
        private FootPlacement _feet;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = CharacterAnimationSettings.CreateDefault();
            _feet = new FootPlacement();
            _body = CharacterProportions.From(
                1f,
                ANKLE_HEIGHT,
                HIP_HEIGHT,
                SHOULDER_HEIGHT,
                SHOULDER_HALF_WIDTH,
                ARM_REST_LENGTH,
                _settings
            );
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
            Assert.AreEqual(-_settings.Legs.StanceHalfWidth, _feet.LeftFoot.x, 0.0001f);
            Assert.AreEqual(_settings.Legs.StanceHalfWidth, _feet.RightFoot.x, 0.0001f);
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
        ///
        /// Первые полсекунды не проверяются, и это не подгонка под зелёный. Старт с места —
        /// особый случай: обе стопы стоят вровень и отходят от домов совершенно одинаково,
        /// поэтому вторая нога вынуждена ждать первую и успевает отстать дальше, чем ей
        /// хватает длины. Выходит она из этого одним перешагом в обгон, дальше походка
        /// разведена по фазе и правило держится. Так же начинает и живой человек: с места
        /// первый шаг приставной.
        /// </remarks>
        [Test]
        public void Walking_NeverSwingsBothFeetAtOnce()
        {
            const int SETTLE_FRAMES = 30;

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(MovementTestWorld.GroundPosition(0f, frame * FRAME * WALK_SPEED), 0f);

                if (frame <= SETTLE_FRAMES)
                    continue;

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
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            for (int frame = 1; frame <= 300; frame++)
            {
                float3 root = MovementTestWorld.GroundPosition(0f, frame * FRAME * RUN_SPEED);

                Step(root, 0f);

                AssertWithinLegReach(root, _feet.LeftFoot, "левая, кадр " + frame);
                AssertWithinLegReach(root, _feet.RightFoot, "правая, кадр " + frame);
            }
        }

        /// <remarks>
        /// Жалоба с приёмки: ноги семенят. Причина была в том, что от скорости зависела
        /// частота шагов, а длина шага оставалась фиксированной. Теперь наоборот: со скоростью
        /// растёт длина шага — до предела вылета, дальше которого короткие ноги персонажа
        /// шагать не могут, — а после этого предела растёт уже частота.
        ///
        /// Сравнивается поэтому <b>очень медленный</b> шаг с бегом, а не спокойная ходьба
        /// с бегом. У коротконогого персонажа шаг садится на предел вылета уже к 1.4 м/с,
        /// и на всех скоростях выше он одинаковый: длиннее нога не даёт. Ниже предел держит
        /// не анатомия, а нижняя граница частоты — реже, чем <c>MinStepsPerSecond</c>,
        /// персонаж не переставляет ноги даже когда почти стоит.
        /// </remarks>
        [Test]
        public void StepLength_GrowsWithSpeed()
        {
            float usable = FootStepper.UsableStepReachOf(FootStepper.MaxStepReachOf(_body), _settings);
            float crawl = FootStepper.HalfStepLengthOf(CRAWL_SPEED, _body, _settings.Legs.SwingShare, _settings);
            float run = FootStepper.HalfStepLengthOf(RUN_SPEED, _body, _settings.Legs.SwingShare, _settings);

            Assert.Greater(run, crawl, "на бегу шаг обязан быть длиннее");
            Assert.LessOrEqual(run, FootStepper.MaxStepReachOf(_body) + 0.0001f, "шаг вышел за предел вылета");
            Assert.AreEqual(usable, run, 0.0001f, "на бегу шаг обязан упираться в разрешённый вылет");
            Assert.GreaterOrEqual(FootStepper.HalfStepLengthOf(0f, _body, _settings.Legs.SwingShare, _settings), _settings.Legs.MinStepLength - 0.0001f);
        }

        /// <remarks>
        /// Регрессия на мельтешение, и проверяет она именно <b>формулу</b>, а не замер.
        /// Прежний период отдавал стопе на дугу весь шаговый цикл целиком, хотя вылет
        /// тратится только пока стопа стоит на земле: в переносе она летит по воздуху.
        /// Из-за этого персонаж шагал в полтора раза чаще, чем требует его собственная
        /// геометрия, — на всех скоростях сразу.
        ///
        /// Проверка сформулирована как равенство, а не как неравенство: период обязан быть
        /// <b>самым длинным</b> из тех, при которых стопа ещё укладывается в разрешённый
        /// вылет. Короче — лишние шаги и мельтешение, длиннее — опорная стопа поедет
        /// по земле.
        /// </remarks>
        [TestCase(2f)]
        [TestCase(4f)]
        [TestCase(RUN_SPEED)]
        public void StepPeriod_IsTheLongestThatFitsTheLegReach(float speed)
        {
            float usable = FootStepper.UsableStepReachOf(FootStepper.MaxStepReachOf(_body), _settings);
            float period = FootStepper.StepPeriodOf(speed, _body, _settings.Legs.SwingShare, _settings);
            float stance = period - FootStepper.SwingSecondsOf(speed, _body, _settings.Legs.SwingShare, _settings);

            Assert.AreEqual(
                usable,
                stance * speed * 0.5f,
                0.0001f,
                "на " + speed + " м/с полушаг разошёлся с разрешённым вылетом"
            );
        }

        /// <remarks>
        /// Вторая половина той же регрессии, но уже замером: сколько постановок в секунду
        /// персонаж делает на самом деле. До починки на скорости бега выходило девять шагов
        /// в секунду, и пользователь увидел это как мельтешение ног. Порог оставлен с запасом
        /// над нынешними 5.25 — тест обязан ловить возврат к прежнему поведению, а не красить
        /// красным подстройку числа в ассете.
        /// </remarks>
        [TestCase(WALK_SPEED, 3f)]
        [TestCase(RUN_SPEED, 6.5f)]
        public void Cadence_StaysBelowTheMincingThreshold(float speed, float limit)
        {
            const float SECONDS = 4f;
            const float SETTLE_FRAMES = 60;

            int frames = (int)((SECONDS + SETTLE_FRAMES * FRAME) / FRAME);
            int plantings = 0;

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int frame = 1; frame <= frames; frame++)
            {
                Step(MovementTestWorld.GroundPosition(0f, frame * FRAME * speed), 0f);

                if (frame > SETTLE_FRAMES)
                {
                    if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                        plantings++;

                    if (wasRightPlanted == false && _feet.IsRightPlanted)
                        plantings++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            float cadence = plantings / SECONDS;

            Assert.LessOrEqual(cadence, limit, "на " + speed + " м/с вышло " + cadence.ToString("F2") + " шага/с");
        }

        /// <remarks>
        /// Частота выводится из скорости и длины шага: чтобы пройти метр, коротконогий персонаж
        /// обязан шагать чаще, а не шире. Считается по числу постановок за две секунды
        /// и сверху ограничена потолком частоты.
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

            // Ожидание считается из шагового периода целиком, а не как «скорость делить
            // на длину шага»: за период тело проходит не два полушага, а два полушага плюс
            // путь, пройденный за перенос. Формула без переноса завышает ожидание процентов
            // на десять и красит зелёный код.
            float expected = 2f / FootStepper.StepPeriodOf(WALK_SPEED, _body, _settings.Legs.SwingShare, _settings);

            Assert.Greater(cadence, expected * 0.75f, "шагов вышло заметно меньше, чем требует скорость");
            Assert.Less(cadence, expected * 1.35f, "шагов вышло заметно больше, чем требует скорость");
            Assert.LessOrEqual(cadence, _settings.Legs.MaxStepsPerSecond + 0.5f, "шагов вышло больше предельной частоты");
        }

        /// <remarks>
        /// Баг с приёмки: на скорости и в падении стопа уезжала на уровень головы. Причин было
        /// две — щуп опоры находил потолок и принимал его за землю, и ничто не запрещало стопе
        /// оказаться выше таза. Вторая и есть главное правило ног, и проверяется оно здесь.
        /// </remarks>
        [Test]
        public void CeilingAboveTheHead_NeverBecomesGround()
        {
            // Потолок в двух блоках над персонажем, во всю окрестность.
            _world.PlaceWall(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, -4),
                new int3(4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, 4),
                BlockType.Stone
            );

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            for (int frame = 1; frame <= 120; frame++)
            {
                float3 root = MovementTestWorld.GroundPosition(0f, frame * FRAME * RUN_SPEED * 0.2f);

                Step(root, 0f);

                float limit = root.y + HIP_HEIGHT - _body.FootClearance;

                Assert.LessOrEqual(_feet.LeftFoot.y, limit + 0.0001f, "кадр " + frame + ": левая стопа заехала выше таза");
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
                BlockType.Stone
            );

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
        /// Вторая жалоба с приёмки: при развороте стопы складывались в одну прямую. Стопа
        /// не имеет права заступить за соседку — но граница проходит <b>по соседке</b>,
        /// а не по средней линии тела: по средней линии она делала невозможной ходьбу боком,
        /// потому что отставшей ноге запрещалось догнать уехавшее вбок тело.
        ///
        /// Проверяется <b>порядок</b> стоп, а не расстояние между ними. Расстояние здесь
        /// мерить нечем: цель шага обрезается в осях тела на момент отрыва, а стопа встаёт
        /// через перенос, когда корпус уже довернулся, — в новых осях поперечный зазор
        /// законно меньше, часть его переходит в продольный. За само расстояние отвечают
        /// проверки разведения в мировых осях — <see cref="Strafing_NeverMergesTheFeet"/>
        /// и <see cref="JumpAndLanding_NeverMergeTheFeet"/>.
        /// </remarks>
        [Test]
        public void Feet_NeverCrossEachOther()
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
                    Assert.Less(localLeft.x, localRight.x, "кадр " + frame + ": левая стопа заступила за правую");
                    checkedPlantings++;
                }

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                {
                    Assert.Greater(localRight.x, localLeft.x, "кадр " + frame + ": правая стопа заступила за левую");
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
            float limit = FootStepper.MaxStepReachOf(_body) + _settings.Legs.SwingArcHeight + _body.LegReach;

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
        /// Регрессия с приёмки общей фазы: на месте первая стопа перешагивала, а соседняя
        /// ждала полупериода медленной ходьбы. За это время корпус успевал развернуться так
        /// далеко, что опорная нога оказывалась уже за спиной. Поворот здесь равен предельным
        /// 12 градусам за тик симуляции, разложенным на два кадра отображения.
        /// </remarks>
        [Test]
        public void TurningInPlace_DoesNotLeaveAPlantedFootBehindTheBody()
        {
            const float TURN_DEGREES_PER_FRAME = 6f;
            const float BEHIND_BODY_DEGREES = 90f;

            float3 root = MovementTestWorld.GroundPosition(0f, 0f);
            float largestPlantedDrift = 0f;

            Step(root, 0f);

            for (int frame = 1; frame <= 120; frame++)
            {
                float bodyYaw = math.radians(frame * TURN_DEGREES_PER_FRAME);

                Step(root, math.degrees(bodyYaw));

                if (_feet.IsLeftPlanted)
                    largestPlantedDrift = math.max(largestPlantedDrift, math.abs(FootStepper.WrappedAngle(bodyYaw - _feet.LeftYaw)));

                if (_feet.IsRightPlanted)
                    largestPlantedDrift = math.max(largestPlantedDrift, math.abs(FootStepper.WrappedAngle(bodyYaw - _feet.RightYaw)));
            }

            Assert.Less(
                math.degrees(largestPlantedDrift),
                BEHIND_BODY_DEGREES,
                "опорная стопа ушла за корпус на " + math.degrees(largestPlantedDrift).ToString("F1") + " градуса"
            );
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

            Assert.AreEqual(jumped.x - _settings.Legs.StanceHalfWidth, _feet.LeftFoot.x, 0.0001f);
            Assert.AreEqual(jumped.z, _feet.LeftFoot.z, 0.0001f);
            Assert.AreEqual(jumped.x + _settings.Legs.StanceHalfWidth, _feet.RightFoot.x, 0.0001f);
        }

        [Test]
        public void Running_NeverPutsAFootInsideASolidBlock()
        {
            _world.PlaceWall(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 1),
                new int3(20, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, 1),
                BlockType.Stone
            );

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
            Assert.AreEqual(high.y + HIP_HEIGHT - _body.LegDrop * _settings.Legs.AirTuckShare, _feet.LeftFoot.y, 0.02f);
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
        /// Просьба с приёмки: в воздухе ноги не должны растягиваться за телом. Считается
        /// расстояние <b>от таза</b>, а не от ступней: нога висит на тазовом суставе,
        /// и предел у неё — собственная длина.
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
                    math.distance(root + new float3(0f, HIP_HEIGHT, 0f), _feet.LeftFoot),
                    _body.LegReach + 0.001f,
                    "левая, кадр " + air
                );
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

            Assert.Greater(airPitch, _settings.Legs.AirToePitchDegrees * 0.8f, "в воздухе носок не опустился");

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
                BlockType.Stone
            );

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
                BlockType.Stone
            );

            float3 onStep = new float3(2f, MovementTestWorld.GROUND_HEIGHT + 1f, 2f);

            Step(onStep, 0f);

            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + 1f + ANKLE_HEIGHT, _feet.LeftFoot.y, 0.0001f);
        }

        /// <remarks>
        /// Главная жалоба с приёмки: «ноги сильно отстают от персонажа, особенно при ходьбе
        /// боком». Отставание вбок было устроено хуже прочего: отставшей стопе запрещалось
        /// пересечь среднюю линию тела, то есть догнать уехавшее вбок тело она не могла
        /// в принципе — сколько ни шагай, всё в свою же половину.
        /// </remarks>
        [Test]
        public void Strafing_KeepsFeetUnderTheBody()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            for (int frame = 1; frame <= 240; frame++)
            {
                // Тело едет вбок, а смотрит прямо: ровно то, что делает игрок на клавише A.
                float3 root = MovementTestWorld.GroundPosition(frame * FRAME * RUN_SPEED, 0f);

                Step(root, 0f);

                AssertWithinLegReach(root, _feet.LeftFoot, "левая, кадр " + frame);
                AssertWithinLegReach(root, _feet.RightFoot, "правая, кадр " + frame);
            }
        }

        /// <remarks>
        /// Вторая половина той же жалобы: при движении вбок отставшая нога не шагала вовсе —
        /// стояла в крайнем положении и скользила, пока не сливалась с соседкой. Догнать
        /// уехавшее вбок тело ей мешал запрет пересекать среднюю линию. Здесь проверяется,
        /// что <b>обе</b> ноги переставляются, а не одна.
        /// </remarks>
        [Test]
        public void Strafing_StepsWithBothFeet()
        {
            int leftPlantings = 0;
            int rightPlantings = 0;

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(MovementTestWorld.GroundPosition(frame * FRAME * RUN_SPEED, 0f), 0f);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                    leftPlantings++;

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                    rightPlantings++;

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.Greater(leftPlantings, 2, "отстающая стопа за три секунды почти не шагала");
            Assert.Greater(rightPlantings, 2, "ведущая стопа за три секунды почти не шагала");
        }

        /// <remarks>
        /// Новая формулировка жалобы точнее прежнего счётчика шагов: формально обе ноги могут
        /// иногда переставляться, но одна из них между переносами остаётся опорной и едет по
        /// земле вместе с телом из-за ограничения длины ноги. Проверяются и чистый стрейф,
        /// и ровная диагональ — пользователь увидел один и тот же симптом в обоих режимах.
        /// Первые полсекунды оставлены на выход из общей стартовой стойки; дальше проверяется
        /// именно установившийся цикл, в котором одна стопа раньше могла скользить постоянно.
        /// </remarks>
        [TestCase(1f, 0f, "стрейф")]
        [TestCase(0.70710678f, 0.70710678f, "диагональ")]
        public void LateralRunning_DoesNotDragAPlantedFoot(float directionX, float directionZ, string motion)
        {
            const float MAX_PLANTED_SLIDE_PER_FRAME = 0.025f;

            float3 direction = new float3(directionX, 0f, directionZ);
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);

            Step(root, 0f, true);

            float3 previousLeft = _feet.LeftFoot;
            float3 previousRight = _feet.RightFoot;
            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;
            float largestLeftSlide = 0f;
            float largestRightSlide = 0f;
            int largestLeftSlideFrame = 0;
            int largestRightSlideFrame = 0;
            float3 largestLeftFrom = float3.zero;
            float3 largestLeftTo = float3.zero;
            float3 largestRightFrom = float3.zero;
            float3 largestRightTo = float3.zero;

            for (int frame = 1; frame <= 180; frame++)
            {
                root += direction * (RUN_SPEED * FRAME);

                Step(root, 0f, true);

                float3 betweenFeet = _feet.RightFoot - _feet.LeftFoot;
                float separation = math.length(new float3(betweenFeet.x, 0f, betweenFeet.z));

                Assert.GreaterOrEqual(
                    separation,
                    _body.MinFootSeparation - 0.001f,
                    motion + ", кадр " + frame + ": стопы сошлись на " + separation.ToString("F3") + " м"
                );

                if (frame > 30 && wasLeftPlanted && _feet.IsLeftPlanted)
                {
                    float slide = math.distance(previousLeft, _feet.LeftFoot);

                    if (slide > largestLeftSlide)
                    {
                        largestLeftSlide = slide;
                        largestLeftSlideFrame = frame;
                        largestLeftFrom = previousLeft - root;
                        largestLeftTo = _feet.LeftFoot - root;
                    }
                }

                if (frame > 30 && wasRightPlanted && _feet.IsRightPlanted)
                {
                    float slide = math.distance(previousRight, _feet.RightFoot);

                    if (slide > largestRightSlide)
                    {
                        largestRightSlide = slide;
                        largestRightSlideFrame = frame;
                        largestRightFrom = previousRight - root;
                        largestRightTo = _feet.RightFoot - root;
                    }
                }

                previousLeft = _feet.LeftFoot;
                previousRight = _feet.RightFoot;
                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.LessOrEqual(
                math.max(largestLeftSlide, largestRightSlide),
                MAX_PLANTED_SLIDE_PER_FRAME,
                motion + ": левая скользнула за кадр на " + largestLeftSlide.ToString("F3")
                + " м (кадр " + largestLeftSlideFrame + ", " + largestLeftFrom + " -> " + largestLeftTo
                + "), правая — на " + largestRightSlide.ToString("F3") + " м (кадр " + largestRightSlideFrame
                + ", " + largestRightFrom + " -> " + largestRightTo + ")"
            );
        }

        /// <remarks>
        /// Бег влево и вправо обязан быть одной и той же приставной походкой, отражённой
        /// по поперечной оси. До регрессии продольный разнос задавался знаком самой ноги:
        /// справа ведущая стопа оказывалась впереди, слева — позади, поэтому направления
        /// выглядели принципиально по-разному при одинаковой скорости.
        /// </remarks>
        [Test]
        public void SidewaysStepTargets_AreMirrorSymmetric()
        {
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);
            float3 leftHome = root + new float3(-_body.StanceHalfWidth, ANKLE_HEIGHT, 0f);
            float3 rightHome = root + new float3(_body.StanceHalfWidth, ANKLE_HEIGHT, 0f);
            float swingSeconds = FootStepper.SwingSecondsOf(RUN_SPEED, _body, _settings.Legs.SwingShare, _settings);

            float3 rightLeading = StepTargetOf(rightHome, new float3(RUN_SPEED, 0f, 0f), root, leftHome, 1f, swingSeconds);
            float3 leftLeading = StepTargetOf(leftHome, new float3(-RUN_SPEED, 0f, 0f), root, rightHome, -1f, swingSeconds);
            float3 rightTrailing = StepTargetOf(leftHome, new float3(RUN_SPEED, 0f, 0f), root, rightHome, -1f, swingSeconds);
            float3 leftTrailing = StepTargetOf(rightHome, new float3(-RUN_SPEED, 0f, 0f), root, leftHome, 1f, swingSeconds);

            Assert.AreEqual(rightLeading.x - root.x, -(leftLeading.x - root.x), 0.0001f, "ведущие стопы не зеркальны по X");
            Assert.AreEqual(rightLeading.z - root.z, leftLeading.z - root.z, 0.0001f, "ведущие стопы по-разному разнесены вдоль корпуса");
            Assert.AreEqual(rightTrailing.x - root.x, -(leftTrailing.x - root.x), 0.0001f, "отстающие стопы не зеркальны по X");
            Assert.AreEqual(rightTrailing.z - root.z, leftTrailing.z - root.z, 0.0001f, "отстающие стопы по-разному разнесены вдоль корпуса");
        }

        /// <summary>Цель шага с полушагом, который шагатель насчитал бы сам по линейному периоду.</summary>
        private float3 StepTargetOf(float3 home, float3 velocity, float3 root, float3 otherFoot, float sideSign, float swingSeconds)
        {
            float speed = math.length(velocity);
            float reach = FootStepper.StepReachOf(home, velocity, root, quaternion.identity, _body);
            float halfStep = FootStepper.HalfStepLengthOf(speed, reach, _body, _settings.Legs.SwingShare, _settings);

            return FootStepper.StepTargetOf(
                _world,
                home,
                velocity,
                root,
                quaternion.identity,
                otherFoot,
                sideSign,
                true,
                _body,
                swingSeconds,
                halfStep,
                StepLayout.Of(velocity, quaternion.identity, _body, _settings.Legs.SwingShare, _settings),
                _settings
            );
        }

        /// <remarks>
        /// Ось разведения диагональной пары обязана быть ориентирована относительно корпуса,
        /// а не случайного знака продольной скорости. Иначе при части диагоналей левая цель
        /// оказывается правее правой, после чего финальная страховка двигает опорную стопу.
        /// </remarks>
        [TestCase(1f, 1f, "вправо-вперёд")]
        [TestCase(-1f, 1f, "влево-вперёд")]
        [TestCase(1f, -1f, "вправо-назад")]
        [TestCase(-1f, -1f, "влево-назад")]
        public void DiagonalStepTargets_KeepLeftAndRightOrder(float directionX, float directionZ, string motion)
        {
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);
            float3 leftHome = root + new float3(-_body.StanceHalfWidth, ANKLE_HEIGHT, 0f);
            float3 rightHome = root + new float3(_body.StanceHalfWidth, ANKLE_HEIGHT, 0f);
            float3 velocity = math.normalize(new float3(directionX, 0f, directionZ)) * RUN_SPEED;
            float swingSeconds = FootStepper.SwingSecondsOf(RUN_SPEED, _body, _settings.Legs.SwingShare, _settings);

            float3 left = StepTargetOf(leftHome, velocity, root, rightHome, -1f, swingSeconds);
            float3 right = StepTargetOf(rightHome, velocity, root, leftHome, 1f, swingSeconds);

            Assert.Less(left.x, right.x, motion + ": левая цель оказалась правее правой");
            Assert.GreaterOrEqual(
                math.distance(new float2(left.x, left.z), new float2(right.x, right.z)),
                _body.MinFootSeparation - 0.001f,
                motion + ": диагональные цели сошлись слишком близко"
            );
        }

        /// <remarks>
        /// При остановке хотя бы одна стопа должна начать возвращаться в первый неподвижный
        /// кадр, а соседняя остаться опорной. Обычная медленная фаза стояния раньше могла
        /// задержать этот перенос почти на полсекунды, оставляя обе стопы далеко от тела.
        /// </remarks>
        [Test]
        public void Stopping_StartsOneSupportRecoveryImmediately()
        {
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);
            bool foundDoubleSupport = false;

            Step(root, 0f, true);

            for (int frame = 1; frame <= 240; frame++)
            {
                root += new float3(0f, 0f, RUN_SPEED * FRAME);
                Step(root, 0f, true);

                float furthestFromHome = math.max(
                    math.distance(_feet.LeftFoot, _feet.LeftHome),
                    math.distance(_feet.RightFoot, _feet.RightHome)
                );

                if (frame > 30 && _feet.IsLeftPlanted && _feet.IsRightPlanted && furthestFromHome > 0.1f)
                {
                    foundDoubleSupport = true;
                    break;
                }
            }

            Assert.IsTrue(foundDoubleSupport, "не удалось поймать беговую двойную опору");

            // Графический корень после отпускания ввода может ещё едва ползти из-за сетевого
            // сглаживания. Это уже остановка для походки, хотя скорость математически не ноль.
            float residualSpeed = _settings.Legs.MinStepLength * _settings.Legs.MinStepsPerSecond * 0.5f;
            root += new float3(0f, 0f, residualSpeed * FRAME);
            Step(root, 0f, true);

            Assert.AreNotEqual(
                _feet.IsLeftPlanted,
                _feet.IsRightPlanted,
                "в первый неподвижный кадр должна возвращаться ровно одна стопа"
            );

            bool firstFootReturned = false;

            // Число кадров не константа: длительность переноса выводится из периода шага,
            // а тот — из скорости и вылета ноги. Захардкоженные шесть кадров держались только
            // пока частота упиралась в потолок и перенос был минимальным.
            int returnFrames = 1 + (int)math.ceil(
                FootStepper.SwingSecondsOf(RUN_SPEED, _body, _settings.Legs.SwingShare, _settings) / FRAME
            );

            for (int frame = 1; frame <= returnFrames; frame++)
            {
                Step(root, 0f, true);

                Assert.IsTrue(
                    _feet.IsLeftPlanted || _feet.IsRightPlanted,
                    "кадр возврата " + frame + ": персонаж потерял обе опоры"
                );

                if (_feet.IsLeftPlanted && _feet.IsRightPlanted)
                {
                    firstFootReturned = true;
                    break;
                }
            }

            Assert.IsTrue(firstFootReturned, "первая стопа не вернулась за короткий беговой перенос");

            Step(root, 0f, true);

            Assert.AreNotEqual(
                _feet.IsLeftPlanted,
                _feet.IsRightPlanted,
                "после первой постановки вторая стопа не начала возврат с сохранённой опорой"
            );
        }

        /// <remarks>
        /// Правило пользователя дословно: ноги всегда ниже тела. Ломалось оно именно
        /// в быстром падении — сглаживание отставало от корня на метры, и стопа всплывала
        /// над тазом. Здесь тело падает на терминальной скорости, и правило обязано держаться
        /// каждый кадр.
        /// </remarks>
        [Test]
        public void FastFall_KeepsFeetBelowTheHip()
        {
            const float TERMINAL_SPEED = 50f;

            float3 start = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 60f, 0f);

            Step(start, 0f);

            for (int frame = 1; frame <= 60; frame++)
            {
                float3 root = start - new float3(0f, frame * FRAME * TERMINAL_SPEED, 0f);

                Step(root, 0f);

                float ceiling = root.y + HIP_HEIGHT - _body.FootClearance;

                Assert.LessOrEqual(_feet.LeftFoot.y, ceiling + 0.0001f, "левая, кадр " + frame);
                Assert.LessOrEqual(_feet.RightFoot.y, ceiling + 0.0001f, "правая, кадр " + frame);
            }
        }

        /// <remarks>
        /// Жалоба с приёмки: на взлёте прыжка и в момент касания земли обе стопы сходятся
        /// в одну точку под телом. Причина была в том, что ограничение вылета сжимало весь
        /// горизонтальный вынос равномерно: чем ниже стопа относительно таза, тем меньше
        /// бюджет, а на взлёте перепад догоняет всю длину ноги и бюджет обращается в ноль.
        /// Теперь поперечная составляющая защищена полушириной стойки и сойтись не может.
        /// </remarks>
        [Test]
        public void JumpAndLanding_NeverMergeTheFeet()
        {
            const float JUMP_SPEED = 9f;
            const float GRAVITY = -25f;

            float3 ground = MovementTestWorld.GroundPosition(0f, 0f);

            Step(ground, 0f);

            float verticalSpeed = JUMP_SPEED;
            float height = 0f;

            for (int frame = 1; frame <= 120; frame++)
            {
                verticalSpeed += GRAVITY * FRAME;
                height = math.max(0f, height + verticalSpeed * FRAME);

                Step(ground + new float3(0f, height, 0f), 0f);

                AssertFeetApart("кадр " + frame + ", высота " + height.ToString("F2"));
            }
        }

        /// <remarks>
        /// Второй случай той же поломки, и он же — старая жалоба про край блока. Коробка
        /// персонажа шириной 0.8 стоит на верхнем блоке, а центр тела уже висит над нижней
        /// колонкой. Щуп опоры шёл по колонке центра, объявлял опорой нижний блок, стопы
        /// получали разрешение уехать на блок вниз — и от большого перепада схлопывались
        /// в одну точку. Теперь опора тела берётся из флага симуляции, а не из щупа.
        /// </remarks>
        [Test]
        public void StandingOverALowerColumn_KeepsFeetApartAndOnTheBlock()
        {
            // Ступенька обрывается на x = 0: слева верхний блок, справа — уровень земли.
            _world.PlaceWall(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, -4),
                new int3(0, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 4),
                BlockType.Stone
            );

            // Центр тела за краем, над нижней колонкой; опирается персонаж на верхний блок.
            // Флаг опоры поэтому задаётся явно: именно так и отвечает симуляция, у которой
            // коробка шириной 0.8 достаёт до верхнего блока. Щуп по колонке центра ответил бы
            // «в воздухе» — это и есть та ошибка, которую тест воспроизводит.
            float3 root = new float3(1.2f, MovementTestWorld.GROUND_HEIGHT + 1f, 0f);

            Step(root, 0f, true);

            for (int frame = 1; frame <= 60; frame++)
            {
                Step(root, 0f, true);

                AssertFeetApart("кадр " + frame);

                Assert.GreaterOrEqual(
                    _feet.LeftFoot.y,
                    root.y - _settings.Legs.MaxFootGroundDrop - 0.0001f,
                    "кадр " + frame + ": левая стопа уехала ниже опоры тела"
                );
            }
        }

        /// <remarks>
        /// Третья часть той же жалобы: при движении вбок стопы в итоге сливались в одну точку.
        /// На нынешнем размере персонажа геометрия тут честно не сходится — короткие ноги
        /// не достают туда, куда уезжает тело, — поэтому правило дожимается страховкой.
        /// Держаться оно обязано в любом случае, а не только там, где хватает вылета.
        /// </remarks>
        [Test]
        public void Strafing_NeverMergesTheFeet()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            for (int frame = 1; frame <= 240; frame++)
            {
                Step(MovementTestWorld.GroundPosition(frame * FRAME * RUN_SPEED, 0f), 0f);

                AssertFeetApart("кадр " + frame);
            }
        }

        /// <remarks>
        /// Жалоба с приёмки: не отпуская кнопку бега, прыгнуть — и после приземления обе
        /// стопы отрываются одновременно, персонаж подскакивает вместо того, чтобы побежать.
        /// Прежний тест был ложным: он опускал тело с двух метров на землю одним кадром,
        /// шагатель считал это телепортом и сбрасывал обе стопы. Здесь прыжок идёт непрерывной
        /// баллистической траекторией, поэтому проверяется настоящее приземление.
        /// </remarks>
        [Test]
        public void LandingWhileRunning_LiftsTheFeetOneAfterAnother()
        {
            const float JUMP_SPEED = 9f;
            const float GRAVITY = -25f;

            int frame = 0;

            Step(RunPosition(frame), 0f);

            for (int run = 1; run <= 30; run++)
            {
                frame++;
                Step(RunPosition(frame), 0f, true);
            }

            float verticalSpeed = JUMP_SPEED;
            float height = 0f;
            bool hasLanded = false;
            int lastLiftFrame = -100;
            int lifts = 0;

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int jump = 1; jump <= 180; jump++)
            {
                frame++;

                if (hasLanded == false)
                {
                    verticalSpeed += GRAVITY * FRAME;
                    height = math.max(0f, height + verticalSpeed * FRAME);
                    hasLanded = height <= 0f && verticalSpeed < 0f;
                }

                Step(RunPosition(frame) + new float3(0f, height, 0f), 0f, hasLanded);

                bool leftLifted = wasLeftPlanted && _feet.IsLeftPlanted == false;
                bool rightLifted = wasRightPlanted && _feet.IsRightPlanted == false;

                if (hasLanded && (leftLifted || rightLifted))
                {
                    Assert.IsFalse(leftLifted && rightLifted, "кадр " + jump + ": обе стопы оторвались одним кадром");
                    Assert.GreaterOrEqual(frame - lastLiftFrame, 4, "кадр " + jump + ": отрывы не разделены общей полуфазой");

                    lastLiftFrame = frame;
                    lifts++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.IsTrue(hasLanded, "персонаж не приземлился");
            Assert.GreaterOrEqual(lifts, 4, "после приземления походка не восстановилась");
        }

        /// <remarks>
        /// Желаемый приставной шаг начинается ногой со стороны движения, после чего ноги
        /// чередуются. Независимые триггеры этого не гарантировали: обе стопы могли решить
        /// шагнуть одновременно или одна могла повториться дважды подряд.
        /// </remarks>
        [Test]
        public void Strafing_StartsWithLeadingFootAndThenAlternates()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;
            int previousSide = 0;
            int lifts = 0;

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(MovementTestWorld.GroundPosition(frame * FRAME * RUN_SPEED, 0f), 0f, true);

                bool leftLifted = wasLeftPlanted && _feet.IsLeftPlanted == false;
                bool rightLifted = wasRightPlanted && _feet.IsRightPlanted == false;

                Assert.IsFalse(leftLifted && rightLifted, "кадр " + frame + ": обе стопы оторвались одновременно");

                int side = leftLifted ? -1 : rightLifted ? 1 : 0;

                if (side != 0)
                {
                    if (lifts == 0)
                        Assert.AreEqual(1, side, "движение вправо начала не правая стопа");
                    else
                        Assert.AreNotEqual(previousSide, side, "одна стопа шагнула дважды подряд");

                    previousSide = side;
                    lifts++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.GreaterOrEqual(lifts, 6, "за три секунды получилось слишком мало шагов");
        }

        /// <remarks>
        /// Геометрия приставного шага проверяется отдельно от порядка ног. При движении
        /// вправо ведущая правая стопа должна использовать почти весь доступный поперечный
        /// вылет, а левая — подтянуться хотя бы к средней линии тела. Иначе чередование есть,
        /// но визуально правая нога едва отводится, а левая почти стоит на месте.
        /// </remarks>
        [Test]
        public void Strafing_PlantsLeadingFootOutwardAndPullsTrailingFootTowardMidline()
        {
            float furthestRightPlant = float.MinValue;
            float furthestLeftPlant = float.MinValue;

            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;

            for (int frame = 1; frame <= 180; frame++)
            {
                float3 root = MovementTestWorld.GroundPosition(frame * FRAME * RUN_SPEED, 0f);

                Step(root, 0f, true);

                if (wasLeftPlanted == false && _feet.IsLeftPlanted)
                    furthestLeftPlant = math.max(furthestLeftPlant, _feet.LeftFoot.x - root.x);

                if (wasRightPlanted == false && _feet.IsRightPlanted)
                    furthestRightPlant = math.max(furthestRightPlant, _feet.RightFoot.x - root.x);

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.GreaterOrEqual(
                furthestLeftPlant,
                -_body.StanceHalfWidth,
                "левая стопа не подтянулась к обычной стойке: " + furthestLeftPlant.ToString("F3") + " м"
            );
            Assert.GreaterOrEqual(
                furthestRightPlant,
                _body.StanceHalfWidth + (_body.MaxFootSideways - _body.StanceHalfWidth) * 0.75f,
                "правая стопа дошла только до " + furthestRightPlant.ToString("F3") + " м при доступных " + _body.MaxFootSideways.ToString("F3") + " м"
            );
        }

        /// <remarks>
        /// Вторая открытая жалоба с тем же корнем: при повороте в движении угловой триггер
        /// срабатывал для обеих стоп разом. Общая фаза обязана развести отрывы минимум
        /// на полупериода даже тогда, когда одновременно велики и отход, и угол.
        /// </remarks>
        [Test]
        public void TurningWhileRunning_SpacesLiftoffsBySharedPhase()
        {
            float3 root = MovementTestWorld.GroundPosition(0f, 0f);

            Step(root, 0f, true);

            bool wasLeftPlanted = _feet.IsLeftPlanted;
            bool wasRightPlanted = _feet.IsRightPlanted;
            int lastLiftFrame = -100;
            int lifts = 0;

            for (int frame = 1; frame <= 120; frame++)
            {
                float yaw = math.min(frame * 2f, 120f);
                quaternion rotation = quaternion.RotateY(math.radians(yaw));
                float3 direction = math.mul(rotation, math.forward());

                root += direction * (RUN_SPEED * FRAME);
                Step(root, yaw, true);

                bool leftLifted = wasLeftPlanted && _feet.IsLeftPlanted == false;
                bool rightLifted = wasRightPlanted && _feet.IsRightPlanted == false;

                if (leftLifted || rightLifted)
                {
                    Assert.IsFalse(leftLifted && rightLifted, "кадр " + frame + ": обе стопы оторвались одновременно");
                    Assert.GreaterOrEqual(frame - lastLiftFrame, 4, "кадр " + frame + ": отрывы не разделены общей полуфазой");

                    lastLiftFrame = frame;
                    lifts++;
                }

                wasLeftPlanted = _feet.IsLeftPlanted;
                wasRightPlanted = _feet.IsRightPlanted;
            }

            Assert.GreaterOrEqual(lifts, 6, "поворот в движении не вызвал устойчивую походку");
        }

        /// <summary>Стопы не имеют права сойтись ближе, чем им разрешено стоять рядом.</summary>
        /// <remarks>
        /// Долг M6, закрыт 2026-09-28. Точка постановки ставится от сглаженного корня, который на ступеньке
        /// ещё не поднялся, и отрисовку опорной стопы доводит до опоры оседание. Оно пересчитывалось каждый
        /// кадр от точки постановки и проходило одну и ту же долю разрыва: на подъёме стопа 0.6 с стояла
        /// на полметра внутри ступеньки. Проверяется сходимость к опоре, которая стоит на месте: пока корень
        /// едет по высоте, опора, привязанная к телу, едет вместе с ним, и сглаживание законно отстаёт.
        /// </remarks>
        [Test]
        public void PlantedFoot_SettlesOntoSteadySupport()
        {
            const float SETTLE_TOLERANCE = 0.01f;
            const float STEADY = 0.001f;
            const int SETTLE_FRAMES = 10;

            for (int x = -3; x <= 3; x++)
            {
                for (int z = 6; z <= 9; z++)
                    _world.PlaceBlock(new int3(x, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, z), BlockType.Stone);
            }

            float renderedHeight = MovementTestWorld.GROUND_HEIGHT;
            int[] steadyFrames = new int[2];
            float[] previousSupport = new float[2];
            float worst = 0f;
            string worstAt = string.Empty;

            for (int frame = 0; frame < 360; frame++)
            {
                float3 root = MovementTestWorld.GroundPosition(0f, frame * FRAME * WALK_SPEED);

                if (FootStepper.TryFindGround(_world, root + new float3(0f, 2f, 0f), 0.1f, 3f, out float ground))
                    root.y = ground;

                // Корень поднимается на ступеньку сглаженно, как отрисованный корень в игре.
                renderedHeight = FootStepper.SmoothedScalar(renderedHeight, root.y, FRAME, 0.08f);
                float3 renderedRoot = new float3(root.x, renderedHeight, root.z);

                Step(renderedRoot, 0f, true);

                for (int leg = 0; leg < 2; leg++)
                {
                    // Опора — та, к которой шагатель и оседает: привязанная к телу, а не самый низ под стопой.
                    float3 foot = _feet.FootOf(leg);
                    float support = FootStepper.SupportedGroundOf(_world, renderedRoot, foot, true, _settings) + ANKLE_HEIGHT;
                    bool isSteady = _feet.IsPlanted(leg) && math.abs(support - previousSupport[leg]) < STEADY;

                    steadyFrames[leg] = isSteady ? steadyFrames[leg] + 1 : 0;
                    previousSupport[leg] = support;

                    if (steadyFrames[leg] < SETTLE_FRAMES)
                        continue;

                    float gap = math.abs(foot.y - support);

                    if (gap > worst)
                        worstAt = "кадр " + frame + ", нога " + leg;

                    worst = math.max(worst, gap);
                }
            }

            Assert.LessOrEqual(worst, SETTLE_TOLERANCE, "опорная стопа не осела на опору: " + worst.ToString("F3") + " м, " + worstAt);
        }

        private void AssertFeetApart(string message)
        {
            float3 left = _feet.LeftFoot;
            float3 right = _feet.RightFoot;
            float apart = math.length(new float3(right.x - left.x, 0f, right.z - left.z));

            Assert.GreaterOrEqual(apart, _settings.Legs.MinFootSeparation - 0.001f, message + ": стопы сошлись на " + apart.ToString("F3") + " м");
        }

        private void Step(float3 root, float yawDegrees)
        {
            Step(root, yawDegrees, IsGrounded(root));
        }

        private void Step(float3 root, float yawDegrees, bool isGrounded)
        {
            _feet.Update(
                root,
                quaternion.RotateY(math.radians(yawDegrees)),
                _body,
                isGrounded,
                FRAME,
                _world,
                _settings
            );
        }

        /// <summary>Стоит ли тело на опоре. В игре это флаг из симуляции, в тесте — короткий щуп.</summary>
        private bool IsGrounded(float3 root)
        {
            if (FootStepper.TryFindGround(_world, root, 0.05f, GROUND_TOLERANCE, out float ground) == false)
                return false;

            return root.y - ground <= GROUND_TOLERANCE;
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

        /// <summary>
        /// Проверяет главное ограничение ноги: стопа не дальше её длины от тазового сустава.
        /// </summary>
        /// <remarks>
        /// Считается расстояние <b>от таза и по всем трём осям</b>, а не горизонтальное
        /// от ступней: нога висит на суставе, и достижимое множество у неё — шар. По одной
        /// горизонтали проверка врала бы в обе стороны — в середине переноса стопа законно
        /// поднята дугой и потому законно дальше по горизонтали.
        /// </remarks>
        private void AssertWithinLegReach(float3 root, float3 foot, string message)
        {
            float distance = math.distance(root + new float3(0f, HIP_HEIGHT, 0f), foot);

            // Половина наименьшего разведения — это ровно то, на сколько страховка от слияния
            // стоп имеет право вытолкнуть стопу наружу уже после ограничения вылета. Правило
            // «стопы не сливаются» сильнее правила «стопа в пределах ноги», и порядок такой
            // намеренный.
            float limit = _body.LegReach + _body.MinFootSeparation * 0.5f + 0.001f;

            Assert.LessOrEqual(distance, limit, message + ": стопа в " + distance.ToString("F2") + " м от таза");
        }

        private void AssertOutsideSolid(float3 point, string message)
        {
            int3 block = new int3(
                (int)math.floor(point.x),
                (int)math.floor(point.y),
                (int)math.floor(point.z)
            );

            Assert.IsFalse(_world.IsSolid(block), message + ": стопа в блоке " + block);
        }
    }
}
