using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Порядок сложения статов, срок модификаторов и их снятие смертью.</summary>
    [TestFixture]
    public sealed class CombatStatsTests
    {
        private const ushort MOVE_SPEED_STAT_ID = 4;
        private const float BASE_MOVE_SPEED = 6f;
        private const int MODIFIER_DURATION_TICKS = 30;

        private Contexts _contexts;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _systems = new Systems();
            _systems.Add(new ApplyStatModifierRequestsSystem(_contexts));
            _systems.Add(new ExpireStatModifiersSystem(_contexts));
            _systems.Add(new RemoveStatModifiersOnDeathSystem(_contexts));
            _systems.Add(new ResolveCombatStatsSystem(_contexts));
            _systems.Add(new CleanupStatModifierRequestsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
        }

        [Test]
        public void Resolve_AppliesAdditiveBeforeMultiplicative()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestModifier(entity.networkId.Value, 2u, 1, 0, 2f, 1f, 0);
            RequestModifier(entity.networkId.Value, 2u, 1, 1, 0f, 1.5f, 0);
            ExecuteAndClean(1u);

            Assert.That(entity.moveSpeed.Value, Is.EqualTo((BASE_MOVE_SPEED + 2f) * 1.5f).Within(0.0001f));
        }

        [Test]
        public void Resolve_DoesNotDependOnOrderOfArrival()
        {
            GameEntity first = CreateCombatant(1u);
            GameEntity second = CreateCombatant(2u);

            RequestModifier(first.networkId.Value, 5u, 1, 0, 3f, 1.25f, 0);
            RequestModifier(first.networkId.Value, 4u, 2, 0, 1f, 0.5f, 0);
            RequestModifier(second.networkId.Value, 4u, 2, 0, 1f, 0.5f, 0);
            RequestModifier(second.networkId.Value, 5u, 1, 0, 3f, 1.25f, 0);
            ExecuteAndClean(1u);

            Assert.That(first.moveSpeed.Value, Is.EqualTo(second.moveSpeed.Value));
        }

        [Test]
        public void Resolve_RunsOnlyWhenModifierSetChanges()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestModifier(entity.networkId.Value, 2u, 1, 0, 2f, 1f, 0);
            ExecuteAndClean(1u);

            entity.ReplaceMoveSpeed(0f);
            ExecuteAndClean(2u);

            Assert.That(entity.moveSpeed.Value, Is.EqualTo(0f));
            Assert.That(entity.isCombatStatsDirty, Is.False);
        }

        [Test]
        public void Expire_AfterDuration_ReturnsBaseValue()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestModifier(entity.networkId.Value, 2u, 1, 0, 4f, 1f, MODIFIER_DURATION_TICKS);
            ExecuteAndClean(1u);

            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED + 4f).Within(0.0001f));

            ExecuteAndClean(1u + MODIFIER_DURATION_TICKS);

            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED).Within(0.0001f));
        }

        [Test]
        public void Apply_WithSameKey_RefreshesInsteadOfTakingAnotherSlot()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestModifier(entity.networkId.Value, 2u, 1, 0, 4f, 1f, MODIFIER_DURATION_TICKS);
            ExecuteAndClean(1u);
            RequestModifier(entity.networkId.Value, 2u, 1, 0, 4f, 1f, MODIFIER_DURATION_TICKS);
            ExecuteAndClean(2u);

            Assert.That(entity.combatStatModifiers.Value.Count, Is.EqualTo(1));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED + 4f).Within(0.0001f));
        }

        [Test]
        public void Death_RemovesModifiersMarkedForIt()
        {
            GameEntity entity = CreateCombatant(1u);

            RequestModifier(entity.networkId.Value, 2u, 1, 0, 4f, 1f, 0);
            ExecuteAndClean(1u);
            entity.isDead = true;
            ExecuteAndClean(2u);

            Assert.That(entity.combatStatModifiers.Value.Count, Is.EqualTo(0));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED).Within(0.0001f));
        }

        /// <summary>
        /// Модификатор на мёртвую цель не ложится — так же, как статус.
        /// </summary>
        /// <remarks>
        /// Флаг снятия смертью здесь нарочно выключен: с ним модификатор снимался бы тем же
        /// тиком, и тест прошёл бы и без проверки на входе.
        /// </remarks>
        [Test]
        public void Apply_ToDeadTarget_IsIgnored()
        {
            GameEntity entity = CreateCombatant(1u);
            entity.isDead = true;

            RequestModifier(entity.networkId.Value, 2u, 1, 0, 4f, 1f, MODIFIER_DURATION_TICKS, removeOnDeath: false);
            ExecuteAndClean(1u);

            Assert.That(entity.combatStatModifiers.Value.Count, Is.EqualTo(0));
            Assert.That(entity.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED).Within(0.0001f));
        }

        /// <remarks>
        /// Номер вне набора ничего не снимает. Без проверки пустой набор уходил в 255 записей:
        /// счётчик — байт, и вычитание единицы из нуля его переворачивало.
        /// </remarks>
        [Test]
        public void RemoveAt_OutsideStoredRange_ChangesNothing()
        {
            CombatStatModifierBuffer empty = default(CombatStatModifierBuffer);
            empty.RemoveAt(0);

            Assert.That(empty.Count, Is.EqualTo(0));

            CombatStatModifierBuffer single = default(CombatStatModifierBuffer);
            single.TryAddOrRefresh(MOVE_SPEED_STAT_ID, 2u, 1, 0, 4f, 1f, MODIFIER_DURATION_TICKS, true, 0u);
            single.RemoveAt(1);

            Assert.That(single.Count, Is.EqualTo(1));
        }

        private void RequestModifier(
            uint targetNetworkId,
            uint sourceNetworkId,
            ushort definitionId,
            ushort effectId,
            float add,
            float multiply,
            int durationTicks,
            bool removeOnDeath = true
        )
        {
            GameEntity request = _contexts.game.CreateEntity();
            request.AddStatModifierRequest(
                targetNetworkId,
                sourceNetworkId,
                definitionId,
                effectId,
                MOVE_SPEED_STAT_ID,
                add,
                multiply,
                durationTicks,
                removeOnDeath,
                0u
            );
        }

        private GameEntity CreateCombatant(uint networkId)
        {
            CombatStatBuffer stats = CombatStatBuffer.FromDefinitions(new[]
            {
                StatDefinition.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED)
            });

            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(float3.zero);
            entity.AddCombatStats(stats);
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));
            entity.AddMoveSpeed(BASE_MOVE_SPEED);

            return entity;
        }

        private void ExecuteAndClean(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
            _systems.Cleanup();
        }
    }
}
