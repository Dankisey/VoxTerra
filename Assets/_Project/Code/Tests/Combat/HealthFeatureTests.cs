using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Net;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Авторитетные правила здоровья до появления оружия и боевых hit-query.</summary>
    [TestFixture]
    public sealed class HealthFeatureTests
    {
        private const uint PROTECTION_ENDS_AT_TICK = 60u;
        private const int PARRY_OPENED_AT_TICK = 10;
        private const int PARRY_DURATION_TICKS = 18;
        /// <summary>Окну в этих тестах ответ не нужен: они проверяют только, какой удар оно ловит.</summary>
        private const ushort NO_PARRY_ABILITY = 0;
        private const ushort FIRST_EFFECT_INDEX = 0;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _systems = new Systems();
            _systems.Add(new ValidateDamageRequestsSystem(_contexts));
            _systems.Add(new FilterDamageByPvPSystem(_contexts));
            _systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            _systems.Add(new ApplyDamageSystem(_contexts));
            _systems.Add(new MarkDeadSystem(_contexts, _catalog));
            _systems.Add(new RegenerateHealthSystem(_contexts, _catalog));
            _systems.Add(new RespawnDeadSystem(_contexts, _catalog));
            _systems.Add(new CleanupDamageRequestsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [TestCase(true, true, 1, 2, 80f)]
        [TestCase(true, true, 1, 1, 100f)]
        [TestCase(true, false, 1, 2, 100f)]
        [TestCase(false, true, 1, 2, 100f)]
        public void Execute_PlayerDamageRequiresMutualPvPAndDifferentTeams(
            bool sourcePvP,
            bool targetPvP,
            byte sourceTeam,
            byte targetTeam,
            float expectedHealth
        )
        {
            GameEntity source = CreateCombatant(1u, 100f, sourceTeam, sourcePvP);
            GameEntity target = CreateCombatant(2u, 100f, targetTeam, targetPvP);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(expectedHealth));
        }

        [Test]
        public void Execute_SpawnProtectionAndDodgeIFramesBlockDamage()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            target.ReplaceSpawnProtectionUntilTick(5u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f));

            target.ReplaceSpawnProtectionUntilTick(0u);
            target.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Dodge,
                    PhaseIndex = (byte)CombatActionPhase.Dodge,
                    PhaseStartedAtTick = 5u,
                    PhaseEndsAtTick = 17u,
                    ActionStartedAtTick = 5u,
                    ActionInstanceId = 1u
                }
            );
            target.ReplaceDodgeIFramesUntilTick(13u);
            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 6u);
            ExecuteAndClean(6u);

            Assert.That(target.health.Current, Is.EqualTo(100f));

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 13u);
            ExecuteAndClean(13u);

            Assert.That(target.health.Current, Is.EqualTo(80f));
        }

        [Test]
        public void Execute_OverkillMarksDeathOnlyOnceAndCancelsAction()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 10f, 2, true);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 100f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(0f));
            Assert.That(target.isDead, Is.True);
            Assert.That(target.deathTick.Value, Is.EqualTo(1u));
            Assert.That(target.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Dead));

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 5f, 2u);
            ExecuteAndClean(2u);

            Assert.That(target.deathTick.Value, Is.EqualTo(1u));
        }

        [Test]
        public void Execute_RegenerationWaitsForDamageDelayAndFreeMode()
        {
            GameEntity target = CreateCombatant(1u, 50f, 1, false);
            target.ReplaceLastDamagedTick(0u);

            ExecuteAndClean((uint)HealthDefinition.DEFAULT_REGEN_DELAY_TICKS - 1u);

            Assert.That(target.health.Current, Is.EqualTo(50f));

            float healthAfterOneRegen = 50f + HealthDefinition.DEFAULT_REGEN_PER_TICK;

            ExecuteAndClean((uint)HealthDefinition.DEFAULT_REGEN_DELAY_TICKS);

            Assert.That(target.health.Current, Is.EqualTo(healthAfterOneRegen).Within(0.00001f));

            target.ReplaceCombatModeUntilTick(200u);
            ExecuteAndClean(100u);

            Assert.That(target.health.Current, Is.EqualTo(healthAfterOneRegen).Within(0.00001f));
        }

        [Test]
        public void Execute_RespawnRestoresCoreStateAndStartsProtection()
        {
            GameEntity target = CreateCombatant(1u, 0f, 1, false);
            target.isDead = true;
            target.ReplaceRespawnAtTick(10u);
            target.ReplacePosition(new float3(9f, 9f, 9f));
            target.ReplaceSpawnPosition(new float3(2f, 3f, 4f));
            target.ReplaceStamina(1f);
            target.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Dodge,
                    PhaseIndex = (byte)CombatActionPhase.Dodge,
                    PhaseStartedAtTick = 1u,
                    PhaseEndsAtTick = 13u,
                    ActionStartedAtTick = 1u,
                    ActionInstanceId = 1u
                }
            );

            ExecuteAndClean(9u);

            Assert.That(target.isDead, Is.True);

            ExecuteAndClean(10u);

            Assert.That(target.isDead, Is.False);
            Assert.That(target.health.Current, Is.EqualTo(target.health.Max));
            Assert.That(target.position.Value, Is.EqualTo(new float3(2f, 3f, 4f)));
            Assert.That(target.stamina.Value, Is.EqualTo(DodgeDefinition.Default.StaminaMax));
            Assert.That(target.spawnProtectionUntilTick.Value, Is.EqualTo(
                10u + (uint)HealthDefinition.DEFAULT_SPAWN_PROTECTION_TICKS
            ));
            Assert.That(target.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        /// <summary>
        /// Невидимость снимается любым прошедшим уроном — и с получившего, и с нанёсшего.
        /// </summary>
        /// <remarks>
        /// Это вся механика дыма кроме сроков: спрятаться можно надолго, но первый же удар
        /// в любую сторону выдаёт. Проверяются обе стороны разом, потому что правило одно
        /// и живёт в одном месте.
        /// </remarks>
        [Test]
        public void Execute_AppliedDamage_RevealsBothTheVictimAndTheAttacker()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            source.AddInvisibleUntilTick(900u);
            target.AddInvisibleUntilTick(900u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(80f));
            Assert.That(CombatInvisibility.IsHidden(target, 1u), Is.False, "получивший урон обязан проявиться");
            Assert.That(CombatInvisibility.IsHidden(source, 1u), Is.False, "ударивший обязан проявиться");
        }

        /// <remarks>
        /// Урон, который не прошёл, невидимость не снимает: иначе прятаться было бы
        /// бессмысленно рядом с любым, кто машет в воздух по неуязвимой цели.
        /// </remarks>
        [Test]
        public void Execute_DamageBlockedBySpawnProtection_KeepsInvisibility()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            target.ReplaceSpawnProtectionUntilTick(5u);
            source.AddInvisibleUntilTick(900u);
            target.AddInvisibleUntilTick(900u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f));
            Assert.That(CombatInvisibility.IsHidden(target, 1u), Is.True);
            Assert.That(CombatInvisibility.IsHidden(source, 1u), Is.True);
        }

        /// <summary>
        /// Спрятавшийся в дыму, ударив сам, теряет неуязвимость дыма — так же, как невидимость.
        /// </summary>
        /// <remarks>
        /// Без этого дым превращался в безнаказанную атаку: шестьдесят тиков бить, не получая
        /// сдачи. Проверяется ответным ударом, потому что правило про него и есть.
        /// </remarks>
        [Test]
        public void SmokedAttacker_LosesInvulnerabilityWhenItDealsDamage()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity victim = CreateCombatant(2u, 100f, 2, true);
            attacker.AddEffectInvulnerabilityUntilTick(PROTECTION_ENDS_AT_TICK);

            CreateDamageRequest(victim.networkId.Value, attacker.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);
            CreateDamageRequest(attacker.networkId.Value, victim.networkId.Value, 20f, 2u);
            ExecuteAndClean(2u);

            Assert.That(victim.health.Current, Is.EqualTo(80f));
            Assert.That(attacker.health.Current, Is.EqualTo(80f), "ответный удар обязан пройти");
        }

        /// <remarks>Ловушка и горение — не удар рукой: как невидимость, так и неуязвимость они не снимают.</remarks>
        [Test]
        public void SmokedAttacker_KeepsInvulnerabilityAfterIndirectDamage()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity victim = CreateCombatant(2u, 100f, 2, true);
            attacker.AddEffectInvulnerabilityUntilTick(PROTECTION_ENDS_AT_TICK);

            CreateDamageRequest(victim.networkId.Value, attacker.networkId.Value, 20f, 1u, isIndirect: true);
            ExecuteAndClean(1u);
            CreateDamageRequest(attacker.networkId.Value, victim.networkId.Value, 20f, 2u);
            ExecuteAndClean(2u);

            Assert.That(victim.health.Current, Is.EqualTo(80f));
            Assert.That(attacker.health.Current, Is.EqualTo(100f));
        }

        /// <remarks>Снимается только неуязвимость от эффекта: защита появления живёт в своём поле и остаётся.</remarks>
        [Test]
        public void SpawnProtectedAttacker_KeepsProtectionWhenItDealsDamage()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity victim = CreateCombatant(2u, 100f, 2, true);
            attacker.ReplaceSpawnProtectionUntilTick(PROTECTION_ENDS_AT_TICK);

            CreateDamageRequest(victim.networkId.Value, attacker.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);
            CreateDamageRequest(attacker.networkId.Value, victim.networkId.Value, 20f, 2u);
            ExecuteAndClean(2u);

            Assert.That(victim.health.Current, Is.EqualTo(80f));
            Assert.That(attacker.health.Current, Is.EqualTo(100f));
        }

        /// <summary>Выдача невидимости продлевает уже висящую, а не укорачивает её.</summary>
        [Test]
        public void ApplyInvisibility_KeepsTheLaterDeadline()
        {
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            ApplyInvisibilityRequestsSystem system = new ApplyInvisibilityRequestsSystem(_contexts);

            SetTick(10);
            _contexts.game.CreateEntity().AddInvisibilityRequest(target.networkId.Value, 900);
            system.Execute();

            Assert.That(target.invisibleUntilTick.Value, Is.EqualTo(910u));

            _contexts.game.CreateEntity().AddInvisibilityRequest(target.networkId.Value, 30);
            system.Execute();

            Assert.That(target.invisibleUntilTick.Value, Is.EqualTo(910u));
        }

        /// <summary>
        /// Запрос защиты живёт один тик, поэтому её срок перестаёт уезжать вперёд.
        /// </summary>
        /// <remarks>
        /// На этом обожглись обе срочные защиты сразу: запросы невидимости и парирования
        /// не попали в список очистки, процессор находил их в группе каждый тик и каждый тик
        /// переставлял срок на «сейчас плюс длительность». Невидимость дыма поэтому не кончалась
        /// никогда — на отладочном HUD навсегда застывшие 899 тиков, — а окно парирования
        /// оставалось открытым после первого же нажатия.
        ///
        /// Тест гоняет два тика подряд: со старым правилом второй тик сдвинул бы срок,
        /// с новым — нет.
        /// </remarks>
        [Test]
        public void Cleanup_ProtectionRequests_LiveExactlyOneTick()
        {
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Systems systems = new Systems();
            systems.Add(new ApplyInvisibilityRequestsSystem(_contexts));
            systems.Add(new ApplyParryRequestsSystem(_contexts));
            systems.Add(new CleanupCombatEffectRequestsSystem(_contexts));
            systems.Initialize();

            SetTick(10);
            _contexts.game.CreateEntity().AddInvisibilityRequest(target.networkId.Value, 900);
            _contexts.game.CreateEntity().AddParryRequest(target.networkId.Value, 18, NO_PARRY_ABILITY, FIRST_EFFECT_INDEX);
            systems.Execute();
            systems.Cleanup();

            Assert.That(target.invisibleUntilTick.Value, Is.EqualTo(910u));
            Assert.That(target.parryWindow.UntilTick, Is.EqualTo(28u));

            SetTick(11);
            systems.Execute();
            systems.Cleanup();

            Assert.That(target.invisibleUntilTick.Value, Is.EqualTo(910u), "невидимость обязана кончаться");
            Assert.That(target.parryWindow.UntilTick, Is.EqualTo(28u), "окно парирования обязано закрываться");
            systems.TearDown();
        }

        /// <remarks>
        /// Удар судится на своём тике, как неуязвимость: заявлен внутри окна — пойман, даже если до сервера
        /// доехал, когда окно уже кончилось. Раньше окно смотрели на тике прихода, и владелец видел искры
        /// там, где сервер засчитывал урон.
        /// </remarks>
        [Test]
        public void Parry_JudgesAStrikeAtItsOwnTick_NotAtArrival()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 20u, arrivalTick: 30u);

            Assert.That(defender.health.Current, Is.EqualTo(100f), "удар внутри окна обязан быть пойман");
            parry.TearDown();
        }

        /// <remarks>Окну нужно начало: иначе удар, сделанный до нажатия защиты, парировался бы задним числом.</remarks>
        [Test]
        public void Parry_DoesNotCatchAStrikeMadeBeforeTheWindowOpened()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 5u, arrivalTick: 12u);

            Assert.That(defender.health.Current, Is.EqualTo(80f), "удар до открытия окна не парируется");
            parry.TearDown();
        }

        /// <remarks>Окно ловит один удар: израсходованное не ловит и тот, что был заявлен раньше пойманного.</remarks>
        [Test]
        public void Parry_SpentWindow_DoesNotCatchAnEarlierStrike()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 15u, arrivalTick: 15u);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 12u, arrivalTick: 16u);

            Assert.That(defender.health.Current, Is.EqualTo(80f), "второй удар прошёл мимо израсходованного окна");
            parry.TearDown();
        }

        private Systems CreateParryPipeline()
        {
            Systems systems = new Systems();
            systems.Add(new ApplyParryRequestsSystem(_contexts));
            systems.Add(new ValidateDamageRequestsSystem(_contexts));
            systems.Add(new FilterDamageByPvPSystem(_contexts));
            systems.Add(new FilterParriedDamageSystem(_contexts));
            systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            systems.Add(new ApplyDamageSystem(_contexts));
            systems.Add(new CleanupDamageRequestsSystem(_contexts));
            systems.Add(new CleanupCombatEffectRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        private void OpenParryWindow(Systems systems, GameEntity defender, int tick)
        {
            SetTick(tick);
            _contexts.game.CreateEntity().AddParryRequest(defender.networkId.Value, PARRY_DURATION_TICKS, NO_PARRY_ABILITY, FIRST_EFFECT_INDEX);
            systems.Execute();
            systems.Cleanup();
        }

        private void StrikeWithKatana(Systems systems, GameEntity attacker, GameEntity defender, uint claimedTick, uint arrivalTick)
        {
            InputCommand strikeCommand = new InputCommand(claimedTick, float2.zero, 0f, 0f, false);
            attacker.ReplaceInput(strikeCommand);

            SetTick((int)arrivalTick);
            CreateDamageRequest(defender.networkId.Value, attacker.networkId.Value, 20f, claimedTick);
            systems.Execute();
            systems.Cleanup();
        }

        private void SetTick(int tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick(tick);
            else
                _contexts.game.SetSimulationTick(tick);
        }

        private GameEntity CreateCombatant(uint networkId, float health, byte teamId, bool isPvPEnabled)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            float3 position = new float3(networkId, 1f, 0f);

            entity.AddNetworkId(networkId);
            entity.isPlayer = true;
            entity.AddPosition(position);
            entity.AddSpawnPosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddBodyYaw(0f);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddHealth(health, 100f);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddRespawnAtTick(0u);
            entity.AddSpawnProtectionUntilTick(0u);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(isPvPEnabled);
            entity.AddCombatModeUntilTick(0u);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
            entity.AddStamina(DodgeDefinition.Default.StaminaMax);
            entity.AddStaminaRegenBlockedUntilTick(0u);
            entity.AddDodgeIFramesUntilTick(0u);

            return entity;
        }

        private void CreateDamageRequest(uint targetNetworkId, uint sourceNetworkId, float amount, uint tick, bool isIndirect = false)
        {
            GameEntity request = _contexts.game.CreateEntity();

            request.AddDamageRequest(
                targetNetworkId,
                sourceNetworkId,
                amount,
                CombatSourceKind.Action,
                1,
                1,
                1,
                tick,
                0u,
                isIndirect
            );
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
