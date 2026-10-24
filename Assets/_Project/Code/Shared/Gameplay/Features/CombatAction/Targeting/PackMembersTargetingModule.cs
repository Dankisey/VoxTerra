using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting
{
    public sealed class PackMembersTargetingModule : CombatTargetingModule<PackMembersCombatTargetingData>
    {
        private const byte HASH_TAG = 10;
        private const uint NO_PACK = 0u;
        private readonly LivingEntityFinder _livingEntityFinder;

        public PackMembersTargetingModule(LivingEntityFinder livingEntityFinderDependency)
        {
            _livingEntityFinder = livingEntityFinderDependency;
        }

        public override byte HashTag => HASH_TAG;

        protected override void Validate(PackMembersCombatTargetingData targeting, string owner, List<string> errors)
        {
        }

        protected override void WriteFields(CombatContentHashWriter writer, PackMembersCombatTargetingData targeting)
        {
        }

        protected override void Resolve(PackMembersCombatTargetingData targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
        {
            uint packId = firing.Source.hasMobPackId ? firing.Source.mobPackId.Value : NO_PACK;

            if (packId == NO_PACK)
                return;

            uint previousId = 0u;

            for (int index = 0; index < CombatRuntimeLimits.TARGET_CAPACITY; index++)
            {
                uint nextId = uint.MaxValue;
                bool hasNext = false;

                foreach (GameEntity candidate in candidates)
                {
                    if (IsMember(candidate, firing.Source, packId) == false)
                        continue;

                    uint networkId = candidate.networkId.Value;
                    bool isNext = networkId > previousId && (hasNext == false || networkId < nextId);

                    if (isNext == false)
                        continue;

                    nextId = networkId;
                    hasNext = true;
                }

                if (hasNext == false)
                    return;

                targets.TryAdd(nextId);
                previousId = nextId;
            }
        }

        private bool IsMember(GameEntity candidate, GameEntity source, uint packId)
        {
            bool isLivingOther = candidate != source && _livingEntityFinder.IsLiving(candidate);

            if (isLivingOther == false)
                return false;

            return candidate.hasNetworkId && candidate.hasMobPackId && candidate.mobPackId.Value == packId;
        }
    }
}
