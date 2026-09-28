using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class PlayerInteractionTests
    {
        private const uint CASTER = 1u;
        private const uint OTHER = 2u;
        private const byte CASTER_TEAM = 1;
        private const byte OTHER_TEAM = 2;
        private const float PUSH_FORCE = 8f;
        private const float HEAL_AMOUNT = 10f;

        private Contexts _contexts;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
        }

        [TearDown]
        public void TearDown()
        {
            _contexts.Reset();
        }

        [Test]
        public void KickOnAnEnemyPlayer_WithoutMutualPvP_DoesNothing()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: true);
            CreatePlayer(OTHER, OTHER_TEAM, isPvPEnabled: false);

            Emit(new KnockbackCombatEffectData(PUSH_FORCE), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.KnockbackRequest).count, Is.EqualTo(0));
        }

        [Test]
        public void KickOnAnEnemyPlayer_WithMutualPvP_Pushes()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: true);
            CreatePlayer(OTHER, OTHER_TEAM, isPvPEnabled: true);

            Emit(new KnockbackCombatEffectData(PUSH_FORCE), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.KnockbackRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void HelpForAnAllyPlayer_WithoutPvP_StillLands()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: false);
            CreatePlayer(OTHER, CASTER_TEAM, isPvPEnabled: false);

            Emit(new HealCombatEffectData(HEAL_AMOUNT), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.HealRequest).count, Is.EqualTo(1));
        }

        [Test]
        public void KickOnANonPlayer_IgnoresPvP()
        {
            CreatePlayer(CASTER, CASTER_TEAM, isPvPEnabled: false);
            GameEntity creature = _contexts.game.CreateEntity();
            creature.AddNetworkId(OTHER);
            creature.AddTeamId(OTHER_TEAM);

            Emit(new KnockbackCombatEffectData(PUSH_FORCE), OTHER);

            Assert.That(_contexts.game.GetGroup(GameMatcher.KnockbackRequest).count, Is.EqualTo(1));
        }

        private void CreatePlayer(uint networkId, byte teamId, bool isPvPEnabled)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.isPlayer = true;
            entity.AddNetworkId(networkId);
            entity.AddTeamId(teamId);
            entity.AddPvPEnabled(isPvPEnabled);
        }

        private void Emit(CombatEffectData effect, uint targetNetworkId)
        {
            CombatEffectContext context = new CombatEffectContext(
                CASTER,
                CombatSourceKind.Ability,
                1,
                1u,
                10u,
                1f,
                float3.zero,
                new float3(0f, 0f, 1f)
            );

            CombatEffectEmitter.Emit(_contexts.game, new List<CombatEffectData> { effect }, context, targetNetworkId);
        }
    }
}
