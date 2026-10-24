using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class ActionTargetResolver
    {
        private readonly CombatTargetingContext _context;

        public ActionTargetResolver(GameContext game, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _context = new CombatTargetingContext(game, world, catalog, history);
        }

        public AbilityTargetBuffer Resolve(in ActionFiring firing, List<GameEntity> candidates)
        {
            CombatTargetingData targeting = firing.Instruction.Targeting;
            CombatTargetingModule module = null;
            bool hasModule = targeting != null && CombatTargetingModules.Default.TryGet(targeting.GetType(), out module);

            if (hasModule == false)
            {
                Debug.LogError("No supported targeting is set for target selection");

                return default;
            }

            AbilityTargetBuffer targets = default;
            targets.Point = firing.SourceFeet;
            targets.Direction = LookDirection.Of(firing.Action.LockedYaw, firing.Command.Pitch);
            module.Resolve(targeting, firing, _context, candidates, ref targets);

            return targets;
        }
    }
}
