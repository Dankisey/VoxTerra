using _Project.Code.Editor.Mobs;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.Status.Systems;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    /// <summary>Поведение в симуляции: волколак видит честно и кусает через запрос, а не сам.</summary>
    /// <remarks>
    /// Мир — настоящее хранилище чанков с плоским полом, укус — из стартового каталога, поведение —
    /// граф меню контента. Волколак смотрит вдоль +Z.
    /// </remarks>
    [TestFixture]
    public sealed class MobBehaviourSystemsTests
    {
        private const string WOLF_BITE_NAME = "WolfBite";
        private const ushort SPECIES_ID = 1;
        private const uint START_TICK = 100u;
        private const float FACING_PLUS_Z = 0f;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = 1.9375f;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;
        private const int TICKS_TO_REACT = 40;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobBehaviourDefinition _behaviour;
        private MobSpeciesDefinition _species;
        private MobSettings _settings;
        private NetworkIdAllocator _networkIds;
        private MobEntityFactory _mobs;
        private Systems _systems;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
            _behaviour = MobBehaviourDefaults.CreateWolf(MobBehaviourDefaults.FindReturnHomeShield(_catalog.Definitions));
            _species = MobSpeciesDefinition.Create(SPECIES_ID, FindBaselineAction(WOLF_BITE_NAME));
            _species.ApplyBehaviourForAuthoring(_behaviour);
            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_species);
            _networkIds = new NetworkIdAllocator(_world.Contexts);
            _mobs = new MobEntityFactory(_world.Contexts, _networkIds, _catalog, _settings);

            MobBrain brain = new MobBrain();
            _systems = new Systems();
            _systems.Add(new ResolveCharacterCapabilitiesSystem(_world.Contexts));
            _systems.Add(new NoticeMobAttackersSystem(_world.Contexts));
            _systems.Add(new SenseMobTargetsSystem(_world.Contexts, _world, _settings, brain, _catalog));
            _systems.Add(new DecideMobBehaviourSystem(_world.Contexts, _settings, brain, new WorldSeed()));
            _systems.Add(new StartRequestedMobAttacksSystem(_world.Contexts, _settings));
            _systems.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_behaviour);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void WolfNextToAnEnemy_StartsItsBiteThroughTheRequest()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(0.5f, 1.7f);

            int ticksToBite = RunUntil(() => wolf.combatActionState.Value.ActionId == (ushort)CombatActionId.CreatureAttack);

            Assert.That(ticksToBite, Is.LessThan(TICKS_TO_REACT), "волколак так и не укусил");
            Assert.That(wolf.hasMobAttackSelfRequest, Is.False, "запрос обязан сниматься в том же тике");
        }

        [Test]
        public void EnemyInFrontInTheOpen_IsSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, 8.5f);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.True);
            Assert.That(wolf.mobSight.NetworkId, Is.EqualTo(player.networkId.Value));
        }

        [Test]
        public void EnemyBehindAWall_IsNotSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(0.5f, 8.5f);
            PlaceWallAcrossZ(4, -3, 1);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.False);
        }

        [Test]
        public void EnemyStepsOutFromBehindTheCorner_IsSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(5.5f, 8.5f);
            PlaceWallAcrossZ(4, -3, 1);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.True);
        }

        [Test]
        public void EnemyBehindTheBack_IsNotSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(0.5f, -6.5f);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.False);
        }

        [Test]
        public void EnemyWithOnlyFeetShowingUnderABeam_IsSeen()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            CreatePlayer(0.5f, 8.5f);
            int beamHeight = MovementTestWorld.FLAT_SURFACE_HEIGHT + 2;
            _world.PlaceWall(new int3(-3, beamHeight, 4), new int3(3, beamHeight, 4), BlockType.Stone);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.True, "ноги видно из-под балки — врага видно");
        }

        [Test]
        public void InvisibleEnemy_IsNotPicked()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, 4.5f);
            MakeInvisible(player);

            RunTicks(1);

            Assert.That(wolf.hasMobSight, Is.False);
        }

        [Test]
        public void EnemyHittingFromBehind_BecomesTheTarget()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, -6.5f);
            RunTicks(1);
            Assert.That(wolf.hasMobSight, Is.False, "со спины волколак не видит");

            GameEntity hit = Hit(wolf, player, isIndirect: false);
            RunTicks(1, START_TICK + 1u);
            hit.Destroy();
            RunTicks(TICKS_TO_REACT, START_TICK + 2u);

            Assert.That(wolf.hasMobTarget, Is.True, "ударившего обязан запомнить");
            Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(StateNameOf(wolf), Is.EqualTo(MobBehaviourDefaults.CHASE));
        }

        [TestCase(MobFactionRelation.Neutral)]
        [TestCase(MobFactionRelation.Friendly)]
        public void DamageFromAPeacefulFaction_DoesNotBecomeAnEnemy(MobFactionRelation relation)
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, -6.5f);
            ulong friendly = relation == MobFactionRelation.Friendly ? MobFactionRules.BitOf(MobFaction.Players) : 0UL;
            wolf.ReplaceMobFaction(MobFaction.Creatures, friendly, 0UL);
            GameEntity hit = Hit(wolf, player, isIndirect: false);
            RunTicks(1);
            hit.Destroy();
            RunTicks(TICKS_TO_REACT, START_TICK + 1u);

            Assert.That(wolf.hasMobAttackedBy, Is.False);
            Assert.That(wolf.hasMobTarget, Is.False);
        }

        [Test]
        public void IndirectDamage_DoesNotRevealAnyone()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, -6.5f);

            GameEntity hit = Hit(wolf, player, isIndirect: true);
            RunTicks(1);
            hit.Destroy();
            RunTicks(TICKS_TO_REACT, START_TICK + 1u);

            Assert.That(wolf.hasMobTarget, Is.False);
        }

        [Test]
        public void LostEnemy_IsSoughtAtItsLastPlace_ThenForgotten()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            GameEntity player = CreatePlayer(0.5f, 6.5f);
            RunTicks(TICKS_TO_REACT);
            Assert.That(StateNameOf(wolf), Is.EqualTo(MobBehaviourDefaults.CHASE));
            float3 lastSeen = player.position.Value;

            PlaceWallAcrossZ(4, -3, 1);
            float3 hidden = MovementTestWorld.GroundPosition(0.5f, 9.5f);
            player.ReplacePosition(hidden);
            uint lostAt = START_TICK + TICKS_TO_REACT;
            int trackTicks = _behaviour.TrackLostTargetTicks;
            RunTicks(trackTicks / 2, lostAt);

            Assert.That(wolf.hasMobSight, Is.False);
            Assert.That(wolf.mobMoveGoal.Point, Is.EqualTo(hidden), "только что потерянного врага ещё чует");

            uint trackOver = lostAt + (uint)trackTicks;
            RunTicks(1, trackOver);
            player.ReplacePosition(MovementTestWorld.GroundPosition(0.5f, 12.5f));
            RunTicks(TICKS_TO_REACT, trackOver + 1u);

            Assert.That(wolf.hasMobTarget, Is.True, "после чутья ещё ищет");
            Assert.That(wolf.mobMoveGoal.Point, Is.EqualTo(hidden), "после чутья ищет у последней известной точки");
            Assert.That(lastSeen, Is.Not.EqualTo(hidden));

            RunTicks(_behaviour.ForgetTargetAfterTicks, trackOver + 1u + TICKS_TO_REACT);

            Assert.That(wolf.hasMobTarget, Is.False, "давно потерянного врага забывает");
            Assert.That(StateNameOf(wolf), Is.EqualTo(MobBehaviourDefaults.IDLE).Or.EqualTo(MobBehaviourDefaults.WANDER), "забыв, успокаивается");
        }

        [Test]
        public void SelfRequests_BecomeTheShieldAndAFullHealNextTick()
        {
            GameEntity wolf = CreateWolf(0.5f, 0.5f);
            StatusDefinition shield = MobBehaviourDefaults.FindReturnHomeShield(_catalog.Definitions);
            wolf.ReplaceHealth(10f, wolf.health.Max);
            Systems effects = new Systems()
                .Add(new RequestMobStatusesAndHealsSystem(_world.Contexts))
                .Add(new ApplyStatusRequestsSystem(_world.Contexts, _catalog))
                .Add(new DispelStatusesSystem(_world.Contexts))
                .Add(new ApplyHealSystem(_world.Contexts));

            wolf.ReplaceMobStatusSelfRequest(shield.Id, 0);
            SetTick(START_TICK);
            effects.Execute();

            Assert.That(CombatInvulnerability.IsInvulnerable(wolf, _catalog.Definitions, START_TICK + 1u), Is.True, "щит не наложился");
            Assert.That(wolf.hasMobStatusSelfRequest, Is.False);

            wolf.ReplaceMobStatusSelfRequest(0, shield.Id);
            wolf.isMobFullHealSelfRequest = true;
            SetTick(START_TICK + 2u);
            effects.Execute();

            Assert.That(CombatInvulnerability.IsInvulnerable(wolf, _catalog.Definitions, START_TICK + 3u), Is.False, "щит не снялся");
            Assert.That(wolf.health.Current, Is.EqualTo(wolf.health.Max), "не вылечился до полного");
            Assert.That(wolf.isMobFullHealSelfRequest, Is.False);
        }

        private GameEntity Hit(GameEntity target, GameEntity source, bool isIndirect)
        {
            GameEntity hit = _world.Game.CreateEntity();
            hit.AddDamageRequest(
                target.networkId.Value,
                source.networkId.Value,
                1f,
                CombatSourceKind.Action,
                (ushort)CombatActionId.Katana,
                0,
                0,
                START_TICK,
                0u,
                isIndirect
            );
            hit.AddDamageApplied(1f, 1f);

            return hit;
        }

        private string StateNameOf(GameEntity mob)
        {
            return _behaviour.StateAt(mob.mobBehaviourState.StateIndex).Name;
        }

        private GameEntity CreateWolf(float x, float z)
        {
            return _mobs.Create(_species, MobSpawn.At(MovementTestWorld.GroundPosition(x, z), FACING_PLUS_Z).WithHome());
        }

        private GameEntity CreatePlayer(float x, float z)
        {
            GameEntity entity = _world.Game.CreateEntity();

            entity.AddNetworkId(_networkIds.Allocate());
            entity.isPlayer = true;
            entity.AddPosition(MovementTestWorld.GroundPosition(x, z));
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(PLAYER_RADIUS, PLAYER_HEIGHT);
            entity.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddTeamId(PLAYER_TEAM);
            entity.AddPvPEnabled(false);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        /// <summary>Стена поперёк взгляда волколака: от пола до высоты в три блока, на линии <paramref name="z"/>.</summary>
        private void PlaceWallAcrossZ(int z, int fromX, int toX)
        {
            int floor = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;

            _world.PlaceWall(new int3(fromX, floor, z), new int3(toX, floor + 2, z), BlockType.Stone);
        }

        private void MakeInvisible(GameEntity player)
        {
            foreach (StatusDefinition status in _catalog.Definitions.Statuses)
            {
                bool hidesCarrier = false;

                foreach (LastingEffectData effect in status.LastingEffects)
                    hidesCarrier |= effect is InvisibilityLastingEffectData;

                if (hidesCarrier == false)
                    continue;

                StatusApplier.Apply(player, status, player.networkId.Value, 1f, START_TICK);

                return;
            }

            Assert.Fail("в стартовом каталоге нет статуса невидимости");
        }

        private int RunUntil(System.Func<bool> isDone)
        {
            for (int ticks = 0; ticks < TICKS_TO_REACT; ticks++)
            {
                Tick(START_TICK + (uint)ticks);

                if (isDone())
                    return ticks;
            }

            return TICKS_TO_REACT;
        }

        private void RunTicks(int count, uint firstTick = START_TICK)
        {
            for (int ticks = 0; ticks < count; ticks++)
                Tick(firstTick + (uint)ticks);
        }

        private void Tick(uint tick)
        {
            SetTick(tick);
            _systems.Execute();
            _systems.Cleanup();
        }

        private void SetTick(uint tick)
        {
            GameContext game = _world.Game;

            if (game.hasSimulationTick)
                game.ReplaceSimulationTick((int)tick);
            else
                game.SetSimulationTick((int)tick);
        }

        private CombatActionDefinition FindBaselineAction(string actionName)
        {
            foreach (CombatActionDefinition action in _catalog.Definitions.Actions)
            {
                if (action != null && action.name == actionName)
                    return action;
            }

            Assert.Fail("в стартовом каталоге нет действия " + actionName);

            return null;
        }
    }
}
