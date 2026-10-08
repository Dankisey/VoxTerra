using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class BowLaunchPitchTests
    {
        private const float HEIGHT = 1.9375f;
        private const float WALL_DISTANCE = 8f;
        private const float TOLERANCE = 0.0001f;
        /// <summary>Сколько параллакс камеры у плеча оставляет между луком и взглядом на открытом небе.</summary>
        private const float OPEN_SKY_MAX_PARALLAX_DEGREES = 2f;
        private const float FULL_CHARGE = 1f;
        private const float NO_CHARGE = 0f;

        private CombatCatalog _catalog;
        private CombatActionDefinition _shotAction;
        private ChargedShotCombatEffectData _shot;
        private ChargeHoldRuleData _draw;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
            _shotAction = _catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow).Shot;
            _shot = ShotOf(_shotAction);
            _draw = ActionInputRules.ChargeOf(_shotAction);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        /// <remarks>
        /// До 2026-10-07 стрела поднималась на дальность, и в небо лук уходил на ~22° выше взгляда.
        /// Пользователь отменил поправку: стрела летит прямо в точку прицела, и лук смотрит почти по взгляду.
        /// </remarks>
        [Test]
        public void OpenSkyShot_KeepsTheBowAlongTheLook()
        {
            bool isFound = BowLaunchPitch.TryOf(
                new WallWorld(float.MaxValue),
                _catalog.Aim,
                _shotAction,
                Drawing(),
                float3.zero,
                HEIGHT,
                LevelLook(),
                out float pitch
            );

            Assert.That(isFound, Is.True);
            Assert.That(math.abs(math.degrees(pitch)), Is.LessThan(OPEN_SKY_MAX_PARALLAX_DEGREES), "без поправки на дальность стрела уходит по взгляду");
        }

        [Test]
        public void Drawing_AimsForTheFullChargeShot()
        {
            WallWorld world = new WallWorld(WALL_DISTANCE);

            BowLaunchPitch.TryOf(world, _catalog.Aim, _shotAction, Drawing(), float3.zero, HEIGHT, LevelLook(), out float pitch);

            Assert.That(pitch, Is.EqualTo(LaunchPitch(world, FULL_CHARGE)).Within(TOLERANCE));
        }

        [Test]
        public void ReleasedShot_AimsForTheChargeItWasReleasedWith()
        {
            WallWorld world = new WallWorld(WALL_DISTANCE);
            CombatActionState released = Drawing();
            released.PhaseIndex = (byte)CombatActionPhase.Release;
            released.ReleasedAtTick = (uint)_draw.MinChargeTicks;

            BowLaunchPitch.TryOf(world, _catalog.Aim, _shotAction, released, float3.zero, HEIGHT, LevelLook(), out float pitch);

            float weakestPitch = LaunchPitch(world, NO_CHARGE);

            // Разницы «слабый круче полного» больше нет: без поправки на дальность заряд меняет только скорость.
            Assert.That(pitch, Is.EqualTo(weakestPitch).Within(TOLERANCE));
        }

        private float LaunchPitch(IWorld world, float charge)
        {
            ProjectileLaunch launch = ProjectileLaunch.OfChargedShot(world, _catalog.Aim, _shot, charge, float3.zero, HEIGHT, LevelLook());
            float3 velocity = launch.Velocity;

            return -math.atan2(velocity.y, math.length(velocity.xz));
        }

        private static CombatActionState Drawing()
        {
            return new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Bow,
                PhaseIndex = (byte)CombatActionPhase.Draw,
                ActionStartedAtTick = 0u
            };
        }

        private static InputCommand LevelLook()
        {
            return new InputCommand(0u, float2.zero, 0f, 0f, false);
        }

        private static ChargedShotCombatEffectData ShotOf(CombatActionDefinition shotAction)
        {
            foreach (ActionInstructionData instruction in shotAction.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData shot)
                        return shot;
                }
            }

            return null;
        }

        /// <summary>Сплошная стена поперёк взгляда на заданном расстоянии вперёд.</summary>
        private sealed class WallWorld : IWorld
        {
            private readonly float _distance;

            public WallWorld(float distance)
            {
                _distance = distance;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return worldPosition.z >= _distance;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
