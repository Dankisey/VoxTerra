using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
    /// <summary>Начинает атаку, которую решило поведение существа, и снимает запрос.</summary>
    /// <remarks>
    /// Атака — та, что задана видом; старт идёт через общую машину фаз (<see cref="MobAttackStarter"/>).
    /// Если за время между решением и стартом существо прервали, атака не начнётся, а запрос всё равно снимается.
    /// </remarks>
    public sealed class StartRequestedMobAttacksSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly MobSettings _settings;

        public StartRequestedMobAttacksSystem(Contexts contexts, MobSettings settings)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.MobAttackSelfRequest, GameMatcher.MobSpeciesId))
        {
            _game = contexts.game;
            _settings = settings;
        }

        protected override void Execute(GameEntity mob)
        {
            uint tick = (uint)_game.simulationTick.Value;
            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);

            GameEntity target = mob.hasMobTarget ? LivingEntityFinder.Find(_game, mob.mobTarget.NetworkId) : null;
            bool canAttack = species != null && target != null && PackAttackPermissionRules.HasPermission(mob) && TeamRelation.AreEnemies(mob, target);

            if (canAttack && MobAttackStarter.TryStart(mob, species.Attack, tick, mob.mobAttackSelfRequest.Yaw))
                mob.ReplaceCombatActionTarget(target.networkId.Value);

            mob.RemoveMobAttackSelfRequest();
        }
    }
}
