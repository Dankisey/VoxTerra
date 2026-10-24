using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems
{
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
            int index = mob.mobAttackSelfRequest.Index;
            float yaw = mob.mobAttackSelfRequest.Yaw;
            mob.RemoveMobAttackSelfRequest();

            if (species == null)
                return;

            bool isKnownRow = index < species.Attacks.Count && index < MobSpeciesDefinition.MAX_ATTACKS;

            if (isKnownRow == false)
            {
                Debug.LogError($"Attack {index} is missing from species {species.SpeciesName} table");

                return;
            }

            MobAttackOption option = species.Attacks[index];
            MobAttackCooldownBuffer cooldowns = mob.hasMobAttackCooldowns ? mob.mobAttackCooldowns.Value : default(MobAttackCooldownBuffer);
            GameEntity target = mob.hasMobTarget ? LivingEntityFinder.Find(_game, mob.mobTarget.NetworkId) : null;
            bool canAttack = target != null
                && option.FitsCombatPhase(mob.hasMobCombatPhase ? mob.mobCombatPhase.Value : (byte)0)
                && cooldowns.IsReadyAt(index, tick)
                && PackAttackPermissionRules.HasPermission(mob)
                && TeamRelation.AreEnemies(mob, target);

            if (canAttack == false || MobAttackStarter.TryStart(mob, option.Action, tick, yaw) == false)
                return;

            mob.ReplaceCombatActionTarget(target.networkId.Value);
            byte combatPhase = mob.hasMobCombatPhase ? mob.mobCombatPhase.Value : (byte)0;
            mob.ReplaceMobAttackCooldowns(CooldownsAfterStart(species, cooldowns, index, tick, combatPhase));
        }

        private static MobAttackCooldownBuffer CooldownsAfterStart(MobSpeciesDefinition species, MobAttackCooldownBuffer cooldowns, int startedIndex, uint tick, byte combatPhase)
        {
            int rows = math.min(species.Attacks.Count, MobSpeciesDefinition.MAX_ATTACKS);

            for (int index = 0; index < rows; index++)
            {
                MobAttackOption option = species.Attacks[index];

                if (option == null)
                    continue;

                int waitTicks = index == startedIndex ? math.max(option.CooldownTicks, option.TicksAfterAnyAttack) : option.TicksAfterAnyAttack;
                float cooldownShare = combatPhase > 0 ? species.LaterPhaseCooldownShare : 1f;
                waitTicks = (int)math.ceil(waitTicks * cooldownShare);
                uint readyAtTick = math.max(cooldowns.ReadyAtTickOf(index), tick + (uint)waitTicks);
                cooldowns = cooldowns.WithReadyAtTick(index, readyAtTick);
            }

            return cooldowns;
        }
    }
}
