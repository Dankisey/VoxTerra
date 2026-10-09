using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    /// <summary>Провокация: нейтрал, попавший в существо, — его враг, пока оно его помнит.</summary>
    /// <remarks>
    /// Решение пользователя 2026-10-08. Чужого обидчика мстит вся стая ударенного; сосед по стае — дуэль
    /// один на один, остальные не вмешиваются и стая не делится. Волки и мыши тестовой сцены — одна фракция
    /// Creatures, внутри неё нейтральны.
    /// </remarks>
    [TestFixture]
    public sealed class MobProvocationTests
    {
        private const int SEED = 20261008;
        private const int TICKS_TO_REACT = 40;
        private const int TICKS_TO_ATTACK = 90;
        private const int TICKS_TO_FORGET = 60;
        private const float FAR_AWAY = 200f;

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
                Assert.That(packId, Is.Not.Zero, "волки не собрались в стаю");
                Assert.That(TeamRelation.AreEnemies(victim, offender), Is.False);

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
                Assert.That(hasVictimAttacked, Is.True, "ударенный не ответил обидчику");
                Assert.That(bystander.hasMobTarget, Is.False, "сосед вмешался в дуэль");
                Assert.That(hasBystanderAttacked, Is.False);

                // Ответный укус провоцирует обидчика так же, один на один: злиться можно только на укусившего.
                if (offender.hasMobTarget)
                {
                    Assert.That(offender.health.Current, Is.LessThan(offender.health.Max), "обидчик злится, хотя его не били");
                    Assert.That(offender.mobTarget.NetworkId, Is.EqualTo(victim.networkId.Value));
                }

                Assert.That(offender.mobPackId.Value, Is.EqualTo(packId), "стая разделилась из-за дуэли");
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
                GameEntity bat = scene.SpawnBat(Ground(0f, 8f), math.PI);
                scene.RunTicks(2);
                Assert.That(bat.mobPackId.Value, Is.Not.EqualTo(victim.mobPackId.Value), "мышь в одной стае с волками");

                HitOnce(scene, victim, bat);
                scene.RunTicks(TICKS_TO_REACT);

                foreach (GameEntity wolf in new[] { victim, second, third })
                {
                    Assert.That(wolf.hasMobTarget, Is.True, "волк #" + wolf.networkId.Value + " не мстит");
                    Assert.That(wolf.mobTarget.NetworkId, Is.EqualTo(bat.networkId.Value));
                    Assert.That(TeamRelation.AreEnemies(wolf, bat), Is.True);
                }

                Assert.That(TeamRelation.AreEnemies(bat, victim), Is.False, "мышь злится, хотя её не били");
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
                Assert.That(TeamRelation.AreEnemies(victim, bat), Is.True);

                bat.ReplacePosition(bat.position.Value + new float3(FAR_AWAY, 0f, 0f));
                scene.RunTicks(TICKS_TO_FORGET);

                Assert.That(victim.hasMobTarget, Is.False, "дальше предела погони обидчик не забыт");
                Assert.That(TeamRelation.AreEnemies(victim, bat), Is.True, "забывание цели не стирает прямой удар");
                victim.ReplaceHealth(victim.health.Max, victim.health.Max);
                scene.RunTicks(1);
                Assert.That(TeamRelation.AreEnemies(victim, bat), Is.False);
            }
        }

        private static float3 Ground(float x, float z)
        {
            return new float3(x + 0.5f, MobTestScene.GROUND, z + 0.5f);
        }

        /// <remarks>Обычный запрос урона: его проводит и снимает здоровье тика сцены.</remarks>
        private static void HitOnce(MobTestScene scene, GameEntity target, GameEntity source)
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
