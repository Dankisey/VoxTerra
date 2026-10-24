using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class MobProvocationTests
    {
        private const int SEED = 20261008;
        private const int TICKS_TO_REACT = 40;
        private const int TICKS_TO_ATTACK = 90;
        private const int TICKS_TO_FORGET = 60;
        private const float FAR_AWAY = 200f;
        private const float OUTSIDER_DISTANCE = 30f;
        private readonly TeamRelation _teamRelation;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobProvocationTests()
        {
            _teamRelation = _testComposition.Get<TeamRelation>();
        }

        [Test]
        public void HitByAPackMate_IsADuelAndThePackStaysTogether()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                GameEntity victim = scene.SpawnWolf(Ground(0f, 0f), 0f);
                GameEntity offender = scene.SpawnWolf(Ground(2f, 0f), 0f);
                GameEntity bystander = scene.SpawnWolf(Ground(-2f, 0f), 0f);
                scene.RunTicks(2);
                uint packId = victim.mobPackId.Value;
                Assert.That(packId, Is.Not.Zero, "The wolves did not form a pack");
                Assert.That(_teamRelation.AreEnemies(victim, offender), Is.False);

                HitOnce(scene, victim, offender);
                bool hasVictimAttacked = false;
                bool hasBystanderAttacked = false;

                for (int tick = 0; tick < TICKS_TO_ATTACK; tick++)
                {
                    scene.RunTicks(1);
                    hasVictimAttacked |= victim.combatActionState.Value.ActionId != 0;
                    hasBystanderAttacked |= bystander.combatActionState.Value.ActionId != 0;
                }

                Assert.That(victim.mobTarget.NetworkId, Is.EqualTo(offender.networkId.Value));
                Assert.That(victim.mobTarget.IsProvoked, Is.True);
                Assert.That(hasVictimAttacked, Is.True, "The victim did not retaliate against the attacker");
                Assert.That(bystander.hasMobTarget, Is.False, "A neighbor joined the duel");
                Assert.That(hasBystanderAttacked, Is.False);

                if (offender.hasMobTarget)
                {
                    Assert.That(offender.health.Current, Is.LessThan(offender.health.Max), "The attacker is angry without being hit");
                    Assert.That(offender.mobTarget.NetworkId, Is.EqualTo(victim.networkId.Value));
                }

                Assert.That(offender.mobPackId.Value, Is.EqualTo(packId), "The duel split the pack");
                Assert.That(bystander.mobPackId.Value, Is.EqualTo(packId));
            }
        }

        [Test]
        public void HitByAnOutsider_ThePackTakesRevengeTogether()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                GameEntity victim = scene.SpawnWolf(Ground(0f, 0f), 0f);
                GameEntity second = scene.SpawnWolf(Ground(2f, 0f), 0f);
                GameEntity third = scene.SpawnWolf(Ground(-2f, 0f), 0f);

                GameEntity bat = scene.SpawnBat(Ground(0f, OUTSIDER_DISTANCE), math.PI);
                scene.RunTicks(2);
                Assert.That(bat.mobPackId.Value, Is.Not.EqualTo(victim.mobPackId.Value), "The bat shares a pack with wolves");

                HitOnce(scene, victim, bat);
                scene.RunTicks(TICKS_TO_REACT);

                foreach (GameEntity wolf in new[] { victim, second, third })
                {
                    Assert.That(wolf.hasMobTarget, Is.True, "Wolf #" + wolf.networkId.Value + " is not retaliating");
                    Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(bat.networkId.Value));
                    Assert.That(_teamRelation.AreEnemies(wolf, bat), Is.True);
                }

                Assert.That(_teamRelation.AreEnemies(bat, victim), Is.False, "The bat is angry without being hit");
            }
        }

        [Test]
        public void ForgottenOffender_KeepsItsMarkUntilAFullHeal()
        {
            using (MobTestScene scene = new MobTestScene(SEED))
            {
                GameEntity victim = scene.SpawnWolf(Ground(0f, 0f), 0f);
                GameEntity bat = scene.SpawnBat(Ground(0f, 8f), math.PI);
                scene.RunTicks(2);
                HitOnce(scene, victim, bat);
                scene.RunTicks(TICKS_TO_REACT);
                Assert.That(_teamRelation.AreEnemies(victim, bat), Is.True);

                bat.ReplacePosition(bat.position.Value + new float3(FAR_AWAY, 0f, 0f));
                scene.RunTicks(TICKS_TO_FORGET);

                Assert.That(victim.hasMobTarget, Is.False, "The attacker was not forgotten beyond chase range");
                Assert.That(_teamRelation.AreEnemies(victim, bat), Is.True, "Forgetting the target does not erase a direct hit");
                victim.ReplaceHealth(victim.health.Max, victim.health.Max);
                scene.RunTicks(1);
                Assert.That(_teamRelation.AreEnemies(victim, bat), Is.False);
            }
        }

        private float3 Ground(float x, float z)
        {
            return new float3(x + 0.5f, MobTestScene.GROUND, z + 0.5f);
        }

        private void HitOnce(MobTestScene scene, GameEntity target, GameEntity source)
        {
            GameEntity hit = scene.World.Game.CreateEntity();
            hit.AddDamageRequest(
                target.networkId.Value,
                source.networkId.Value,
                1f,
                CombatSourceKind.Action,
                (ushort)CombatActionId.CreatureAttack,
                0,
                0,
                scene.Tick + 1u,
                0u,
                false
            );
            scene.RunTicks(1);
        }
    }
}
