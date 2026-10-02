using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Инструкция на событие срабатывает в тик события, один раз за запуск и только если событие случилось.</summary>
    /// <remarks>
    /// Действия здесь тестовые: в игровом контенте событий пока нет, и у скачка по-прежнему нет урона
    /// на приземлении. Состояние действия в большинстве тестов выставлено один раз и не двигается,
    /// а опору исполнителю тест ставит сам по расписанию — так проверяется именно правило события,
    /// а не движение. Отдельный тест гоняет настоящий шаг владельца, как это делает мост.
    /// </remarks>
    [TestFixture]
    public sealed class ActionEventTests
    {
        private const ushort ACTION_ID = 201;
        private const ushort LEAP_SLAM_ID = 7;
        private const uint ACTOR_ID = 1u;
        private const uint TARGET_ID = 2u;
        private const uint ACTION_STARTED_AT_TICK = 10u;
        private const uint ACTION_INSTANCE_ID = 3u;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 8;
        private const int RECOVERY_TICKS = 20;
        private const int AT_PHASE_START = 0;
        private const float HEAL = 10f;
        private const float DAMAGE = 20f;
        private const float SLAM_RADIUS = 3f;
        private const float BODY_RADIUS = 0.4f;
        private const float BODY_HEIGHT = 1.9375f;
        private const float FULL_HEALTH = 100f;
        private const float STRIKE_REACH = 2f;
        private const float STRIKE_HALF_ANGLE_DEGREES = 60f;
        private const byte WHOLE_BODY_ZONE = 0;
        private const float NEUTRAL_MULTIPLIER = 1f;
        private const ushort PHYSICAL_DAMAGE_TYPE_ID = 1;
        private const ushort PROJECTILE_ID = 1;
        private const float PROJECTILE_SPEED = 20f;
        private const float PROJECTILE_GRAVITY = 0f;
        private const float PROJECTILE_RADIUS = 0.1f;
        private const string ERROR_SEPARATOR = "\n";

        /// <summary>С запасом за конец действия: срабатываний после конца быть не должно.</summary>
        private const uint TICKS_AFTER_ACTION = 5u;

        /// <summary>Расписание опоры: оторвался, приземлился, снова оторвался и снова приземлился — всё внутри отхода.</summary>
        private const uint FIRST_TAKEOFF_TICK = 22u;
        private const uint FIRST_LANDING_TICK = 27u;
        private const uint SECOND_TAKEOFF_TICK = 30u;
        private const uint SECOND_LANDING_TICK = 33u;

        /// <summary>Полёт, начатый в отходе и кончившийся после конца действия.</summary>
        private const uint LATE_TAKEOFF_TICK = 38u;
        private const uint LATE_LANDING_TICK = 43u;

        /// <summary>Настоящий скачок: толчок вперёд и вверх, а отход длиннее полёта, чтобы действие шло до приземления.</summary>
        private const float LEAP_SPEED = 12f;
        private const float LEAP_LIFT_SHARE = 0.5f;
        private const int LEAP_RECOVERY_TICKS = 60;
        private const int LEAP_COOLDOWN_TICKS = 60;
        private const uint LEAP_PRESS_TICK = 1u;
        private const uint LEAP_LAST_TICK = 40u;
        private const float LEAP_SLAM_RADIUS = 20f;
        private const float BASE_MOVE_SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const int FLOOR_LEVEL = -1;

        private Contexts _contexts;
        private CombatCatalog _catalog;
        private MovementSettings _movementSettings;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _movementSettings = ScriptableObject.CreateInstance<MovementSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            _systems?.TearDown();
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_movementSettings);
        }

        /// <remarks>Второе приземление того же запуска удара не повторяет: событие отвечено.</remarks>
        [Test]
        public void LandedEvent_LeapWithLandingDamage_DamagesAroundOnlyOnTheFirstLandingTick()
        {
            UseAction(LandingSlam());
            GameEntity actor = CreateActor();
            CreateTarget();

            List<uint> firedTicks = RunWholeAction(GameMatcher.DamageRequest, actor, IsGroundedByFlightSchedule);

            Assert.That(firedTicks, Is.EqualTo(new List<uint> { FIRST_LANDING_TICK }));
        }

        [Test]
        public void LandedEvent_DoesNotFireWhenThePerformerNeverLeftTheGround()
        {
            UseAction(LandingSlam());
            GameEntity actor = CreateActor();
            CreateTarget();

            List<uint> firedTicks = RunWholeAction(GameMatcher.DamageRequest, actor, AlwaysGrounded);

            Assert.That(firedTicks, Is.Empty);
        }

        /// <remarks>Приземление после конца действия ему уже не принадлежит.</remarks>
        [Test]
        public void LandedEvent_DoesNotFireWhenThePerformerLandsAfterTheActionEnded()
        {
            UseAction(LandingSlam());
            GameEntity actor = CreateActor();
            CreateTarget();

            List<uint> firedTicks = RunWholeAction(GameMatcher.DamageRequest, actor, IsGroundedByLateLandingSchedule);

            Assert.That(firedTicks, Is.Empty);
        }

        /// <remarks>
        /// Инструкция на событие стоит в списке первой, а срабатывает всё равно в тик попадания:
        /// события разбираются после инструкций по фазам. Рез длится всю активную фазу, но
        /// ответ на попадание приходит один раз.
        /// </remarks>
        [Test]
        public void HitTargetEvent_FiresOnTheTickOfTheFirstHitAndOnlyOnce()
        {
            CombatActionDefinition action = UseAction(HealOnHit(), CutForTheWholeActivePhase());
            uint activeStartTick = CombatActionTimeline.PhaseStartTickOf(action, ACTION_STARTED_AT_TICK, ActionTriggerPhase.Active);
            GameEntity actor = CreateActor();
            CreateTarget();

            List<uint> firedTicks = RunWholeAction(GameMatcher.HealRequest, actor, AlwaysGrounded);

            Assert.That(firedTicks, Is.EqualTo(new List<uint> { activeStartTick }));
        }

        [Test]
        public void HitTargetEvent_DoesNotFireWhenNoInstructionHitAnyone()
        {
            UseAction(HealOnHit(), CutForTheWholeActivePhase());
            GameEntity actor = CreateActor();

            List<uint> firedTicks = RunWholeAction(GameMatcher.HealRequest, actor, AlwaysGrounded);

            Assert.That(firedTicks, Is.Empty);
        }

        /// <remarks>Бафф на себя — не попадание: иначе любое действие с ним «попадало» бы в тот же тик.</remarks>
        [Test]
        public void HitTargetEvent_DoesNotCountThePerformerItself()
        {
            ActionInstructionData healSelf = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, AT_PHASE_START),
                new SelfCombatTargetingData(),
                new HealCombatEffectData(HEAL)
            );
            ActionInstructionData damageSelfOnHit = new ActionInstructionData(
                new EventActionTriggerData(ActionEvent.HitTarget),
                new SelfCombatTargetingData(),
                new DamageCombatEffectData(DAMAGE, DamageTypeDefinition.Create(PHYSICAL_DAMAGE_TYPE_ID))
            );
            UseAction(healSelf, damageSelfOnHit);
            GameEntity actor = CreateActor();
            CreateTarget();

            List<uint> firedTicks = RunWholeAction(GameMatcher.DamageRequest, actor, AlwaysGrounded);

            Assert.That(firedTicks, Is.Empty);
        }

        /// <remarks>
        /// Скачок из данных, как его увидит сервер: шаг владельца поднимает исполнителя толчком
        /// и опускает гравитацией на пол, а мост кладёт результат в сущность. Урон вокруг приходит
        /// ровно в тик, в который шаг впервые снова поставил его на землю.
        /// </remarks>
        [Test]
        public void LandedEvent_ThroughTheRealOwnerStep_LeapDamagesAroundOnTheLandingTick()
        {
            AbilitySlots slots = UseLeapSlam();
            GameEntity caster = CreateActor();
            caster.AddAbilityLoadout(LEAP_SLAM_ID, 0, 0);
            caster.ReplaceCombatActionState(CombatActionStateMachine.Idle);
            CreateTarget(new float3(0.5f, 0f, -2f));
            FloorWorld world = new FloorWorld();
            PlayerSimulationState state = GroundedState();
            IGroup<GameEntity> damageRequests = _contexts.game.GetGroup(GameMatcher.DamageRequest);
            List<uint> damageTicks = new List<uint>();
            List<uint> damagedTargets = new List<uint>();
            uint landingTick = 0u;
            bool hasBeenAirborne = false;

            for (uint tick = LEAP_PRESS_TICK; tick <= LEAP_LAST_TICK; tick++)
            {
                InputCommand input = tick == LEAP_PRESS_TICK ? PressFirstAbility(tick) : Idle(tick);
                state = Step(state, input, world, slots);
                WriteOwnerState(caster, state, input);

                bool hasJustLanded = hasBeenAirborne && state.Movement.IsGrounded && landingTick == 0u;
                hasBeenAirborne |= state.Movement.IsGrounded == false;

                if (hasJustLanded)
                    landingTick = tick;

                SetTick(tick);
                _systems.Execute();

                foreach (GameEntity request in damageRequests.GetEntities())
                {
                    damageTicks.Add(tick);
                    damagedTargets.Add(request.damageRequest.TargetNetworkId);
                    request.Destroy();
                }
            }

            Assert.That(landingTick, Is.Not.EqualTo(0u), "скачок не приземлился за время теста");
            Assert.That(caster.combatActionState.Value.DefinitionId, Is.EqualTo(LEAP_SLAM_ID), "действие кончилось раньше приземления");
            Assert.That(damageTicks, Is.EqualTo(new List<uint> { landingTick }));
            Assert.That(damagedTargets, Is.EqualTo(new List<uint> { TARGET_ID }), "удар при приземлении задел не того");
        }

        /// <remarks>Владелец показывает свои снаряды сразу, а тика события не знает — такой снаряд остался бы без предсказания.</remarks>
        [Test]
        public void Validator_RejectsAProjectileLaunchedOnAnEvent()
        {
            ProjectileDefinition projectile = ProjectileDefinition.Create(PROJECTILE_ID, PROJECTILE_SPEED, PROJECTILE_GRAVITY, PROJECTILE_RADIUS);
            ActionInstructionData throwOnLanding = new ActionInstructionData(
                new EventActionTriggerData(ActionEvent.Landed),
                new SelfCombatTargetingData(),
                new SpawnProjectileCombatEffectData(projectile)
            );
            CombatActionDefinition action = CombatActionDefinition.Create(ACTION_ID, throwOnLanding);
            CombatCatalogKnownIds knownIds = new CombatCatalogKnownIds(
                new HashSet<ushort>(),
                new HashSet<ushort>(),
                new HashSet<ushort>(),
                new HashSet<ushort> { PROJECTILE_ID },
                new HashSet<ushort>(),
                new HashSet<ushort>(),
                new HashSet<ushort> { ACTION_ID }
            );
            List<string> errors = new List<string>();

            CombatActionValidator.Validate(action, "Test", knownIds, errors);

            Assert.That(string.Join(ERROR_SEPARATOR, errors), Does.Contain("снаряд по событию"));

            Object.DestroyImmediate(action);
            Object.DestroyImmediate(projectile);
        }

        private static ActionInstructionData LandingSlam()
        {
            return new ActionInstructionData(
                new EventActionTriggerData(ActionEvent.Landed),
                new RadialAroundSelfCombatTargetingData(SLAM_RADIUS),
                new DamageCombatEffectData(DAMAGE, DamageTypeDefinition.Create(PHYSICAL_DAMAGE_TYPE_ID))
            );
        }

        private static ActionInstructionData HealOnHit()
        {
            return new ActionInstructionData(
                new EventActionTriggerData(ActionEvent.HitTarget),
                new SelfCombatTargetingData(),
                new HealCombatEffectData(HEAL)
            );
        }

        private static ActionInstructionData CutForTheWholeActivePhase()
        {
            return new ActionInstructionData(
                new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                new StrikeVolumeCombatTargetingData(ForwardSector()),
                new DamageCombatEffectData(DAMAGE, DamageTypeDefinition.Create(PHYSICAL_DAMAGE_TYPE_ID))
            );
        }

        private static bool AlwaysGrounded(uint tick)
        {
            return true;
        }

        private static bool IsGroundedByFlightSchedule(uint tick)
        {
            bool isInFirstFlight = tick >= FIRST_TAKEOFF_TICK && tick < FIRST_LANDING_TICK;
            bool isInSecondFlight = tick >= SECOND_TAKEOFF_TICK && tick < SECOND_LANDING_TICK;

            return isInFirstFlight == false && isInSecondFlight == false;
        }

        private static bool IsGroundedByLateLandingSchedule(uint tick)
        {
            bool isInFlight = tick >= LATE_TAKEOFF_TICK && tick < LATE_LANDING_TICK;

            return isInFlight == false;
        }

        private CombatActionDefinition UseAction(params ActionInstructionData[] instructions)
        {
            CombatActionDefinition action = CombatActionDefinition.Create(ACTION_ID, instructions)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS);

            _catalog.ApplyDefinitionsForAuthoring(
                new CombatCatalogData(null, null, null, null, null, null)
                    .WithActions(action)
            );
            CreateSystems(new EmptyWorld());

            return action;
        }

        /// <summary>Скачок с уроном при приземлении: своего урона на старте у него нет, только толчок и событие.</summary>
        private AbilitySlots UseLeapSlam()
        {
            ActionInstructionData slamOnLanding = new ActionInstructionData(
                new EventActionTriggerData(ActionEvent.Landed),
                new RadialAroundSelfCombatTargetingData(LEAP_SLAM_RADIUS),
                new DamageCombatEffectData(DAMAGE, DamageTypeDefinition.Create(PHYSICAL_DAMAGE_TYPE_ID))
            );
            AbilityDefinition leapSlam = AbilityDefinition.Create(LEAP_SLAM_ID, new SelfCombatTargetingData())
                .WithCooldownTicks(LEAP_COOLDOWN_TICKS)
                .WithMaxCharges(1)
                .WithWindupTicks(0)
                .WithActiveTicks(1)
                .WithRecoveryTicks(LEAP_RECOVERY_TICKS)
                .WithInstructions(slamOnLanding)
                .WithSelfImpulse(new AbilitySelfImpulse(LEAP_SPEED, LEAP_LIFT_SHARE));

            _catalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(new[] { leapSlam }, null, null, null, null, null));
            CreateSystems(new FloorWorld());

            return AbilitySlots.FromCatalog(_catalog.Definitions, LEAP_SLAM_ID, 0, 0);
        }

        private void CreateSystems(IWorld world)
        {
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_contexts));
            _systems.Add(new TrackActionGroundContactSystem(_contexts));
            _systems.Add(new FireActionInstructionsSystem(_contexts, world, _catalog));
            _systems.Add(new DestroyExpiredActionHitRecordsSystem(_contexts));
            _systems.Initialize();
        }

        /// <summary>Гоняет системы от старта действия до его конца с запасом и отдаёт тики, в которые появились запросы.</summary>
        /// <remarks>Опору перед каждым тиком ставит расписание; запросы снимаются после тика, как их снял бы cleanup.</remarks>
        private List<uint> RunWholeAction(IMatcher<GameEntity> requestMatcher, GameEntity actor, System.Func<uint, bool> isGroundedAt)
        {
            List<uint> firedTicks = new List<uint>();
            IGroup<GameEntity> requests = _contexts.game.GetGroup(requestMatcher);
            uint lastTick = ACTION_STARTED_AT_TICK + WINDUP_TICKS + ACTIVE_TICKS + RECOVERY_TICKS + TICKS_AFTER_ACTION;
            uint actionEndTick = ACTION_STARTED_AT_TICK + WINDUP_TICKS + ACTIVE_TICKS + RECOVERY_TICKS;

            for (uint tick = ACTION_STARTED_AT_TICK; tick <= lastTick; tick++)
            {
                if (tick == actionEndTick)
                    actor.ReplaceCombatActionState(CombatActionStateMachine.Idle);

                actor.isGrounded = isGroundedAt(tick);
                SetTick(tick);
                _systems.Execute();

                for (int request = 0; request < requests.count; request++)
                    firedTicks.Add(tick);

                foreach (GameEntity entity in requests.GetEntities())
                    entity.Destroy();
            }

            return firedTicks;
        }

        /// <remarks>Команды у исполнителя нет — он живёт в тике сервера, как будущий моб.</remarks>
        private GameEntity CreateActor()
        {
            GameEntity actor = _contexts.game.CreateEntity();
            actor.AddNetworkId(ACTOR_ID);
            actor.AddPosition(new float3(0.5f, 0f, 0.5f));
            actor.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            actor.AddHealth(FULL_HEALTH, FULL_HEALTH);
            actor.AddCombatStatuses(default(CombatStatusBuffer));
            actor.AddCombatActionState(
                new CombatActionState
                {
                    DefinitionId = ACTION_ID,
                    PhaseIndex = (byte)CombatActionPhase.Windup,
                    ActionStartedAtTick = ACTION_STARTED_AT_TICK,
                    PhaseStartedAtTick = ACTION_STARTED_AT_TICK,
                    ActionInstanceId = ACTION_INSTANCE_ID,
                    ClaimedTick = ACTION_STARTED_AT_TICK
                }
            );
            actor.isGrounded = true;

            return actor;
        }

        private GameEntity CreateTarget()
        {
            return CreateTarget(new float3(0.5f, 0f, 1.5f));
        }

        private GameEntity CreateTarget(float3 position)
        {
            GameEntity target = _contexts.game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(position);
            target.AddCapsuleShape(BODY_RADIUS, BODY_HEIGHT);
            target.AddHealth(FULL_HEALTH, FULL_HEALTH);
            target.AddCombatStatuses(default(CombatStatusBuffer));
            target.isGrounded = true;

            return target;
        }

        /// <summary>Кладёт в сущность то же, что кладёт мост после шага владельца.</summary>
        private static void WriteOwnerState(GameEntity entity, PlayerSimulationState state, InputCommand input)
        {
            entity.ReplaceInput(input);
            entity.ReplacePosition(state.Movement.Position);
            entity.ReplaceCombatActionState(state.Action);
            entity.isGrounded = state.Movement.IsGrounded;
        }

        private PlayerSimulationState Step(PlayerSimulationState state, InputCommand input, IWorld world, AbilitySlots slots)
        {
            MovementBody body = new MovementBody
            {
                Radius = BODY_RADIUS,
                Height = BODY_HEIGHT,
                Speed = BASE_MOVE_SPEED,
                JumpSpeed = JUMP_SPEED
            };

            return PlayerSimulationStep.Execute(
                state,
                input,
                body,
                world,
                _movementSettings,
                DodgeDefinition.Default,
                null,
                null,
                slots
            );
        }

        private static PlayerSimulationState GroundedState()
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
                MoveSpeed = BASE_MOVE_SPEED
            };
        }

        private static InputCommand PressFirstAbility(uint tick)
        {
            return new InputCommand(
                tick,
                float2.zero,
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.AbilityOne,
                byte.MinValue,
                1,
                tick
            );
        }

        private static InputCommand Idle(uint tick)
        {
            return new InputCommand(tick, float2.zero, 0f, 0f, false);
        }

        private static CombatHitShapeDefinition ForwardSector()
        {
            return new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                STRIKE_REACH,
                BODY_HEIGHT,
                STRIKE_HALF_ANGLE_DEGREES,
                WHOLE_BODY_ZONE,
                NEUTRAL_MULTIPLIER
            );
        }

        private void SetTick(uint tick)
        {
            if (_contexts.game.hasSimulationTick)
                _contexts.game.ReplaceSimulationTick((int)tick);
            else
                _contexts.game.SetSimulationTick((int)tick);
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

        /// <summary>Бесконечный каменный пол под ступнями: скачку есть куда приземлиться.</summary>
        private sealed class FloorWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return worldPosition.y == FLOOR_LEVEL;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}
