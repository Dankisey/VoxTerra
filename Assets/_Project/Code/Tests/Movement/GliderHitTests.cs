using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class GliderHitTests
    {
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const uint PILOT_ID = 10u;
        private const uint ATTACKER_ID = 20u;
        private const uint HIT_TICK = 100u;
        private const float DAMAGE = 5f;
        private const float HEALTH = 100f;

        private Contexts _contexts;
        private MovementSettings _movement;
        private CombatCatalog _catalog;
        private GameEntity _pilot;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public GliderHitTests()
        {
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
        }

        [SetUp]
        public void SetUp()
        {
            _movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MOVEMENT_PATH);
            _catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Assert.That(_movement, Is.Not.Null);
            Assert.That(_catalog, Is.Not.Null);
            Assert.That(_movement.Glide.HitEffects, Is.Not.Null, "Shipped glide settings need hit effects.");
            _contexts = new Contexts();
            _contexts.game.SetSimulationTick((int)HIT_TICK);
            _pilot = CreateCombatant(PILOT_ID, true);
            CreateCombatant(ATTACKER_ID, false);
        }

        [Test]
        public void DirectHitOnAnOpenGlider_StaggersThePilotOnTheNextTick()
        {
            _pilot.AddGlide(new GlideState { IsOpen = true });
            Hit(false);

            new RequestGliderHitRepliesSystem(_contexts).Execute();
            Assert.That(
                _characterCapabilityRules.IsStaggered(_pilot.combatActionState.Value), Is.False, "No stagger before the reply tick.");

            ReplyOnTheNextTick();

            Assert.That(_characterCapabilityRules.IsStaggered(_pilot.combatActionState.Value), Is.True);
            Assert.That(_contexts.game.GetGroup(GameMatcher.GliderHitReplyRequest).count, Is.Zero, "The emitter destroys the request.");
        }

        [Test]
        public void VolleyOnTheSameTick_LeavesOneRequestPerPilot()
        {
            _pilot.AddGlide(new GlideState { IsOpen = true });
            Hit(false);
            Hit(false);

            new RequestGliderHitRepliesSystem(_contexts).Execute();

            Assert.That(_contexts.game.GetGroup(GameMatcher.GliderHitReplyRequest).count, Is.EqualTo(1));
        }

        [TestCase(true, true)]
        [TestCase(false, false)]
        public void IndirectDamageOrAFoldedGlider_DoesNotStagger(bool isGliderOpen, bool isIndirect)
        {
            _pilot.AddGlide(new GlideState { IsOpen = isGliderOpen });
            Hit(isIndirect);

            new RequestGliderHitRepliesSystem(_contexts).Execute();
            ReplyOnTheNextTick();

            Assert.That(_characterCapabilityRules.IsStaggered(_pilot.combatActionState.Value), Is.False);
        }

        private void ReplyOnTheNextTick()
        {
            _contexts.game.ReplaceSimulationTick((int)HIT_TICK + 1);
            new EmitGliderHitRepliesSystem(_contexts, _catalog, _movement, combatEffectEmitterDependency: _testComposition.Get<CombatEffectEmitter>()).Execute();
            new ApplyStaggerRequestsSystem(_contexts, _catalog, staggerRulesDependency: _testComposition.Get<StaggerRules>()).Execute();
        }

        private void Hit(bool isIndirect)
        {
            GameEntity damage = _contexts.game.CreateEntity();
            damage.AddDamageRequest(PILOT_ID, ATTACKER_ID, DAMAGE, CombatSourceKind.Projectile, 1, 0, 0, HIT_TICK, 1u, isIndirect);
            damage.AddDamageApplied(DAMAGE, DAMAGE);
        }

        private GameEntity CreateCombatant(uint networkId, bool isPlayer)
        {
            GameEntity combatant = _contexts.game.CreateEntity();
            combatant.AddNetworkId(networkId);
            combatant.isPlayer = isPlayer;
            combatant.isMob = isPlayer == false;
            combatant.AddPosition(new float3(0f, 20f, networkId));
            combatant.AddHealth(HEALTH, HEALTH);
            combatant.AddCombatStatuses(default);
            combatant.AddCombatActionState(_combatActionStateMachine.Idle);

            return combatant;
        }
    }
}
