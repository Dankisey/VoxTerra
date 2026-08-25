using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>
    /// Постановка стоп: опорная нога стоит намертво, шаг случается там, где должен,
    /// и стопа никогда не оказывается внутри блока.
    /// </summary>
    /// <remarks>
    /// Проверяется без сцены и без арматуры — шагатель знает только точки в мире. Мир при
    /// этом настоящий, тот же <see cref="MovementTestWorld"/>, что и у тестов движения:
    /// «стопа встала в стену» надо ловить на настоящих блоках, а не на выдуманном интерфейсе.
    ///
    /// Числа настроек берутся из класса, а не из ассета: тест обязан проверять алгоритм,
    /// а не содержимое файла в <c>Settings/</c>, иначе правка порога шага в инспекторе
    /// красила бы тесты.
    /// </remarks>
    [TestFixture]
    public sealed class FootPlacementTests
    {
        private const float ANKLE_HEIGHT = 0.125f;
        private const float FRAME = 1f / 60f;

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

            // Тело уезжает вперёд мелкими шагами, но ещё не настолько, чтобы начался перенос.
            for (int frame = 1; frame <= 5; frame++)
                Step(MovementTestWorld.GroundPosition(0f, frame * 0.01f), 0f);

            Assert.IsTrue(math.all(plantedLeft == _feet.LeftFoot), "левая стопа сдвинулась");
            Assert.IsTrue(math.all(plantedRight == _feet.RightFoot), "правая стопа сдвинулась");
        }

        [Test]
        public void WalkingPastTheThreshold_StartsAStep()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            float3 plantedLeft = _feet.LeftFoot;
            float3 plantedRight = _feet.RightFoot;

            WalkForward(1f, 3f);

            bool leftMoved = math.any(plantedLeft != _feet.LeftFoot);
            bool rightMoved = math.any(plantedRight != _feet.RightFoot);

            Assert.IsTrue(leftMoved || rightMoved, "ни одна стопа не шагнула");
        }

        /// <remarks>
        /// Обе ноги одновременно в переносе быть не могут: иначе персонаж на каждом шаге
        /// подпрыгивает.
        /// </remarks>
        [Test]
        public void Walking_NeverSwingsBothFeetAtOnce()
        {
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            float3 previousLeft = _feet.LeftFoot;
            float3 previousRight = _feet.RightFoot;

            for (int frame = 1; frame <= 120; frame++)
            {
                Step(MovementTestWorld.GroundPosition(0f, frame * FRAME * 4f), 0f);

                bool leftMoving = math.any(previousLeft != _feet.LeftFoot);
                bool rightMoving = math.any(previousRight != _feet.RightFoot);

                Assert.IsFalse(leftMoving && rightMoving, "кадр " + frame + ": обе стопы в переносе");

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

            for (int frame = 1; frame <= 60; frame++)
                Step(root, 180f);

            Assert.IsTrue(math.any(plantedLeft != _feet.LeftFoot), "после разворота кругом стопа осталась на месте");
            Assert.AreEqual(_settings.StanceHalfWidth, _feet.LeftFoot.x, 0.05f, "стопа не перешла на свою сторону");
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
        public void Walking_NeverPutsAFootInsideASolidBlock()
        {
            // Стена вдоль оси X: персонаж идёт вплотную к ней, и стопы обязаны остаться снаружи.
            _world.PlaceWall(
                new int3(-4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, 1),
                new int3(4, MovementTestWorld.FLAT_SURFACE_HEIGHT + 3, 1),
                BlockType.Stone);

            Step(MovementTestWorld.GroundPosition(-3f, 0.5f), 90f);

            for (int frame = 1; frame <= 180; frame++)
            {
                Step(MovementTestWorld.GroundPosition(-3f + frame * FRAME * 4f, 0.5f), 90f);

                AssertOutsideSolid(_feet.LeftFoot, "левая, кадр " + frame);
                AssertOutsideSolid(_feet.RightFoot, "правая, кадр " + frame);
            }
        }

        /// <remarks>
        /// Над пропастью опоры нет ни под одной стопой, и шага быть не должно вовсе:
        /// в воздухе стопы держатся у тела и поджимаются.
        /// </remarks>
        [Test]
        public void WithoutGround_TucksFeetAndDoesNotStep()
        {
            float3 high = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 10f, 0f);

            Step(high, 0f);
            Step(high, 0f);

            Assert.IsTrue(_feet.IsAirborne);
            Assert.AreEqual(high.y + ANKLE_HEIGHT + _settings.AirTuck, _feet.LeftFoot.y, 0.0001f);
            Assert.IsFalse(_feet.IsStepping, "в воздухе начался перенос");
        }

        /// <remarks>
        /// Приземление ставит обе стопы немедленно: иначе персонаж после прыжка секунду
        /// доносит ноги до земли, стоя на воздухе.
        /// </remarks>
        [Test]
        public void Landing_PlantsBothFeetImmediately()
        {
            float3 high = new float3(0f, MovementTestWorld.GROUND_HEIGHT + 10f, 0f);

            Step(high, 0f);
            Step(high, 0f);
            Step(MovementTestWorld.GroundPosition(0f, 0f), 0f);

            Assert.IsFalse(_feet.IsAirborne);
            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT, _feet.LeftFoot.y, 0.0001f);
            Assert.AreEqual(MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT, _feet.RightFoot.y, 0.0001f);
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

        private void WalkForward(float speed, float seconds)
        {
            int frames = (int)(seconds / FRAME);

            for (int frame = 1; frame <= frames; frame++)
                Step(MovementTestWorld.GroundPosition(0f, frame * FRAME * speed), 0f);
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
