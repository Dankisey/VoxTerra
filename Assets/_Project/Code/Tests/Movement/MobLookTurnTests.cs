using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Movement
{
    /// <summary>Отдельный взгляд не меняет курс текущего укуса и не поворачивает прерванное существо.</summary>
    [TestFixture]
    public sealed class MobLookTurnTests
    {
        private const uint FIRST_TICK = 1u;
        private const uint ATTACK_END_TICK = 30u;
        private const int STAGGER_TICKS = 30;
        private const float LOCKED_YAW = 0f;
        private const float YAW_TOLERANCE = 0.0001f;
        private const bool LOOK_WHILE_MOVING = false;

        private Contexts _contexts;
        private MovementSettings _settings;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _settings = ScriptableObject.CreateInstance<MovementSettings>();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            _systems.Add(new RotateTowardsMoveDirectionSystem(_contexts, _settings));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _contexts.game.Reset();
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void CreatureAttack_KeepsLockedCourseUntilIdleThenTurnsToLookGoal()
        {
            CombatActionState attack = CombatActionStateMachine.Started(
                    CombatActionStateMachine.Idle,
                    CombatActionId.CreatureAttack,
                    CombatActionPhase.Windup,
                    FIRST_TICK,
                    ATTACK_END_TICK
                )
                .WithLockedYaw(LOCKED_YAW);
            GameEntity mob = SpawnMob(attack);

            _systems.Execute();

            Assert.That(mob.isCanMove, Is.True, "Обычное движение во время укуса разрешено");
            Assert.AreEqual(LOCKED_YAW, MovementStep.YawOf(mob.rotation.Value), YAW_TOLERANCE, "Морда должна сохранять курс серверного сектора укуса");

            mob.ReplaceCombatActionState(CombatActionStateMachine.Idle);
            _systems.Execute();

            Assert.Greater(MovementStep.YawOf(mob.rotation.Value), LOCKED_YAW + YAW_TOLERANCE, "После укуса существо снова доворачивается к врагу справа");
        }

        [Test]
        public void Stagger_BlocksTurningToLookGoal()
        {
            CombatActionState stagger = CombatActionStateMachine.Staggered(CombatActionStateMachine.Idle, FIRST_TICK, STAGGER_TICKS);
            GameEntity mob = SpawnMob(stagger);

            _systems.Execute();

            Assert.That(mob.isCanMove, Is.False, "Прерывание запрещает управление");
            Assert.AreEqual(LOCKED_YAW, MovementStep.YawOf(mob.rotation.Value), YAW_TOLERANCE, "Прерванное существо не поворачивается вслед за врагом");
        }

        private GameEntity SpawnMob(CombatActionState action)
        {
            GameEntity mob = _contexts.game.CreateEntity();
            mob.isMob = true;
            mob.AddPosition(float3.zero);
            mob.AddDirection(float3.zero);
            mob.AddRotation(quaternion.RotateY(LOCKED_YAW));
            mob.AddCombatActionState(action);
            mob.AddMobLookGoal(new float3(1f, 0f, 0f), LOOK_WHILE_MOVING);

            return mob;
        }
    }
}
