using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Tests.AI;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class TrollRoarTests
    {
        private const int SEED = 71;
        private const int BUDGET = 3;
        private const int SETTLE_TICKS = 2;
        private const int KICK_TICKS = 12;
        private const float TOLERANCE = 0.001f;
        private const float FACING_DOT = 0.99f;
        private const int LOCKED_WATCH_TICKS = 20;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly MobAttackStarter _mobAttackStarter;
        private readonly MovementStep _movementStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        public TrollRoarTests()
        {
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _mobAttackStarter = _testComposition.Get<MobAttackStarter>();
            _movementStep = _testComposition.Get<MovementStep>();
        }

        [Test]
        public void RoarStartingWithItsBackToTheEnemy_TurnsDuringPreparationWithoutWalking_ThenKeepsItsCourse()
        {
            using (MobTestScene scene = new MobTestScene(SEED, usesProjectCombat: true))
            {
                float3 feet = new float3(0.5f, MobTestScene.GROUND, 0.5f);
                GameEntity troll = scene.SpawnTroll(feet, math.PI);
                scene.RunTicks(SETTLE_TICKS);
                GameEntity player = scene.SpawnDurablePlayer(feet + new float3(0f, 0f, 5f));
                Freeze(troll);
                troll.ReplaceMobLookGoal(player.position.Value, false);
                troll.ReplaceCombatActionTarget(player.networkId.Value);
                CombatActionDefinition roar = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_ROAR);

                Assert.That(_mobAttackStarter.TryStart(troll, roar, scene.Tick, 0f), Is.True);
                float3 start = troll.position.Value;
                float3 forward = math.mul(troll.rotation.Value, new float3(0f, 0f, 1f));
                Assert.That(forward.z, Is.LessThan(0f), "Roar starts on the old heading without an instant turn");

                scene.RunTicks(roar.WindupTicks + 1);
                forward = math.mul(troll.rotation.Value, new float3(0f, 0f, 1f));

                Assert.That(forward.z, Is.GreaterThan(FACING_DOT), "Faces the enemy by the wave");
                Assert.That(math.distance(troll.position.Value.xz, start.xz), Is.LessThan(TOLERANCE), "Only turns during preparation; does not move");
                float yaw = _movementStep.YawOf(troll.rotation.Value);
                player.ReplacePosition(feet + new float3(5f, 0f, 0f));
                troll.ReplaceMobLookGoal(player.position.Value, false);
                scene.RunTicks(LOCKED_WATCH_TICKS);

                Assert.That(
                    _movementStep.YawOf(troll.rotation.Value), Is.EqualTo(yaw).Within(TOLERANCE), "Roar itself no longer changes heading");
            }
        }

        [Test]
        public void Roar_PushesOnlyNearbyEnemiesWithoutDamage_AndBuffsItsWholePackForTheStatusLifetime()
        {
            using (MobTestScene scene = new MobTestScene(SEED, usesProjectCombat: true))
            {
                uint camp = scene.CreateCamp(BUDGET);
                uint otherCamp = scene.CreateCamp(BUDGET);
                float ground = MobTestScene.GROUND;
                GameEntity troll = scene.SpawnCampTroll(new float3(0f, ground, 0f), 0f, camp);
                GameEntity goblin = scene.SpawnCampGoblin(new float3(0f, ground, 24f), math.PI, camp);
                GameEntity foreign = scene.SpawnCampGoblin(new float3(0f, ground, 28f), math.PI, otherCamp);
                scene.RunTicks(SETTLE_TICKS);
                Freeze(troll);
                Freeze(goblin);
                Freeze(foreign);
                GameEntity nearby = scene.SpawnDurablePlayer(new float3(0f, ground, 2.5f));
                GameEntity distant = scene.SpawnDurablePlayer(new float3(0f, ground, -5f));
                float nearbyHealth = nearby.health.Current;
                float distantHealth = distant.health.Current;
                float speed = goblin.moveSpeed.Value;
                float damage = goblin.combatStats.Value.ValueOf(CombatStatKind.DamageDealt);
                CombatActionDefinition roar = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_ROAR);
                StatusDefinition rally = _contentFinder.LoadGameplayAssets().CombatCatalog.Definitions.StatusById(CombatContentIds.Statuses.GOBLIN_RALLY);
                troll.ReplaceCombatActionTarget(nearby.networkId.Value);

                Assert.That(_mobAttackStarter.TryStart(troll, roar, scene.Tick, 0f), Is.True);
                scene.RunTicks(roar.WindupTicks + 1);

                Assert.That(nearby.hasPendingImpulse, Is.True, "Wave leaves impulse for the player step");
                Assert.That(nearby.pendingImpulse.Value.z, Is.GreaterThan(0f), "Outward from the troll");
                Assert.That(distant.hasPendingImpulse, Is.False, "Wave does not push outside its boundary");
                Assert.That(nearby.health.Current, Is.EqualTo(nearbyHealth), "Roar deals no damage");
                Assert.That(distant.health.Current, Is.EqualTo(distantHealth));
                Assert.That(goblin.moveSpeed.Value, Is.EqualTo(speed * 1.2f).Within(TOLERANCE), "Allied goblin is buffed even at a distance");
                Assert.That(goblin.combatStats.Value.ValueOf(CombatStatKind.DamageDealt), Is.EqualTo(damage * 1.25f).Within(TOLERANCE));
                Assert.That(foreign.combatStatuses.Value.Count, Is.Zero, "Other pack receives no buff");
                Assert.That(troll.combatStatuses.Value.Count, Is.Zero, "Troll does not buff itself");
                scene.RunTicks(rally.DurationTicks + 1);

                Assert.That(goblin.combatStatuses.Value.Count, Is.Zero);
                Assert.That(goblin.moveSpeed.Value, Is.EqualTo(speed).Within(TOLERANCE));
                Assert.That(goblin.combatStats.Value.ValueOf(CombatStatKind.DamageDealt), Is.EqualTo(damage).Within(TOLERANCE));
            }
        }

        [Test]
        public void KickDuringTheRoar_DoesNotInterruptItsWindup_AndTheRallyStillFires()
        {
            using (MobTestScene scene = new MobTestScene(SEED, usesProjectCombat: true))
            {
                uint camp = scene.CreateCamp(BUDGET);
                float ground = MobTestScene.GROUND;
                GameEntity troll = scene.SpawnCampTroll(new float3(0f, ground, 0f), 0f, camp);
                GameEntity goblin = scene.SpawnCampGoblin(new float3(0f, ground, 24f), math.PI, camp);
                scene.RunTicks(SETTLE_TICKS);
                Freeze(troll);
                Freeze(goblin);
                GameEntity player = scene.SpawnDurablePlayer(new float3(0f, ground, 5f));
                CombatActionDefinition roar = _contentFinder.FindAction(CombatContentIds.Actions.Creatures.TROLL_ROAR);
                troll.ReplaceCombatActionTarget(player.networkId.Value);
                Assert.That(_mobAttackStarter.TryStart(troll, roar, scene.Tick, 0f), Is.True);
                uint instance = troll.combatActionState.Value.ActionInstanceId;
                scene.World.Game.CreateEntity().AddStaggerRequest(troll.networkId.Value, player.networkId.Value, KICK_TICKS);
                scene.RunTicks(1);

                Assert.That(troll.combatActionState.Value.ActionInstanceId, Is.EqualTo(instance));
                Assert.That(_characterCapabilityRules.IsStaggered(troll.combatActionState.Value), Is.False);
                scene.RunTicks(roar.WindupTicks);
                Assert.That(goblin.combatStatuses.Value.Count, Is.EqualTo(1));
            }
        }

        private void Freeze(GameEntity mob)
        {
            mob.ReplaceMobBehaviourState(mob.mobBehaviourState.StateIndex, mob.mobBehaviourState.EnteredAtTick, uint.MaxValue);

            if (mob.hasMobMoveGoal)
                mob.RemoveMobMoveGoal();
        }
    }
}
