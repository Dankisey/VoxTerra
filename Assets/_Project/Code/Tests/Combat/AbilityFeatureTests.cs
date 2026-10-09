using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Gameplay.Features.Zone.Systems;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Способности собираются данными: тот же runtime обслуживает три игровые способности
    /// и синтетическую пачку из десяти горящих стрел с вампиризмом и ускорением.
    /// </summary>
    [TestFixture]
    public sealed class AbilityFeatureTests
    {
        private const ushort DASH_STRIKE_ID = 1;
        private const ushort SHOCKWAVE_ID = 2;
        private const ushort HEAL_ID = 3;
        private const ushort BURNING_VOLLEY_ID = 4;
        private const ushort BATTLE_CRY_ID = 5;
        private const ushort MARK_ID = 6;
        private const ushort LEAP_ID = 7;
        private const ushort SMOKE_SCREEN_ID = 8;
        private const ushort TRAP_ID = 9;
        private const ushort PARRY_ID = 10;
        private const ushort SECOND_WIND_ID = 11;
        private const ushort NEAREST_STRIKE_ID = 12;
        private const ushort PUSHING_PARRY_ID = 13;
        private const ushort TRAP_ZONE_ID = 1;
        private const ushort PARRY_STAGGER_SET_ID = 1;
        private const ushort PARRY_PUSH_SET_ID = 2;
        private const ushort BURN_STATUS_ID = 1;
        private const ushort INSPIRATION_STATUS_ID = 2;
        private const ushort MARK_STATUS_ID = 3;
        private const ushort SMOKE_STATUS_ID = 5;
        private const ushort PARRY_STATUS_ID = 7;
        private const ushort SLOW_STATUS_ID = 8;
        private const ushort PUSHING_PARRY_STATUS_ID = 12;
        private const ushort FRENZY_STATUS_ID = 13;
        private const ushort LIFESTEAL_STATUS_ID = 14;
        private const int LASTING_ONLY_PERIOD_TICKS = 1;
        private const int LIFESTEAL_TICKS = 90;
        private const ushort ARROW_PROJECTILE_ID = 1;
        private const ushort MOVE_SPEED_STAT_ID = 4;
        private const ushort DAMAGE_DEALT_STAT_ID = 5;
        private const ushort DAMAGE_TAKEN_STAT_ID = 6;
        private const int VOLLEY_PROJECTILE_COUNT = 10;
        private const float BASE_MOVE_SPEED = 6f;
        private const float BATTLE_CRY_SPEED_MULTIPLIER = 1.25f;
        private const float MARK_DAMAGE_TAKEN_MULTIPLIER = 1.5f;
        private const float MARK_REACH = 12f;
        private const float NEAREST_STRIKE_DAMAGE = 15f;
        private const float NO_MULTIPLIER = 1f;
        private const float LEAP_SPEED = 12f;
        private const float LEAP_LIFT_SHARE = 0.5f;
        private const int SMOKE_SCREEN_INVULNERABLE_TICKS = 10;
        private const float TRAP_DAMAGE = 6f;
        private const int TRAP_PERIOD_TICKS = 5;
        private const int TRAP_LIFETIME_TICKS = 12;
        private const int PARRY_WINDOW_TICKS = 6;
        private const int PARRY_STAGGER_TICKS = 20;
        private const float PARRY_PUSH_FORCE = 8f;
        private const float DASH_STRIKE_DAMAGE = 25f;

        /// <summary>Команда исполнителя. Всё, что стоит в другой команде, ему враг.</summary>
        private const byte CASTER_TEAM = 1;
        private const byte ENEMY_TEAM = 2;
        private const float TARGET_RADIUS = 0.4f;
        private const float TARGET_HEIGHT = 1.6875f;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private CombatHistory _history;
        private BlockWorld _world;
        private MovementSettings _movementSettings;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _world = new BlockWorld();
            _history = new CombatHistory();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(TestCatalog());
            _systems = CreateSystems();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_movementSettings);
        }

        [Test]
        public void DashStrike_DamagesTargetInFrontSector()
        {
            GameEntity caster = Caster(1u, new float3(0f, 0f, 0f));
            GameEntity target = CreateCombatant(2u, new float3(0f, 0f, 1.5f));

            StartAbility(caster, DASH_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(75f).Within(0.0001f));
        }

        [Test]
        public void Shockwave_DamagesEveryTargetAroundAndPushesThemAway()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity left = CreateCombatant(2u, new float3(-1.5f, 0f, 0f));
            GameEntity right = CreateCombatant(3u, new float3(1.5f, 0f, 0f));

            StartAbility(caster, SHOCKWAVE_ID, 1);
            ExecuteAndClean(1u);

            Assert.That(left.health.Current, Is.EqualTo(80f).Within(0.0001f));
            Assert.That(right.health.Current, Is.EqualTo(80f).Within(0.0001f));
            Assert.That(left.pendingImpulse.Value.x, Is.LessThan(0f));
            Assert.That(right.pendingImpulse.Value.x, Is.GreaterThan(0f));
        }

        [Test]
        public void SelfHeal_RestoresOnlyTheCaster()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity other = CreateCombatant(2u, new float3(0f, 0f, 1.5f));
            caster.ReplaceHealth(50f, 100f);
            other.ReplaceHealth(50f, 100f);

            StartAbility(caster, HEAL_ID, 2);
            ExecuteAndClean(1u);

            Assert.That(caster.health.Current, Is.EqualTo(75f).Within(0.0001f));
            Assert.That(other.health.Current, Is.EqualTo(50f).Within(0.0001f));
        }

        /// <remarks>
        /// Залп собран на targeting «на себя»: точки прицела у него нет вовсе, и снаряды летят
        /// вдоль взгляда из груди. Это и проверяется заодно — способность, которая не считала
        /// точку, не имеет права стрелять себе под ноги.
        /// </remarks>
        [Test]
        public void BurningVolley_IsAssembledFromDataAlone()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity target = CreateCombatant(2u, new float3(0f, 0f, 4f));
            caster.ReplaceHealth(50f, 100f);

            StartAbility(caster, BURNING_VOLLEY_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(ProjectileCount(), Is.EqualTo(VOLLEY_PROJECTILE_COUNT));
            Assert.That(caster.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED * 1.5f).Within(0.0001f));

            for (uint tick = 2u; tick <= 12u; tick++)
                ExecuteAndClean(tick);

            Assert.That(target.health.Current, Is.LessThan(100f));
            Assert.That(target.combatStatuses.Value.Count, Is.GreaterThan(0));
            Assert.That(caster.health.Current, Is.GreaterThan(50f));
        }

        /// <remarks>
        /// Зона — первая сущность боя, которая живёт своим временем: она не двигается,
        /// повторяет эффекты по периоду и исчезает по сроку. Проверяется всё три сразу,
        /// потому что порознь они ничего не значат: зона, которая тикает, но не исчезает,
        /// так же сломана, как зона, которая исчезает, не тикнув ни разу.
        /// </remarks>
        [Test]
        public void Trap_TicksOnItsPeriodAndDisappearsWhenItsLifetimeEnds()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateCombatant(2u, new float3(0f, 0f, 4f));

            StartAbility(caster, TRAP_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(ZoneCount(), Is.EqualTo(1), "ловушка не встала");
            Assert.That(enemy.health.Current, Is.EqualTo(100f - TRAP_DAMAGE).Within(0.0001f), "ловушка не сработала сразу");

            // Замедление держится, пока цель в зоне: обычный модификатор скорости.
            Assert.That(enemy.moveSpeed.Value, Is.LessThan(BASE_MOVE_SPEED));

            StopAction(caster);

            for (uint tick = 2u; tick <= 1u + (uint)TRAP_PERIOD_TICKS; tick++)
                ExecuteAndClean(tick);

            Assert.That(
                enemy.health.Current,
                Is.EqualTo(100f - TRAP_DAMAGE * 2f).Within(0.0001f),
                "ловушка не тикнула во второй раз ровно через свой период"
            );

            for (uint tick = 2u + (uint)TRAP_PERIOD_TICKS; tick <= 2u + (uint)TRAP_LIFETIME_TICKS; tick++)
                ExecuteAndClean(tick);

            Assert.That(ZoneCount(), Is.EqualTo(0), "ловушка не исчезла по своему сроку");
        }

        /// <remarks>
        /// Ловушка ставится под прицел и обязана бить только чужих: своего, стоящего в ней,
        /// она не трогает — иначе способность контроля становится способом убить себя.
        /// </remarks>
        [Test]
        public void Trap_LeavesItsOwnerAlone()
        {
            GameEntity caster = Caster(1u, float3.zero);

            StartAbility(caster, TRAP_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(caster.health.Current, Is.EqualTo(100f).Within(0.0001f));
        }

        /// <remarks>
        /// Парирование — единственное место, где входящий урон не просто гаснет, а порождает
        /// встречный эффект. Ответ — обычный эффект из данных, и ложится он тиком позже:
        /// парирование судится ниже процессоров, и запрос из того же тика никто бы не исполнил.
        /// </remarks>
        [Test]
        public void Parry_EatsTheHitAndStunsTheAttackerOnTheNextTick()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateCombatant(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, PARRY_ID, 0);
            ExecuteAndClean(1u);
            StopAction(caster);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);
            StopAction(enemy);
            ExecuteAndClean(3u);

            Assert.That(caster.health.Current, Is.EqualTo(100f).Within(0.0001f), "парирование пропустило урон");
            Assert.That(enemy.combatActionState.Value.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger), "атакующий не получил ответа");
            Assert.That(enemy.combatActionState.Value.PhaseEndsAtTick, Is.EqualTo(3u + (uint)PARRY_STAGGER_TICKS));
        }

        /// <remarks>
        /// Ответ на парирование меняется в данных, а не в коде: другой набор эффектов — другой
        /// ответ. Здесь вместо прерывания атакующего отталкивает от того, кто парировал.
        /// </remarks>
        [Test]
        public void Parry_ReplyIsWhateverEffectsTheDataLists()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateCombatant(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, PUSHING_PARRY_ID, 0);
            ExecuteAndClean(1u);
            StopAction(caster);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);
            StopAction(enemy);
            ExecuteAndClean(3u);

            Assert.That(caster.health.Current, Is.EqualTo(100f).Within(0.0001f), "парирование пропустило урон");
            Assert.That(enemy.pendingImpulse.Value.z, Is.LessThan(0f), "атакующего не оттолкнуло от парировавшего");
            Assert.That(CombatActionStateMachine.IsStaggered(enemy.combatActionState.Value), Is.False, "ответ прервал, хотя в данных его нет");
        }

        /// <remarks>
        /// Окно ловит <b>один</b> удар и закрывается им же. Без этого одно нажатие держало
        /// защиту весь свой срок, и парирование превращалось в блок: секунда неуязвимости
        /// к ближнему бою вместо угаданного момента. Закрытое окно заодно гасит обводку —
        /// по ней игрок и видит, что защита израсходована.
        /// </remarks>
        [Test]
        public void Parry_ClosesItsWindowWithTheHitItCaught()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateCombatant(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, PARRY_ID, 0);
            ExecuteAndClean(1u);
            StopAction(caster);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);

            Assert.That(
                ParryWindowRules.UntilTick(caster, _catalog.Definitions),
                Is.LessThanOrEqualTo(2u),
                "окно осталось открытым после пойманного удара"
            );

            StopAction(enemy);
            StartAbility(enemy, DASH_STRIKE_ID, 0, 3u);
            ExecuteAndClean(3u);

            Assert.That(caster.health.Current, Is.LessThan(100f), "закрытое окно продолжает гасить удары");
        }

        /// <remarks>
        /// Стойка защиты кончается вместе с окном. Действие парирования длится ровно столько,
        /// сколько открыто окно, поэтому после пойманного удара персонаж, продолжающий стоять
        /// с клинком перед собой, показывает защиту, которой у него уже нет.
        /// </remarks>
        [Test]
        public void Parry_EndsTheGuardWhenItCatchesAHit()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateCombatant(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, PARRY_ID, 0);
            ExecuteAndClean(1u);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);

            Assert.That(
                caster.combatActionState.Value.ActionId,
                Is.EqualTo((ushort)CombatActionId.None),
                "стойка защиты осталась стоять после пойманного удара"
            );
        }

        /// <remarks>
        /// Отскок двигает <b>самого исполнителя</b>, и делает это шаг владельца, а не серверный
        /// конвейер эффектов. Проверка идёт через настоящий шаг именно поэтому: эффект доехал бы
        /// до клиента вместе с reconcile, то есть спустя ping, и снаружи это читалось бы
        /// телепортом. Направление — назад от прицела: это уход, а не сближение.
        /// </remarks>
        [Test]
        public void Leap_IsPredictedByTheOwnerStepAndPushesBackFromTheAim()
        {
            AbilitySlots slots = AbilitySlots.FromCatalog(_catalog.Definitions, LEAP_ID, 0, 0);
            PlayerSimulationState state = NeutralState();

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne), slots);

            Assert.That(
                math.length(state.PendingImpulse),
                Is.EqualTo(0f).Within(0.0001f),
                "отскок сработал прямо в тик нажатия, не отстояв замах"
            );

            state = Step(state, Idle(2u), slots);

            Assert.That(state.Movement.Velocity.z, Is.LessThan(0f), "отскок не унёс исполнителя назад");
            Assert.That(state.Movement.Velocity.y, Is.GreaterThan(0f), "отскок не оторвал исполнителя от земли");
            Assert.That(math.abs(state.Movement.Velocity.x), Is.LessThan(0.001f), "отскок увёл исполнителя вбок");
        }

        /// <remarks>
        /// Очистка снимает <b>чужое</b> и не трогает своё: метка врага уходит, союзный клич
        /// остаётся. Отличать одно от другого по флагу в определении нельзя — первая же
        /// опечатка авторинга снимала бы собственный бафф.
        /// </remarks>
        [Test]
        public void SecondWind_TakesOffWhatEnemiesPutOn_AndKeepsAlliedBuffs()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateCombatant(2u, new float3(0f, 0f, -1.5f));

            StartMark(enemy, caster, 1u);
            ExecuteAndClean(1u);
            StopAction(enemy);

            Assert.That(
                caster.combatStats.Value.MultiplierOf(CombatStatKind.DamageTaken),
                Is.EqualTo(MARK_DAMAGE_TAKEN_MULTIPLIER).Within(0.0001f),
                "метка не встала, и снимать нечего"
            );

            StartAbility(caster, BATTLE_CRY_ID, 0, 2u);
            ExecuteAndClean(2u);
            StopAction(caster);

            StartAbility(caster, SECOND_WIND_ID, 0, 3u);
            ExecuteAndClean(3u);

            Assert.That(
                caster.combatStats.Value.MultiplierOf(CombatStatKind.DamageTaken),
                Is.EqualTo(1f).Within(0.0001f),
                "второе дыхание не сняло чужую метку"
            );
            Assert.That(
                caster.moveSpeed.Value,
                Is.EqualTo(BASE_MOVE_SPEED * BATTLE_CRY_SPEED_MULTIPLIER).Within(0.0001f),
                "второе дыхание сняло собственный клич"
            );
        }

        /// <remarks>
        /// Дым режется тем же фильтром, что кадры рывка и защита появления: срок берётся
        /// из общего <c>CombatInvulnerability</c>, а не из своего поля. Иначе сервер и клиент
        /// разошлись бы в том, показывать ли попадание.
        /// </remarks>
        [Test]
        public void SmokeScreen_BlocksDamageUntilItsWindowEnds()
        {
            GameEntity caster = Caster(1u, float3.zero);

            // Враг стоит позади: его сектор удара смотрит вперёд, в сторону исполнителя.
            GameEntity enemy = CreateCombatant(2u, new float3(0f, 0f, -1.5f));

            StartAbility(caster, SMOKE_SCREEN_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(
                CombatInvulnerability.UntilTick(caster, _catalog.Definitions),
                Is.EqualTo(1u + (uint)SMOKE_SCREEN_INVULNERABLE_TICKS)
            );

            StartAbility(enemy, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);

            Assert.That(caster.health.Current, Is.EqualTo(100f).Within(0.0001f), "дым не спас от удара");

            // Без этого действие исполнителя осталось бы «начавшимся в этот же тик» навсегда,
            // и дым выдавался бы заново каждый тик: в игре так не бывает, а в тесте состояние
            // застывает, потому что его никто не двигает.
            StopAction(caster);

            StartAbility(enemy, DASH_STRIKE_ID, 0, 20u);
            ExecuteAndClean(20u);

            Assert.That(caster.health.Current, Is.EqualTo(100f - DASH_STRIKE_DAMAGE).Within(0.0001f));
        }

        /// <remarks>
        /// Клич — первая способность, которой цели нужны <b>по отношению</b>, а не по
        /// геометрии: без стороны он раздавал бы ускорение противнику, стоящему рядом.
        /// </remarks>
        [Test]
        public void BattleCry_BuffsTheCasterAndAllies_ButNotEnemies()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity ally = CreateCombatant(2u, new float3(1.5f, 0f, 0f), CASTER_TEAM);
            GameEntity enemy = CreateCombatant(3u, new float3(-1.5f, 0f, 0f));

            StartAbility(caster, BATTLE_CRY_ID, 0);
            ExecuteAndClean(1u);

            float buffed = BASE_MOVE_SPEED * BATTLE_CRY_SPEED_MULTIPLIER;

            Assert.That(caster.moveSpeed.Value, Is.EqualTo(buffed).Within(0.0001f));
            Assert.That(ally.moveSpeed.Value, Is.EqualTo(buffed).Within(0.0001f));
            Assert.That(enemy.moveSpeed.Value, Is.EqualTo(BASE_MOVE_SPEED).Within(0.0001f));
        }

        /// <remarks>
        /// Метка не наносит урона вовсе: она множит чужой. Проверяется поэтому вторым
        /// действием — уроном, который пришёл уже после неё.
        /// </remarks>
        [Test]
        public void Mark_MakesTheTargetTakeMoreDamageFromEverythingAfterIt()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity target = CreateCombatant(2u, new float3(0f, 0f, 1.5f));

            StartMark(caster, target, 1u);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f).Within(0.0001f), "метка сама по себе ранит");

            StartAbility(caster, DASH_STRIKE_ID, 0, 2u);
            ExecuteAndClean(2u);

            float expected = 100f - DASH_STRIKE_DAMAGE * MARK_DAMAGE_TAKEN_MULTIPLIER;

            Assert.That(target.health.Current, Is.EqualTo(expected).Within(0.0001f));
        }

        /// <remarks>
        /// Лимит целей обязан срезать дальних, а не тех, у кого номер больше: иначе
        /// способность с одной целью бьёт в того, кто раньше подключился к серверу.
        /// Дальний здесь стоит с меньшим номером именно поэтому.
        /// </remarks>
        [Test]
        public void SingleTargetAbility_TakesTheNearestTargetRatherThanTheFirstId()
        {
            GameEntity caster = Caster(9u, float3.zero);
            GameEntity far = CreateCombatant(2u, new float3(0f, 0f, 2.3f));
            GameEntity near = CreateCombatant(3u, new float3(0f, 0f, 1f));

            StartAbility(caster, NEAREST_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(near.health.Current, Is.EqualTo(100f - NEAREST_STRIKE_DAMAGE).Within(0.0001f));
            Assert.That(far.health.Current, Is.EqualTo(100f).Within(0.0001f));
        }

        /// <remarks>
        /// Метка берёт того, кого назвал прицел, а не ближайшего в секторе. Раньше сектор
        /// выходил из ступней по курсу, а камера сидит у плеча: цель ровно под перекрестием
        /// в него не попадала, а стоящая ближе по курсу — попадала.
        /// </remarks>
        [Test]
        public void Mark_HitsTheClaimedTarget_RatherThanTheNearestOne()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity near = CreateCombatant(2u, new float3(0f, 0f, 1.5f));
            GameEntity claimed = CreateCombatant(3u, new float3(1.5f, 0f, 5f));

            StartMark(caster, claimed, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(claimed), Is.EqualTo(MARK_DAMAGE_TAKEN_MULTIPLIER).Within(0.0001f));
            Assert.That(DamageTakenMultiplierOf(near), Is.EqualTo(NO_MULTIPLIER).Within(0.0001f));
        }

        /// <remarks>Сторону цели проверяет сервер: клиент называет любого, кто стоит под перекрестием.</remarks>
        [Test]
        public void Mark_IgnoresAClaimedAlly()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity ally = CreateCombatant(2u, new float3(0f, 0f, 3f), CASTER_TEAM);

            StartMark(caster, ally, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(ally), Is.EqualTo(NO_MULTIPLIER).Within(0.0001f));
        }

        [Test]
        public void Mark_IgnoresAClaimedTargetBeyondItsReach()
        {
            GameEntity caster = Caster(1u, float3.zero);
            GameEntity enemy = CreateCombatant(2u, new float3(0f, 0f, MARK_REACH + 3f));

            StartMark(caster, enemy, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(enemy), Is.EqualTo(NO_MULTIPLIER).Within(0.0001f));
        }

        [Test]
        public void Mark_IgnoresAClaimedTargetBehindAWall()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity enemy = CreateCombatant(2u, new float3(0.5f, 0f, 6.5f));

            for (int x = -2; x <= 2; x++)
            {
                for (int y = 0; y < 4; y++)
                    _world.AddStone(new int3(x, y, 3));
            }

            StartMark(caster, enemy, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(enemy), Is.EqualTo(NO_MULTIPLIER).Within(0.0001f));
        }

        /// <remarks>
        /// Видимость считается от глаз, а не от ступней. Луч от ступней к середине тела цели
        /// на ровной земле идёт ниже метра и режется любой одиночной ступенькой, поверх
        /// которой игрок цель прекрасно видит.
        /// </remarks>
        [Test]
        public void Mark_SeesTheClaimedTargetOverAOneBlockStep()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity enemy = CreateCombatant(2u, new float3(0.5f, 0f, 6.5f));

            _world.AddStone(new int3(0, 0, 3));

            StartMark(caster, enemy, 1u);
            ExecuteAndClean(1u);

            Assert.That(DamageTakenMultiplierOf(enemy), Is.EqualTo(MARK_DAMAGE_TAKEN_MULTIPLIER).Within(0.0001f));
        }

        /// <remarks>
        /// Рывок-удар здесь играет роль пинка: тот же сектор перед исполнителем. Цель выбирается
        /// там, где её видел атакующий в заявленный тик, а не там, где она стоит на сервере сейчас:
        /// у удалённого клиента между ними пинг и интерполяция. Раньше объёмные способности брали
        /// только нынешние позиции, и по бегущей цели пинок промахивался.
        /// </remarks>
        [Test]
        public void Kick_HitsTheTargetWhereTheAttackerSawIt()
        {
            const uint CLAIMED_TICK = 5u;

            GameEntity caster = Caster(1u, float3.zero);
            GameEntity target = CreateCombatant(2u, new float3(0f, 0f, 6f));

            _history.BeginTick(CLAIMED_TICK);
            _history.Record(new CombatHistoryPose
            {
                NetworkId = 2u,
                Position = new float3(0f, 0f, 1.5f),
                Hitbox = BodyHitbox.Standing(TARGET_RADIUS, TARGET_HEIGHT),
                IsAlive = true
            });

            StartAbility(caster, DASH_STRIKE_ID, 0, CLAIMED_TICK);
            ExecuteAndClean(CLAIMED_TICK);

            Assert.That(target.health.Current, Is.EqualTo(100f - DASH_STRIKE_DAMAGE).Within(0.0001f));
        }

        /// <remarks>
        /// Откат ограничен тем же окном, что у катаны и стрел (<c>CanRewindTo</c>): заявленный тик старше —
        /// берутся нынешние позы. Раньше способность откатывалась на сколько хватало истории — до секунды.
        /// </remarks>
        [Test]
        public void Kick_ClaimedBeyondTheRewindWindow_UsesPresentPoses()
        {
            const uint CLAIMED_TICK = 5u;
            const uint ARRIVAL_TICK = CLAIMED_TICK + CombatHistory.MAX_REWIND_TICKS + 1u;

            GameEntity caster = Caster(1u, float3.zero);
            GameEntity target = CreateCombatant(2u, new float3(0f, 0f, 6f));

            _history.BeginTick(CLAIMED_TICK);
            _history.Record(new CombatHistoryPose
            {
                NetworkId = 2u,
                Position = new float3(0f, 0f, 1.5f),
                Hitbox = BodyHitbox.Standing(TARGET_RADIUS, TARGET_HEIGHT),
                IsAlive = true
            });

            StartAbility(caster, DASH_STRIKE_ID, 0, CLAIMED_TICK);
            ExecuteAndClean(ARRIVAL_TICK);

            Assert.That(target.health.Current, Is.EqualTo(100f), "слишком старый тик не должен откатывать цель");
        }

        /// <remarks>
        /// Видимость объёма считается от глаз исполнителя. Луч от ступней к середине тела цели
        /// идёт ниже метра и режется ступенькой в один блок, поверх которой цель видна.
        /// </remarks>
        [Test]
        public void Kick_SeesTheTargetOverAOneBlockStep()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity target = CreateCombatant(2u, new float3(0.5f, 0f, 2.5f));

            _world.AddStone(new int3(0, 0, 1));

            StartAbility(caster, DASH_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f - DASH_STRIKE_DAMAGE).Within(0.0001f));
        }

        /// <remarks>Стена выше глаз по-прежнему закрывает цель: видимость от глаз не значит сквозь стены.</remarks>
        [Test]
        public void Kick_DoesNotHitThroughAWall()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity target = CreateCombatant(2u, new float3(0.5f, 0f, 2.5f));

            for (int y = 0; y < 3; y++)
                _world.AddStone(new int3(0, y, 1));

            StartAbility(caster, DASH_STRIKE_ID, 0);
            ExecuteAndClean(1u);

            Assert.That(target.health.Current, Is.EqualTo(100f).Within(0.0001f));
        }

        /// <remarks>
        /// Промах мимо цели не тратит способность: без цели под перекрестием нажатие пропадает
        /// целиком — ни позы, ни заряда, ни боевого режима. Раньше метка стартовала всегда
        /// и тратила заряд, даже если выбирать было некого.
        /// </remarks>
        [Test]
        public void TargetedAbility_WithNoTargetUnderCrosshair_DoesNotStartOrSpendACharge()
        {
            PlayerSimulationState state = NeutralState();

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne), MarkInFirstSlot());

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.AbilityOneCharges, Is.EqualTo(1));
            Assert.That(state.AbilityOneReadyAtTick, Is.EqualTo(0u));
            Assert.That(state.CombatModeUntilTick, Is.EqualTo(0u), "несостоявшаяся способность отобрала камеру");
            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.None), "промах остался ждать цели в буфере");
        }

        /// <remarks>
        /// Цель запоминается в тик старта и доезжает до активной фазы в состоянии действия:
        /// к концу замаха перекрестие может смотреть уже в другое место.
        /// </remarks>
        [Test]
        public void TargetedAbility_WithTargetUnderCrosshair_StartsAndRemembersTheTarget()
        {
            PlayerSimulationState state = NeutralState();
            InputCommand press = AimAbility(1u, PlayerInputButtons.AbilityOne, 2u, new float3(0.5f, 1f, 6f));

            state = Step(state, press, MarkInFirstSlot());

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
            Assert.That(state.AbilityOneCharges, Is.EqualTo(0));
            Assert.That(state.ActionTargetNetworkId, Is.EqualTo(2u));
        }

        /// <remarks>Цель за пределом дальности — всё равно что никакой: способность её не достанет.</remarks>
        [Test]
        public void TargetedAbility_WithTargetBeyondItsReach_DoesNotStart()
        {
            PlayerSimulationState state = NeutralState();
            float3 farAimPoint = new float3(0.5f, 1f, 0.5f + MARK_REACH + 1f);
            InputCommand press = AimAbility(1u, PlayerInputButtons.AbilityOne, 2u, farAimPoint);

            state = Step(state, press, MarkInFirstSlot());

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.AbilityOneCharges, Is.EqualTo(1));
        }

        /// <remarks>
        /// Союзник под перекрестием для метки — всё равно что никто: сервер его отбросит, и заряд
        /// ушёл бы впустую. Сторону шаг спрашивает у моста — других сущностей он не видит.
        /// </remarks>
        [Test]
        public void Mark_OnAnAllyUnderTheCrosshair_DoesNotStartOrSpendACharge()
        {
            PlayerSimulationState state = NeutralState();
            InputCommand press = AimAbility(1u, PlayerInputButtons.AbilityOne, 2u, new float3(0.5f, 1f, 3f));
            FixedSideAimTargets aimTargets = new FixedSideAimTargets(CombatTargetSide.Allies);

            state = Step(state, press, MarkInFirstSlot(), aimTargets);

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(state.AbilityOneCharges, Is.EqualTo(1));
        }

        [Test]
        public void Mark_OnAnEnemyUnderTheCrosshair_Starts()
        {
            PlayerSimulationState state = NeutralState();
            InputCommand press = AimAbility(1u, PlayerInputButtons.AbilityOne, 2u, new float3(0.5f, 1f, 3f));
            FixedSideAimTargets aimTargets = new FixedSideAimTargets(CombatTargetSide.Enemies);

            state = Step(state, press, MarkInFirstSlot(), aimTargets);

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
            Assert.That(state.ActionTargetNetworkId, Is.EqualTo(2u));
        }

        /// <remarks>
        /// Пустой слот описывается двумя числами сразу: зарядов нет и срок возврата ещё
        /// не наступил. Одного нуля зарядов мало — такое состояние восстановление считает
        /// просроченным и чинит, выдавая заряд немедленно.
        /// </remarks>
        [Test]
        public void Ability_WithoutCharges_DoesNotStart()
        {
            PlayerSimulationState state = NeutralState();
            state.AbilityOneCharges = 0;
            state.AbilityOneReadyAtTick = 50u;

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne));

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [Test]
        public void Ability_SpendsChargeAndBlocksItselfUntilCooldownEnds()
        {
            PlayerSimulationState state = NeutralState();
            AbilityDefinition dashStrike = _catalog.Definitions.AbilityById(DASH_STRIKE_ID);

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne));

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
            Assert.That(state.AbilityOneCharges, Is.EqualTo(dashStrike.MaxCharges - 1));
            Assert.That(state.AbilityOneReadyAtTick, Is.EqualTo(1u + (uint)dashStrike.CooldownTicks));

            for (uint tick = 2u; tick < 20u; tick++)
                state = Step(state, Idle(tick));

            state = Step(state, PressAbility(20u, PlayerInputButtons.AbilityOne));

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
        }

        [Test]
        public void Ability_AfterCooldown_StartsAgain()
        {
            PlayerSimulationState state = NeutralState();
            AbilityDefinition dashStrike = _catalog.Definitions.AbilityById(DASH_STRIKE_ID);
            uint readyTick = 1u + (uint)dashStrike.CooldownTicks;

            state = Step(state, PressAbility(1u, PlayerInputButtons.AbilityOne));

            for (uint tick = 2u; tick < readyTick; tick++)
                state = Step(state, Idle(tick));

            state = Step(state, PressAbility(readyTick, PlayerInputButtons.AbilityOne));

            Assert.That(state.Action.ActionId, Is.EqualTo((ushort)CombatActionId.Ability));
        }

        /// <remarks>
        /// Единственная проверка, которая идёт через <b>настоящий</b> шаг владельца, а не через
        /// выставленное руками состояние. Именно на этом стыке восемь способностей из девяти
        /// молча не выпускали ни одного эффекта: активная фаза длиной в тик кончается в том же
        /// шаге, в котором началась, и состояния «сейчас Active, и началась она сегодня»
        /// не бывает ни на одном тике. Работал только пинок — он один живёт с двумя тиками.
        /// </remarks>
        [Test]
        public void Ability_WithSingleTickActivePhase_EmitsItsEffectsExactlyOnce()
        {
            GameEntity caster = Caster(1u, new float3(0.5f, 0f, 0.5f));
            GameEntity target = CreateCombatant(2u, new float3(0.5f, 0f, 2f));
            PlayerSimulationState state = NeutralState();

            caster.ReplaceAbilityLoadout(DASH_STRIKE_ID, SHOCKWAVE_ID, HEAL_ID);

            for (uint tick = 1u; tick <= 10u; tick++)
            {
                InputCommand input = tick == 1u
                    ? PressAbility(tick, PlayerInputButtons.AbilityOne)
                    : Idle(tick);

                state = Step(state, input);
                WriteOwnerState(caster, state, input);
                ExecuteAndClean(tick);
            }

            Assert.That(
                target.health.Current,
                Is.EqualTo(100f - DASH_STRIKE_DAMAGE).Within(0.0001f),
                "способность с активной фазой в один тик не выпустила эффекты ровно один раз"
            );
        }

        /// <summary>Кладёт в сущность то же, что кладёт мост после шага владельца.</summary>
        private static void WriteOwnerState(GameEntity entity, PlayerSimulationState state, InputCommand input)
        {
            entity.ReplaceInput(input);
            entity.ReplaceCombatActionState(state.Action);
            entity.ReplaceCombatActionTarget(state.ActionTargetNetworkId);
        }

        private AbilitySlots MarkInFirstSlot()
        {
            return AbilitySlots.FromCatalog(_catalog.Definitions, MARK_ID, 0, 0);
        }

        private static float DamageTakenMultiplierOf(GameEntity entity)
        {
            return entity.combatStats.Value.MultiplierOf(CombatStatKind.DamageTaken);
        }

        private PlayerSimulationState Step(PlayerSimulationState state, InputCommand input)
        {
            return Step(state, input, AbilitySlots.FromCatalog(_catalog.Definitions, DASH_STRIKE_ID, SHOCKWAVE_ID, HEAL_ID));
        }

        private PlayerSimulationState Step(PlayerSimulationState state, InputCommand input, AbilitySlots slots)
        {
            return Step(state, input, slots, null);
        }

        private PlayerSimulationState Step(
            PlayerSimulationState state,
            InputCommand input,
            AbilitySlots slots,
            IAimTargetFilter aimTargets
        )
        {
            return PlayerSimulationStep.Execute(
                state,
                input,
                new MovementBody
                {
                    Radius = TARGET_RADIUS,
                    Height = TARGET_HEIGHT,
                    Speed = BASE_MOVE_SPEED,
                    JumpSpeed = 9f
                },
                _world,
                _movementSettings,
                new PlayerCombatContent(DodgeDefinition.Default)
                    .WithAbilities(slots)
                    .WithInputBufferTicks(CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS)
                    .WithAimTargets(aimTargets)
            );
        }

        private Systems CreateSystems()
        {
            _movementSettings = ScriptableObject.CreateInstance<MovementSettings>();

            Systems systems = new Systems();
            systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            systems.Add(new EmitParryRepliesSystem(_contexts, _catalog));
            systems.Add(new FireActionInstructionsSystem(_contexts, _world, _catalog, _history));
            systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            systems.Add(new SpawnRequestedProjectilesSystem(_contexts, _world, _catalog, null));
            systems.Add(new SpawnRequestedZonesSystem(_contexts, _catalog));
            systems.Add(new EmitZoneEnterEffectsSystem(_contexts, _world, _catalog));
            systems.Add(new EmitZoneStayEffectsSystem(_contexts, _world, _catalog));
            systems.Add(new DestroyExpiredZonesSystem(_contexts));
            systems.Add(new CleanupZoneSpawnRequestsSystem(_contexts));
            systems.Add(new AdvanceProjectilesSystem(_contexts, _world, _catalog));
            systems.Add(new CleanupProjectileSpawnRequestsSystem(_contexts));
            systems.Add(new ApplyStatusRequestsSystem(_contexts, _catalog));
            systems.Add(new EmitPeriodicStatusEffectsSystem(_contexts, _catalog));
            systems.Add(new ExpireStatusesSystem(_contexts));
            systems.Add(new CleanseStatusesSystem(_contexts));
            systems.Add(new CleanupStatusRequestsSystem(_contexts));
            systems.Add(new RebuildStatModifiersSystem(_contexts, _catalog));
            systems.Add(new ResolveCombatStatsSystem(_contexts));
            systems.Add(new ApplyKnockbackRequestsSystem(_contexts));
            systems.Add(new ApplyStaggerRequestsSystem(_contexts));
            systems.Add(new CleanupCombatEffectRequestsSystem(_contexts));
            systems.Add(new ValidateDamageRequestsSystem(_contexts));
            systems.Add(new FilterDamageByPvPSystem(_contexts));
            systems.Add(new FilterParriedDamageSystem(_contexts, _world, _catalog));
            systems.Add(new FilterInvulnerableDamageSystem(_contexts, _catalog));
            systems.Add(new ApplyDamageSystem(_contexts, _catalog));
            systems.Add(new ApplyLifestealSystem(_contexts, _catalog));
            systems.Add(new ApplyHealSystem(_contexts));
            systems.Add(new CleanupDamageRequestsSystem(_contexts));
            systems.Add(new CleanupHealRequestsSystem(_contexts));
            systems.Initialize();

            return systems;
        }

        /// <summary>Каталог теста: три игровые способности и синтетическая пачка из данных.</summary>
        /// <remarks>
        /// Определения связаны ссылками, поэтому порядок здесь — порядок зависимостей:
        /// анимации и тип урона раньше всех, снаряд раньше залпа, который его выпускает.
        /// </remarks>
        private static CombatCatalogData TestCatalog()
        {
            DamageTypeDefinition physical = DamageTypeDefinition.Create(1);
            StatDefinition moveSpeed = StatDefinition.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED);
            StatDefinition damageDealt = StatDefinition.Create(DAMAGE_DEALT_STAT_ID, CombatStatKind.DamageDealt, 1f);
            StatDefinition damageTaken = StatDefinition.Create(DAMAGE_TAKEN_STAT_ID, CombatStatKind.DamageTaken, 1f);

            StatusDefinition inspiration = LastingStatus(INSPIRATION_STATUS_ID, 60, new ModifyStatLastingEffectData(moveSpeed, 0f, BATTLE_CRY_SPEED_MULTIPLIER));
            StatusDefinition markStatus = LastingStatus(MARK_STATUS_ID, 60, new ModifyStatLastingEffectData(damageTaken, 0f, MARK_DAMAGE_TAKEN_MULTIPLIER));
            StatusDefinition smoke = LastingStatus(SMOKE_STATUS_ID, SMOKE_SCREEN_INVULNERABLE_TICKS, new InvulnerabilityLastingEffectData(true));
            StatusDefinition slow = LastingStatus(SLOW_STATUS_ID, TRAP_PERIOD_TICKS, new ModifyStatLastingEffectData(moveSpeed, 0f, 0.5f));
            StatusDefinition frenzy = LastingStatus(FRENZY_STATUS_ID, 60, new ModifyStatLastingEffectData(moveSpeed, 0f, 1.5f));
            StatusDefinition lifesteal = LastingStatus(LIFESTEAL_STATUS_ID, LIFESTEAL_TICKS, new LifestealLastingEffectData(0.5f));

            CombatHitShapeDefinition sector = new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                2.5f,
                TARGET_HEIGHT,
                60f,
                0,
                1f
            );

            AbilityDefinition dashStrike = AbilityDefinition.Create(
                DASH_STRIKE_ID,
                new TargetsInVolumeCombatTargetingData(sector, 4),
                new DamageCombatEffectData(DASH_STRIKE_DAMAGE, physical)
            )
                .WithCooldownTicks(30)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition shockwave = AbilityDefinition.Create(
                SHOCKWAVE_ID,
                new RadialAroundSelfCombatTargetingData(3f),
                new DamageCombatEffectData(20f, physical),
                new KnockbackCombatEffectData(8f)
            )
                .WithCooldownTicks(45)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition heal = AbilityDefinition.Create(
                HEAL_ID,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(25f)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition battleCry = AbilityDefinition.Create(
                BATTLE_CRY_ID,
                new RadialAroundSelfCombatTargetingData(
                    8f,
                    CombatRuntimeLimits.TARGET_CAPACITY,
                    CombatTargetSide.Allies,
                    true
                ),
                new ApplyStatusCombatEffectData(inspiration)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition mark = AbilityDefinition.Create(
                MARK_ID,
                new AimedTargetCombatTargetingData(MARK_REACH),
                new ApplyStatusCombatEffectData(markStatus)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition nearestStrike = AbilityDefinition.Create(
                NEAREST_STRIKE_ID,
                new TargetsInVolumeCombatTargetingData(sector, 1),
                new DamageCombatEffectData(NEAREST_STRIKE_DAMAGE, physical)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition leap = AbilityDefinition.Create(LEAP_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4)
                .WithSelfImpulse(new AbilitySelfImpulse(LEAP_SPEED, LEAP_LIFT_SHARE, true));

            AbilityDefinition secondWind = AbilityDefinition.Create(
                SECOND_WIND_ID,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(10f),
                new CleanseCombatEffectData()
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition smokeScreen = AbilityDefinition.Create(
                SMOKE_SCREEN_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(smoke)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            ZoneDefinition trapZone = ZoneDefinition.Create(
                TRAP_ZONE_ID,
                2f,
                2f,
                TRAP_LIFETIME_TICKS,
                TRAP_PERIOD_TICKS
            )
                .WithStayEffects(
                    new DamageCombatEffectData(TRAP_DAMAGE, physical),
                    new ApplyStatusCombatEffectData(slow)
                );

            AbilityDefinition trap = AbilityDefinition.Create(
                TRAP_ID,
                new DirectionCombatTargetingData(4f),
                new SpawnZoneCombatEffectData(trapZone)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            EffectSetDefinition parryStagger = EffectSetDefinition.Create(PARRY_STAGGER_SET_ID, new StaggerCombatEffectData(PARRY_STAGGER_TICKS));
            EffectSetDefinition parryPush = EffectSetDefinition.Create(PARRY_PUSH_SET_ID, new KnockbackCombatEffectData(PARRY_PUSH_FORCE));
            StatusDefinition parryWindow = LastingStatus(PARRY_STATUS_ID, PARRY_WINDOW_TICKS, new ParryWindowLastingEffectData(parryStagger));
            StatusDefinition pushingParryWindow = LastingStatus(PUSHING_PARRY_STATUS_ID, PARRY_WINDOW_TICKS, new ParryWindowLastingEffectData(parryPush));

            AbilityDefinition parry = AbilityDefinition.Create(
                PARRY_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(parryWindow)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            AbilityDefinition pushingParry = AbilityDefinition.Create(
                PUSHING_PARRY_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(pushingParryWindow)
            )
                .WithCooldownTicks(60)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            StatusDefinition burn = StatusDefinition.Create(
                BURN_STATUS_ID,
                60,
                10,
                new DamageCombatEffectData(2f, physical)
            );

            ProjectileDefinition arrow = ProjectileDefinition.Create(
                ARROW_PROJECTILE_ID,
                30f,
                0f,
                0.05f,
                new DamageCombatEffectData(5f, physical),
                new ApplyStatusCombatEffectData(burn)
            )
                .WithLifetimeTicks(90)
                .WithMaxSubstep(0.5f);

            AbilityDefinition burningVolley = AbilityDefinition.Create(
                BURNING_VOLLEY_ID,
                new SelfCombatTargetingData(),
                VolleyEffects(arrow, frenzy, lifesteal)
            )
                .WithCooldownTicks(90)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(4);

            return new CombatCatalogData(
                new[] { dashStrike, shockwave, heal, burningVolley, battleCry, mark, leap, smokeScreen, trap, parry, secondWind, nearestStrike, pushingParry },
                new[] { burn, inspiration, markStatus, smoke, parryWindow, slow, pushingParryWindow, frenzy, lifesteal },
                new[] { moveSpeed, damageDealt, damageTaken },
                new[] { physical },
                new WeaponDefinition[0],
                new[] { arrow },
                new[] { trapZone })
                .WithEffectSets(parryStagger, parryPush);
        }

        /// <summary>Десять стрел, вампиризм и временное ускорение — одним списком данных.</summary>
        /// <remarks>Вампиризм и ускорение — статусы на самом исполнителе: targeting залпа «на себя».</remarks>
        private static CombatEffectData[] VolleyEffects(ProjectileDefinition arrow, StatusDefinition frenzy, StatusDefinition lifesteal)
        {
            CombatEffectData[] effects = new CombatEffectData[VOLLEY_PROJECTILE_COUNT + 2];

            for (int index = 0; index < VOLLEY_PROJECTILE_COUNT; index++)
                effects[index] = new SpawnProjectileCombatEffectData(arrow);

            effects[VOLLEY_PROJECTILE_COUNT] = new ApplyStatusCombatEffectData(lifesteal);
            effects[VOLLEY_PROJECTILE_COUNT + 1] = new ApplyStatusCombatEffectData(frenzy);

            return effects;
        }

        /// <summary>Статус без периодики с одним длящимся эффектом, по слоту на источник — как в стартовом контенте.</summary>
        private static StatusDefinition LastingStatus(ushort id, int durationTicks, LastingEffectData effect)
        {
            return StatusDefinition.Create(id, durationTicks, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(effect);
        }

        private int ZoneCount()
        {
            return _contexts.game.GetGroup(GameMatcher.Zone).count;
        }

        private int ProjectileCount()
        {
            return _contexts.game.GetGroup(GameMatcher.Projectile).count;
        }

        private void StartAbility(GameEntity caster, ushort abilityId, byte slot)
        {
            StartAbility(caster, abilityId, slot, 1u);
        }

        /// <summary>Ставит способность в тот тик, с которого её подхватывает pipeline.</summary>
        /// <remarks>
        /// Начало действия отсчитывается назад от заданного тика на длину замаха — ровно так,
        /// как его посчитал бы шаг владельца. Раньше здесь стояло «действие началось в этот же
        /// тик», и такого состояния машина действий не производит никогда: сам момент удара
        /// наступает не раньше следующего тика после старта.
        /// </remarks>
        private void StartAbility(GameEntity caster, ushort abilityId, byte slot, uint tick)
        {
            AbilityDefinition definition = _catalog.Definitions.AbilityById(abilityId);
            uint windup = definition != null && definition.WindupTicks > 1 ? (uint)definition.WindupTicks : 1u;
            uint startedAtTick = tick - windup;

            caster.ReplaceAbilityLoadout(
                slot == 0 ? abilityId : (ushort)0,
                slot == 1 ? abilityId : (ushort)0,
                slot == 2 ? abilityId : (ushort)0
            );
            caster.ReplaceInput(new InputCommand(tick, float2.zero, 0f, 0f, false));
            caster.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Ability,
                    DefinitionId = abilityId,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = tick,
                    PhaseEndsAtTick = tick + 1u,
                    ActionStartedAtTick = startedAtTick,
                    ActionInstanceId = tick,
                    ComboIndex = slot,
                    ClaimedTick = tick,
                    RequestId = (ushort)tick
                }
            );
        }

        /// <summary>Ставит метку так, будто в тик старта под перекрестием стояла эта цель.</summary>
        private void StartMark(GameEntity caster, GameEntity target, uint tick)
        {
            StartAbility(caster, MARK_ID, 0, tick);
            caster.ReplaceCombatActionTarget(target.networkId.Value);
        }

        /// <summary>Возвращает сущность в нейтральное состояние: действия больше нет.</summary>
        private static void StopAction(GameEntity entity)
        {
            entity.ReplaceCombatActionState(CombatActionStateMachine.Idle);
        }

        /// <summary>Исполнитель способности: он в своей команде, всё остальное — чужие.</summary>
        private GameEntity Caster(uint networkId, float3 position)
        {
            return CreateCombatant(networkId, position, CASTER_TEAM);
        }

        /// <summary>Боец во вражеской команде: обычная цель атакующей способности.</summary>
        private GameEntity CreateCombatant(uint networkId, float3 position)
        {
            return CreateCombatant(networkId, position, ENEMY_TEAM);
        }

        private GameEntity CreateCombatant(uint networkId, float3 position, byte teamId)
        {
            CombatStatBuffer stats = CombatStatBuffer.FromDefinitions(new[]
            {
                StatDefinition.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, BASE_MOVE_SPEED),
                StatDefinition.Create(DAMAGE_DEALT_STAT_ID, CombatStatKind.DamageDealt, 1f),
                StatDefinition.Create(DAMAGE_TAKEN_STAT_ID, CombatStatKind.DamageTaken, 1f)
            });

            GameEntity entity = _contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            entity.AddPosition(position);
            entity.AddVelocity(float3.zero);
            entity.AddCapsuleShape(TARGET_RADIUS, TARGET_HEIGHT);
            entity.AddHealth(100f, 100f);
            entity.AddLastDamagedTick(0u);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(false);
            entity.AddInput(default(InputCommand));
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddAbilityLoadout(0, 0, 0);
            entity.AddAbilityCooldowns(0u, 0u, 0u);
            entity.AddAbilityCharges(1, 1, 1);
            entity.AddCombatStatuses(default(CombatStatusBuffer));
            entity.AddCombatStats(stats);
            entity.AddCombatStatModifiers(default(CombatStatModifierBuffer));
            entity.AddMoveSpeed(BASE_MOVE_SPEED);
            entity.AddPendingImpulse(float3.zero);

            return entity;
        }

        private PlayerSimulationState NeutralState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new float3(0.5f, 0f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                EquippedWeaponId = (ushort)CombatActionId.Katana,
                Stamina = DodgeDefinition.Default.StaminaMax,
                AbilityOneCharges = 1,
                AbilityTwoCharges = 1,
                AbilityThreeCharges = 1,
                MoveSpeed = BASE_MOVE_SPEED
            };
        }

        private static InputCommand PressAbility(uint tick, PlayerInputButtons button)
        {
            return new InputCommand(
                tick,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                button,
                byte.MinValue,
                1,
                tick
            );
        }

        private static InputCommand AimAbility(uint tick, PlayerInputButtons button, uint aimTargetNetworkId, float3 aimPoint)
        {
            return new InputCommand(
                tick,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                button,
                byte.MinValue,
                1,
                tick,
                aimPoint: aimPoint,
                aimTargetNetworkId: aimTargetNetworkId
            );
        }

        private static InputCommand Idle(uint tick)
        {
            return new InputCommand(tick, float2.zero, 0f, 0f, false);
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

        /// <summary>Мир без блоков, пока тест сам их не поставит: геометрия мешает только там, где её просят.</summary>
        private sealed class BlockWorld : IWorld
        {
            private readonly HashSet<int3> _solidBlocks = new();

            public void AddStone(int3 worldPosition)
            {
                _solidBlocks.Add(worldPosition);
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return _solidBlocks.Contains(worldPosition);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }

        /// <summary>Любой, кто стоит под перекрестием, для исполнителя одной и той же стороны.</summary>
        private sealed class FixedSideAimTargets : IAimTargetFilter
        {
            private readonly CombatTargetSide _sideOfEveryone;

            public FixedSideAimTargets(CombatTargetSide sideOfEveryone)
            {
                _sideOfEveryone = sideOfEveryone;
            }

            public bool Accepts(uint targetNetworkId, CombatTargetSide side)
            {
                return side == CombatTargetSide.Everyone || side == _sideOfEveryone;
            }
        }
    }
}
