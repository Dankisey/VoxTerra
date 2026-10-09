using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Net
{
    /// <summary>
    /// Тик, за который команда не пришла, не имеет права двигать ни курс корпуса, ни сроки.
    /// </summary>
    /// <remarks>
    /// Пропущенная команда приезжает пустой, и ядовиты в ней два поля: курс взгляда
    /// и заявленный тик. Проект на этом наступал дважды. Сначала персонаж разворачивался
    /// на +Z в боевом режиме — закрыли подстановкой взгляда. Осталась вторая половина:
    /// заявленный тик сваливается в локальную ось владельца, то есть далеко в прошлое
    /// относительно серверной, и <c>CombatModeRules.IsActive</c> отвечает «активен» на любой уже
    /// истёкший режим. Корпус в этот тик встаёт по взгляду, хотя игрок давно вышел из боя,
    /// и остаётся там — в свободном режиме курс просто сохраняется.
    ///
    /// Числа тиков здесь нарочно разведены: локальный маленький, заявленный большой.
    /// Так тест падает при любой попытке снова оставить в пропущенной команде ноль.
    /// </remarks>
    [TestFixture]
    public sealed class LastKnownInputTests
    {
        private const uint LOCAL_TICK = 12u;
        private const uint NETWORK_TICK = 4012u;
        private const float LOOK_YAW = 1.3f;
        private const float LOOK_PITCH = -0.4f;
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;

        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void Filled_KeepsTheLookOfTheLastRealCommand()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(RealCommand());

            InputCommand filled = known.Filled(MissingCommand(LOCAL_TICK + 1u));

            Assert.That(filled.Yaw, Is.EqualTo(LOOK_YAW));
            Assert.That(filled.Pitch, Is.EqualTo(LOOK_PITCH));
        }

        /// <remarks>
        /// Смещение между осями постоянно, поэтому заявленный тик пропущенной команды — это
        /// её собственный номер плюс та же разница, что была у последней настоящей.
        /// </remarks>
        [Test]
        public void Filled_PutsTheClaimedTickOnTheNetworkAxis()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(RealCommand());

            InputCommand filled = known.Filled(MissingCommand(LOCAL_TICK + 3u));

            Assert.That(filled.ClaimedTick, Is.EqualTo(NETWORK_TICK + 3u));
        }

        /// <remarks>
        /// Оси и кнопки достраивать нельзя: персонаж на пропущенном тике обязан
        /// останавливаться, а не продолжать бежать и бить по последней команде.
        /// </remarks>
        [Test]
        public void Filled_LeavesMovementAndButtonsEmpty()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(RealCommand());

            InputCommand filled = known.Filled(MissingCommand(LOCAL_TICK + 1u));

            Assert.That(filled.MoveAxis, Is.EqualTo(float2.zero));
            Assert.That(filled.HeldButtons, Is.EqualTo(PlayerInputButtons.None));
            Assert.That(filled.PressedButtons, Is.EqualTo(PlayerInputButtons.None));
            Assert.That(filled.IsJumpHeld, Is.False);
        }

        /// <summary>
        /// Пропущенный тик после выхода из боя не разворачивает корпус на взгляд.
        /// </summary>
        /// <remarks>
        /// Это и есть жалоба целиком: игрок вне боевого режима, стоит на месте, и один
        /// потерянный пакет ставит его корпус по последнему известному взгляду. Со старым
        /// правилом тест красный — проверено обратным прогоном: заявленный тик приезжал 15
        /// вместо 4015, режим считался активным, и курс корпуса становился равен курсу взгляда.
        /// </remarks>
        [Test]
        public void Step_OnAMissingTickOutsideCombatMode_KeepsTheBodyYaw()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(RealCommand());
            PlayerSimulationState state = StandingState();
            float bodyYawBefore = state.Movement.Yaw;

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                state,
                known.Filled(MissingCommand(LOCAL_TICK + 1u)),
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(DodgeDefinition.Default)
            );

            Assert.That(CombatModeRules.IsActive(state.CombatModeUntilTick, NETWORK_TICK + 1u), Is.False);
            Assert.That(result.Movement.Yaw, Is.EqualTo(bodyYawBefore));
        }

        /// <summary>В настоящем боевом режиме пропущенный тик по-прежнему держит курс взгляда.</summary>
        [Test]
        public void Step_OnAMissingTickInsideCombatMode_KeepsFollowingTheLook()
        {
            LastKnownInput known = new LastKnownInput();
            known.Remember(RealCommand());
            PlayerSimulationState state = StandingState();
            state.CombatModeUntilTick = NETWORK_TICK + CombatModeRules.ACTION_DURATION_TICKS;

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                state,
                known.Filled(MissingCommand(LOCAL_TICK + 1u)),
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(DodgeDefinition.Default)
            );

            Assert.That(result.Movement.Yaw, Is.EqualTo(LOOK_YAW).Within(1e-5f));
        }

        private static InputCommand RealCommand()
        {
            return new InputCommand(
                LOCAL_TICK,
                new float2(0f, 1f),
                LOOK_YAW,
                LOOK_PITCH,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                0,
                NETWORK_TICK
            );
        }

        /// <summary>Команда, которой не было: FishNet заполняет в ней только номер тика.</summary>
        private static InputCommand MissingCommand(uint tick)
        {
            InputCommand missing = default(InputCommand);
            missing.SetTick(tick);

            return missing;
        }

        /// <summary>Игрок стоит на месте, а боевой режим давно истёк.</summary>
        private static PlayerSimulationState StandingState()
        {
            const float BODY_YAW = -0.7f;

            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = MovementTestWorld.GroundPosition(0.5f, 0.5f),
                    Rotation = quaternion.RotateY(BODY_YAW),
                    Yaw = BODY_YAW,
                    IsGrounded = true
                },
                CombatModeUntilTick = NETWORK_TICK - CombatModeRules.ACTION_DURATION_TICKS
            };
        }

        private static MovementBody Body()
        {
            return new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
        }
    }
}
