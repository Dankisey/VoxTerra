using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    public static class PackGroupRules
    {
        public static bool CanShare(GameEntity left, GameEntity right, IPackGroupRelations relations)
        {
            bool isLeftPeaceful = IsPeaceful(relations.GetRelation(left, right));
            bool isRightPeaceful = IsPeaceful(relations.GetRelation(right, left));

            return isLeftPeaceful && isRightPeaceful;
        }

        public static bool IsHostile(GameEntity source, GameEntity target, IPackGroupRelations relations)
        {
            if (MobProvocation.IsProvokedBy(source, target))
                return true;

            return relations.GetRelation(source, target) == MobFactionRelation.Hostile;
        }

        private static bool IsPeaceful(MobFactionRelation relation)
        {
            return relation == MobFactionRelation.Friendly || relation == MobFactionRelation.Neutral;
        }
    }
}
