using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Dodge.Systems;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Авторитетная катана: cleave, порядок целей и память попаданий.</summary>
    [TestFixture]
    public sealed class MeleeFeatureTests
    {
        /// <summary>Когда начат удар у атакующего, выставленного прямо в активной фазе.</summary>
        private const uint ATTACK_STARTED_AT_TICK = 10u;
        private const uint SWING_STARTED_AT_TICK = 3u;

        /// <summary>На сколько тиков заявленный шаг удара опередил его приход на сервер.</summary>
        private const uint TICKS_OF_DELAY = 2u;
        private const uint STRIKE_TICK = 9u;
        private const uint SWING_INSTANCE_ID = 4u;
        private const ushort SWING_REQUEST_ID = 7;
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = 1.6875f;
        private const float FULL_HEALTH = 100f;
        private const ushort SHORT_SMOKE_STATUS_ID = 100;
        private const ushort LONG_SMOKE_STATUS_ID = 101;
        private const int LASTING_ONLY_PERIOD_TICKS = 1;
        private const int SHORT_SMOKE_TICKS = 2;
        private const int LONG_SMOKE_TICKS = 100;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private Systems _systems;
        private StatusDefinition _shortSmoke;
        private StatusDefinition _longSmoke;

        /// <summary>Первый тик активной фазы удара, начатого на <see cref="ATTACK_STARTED_AT_TICK"/>.</summary>
        private uint _attackTick;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyM5BaselineForAuthoring();
            _catalog.ApplyDefinitionsForAuthoring(WithSmokeOfTestLengths(_catalog.Definitions));
            _attackTick = ActiveStartOf(ATTACK_STARTED_AT_TICK);
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(), _catalog));
            _systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Execute_CleavesTargetsInNetworkIdOrderAndHitsEachOnlyOnce()
        {
            CreateAttacker(10u, 1u);
            CreateTarget(3u, new float3(0f, 1f, 0.65f));
            CreateTarget(2u, new float3(0.2f, 1f, 0.7f));

            Execute(_attackTick);

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(2));
            Assert.That(requests[0].damageRequest.TargetNetworkId, Is.EqualTo(2u));
            Assert.That(requests[1].damageRequest.TargetNetworkId, Is.EqualTo(3u));

            Execute(_attackTick + 1u);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(2));
            Assert.That(_contexts.game.GetGroup(GameMatcher.ActionHitRecord).count, Is.EqualTo(2));
        }

        [Test]
        public void Execute_WallBlocksKatanaDamageRequest()
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog));
            _systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            _systems.Initialize();

            CreateAttacker(10u, 3u);
            CreateTarget(2u, new float3(0f, 1f, 1.1f));

            Execute(_attackTick);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        /// <remarks>
        /// Видимость удара смотрится от глаз, как у способностей. Из ступней луч упирался в саму ступеньку,
        /// стоило атакующему подойти к уступу вплотную, и цель наверху была неуязвима для клинка, который
        /// её явно задевает.
        /// </remarks>
        [Test]
        public void Execute_HitsATargetOnALedgeFromItsFoot()
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(new int3(0, 1, 1)), _catalog));
            _systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            _systems.Initialize();

            GameEntity attacker = CreateAttacker(10u, 3u);
            attacker.ReplacePosition(new float3(0.5f, 1f, 0.9f));
            CreateTarget(2u, new float3(0.5f, 2f, 1.6f));

            Execute(_attackTick);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void Execute_HitsTheTargetWhereItStoodAtTheStrikeTick()
        {
            uint claimedTick = _attackTick;
            uint serverTick = _attackTick + TICKS_OF_DELAY;

            CombatHistory history = new CombatHistory();
            history.BeginTick(claimedTick);
            history.Record(Pose(2u, new float3(0f, 1f, 0.7f), false));
            UseSystemsReadingHistory(history);

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.AddInput(CommandClaiming(claimedTick));
            GameEntity target = CreateTarget(2u, new float3(12f, 1f, 0f));

            Execute(serverTick);

            GameEntity[] requests = _contexts.game.GetGroup(GameMatcher.DamageRequest).GetEntities();

            Assert.That(requests.Length, Is.EqualTo(1));
            Assert.That(requests[0].damageRequest.TargetNetworkId, Is.EqualTo(target.networkId.Value));
            Assert.That(requests[0].isDamageHistoricalStateValidated, Is.True);
        }

        [Test]
        public void Execute_DoesNotHitTargetInvulnerableAtTheStrikeTick()
        {
            uint claimedTick = _attackTick;
            uint serverTick = _attackTick + TICKS_OF_DELAY;

            CombatHistory history = new CombatHistory();
            history.BeginTick(claimedTick);
            history.Record(Pose(2u, new float3(0f, 1f, 0.7f), true));
            UseSystemsReadingHistory(history);

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.AddInput(CommandClaiming(claimedTick));
            CreateTarget(2u, new float3(0f, 1f, 0.7f));

            Execute(serverTick);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        /// <remarks>
        /// Удар начат, пока дым ещё защищал, а рез долетел уже после. Клиент в этот тик неуязвимости
        /// не видит и рисует попадание — значит, и сервер обязан засчитать урон.
        /// </remarks>
        [Test]
        public void KatanaStrike_LandingAfterSmokeEnded_Hits()
        {
            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            GameEntity attacker = CreateSwingingAttacker(10u, new float3(0f, 1f, 0f));
            GameEntity target = CreateRecordedTarget(2u, new float3(0f, 1f, 0.7f));
            StatusApplier.Apply(target, _shortSmoke, target.networkId.Value, 1f, SWING_STARTED_AT_TICK);

            for (uint tick = SWING_STARTED_AT_TICK; tick < STRIKE_TICK; tick++)
                ExecuteSwingStep(attacker, tick, CombatActionPhase.Windup);

            ExecuteSwingStep(attacker, STRIKE_TICK, CombatActionPhase.Active);

            uint shownUntilTick = CombatInvulnerability.UntilTick(target, _catalog.Definitions);
            bool isShownAsInvulnerable = CombatInvulnerability.IsInvulnerableAt(shownUntilTick, STRIKE_TICK);

            Assert.That(isShownAsInvulnerable, Is.False);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
        }

        /// <remarks>Перекат — ответ на замах: рывок, начатый после старта удара, обязан от него спасать.</remarks>
        [Test]
        public void KatanaStrike_DodgeStartedDuringWindup_Protects()
        {
            const uint DODGE_STARTED_AT_TICK = SWING_STARTED_AT_TICK + 2u;

            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            GameEntity attacker = CreateSwingingAttacker(10u, new float3(0f, 1f, 0f));
            GameEntity target = CreateRecordedTarget(2u, new float3(0f, 1f, 0.7f));

            for (uint tick = SWING_STARTED_AT_TICK; tick < STRIKE_TICK; tick++)
            {
                if (tick == DODGE_STARTED_AT_TICK)
                    StartDodge(target, tick);

                ClaimTick(target, tick);
                ExecuteSwingStep(attacker, tick, CombatActionPhase.Windup);
            }

            ClaimTick(target, STRIKE_TICK);
            ExecuteSwingStep(attacker, STRIKE_TICK, CombatActionPhase.Active);

            bool isDodgingAtStrike = CombatInvulnerability.IsInvulnerable(target, _catalog.Definitions, STRIKE_TICK);

            Assert.That(isDodgingAtStrike, Is.True);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        /// <remarks>
        /// Лаг-компенсация: удар заявлен на тике, когда цель была в кадрах рывка, а до сервера дошёл,
        /// когда статус уже кончился. История помнит неуязвимость того тика — удар обязан погаснуть,
        /// хотя сейчас цель уязвима.
        /// </remarks>
        [Test]
        public void KatanaStrike_JudgedInThePastDuringDodgeFrames_IsStillBlocked()
        {
            const uint DODGE_STARTED_AT_TICK = 5u;
            const uint STRIKE_CLAIMED_TICK = 8u;
            const uint STRIKE_ARRIVES_AT_TICK = 15u;

            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            GameEntity target = CreateRecordedTarget(2u, new float3(0f, 1f, 0.7f));
            StartDodge(target, DODGE_STARTED_AT_TICK);

            for (uint tick = DODGE_STARTED_AT_TICK; tick < STRIKE_ARRIVES_AT_TICK; tick++)
            {
                ClaimTick(target, tick);
                Execute(tick);
            }

            GameEntity attacker = CreateSwingingAttacker(10u, new float3(0f, 1f, 0f));
            attacker.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Katana,
                    DefinitionId = FirstStrike().Id,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = STRIKE_CLAIMED_TICK,
                    PhaseEndsAtTick = STRIKE_CLAIMED_TICK + 1u,
                    ActionStartedAtTick = StartedAtTickFor(STRIKE_CLAIMED_TICK),
                    ActionInstanceId = SWING_INSTANCE_ID,
                    ClaimedTick = STRIKE_CLAIMED_TICK,
                    RequestId = SWING_REQUEST_ID
                }
            );
            attacker.ReplaceInput(CommandClaiming(STRIKE_CLAIMED_TICK));
            ClaimTick(target, STRIKE_ARRIVES_AT_TICK);
            Execute(STRIKE_ARRIVES_AT_TICK);

            bool isInvulnerableNow = CombatInvulnerability.IsInvulnerable(target, _catalog.Definitions, STRIKE_ARRIVES_AT_TICK);

            Assert.That(isInvulnerableNow, Is.False, "к приходу удара кадры рывка уже кончились");
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        /// <remarks>
        /// За замах бегущий пробегает больше метра. Клиент судит удар оттуда, где атакующий стоит
        /// в активной фазе, и сервер обязан судить оттуда же, а не с места, где удар начался.
        /// </remarks>
        [Test]
        public void RunningAttacker_IsJudgedFromWhereItStandsInTheActivePhase()
        {
            const float RUN_STEP_PER_TICK = 0.5f;

            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            float3 strikePosition = new float3(0f, 1f, 0f);
            float3 runDirection = new float3(0f, 0f, 1f);
            float runDistance = RUN_STEP_PER_TICK * (STRIKE_TICK - SWING_STARTED_AT_TICK);
            float3 swingStartPosition = strikePosition - runDirection * runDistance;

            GameEntity attacker = CreateSwingingAttacker(10u, swingStartPosition);
            GameEntity target = CreateRecordedTarget(2u, new float3(0f, 1f, 0.7f));

            for (uint tick = SWING_STARTED_AT_TICK; tick < STRIKE_TICK; tick++)
            {
                float distanceRun = RUN_STEP_PER_TICK * (tick - SWING_STARTED_AT_TICK);
                attacker.ReplacePosition(swingStartPosition + runDirection * distanceRun);
                ExecuteSwingStep(attacker, tick, CombatActionPhase.Windup);
            }

            attacker.ReplacePosition(strikePosition);
            ExecuteSwingStep(attacker, STRIKE_TICK, CombatActionPhase.Active);

            bool isHitOnClient = IsHitFromPresentPositions(attacker, target);

            Assert.That(isHitOnClient, Is.True);
            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void SmokeInvulnerability_BlocksKatanaHit()
        {
            const uint TICK = 15u;

            CombatHistory history = new CombatHistory();
            UseSystemsRecordingHistory(history);

            GameEntity attacker = CreateAttacker(10u, 4u);
            attacker.AddRotation(quaternion.identity);
            attacker.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            attacker.AddHealth(FULL_HEALTH, FULL_HEALTH);
            attacker.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Katana,
                    DefinitionId = FirstStrike().Id,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = TICK,
                    PhaseEndsAtTick = TICK + 2u,
                    ActionStartedAtTick = StartedAtTickFor(TICK),
                    ActionInstanceId = 4u,
                    ClaimedTick = TICK,
                    RequestId = 7
                }
            );

            GameEntity target = CreateTarget(2u, new float3(0f, 1f, 0.7f));
            target.AddRotation(quaternion.identity);
            StatusApplier.Apply(target, _longSmoke, target.networkId.Value, 1f, TICK);

            Execute(TICK);

            Assert.That(_contexts.game.GetGroup(GameMatcher.DamageRequest).count, Is.EqualTo(0));
        }

        private GameEntity CreateAttacker(uint networkId, uint actionInstanceId)
        {
            GameEntity entity = _contexts.game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddPosition(new float3(0f, 1f, 0f));
            entity.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Katana,
                    DefinitionId = FirstStrike().Id,
                    PhaseIndex = (byte)CombatActionPhase.Active,
                    PhaseStartedAtTick = _attackTick,
                    PhaseEndsAtTick = _attackTick + 2u,
                    ActionStartedAtTick = ATTACK_STARTED_AT_TICK,
                    ActionInstanceId = actionInstanceId
                }
            );

            return entity;
        }

        private GameEntity CreateTarget(uint networkId, float3 position)
        {
            GameEntity entity = _contexts.game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddPosition(position);
            entity.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            entity.AddHealth(FULL_HEALTH, FULL_HEALTH);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        /// <remarks>Цель, которую история снимает каждый тик, как настоящего игрока на сервере.</remarks>
        private GameEntity CreateRecordedTarget(uint networkId, float3 position)
        {
            GameEntity entity = CreateTarget(networkId, position);
            entity.AddRotation(quaternion.identity);

            return entity;
        }

        /// <remarks>Атакующий-игрок: история снимает и его, а команда каждого шага лежит в сущности.</remarks>
        private GameEntity CreateSwingingAttacker(uint networkId, float3 position)
        {
            GameEntity entity = CreateAttacker(networkId, SWING_INSTANCE_ID);
            entity.ReplacePosition(position);
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            entity.AddHealth(FULL_HEALTH, FULL_HEALTH);
            entity.AddInput(CommandClaiming(SWING_STARTED_AT_TICK));

            return entity;
        }

        /// <summary>Один шаг удара, начатого на <see cref="SWING_STARTED_AT_TICK"/>, как его оставил бы шаг владельца.</summary>
        /// <remarks>Состояние помнит тик и request ID старта, а команда шага заявляет свой тик.</remarks>
        private void ExecuteSwingStep(GameEntity attacker, uint tick, CombatActionPhase phase)
        {
            attacker.ReplaceCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Katana,
                    DefinitionId = FirstStrike().Id,
                    PhaseIndex = (byte)phase,
                    PhaseStartedAtTick = tick,
                    PhaseEndsAtTick = tick + 1u,
                    ActionStartedAtTick = SWING_STARTED_AT_TICK,
                    ActionInstanceId = SWING_INSTANCE_ID,
                    ClaimedTick = SWING_STARTED_AT_TICK,
                    RequestId = SWING_REQUEST_ID
                }
            );
            attacker.ReplaceInput(CommandClaiming(tick));

            Execute(tick);
        }

        /// <remarks>Кадры рывка вешает система рывка, когда команда цели заявит тик их начала.</remarks>
        private void StartDodge(GameEntity target, uint tick)
        {
            DodgeDefinition dodge = _catalog.Definitions.Dodge;

            target.AddCombatActionState(
                new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.Dodge,
                    PhaseIndex = (byte)CombatActionPhase.Dodge,
                    PhaseStartedAtTick = tick,
                    PhaseEndsAtTick = tick + (uint)dodge.DurationTicks,
                    ActionStartedAtTick = tick,
                    ActionInstanceId = 1u,
                    ClaimedTick = tick
                }
            );
        }

        private static void ClaimTick(GameEntity entity, uint tick)
        {
            if (entity.hasInput)
                entity.ReplaceInput(CommandClaiming(tick));
            else
                entity.AddInput(CommandClaiming(tick));
        }

        /// <remarks>
        /// Дым стартового контента длится шестьдесят тиков, а тестам нужны сроки, которые
        /// кончаются посреди замаха или переживают весь бой. Статусы добавлены в каталог:
        /// ассет вне каталога для игры не существует, и спросить про его неуязвимость нельзя.
        /// </remarks>
        private CombatCatalogData WithSmokeOfTestLengths(CombatCatalogData baseline)
        {
            _shortSmoke = SmokeLasting(SHORT_SMOKE_STATUS_ID, SHORT_SMOKE_TICKS);
            _longSmoke = SmokeLasting(LONG_SMOKE_STATUS_ID, LONG_SMOKE_TICKS);
            List<StatusDefinition> statuses = new List<StatusDefinition>(baseline.Statuses) { _shortSmoke, _longSmoke };
            EffectSetDefinition[] effectSets = new List<EffectSetDefinition>(baseline.EffectSets).ToArray();

            return new CombatCatalogData(
                baseline.Abilities,
                statuses,
                baseline.Stats,
                baseline.DamageTypes,
                baseline.Weapons,
                baseline.Projectiles,
                baseline.Zones,
                baseline.Dodge,
                baseline.Health
            )
                .WithEffectSets(effectSets)
                .WithActions(new List<CombatActionDefinition>(baseline.Actions).ToArray());
        }

        private static StatusDefinition SmokeLasting(ushort id, int durationTicks)
        {
            return StatusDefinition.Create(id, durationTicks, LASTING_ONLY_PERIOD_TICKS)
                .WithStackScope(StatusStackScope.PerSource)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(true));
        }

        /// <summary>Та же проверка, что делает клиентская косметика: обе фигуры там, где стоят сейчас.</summary>
        private bool IsHitFromPresentPositions(GameEntity attacker, GameEntity target)
        {
            CombatHitShapeDefinition firstStrikeVolume = StrikeVolumeFinder.Find(FirstStrike());
            CombatHitShape attack = firstStrikeVolume.ToWorld(attacker.position.Value, attacker.combatActionState.Value.LockedYaw);
            List<CombatHitShape> targetZones = new List<CombatHitShape>
            {
                CombatHitShape.Capsule(target.position.Value, BODY_RADIUS, BODY_HEIGHT, 0, 1f)
            };
            HitboxPose targetPose = new HitboxPose(target.networkId.Value, targetZones);

            return CombatHitQuery.TryHit(attack, targetPose, out _);
        }

        private static InputCommand CommandClaiming(uint tick)
        {
            return new InputCommand(tick, float2.zero, 0f, 0f, false);
        }

        private static CombatHistoryPose Pose(uint networkId, float3 position, bool isInvulnerable)
        {
            return new CombatHistoryPose
            {
                NetworkId = networkId,
                Position = position,
                Rotation = quaternion.identity,
                Radius = BODY_RADIUS,
                Height = BODY_HEIGHT,
                IsAlive = true,
                IsInvulnerable = isInvulnerable
            };
        }

        private void UseSystemsReadingHistory(ICombatHistory history)
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(), _catalog, history));
            _systems.Initialize();
        }

        /// <remarks>Порядок как в <c>CombatActionFeature</c>: кадр истории снимается до того, как его спросят.</remarks>
        private void UseSystemsRecordingHistory(ICombatHistory history)
        {
            _systems.TearDown();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            _systems.Add(new ApplyDodgeIframesSystem(_contexts, _catalog));
            _systems.Add(new RecordCombatHistorySystem(_contexts, history, _catalog));
            _systems.Add(new FireActionInstructionsSystem(_contexts, new TestWorld(), _catalog, history));
            _systems.Initialize();
        }

        private CombatActionDefinition FirstStrike()
        {
            return _catalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana).StrikeActionAt(0);
        }

        /// <summary>Первый тик активной фазы первого удара, начатого на этом тике, — по definition, как у сервера.</summary>
        private uint ActiveStartOf(uint startedAtTick)
        {
            return CombatActionTimeline.PhaseStartTickOf(FirstStrike(), startedAtTick, ActionTriggerPhase.Active);
        }

        /// <summary>Когда должен был начаться первый удар, чтобы его активная фаза пришлась на этот тик.</summary>
        private uint StartedAtTickFor(uint activeTick)
        {
            return activeTick - ActiveStartOf(0u);
        }

        private void Execute(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);

            _systems.Execute();
        }

        private sealed class TestWorld : IWorld
        {
            private readonly bool _hasSolid;
            private readonly int3 _solid;

            public TestWorld()
            {
                _hasSolid = false;
            }

            public TestWorld(int3 solid)
            {
                _hasSolid = true;
                _solid = solid;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return _hasSolid && math.all(worldPosition == _solid);
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
