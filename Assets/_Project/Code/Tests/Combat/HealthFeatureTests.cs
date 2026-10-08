using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Авторитетные правила здоровья и защит, которые теперь живут в статусах.</summary>
    [TestFixture]
    public sealed class HealthFeatureTests
    {
        private const int PARRY_OPENED_AT_TICK = 10;
        private const int PARRY_DURATION_TICKS = 18;
        private const int SPAWN_PROTECTION_TICKS = 60;
        private const int DODGE_IFRAME_TICKS = 7;
        private const int SMOKE_INVULNERABLE_TICKS = 60;
        private const int INVISIBLE_TICKS = 900;
        private const int SHORT_INVISIBLE_TICKS = 30;
        private const int LASTING_ONLY_PERIOD_TICKS = 1;

        private const ushort SMOKE_INVULNERABILITY_STATUS_ID = 5;
        private const ushort INVISIBILITY_STATUS_ID = 6;
        private const ushort PARRY_STATUS_ID = 7;
        private const ushort DODGE_IFRAMES_STATUS_ID = 9;
        private const ushort SPAWN_PROTECTION_STATUS_ID = 10;
        private const ushort SHORT_INVISIBILITY_STATUS_ID = 11;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private StatusDefinition _smokeInvulnerability;
        private StatusDefinition _invisibility;
        private StatusDefinition _shortInvisibility;
        private StatusDefinition _parryWindow;
        private StatusDefinition _dodgeIframes;
        private StatusDefinition _spawnProtection;

        private CombatCatalogData Definitions => _catalog.Definitions;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CreateDefinitions());
            _systems = new Systems();
            _systems.Add(new ValidateDamageRequestsSystem(_contexts));
            _systems.Add(new FilterDamageByPvPSystem(_contexts));
            _systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            _systems.Add(new ApplyDamageSystem(_contexts, _catalog));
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
        public void SpawnProtection_BlocksDamage()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Give(target, _spawnProtection, 1u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f));
        }

        /// <remarks>Кадры рывка — статус, наложенный на тик их начала, и урон проходит ровно с тика его конца.</remarks>
        [Test]
        public void DodgeIframes_BlockDamageUntilTheStatusEnds()
        {
            GameEntity source = CreateCombatant(1u, 100f, 1, true);
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Give(target, _dodgeIframes, 6u);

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
            Assert.That(CombatInvulnerability.UntilTick(target, Definitions), Is.EqualTo(10u + (uint)SPAWN_PROTECTION_TICKS));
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
            Give(source, _invisibility, 1u);
            Give(target, _invisibility, 1u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(80f));
            Assert.That(CombatInvisibility.IsHidden(target, Definitions, 1u), Is.False, "получивший урон обязан проявиться");
            Assert.That(CombatInvisibility.IsHidden(source, Definitions, 1u), Is.False, "ударивший обязан проявиться");
            Assert.That(target.combatStatuses.Value.Count, Is.EqualTo(0), "снимается статус целиком");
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
            Give(target, _spawnProtection, 1u);
            Give(source, _invisibility, 1u);
            Give(target, _invisibility, 1u);

            CreateDamageRequest(target.networkId.Value, source.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f));
            Assert.That(CombatInvisibility.IsHidden(target, Definitions, 1u), Is.True);
            Assert.That(CombatInvisibility.IsHidden(source, Definitions, 1u), Is.True);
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
            Give(attacker, _smokeInvulnerability, 1u);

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
            Give(attacker, _smokeInvulnerability, 1u);

            CreateDamageRequest(victim.networkId.Value, attacker.networkId.Value, 20f, 1u, isIndirect: true);
            ExecuteAndClean(1u);
            CreateDamageRequest(attacker.networkId.Value, victim.networkId.Value, 20f, 2u);
            ExecuteAndClean(2u);

            Assert.That(victim.health.Current, Is.EqualTo(80f));
            Assert.That(attacker.health.Current, Is.EqualTo(100f));
        }

        /// <remarks>Утопление, ловушка, горение — не бой: непрямой урон боевой режим не включает, прямой — включает.</remarks>
        [Test]
        public void IndirectDamage_DoesNotTurnCombatModeOn()
        {
            const uint NO_SOURCE = 0u;
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity drowning = CreateCombatant(2u, 100f, 2, true);
            GameEntity burning = CreateCombatant(3u, 100f, 3, true);
            GameEntity struck = CreateCombatant(4u, 100f, 4, true);

            CreateDamageRequest(drowning.networkId.Value, NO_SOURCE, 10f, 1u, isIndirect: true);
            CreateDamageRequest(burning.networkId.Value, attacker.networkId.Value, 10f, 1u, isIndirect: true);
            CreateDamageRequest(struck.networkId.Value, attacker.networkId.Value, 10f, 1u);
            ExecuteAndClean(1u);

            Assert.That(drowning.health.Current, Is.EqualTo(90f), "урон прошёл");
            Assert.That(CombatModeRules.IsActive(drowning.combatModeUntilTick.Value, 1u), Is.False, "утопление не включает бой");
            Assert.That(CombatModeRules.IsActive(burning.combatModeUntilTick.Value, 1u), Is.False, "горение и ловушка тоже");
            Assert.That(CombatModeRules.IsActive(struck.combatModeUntilTick.Value, 1u), Is.True, "удар включает");
        }

        /// <remarks>
        /// Удар ломает только ту неуязвимость, что так помечена: у защиты появления и кадров рывка
        /// флаг выключен, и собственный удар их не снимает.
        /// </remarks>
        [Test]
        public void SpawnProtectedAttacker_KeepsProtectionWhenItDealsDamage()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity victim = CreateCombatant(2u, 100f, 2, true);
            Give(attacker, _spawnProtection, 1u);

            CreateDamageRequest(victim.networkId.Value, attacker.networkId.Value, 20f, 1u);
            ExecuteAndClean(1u);
            CreateDamageRequest(attacker.networkId.Value, victim.networkId.Value, 20f, 2u);
            ExecuteAndClean(2u);

            Assert.That(victim.health.Current, Is.EqualTo(80f));
            Assert.That(attacker.health.Current, Is.EqualTo(100f));
        }

        /// <summary>Два статуса невидимости не укорачивают друг друга: срок — самый поздний конец.</summary>
        [Test]
        public void Invisibility_FromTwoStatuses_LastsUntilTheLaterEnd()
        {
            GameEntity target = CreateCombatant(2u, 100f, 2, true);

            Give(target, _invisibility, 10u);
            Give(target, _shortInvisibility, 10u);

            Assert.That(CombatInvisibility.UntilTick(target, Definitions), Is.EqualTo(910u));
        }

        /// <summary>
        /// Запрос статуса живёт один тик, поэтому срок защиты перестаёт уезжать вперёд.
        /// </summary>
        /// <remarks>
        /// На этом обожглись обе срочные защиты сразу, когда они были отдельными запросами: запрос
        /// не попадал в список очистки, процессор находил его в группе каждый тик и каждый тик
        /// переставлял срок на «сейчас плюс длительность». Теперь обе — статусы, и их запрос
        /// общий, но правило то же: два тика подряд, и срок стоит на месте.
        /// </remarks>
        [Test]
        public void Cleanup_ProtectionStatusRequests_LiveExactlyOneTick()
        {
            GameEntity target = CreateCombatant(2u, 100f, 2, true);
            Systems systems = new Systems();
            systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog));
            systems.Add(new CleanupStatusRequestsSystem(_contexts));
            systems.Initialize();

            SetTick(10);
            RequestStatus(target, INVISIBILITY_STATUS_ID);
            RequestStatus(target, PARRY_STATUS_ID);
            systems.Execute();
            systems.Cleanup();

            Assert.That(CombatInvisibility.UntilTick(target, Definitions), Is.EqualTo(910u));
            Assert.That(ParryWindowRules.UntilTick(target, Definitions), Is.EqualTo(28u));

            SetTick(11);
            systems.Execute();
            systems.Cleanup();

            Assert.That(CombatInvisibility.UntilTick(target, Definitions), Is.EqualTo(910u), "невидимость обязана кончаться");
            Assert.That(ParryWindowRules.UntilTick(target, Definitions), Is.EqualTo(28u), "окно парирования обязано закрываться");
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

        /// <remarks>
        /// Окно ловит один удар: пойманный удар снимает статус окна, и следующий, даже заявленный
        /// раньше пойманного, проходит.
        /// </remarks>
        [Test]
        public void Parry_SpentWindow_DoesNotCatchAnEarlierStrike()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);
            StrikeWithKatana(parry, attacker, defender, claimedTick: 15u, arrivalTick: 15u);

            Assert.That(defender.health.Current, Is.EqualTo(100f), "первый удар пойман");
            Assert.That(ParryWindowRules.UntilTick(defender, Definitions), Is.EqualTo(0u), "пойманный удар снимает статус окна");

            StrikeWithKatana(parry, attacker, defender, claimedTick: 12u, arrivalTick: 16u);

            Assert.That(defender.health.Current, Is.EqualTo(80f), "второй удар прошёл мимо израсходованного окна");
            parry.TearDown();
        }

        /// <remarks>
        /// Запоминается тик самого удара, а не тик прихода: его же спрашивает предсказание владельца.
        /// </remarks>
        [Test]
        public void Parry_RemembersTheTickOfTheStrikeItCaught()
        {
            GameEntity attacker = CreateCombatant(1u, 100f, 1, true);
            GameEntity defender = CreateCombatant(2u, 100f, 2, true);
            Systems parry = CreateParryPipeline();

            OpenParryWindow(parry, defender, PARRY_OPENED_AT_TICK);

            Assert.That(ParryWindowRules.CaughtAtTick(defender), Is.EqualTo(ParryWindowRules.NEVER_CAUGHT), "окно ещё ничего не ловило");

            StrikeWithKatana(parry, attacker, defender, claimedTick: 20u, arrivalTick: 30u);

            Assert.That(ParryWindowRules.CaughtAtTick(defender), Is.EqualTo(20u), "окно обязано запомнить тик пойманного удара");
            parry.TearDown();
        }

        /// <remarks>
        /// На хосте предсказание судит удар уже после сервера, когда пойманный удар окно закрыл,
        /// и по одному сроку окна рисовало попадание рядом с искрами. Удар на тике поимки обязан
        /// остаться отбитым, а удар следующего тика по закрытому окну — нет.
        /// </remarks>
        [Test]
        public void ParryRules_StrikeOnTheCaughtTickStaysParried_TheNextOneDoesNot()
        {
            uint closedWindowUntilTick = 0u;
            uint caughtAtTick = 20u;
            uint nextTick = caughtAtTick + 1u;

            bool isCaughtStrikeParried = ParryWindowRules.IsStrikeParriedAt(closedWindowUntilTick, caughtAtTick, caughtAtTick);
            bool isNextStrikeParried = ParryWindowRules.IsStrikeParriedAt(closedWindowUntilTick, caughtAtTick, nextTick);

            Assert.That(isCaughtStrikeParried, Is.True, "пойманный удар остаётся отбитым после закрытия окна");
            Assert.That(isNextStrikeParried, Is.False, "закрытое окно не отбивает следующий удар");
        }

        [Test]
        public void ParryRules_OpenWindowParriesAStrike_NeverCaughtDoesNotParryTickZero()
        {
            uint openWindowUntilTick = 28u;
            uint strikeTick = 20u;
            uint noWindowUntilTick = 0u;
            uint firstTick = 0u;

            bool isStrikeInOpenWindowParried = ParryWindowRules.IsStrikeParriedAt(openWindowUntilTick, ParryWindowRules.NEVER_CAUGHT, strikeTick);
            bool isFirstTickParriedWithoutWindow = ParryWindowRules.IsStrikeParriedAt(noWindowUntilTick, ParryWindowRules.NEVER_CAUGHT, firstTick);

            Assert.That(isStrikeInOpenWindowParried, Is.True, "удар внутри открытого окна отбит");
            Assert.That(isFirstTickParriedWithoutWindow, Is.False, "«не ловило» не должно совпасть с нулевым тиком удара");
        }

        private Systems CreateParryPipeline()
        {
            Systems systems = new Systems();
            systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog));
            systems.Add(new ValidateDamageRequestsSystem(_contexts));
            systems.Add(new FilterDamageByPvPSystem(_contexts));
            systems.Add(new FilterParriedDamageSystem(_contexts, new EmptyWorld(), _catalog));
            systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            systems.Add(new ApplyDamageSystem(_contexts, _catalog));
            systems.Add(new CleanupDamageRequestsSystem(_contexts));
            systems.Add(new CleanupStatusRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        private void OpenParryWindow(Systems systems, GameEntity defender, int tick)
        {
            SetTick(tick);
            RequestStatus(defender, PARRY_STATUS_ID);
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

        /// <remarks>Статус накладывает себе сам носитель: так защита не зависит от PvP и команд.</remarks>
        private void Give(GameEntity carrier, StatusDefinition status, uint tick)
        {
            StatusApplier.Apply(carrier, status, carrier.networkId.Value, 1f, tick);
        }

        private void RequestStatus(GameEntity carrier, ushort statusId)
        {
            uint carrierNetworkId = carrier.networkId.Value;

            _contexts.game.CreateEntity().AddStatusApplyRequest(carrierNetworkId, carrierNetworkId, statusId, 1f, 0u);
        }

        private void SetTick(int tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick(tick);
            else
                _contexts.game.SetSimulationTick(tick);
        }

        private CombatCatalogData CreateDefinitions()
        {
            _smokeInvulnerability = Lasting(SMOKE_INVULNERABILITY_STATUS_ID, SMOKE_INVULNERABLE_TICKS, new InvulnerabilityLastingEffectData(true));
            _invisibility = Lasting(INVISIBILITY_STATUS_ID, INVISIBLE_TICKS, new InvisibilityLastingEffectData());
            _shortInvisibility = Lasting(SHORT_INVISIBILITY_STATUS_ID, SHORT_INVISIBLE_TICKS, new InvisibilityLastingEffectData());
            _parryWindow = Lasting(PARRY_STATUS_ID, PARRY_DURATION_TICKS, new ParryWindowLastingEffectData(null));
            _dodgeIframes = Lasting(DODGE_IFRAMES_STATUS_ID, DODGE_IFRAME_TICKS, new InvulnerabilityLastingEffectData(false));
            _spawnProtection = Lasting(SPAWN_PROTECTION_STATUS_ID, SPAWN_PROTECTION_TICKS, new InvulnerabilityLastingEffectData(false));

            return new CombatCatalogData(
                new AbilityDefinition[0],
                new[] { _smokeInvulnerability, _invisibility, _shortInvisibility, _parryWindow, _dodgeIframes, _spawnProtection },
                new StatDefinition[0],
                new DamageTypeDefinition[0],
                new WeaponDefinition[0],
                new ProjectileDefinition[0],
                health: new HealthDefinition().WithSpawnProtectionStatus(_spawnProtection)
            );
        }

        private static StatusDefinition Lasting(ushort id, int durationTicks, LastingEffectData effect)
        {
            return StatusDefinition.Create(id, durationTicks, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(effect);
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
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(isPvPEnabled);
            entity.AddCombatModeUntilTick(0u);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
            entity.AddStamina(DodgeDefinition.Default.StaminaMax);
            entity.AddStaminaRegenBlockedUntilTick(0u);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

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

        private sealed class EmptyWorld : IWorld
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
