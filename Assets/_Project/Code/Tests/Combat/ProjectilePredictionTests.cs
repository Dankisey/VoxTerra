using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Снаряды способностей живут по правилам стрелы: владелец показывает их сразу, сервер подтверждает.</summary>
    [TestFixture]
    public sealed class ProjectilePredictionTests
    {
        private const uint CASTER_ID = 1u;
        private const ushort KNIFE_THROW_ID = 2;
        private const uint COMMAND_TICK = 40u;
        private const uint FIRST_ACTION = 5u;
        private const uint SECOND_ACTION = 6u;
        private const float CASTER_RADIUS = 0.4f;
        private const float CASTER_HEIGHT = 1.9375f;
        private const float LOCKED_YAW = 0.1f;
        private const float AIM_YAW = 0.3f;
        private const float AIM_PITCH = 0.05f;
        private const float CLAIMED_DISTANCE = 8f;
        private const ushort REQUEST_ID = 1;

        private static readonly float3 _casterFeet = new float3(1f, 0f, 2f);
        private static readonly float3 _cameraOffset = new float3(0.75f, 1.48f, -2f);

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private AbilityDefinition _knifeThrow;
        private ProjectileDefinition _knife;
        private TestWorld _world;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
            _knifeThrow = _catalog.Definitions.AbilityById(KNIFE_THROW_ID);
            _knife = FirstProjectileOf(_knifeThrow);
            _world = new TestWorld();
            _systems = AbilityProjectileSystems();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        /// <summary>Нож, который владелец показал сразу, и серверный нож из той же команды выходят одинаково.</summary>
        /// <remarks>
        /// Курс, запомненный на нажатии, здесь нарочно другой, чем курс взгляда в тик броска:
        /// луч прицела обязан идти по взгляду этого тика и у сервера, и у владельца.
        /// </remarks>
        [Test]
        public void OwnerKnife_LeavesAlongTheServerKnife_FromTheSameCommand()
        {
            Assert.That(_knife, Is.Not.Null, "у броска ножа нет снаряда");

            InputCommand command = ThrowCommand(COMMAND_TICK);
            CreateCaster(command, FIRST_ACTION);
            SetTick(COMMAND_TICK);

            _systems.Execute();
            _systems.Cleanup();

            GameEntity serverKnife = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            bool isPredicted = ProjectileLaunch.TryOfAction(
                _world,
                _catalog.Aim,
                KnifeThrowTargeting(),
                _knife,
                _casterFeet,
                CASTER_HEIGHT,
                LOCKED_YAW,
                command,
                out ProjectileLaunch ownerKnife
            );

            Assert.That(isPredicted, Is.True);
            Assert.That(serverKnife.position.Value, Is.EqualTo(ownerKnife.Position));
            Assert.That(serverKnife.velocity.Value, Is.EqualTo(ownerKnife.Velocity));
            Assert.That(serverKnife.projectile.PredictionKey, Is.EqualTo(ProjectilePredictionKey.OfAction(FIRST_ACTION, 0)));
        }

        /// <summary>Два ножа одного игрока в полёте не делят ключ.</summary>
        /// <remarks>
        /// Раньше у всех снарядов способностей ключ был ноль: второй не показывался никому,
        /// а отмена первого не уходила, пока жив второй.
        /// </remarks>
        [Test]
        public void TwoAbilityProjectilesOfOnePlayer_HaveDifferentKeys()
        {
            GameEntity caster = CreateCaster(ThrowCommand(COMMAND_TICK), FIRST_ACTION);
            SetTick(COMMAND_TICK);
            _systems.Execute();
            _systems.Cleanup();

            uint secondTick = COMMAND_TICK + 1u;
            caster.ReplaceInput(ThrowCommand(secondTick));
            SetThrowingAction(caster, secondTick, SECOND_ACTION);
            SetTick(secondTick);
            _systems.Execute();
            _systems.Cleanup();

            List<uint> keys = new List<uint>();

            foreach (GameEntity projectile in _contexts.game.GetGroup(GameMatcher.Projectile).GetEntities())
                keys.Add(projectile.projectile.PredictionKey);

            Assert.That(keys.Count, Is.EqualTo(2));
            Assert.That(keys, Is.Unique);
            Assert.That(keys, Does.Contain(ProjectilePredictionKey.OfAction(FIRST_ACTION, 0)));
            Assert.That(keys, Does.Contain(ProjectilePredictionKey.OfAction(SECOND_ACTION, 0)));
        }

        /// <summary>Нож из опоздавшей команды рождается в её тике и догоняется, как стрела.</summary>
        [Test]
        public void LateKnife_IsBornAtItsCommandTick_AndCaughtUp()
        {
            const uint lateTicks = 3u;
            InputCommand command = ThrowCommand(COMMAND_TICK);
            CreateCaster(command, FIRST_ACTION);
            SetTick(COMMAND_TICK + lateTicks);

            _systems.Execute();
            _systems.Cleanup();

            GameEntity serverKnife = _contexts.game.GetGroup(GameMatcher.Projectile).GetSingleEntity();
            ProjectileLaunch.TryOfAction(_world, _catalog.Aim, KnifeThrowTargeting(), _knife, _casterFeet, CASTER_HEIGHT, LOCKED_YAW, command, out ProjectileLaunch launch);
            float3 position = launch.Position;
            float3 velocity = launch.Velocity;

            int straightTicks = ProjectileFall.StraightTicksOf(_knife, math.length(velocity));

            for (uint tick = 0u; tick < lateTicks; tick++)
                ProjectileMotion.MoveThroughVoxels(_world, _knife, tick >= straightTicks, ref position, ref velocity, out _);

            Assert.That(serverKnife.projectile.SpawnTick, Is.EqualTo(COMMAND_TICK));
            Assert.That(serverKnife.position.Value, Is.EqualTo(position));
            Assert.That(serverKnife.velocity.Value, Is.EqualTo(velocity));
        }

        private Systems AbilityProjectileSystems()
        {
            Systems systems = new Systems();
            systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            systems.Add(new FireActionInstructionsSystem(_contexts, _world, _catalog));
            systems.Add(new SpawnRequestedProjectilesSystem(_contexts, _world, _catalog, null));
            systems.Add(new CleanupProjectileSpawnRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        private GameEntity CreateCaster(InputCommand command, uint actionInstanceId)
        {
            GameEntity caster = _contexts.game.CreateEntity();
            caster.AddNetworkId(CASTER_ID);
            caster.AddPosition(_casterFeet);
            caster.AddCapsuleShape(CASTER_RADIUS, CASTER_HEIGHT);
            caster.AddAbilityLoadout(KNIFE_THROW_ID, 0, 0);
            caster.AddInput(command);
            SetThrowingAction(caster, command.ClaimedTick, actionInstanceId);

            return caster;
        }

        /// <summary>Бросок, чья активная фаза начинается ровно в тик этой команды.</summary>
        private void SetThrowingAction(GameEntity caster, uint commandTick, uint actionInstanceId)
        {
            uint startedAtTick = commandTick - (uint)_knifeThrow.WindupTicks;

            if (caster.hasCombatActionState)
                caster.RemoveCombatActionState();

            caster.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Ability,
                    DefinitionId = KNIFE_THROW_ID,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = commandTick,
                    PhaseEndsAtTick = commandTick + 1u,
                    ActionStartedAtTick = startedAtTick,
                    ActionInstanceId = actionInstanceId,
                    LockedYaw = LOCKED_YAW,
                    ClaimedTick = startedAtTick,
                    RequestId = REQUEST_ID
                }
            );
        }

        /// <summary>Команда тика броска с точкой под перекрестием на луче из камеры.</summary>
        private static InputCommand ThrowCommand(uint tick)
        {
            float3 camera = _casterFeet + _cameraOffset;
            float3 aimPoint = camera + LookDirection.Of(AIM_YAW, AIM_PITCH) * CLAIMED_DISTANCE;

            return new InputCommand(
                tick,
                float2.zero,
                AIM_YAW,
                AIM_PITCH,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                REQUEST_ID,
                tick,
                camera,
                aimPoint
            );
        }

        private static ProjectileDefinition FirstProjectileOf(AbilityDefinition ability)
        {
            foreach (ActionInstructionData instruction in ability.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is SpawnProjectileCombatEffectData spawn)
                        return spawn.Projectile;
                }
            }

            return null;
        }

        /// <summary>Выбор целей той инструкции броска, что выпускает нож.</summary>
        private CombatTargetingData KnifeThrowTargeting()
        {
            return _knifeThrow.Instructions[0].Targeting;
        }

        private void SetTick(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);
        }

        private sealed class TestWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
