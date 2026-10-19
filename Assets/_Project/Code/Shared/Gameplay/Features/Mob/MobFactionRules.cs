namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <remarks>Чистые правила общие для серверного поведения и клиентского подбора целей.</remarks>
    public static class MobFactionRules
    {
        public static MobFaction FactionOf(GameEntity entity)
        {
            if (entity == null || entity.isEnabled == false)
                return MobFaction.None;

            if (entity.isPlayer)
                return MobFaction.Players;

            return entity.hasMobFaction ? entity.mobFaction.Value : MobFaction.None;
        }

        /// <summary>Другое существо той же известной фракции; игроки и сам источник сюда не входят.</summary>
        public static bool AreSameFaction(GameEntity source, GameEntity candidate)
        {
            bool areOtherCreatures = source != null && candidate != null && source != candidate
                && source.isPlayer == false && candidate.isPlayer == false;

            if (areOtherCreatures == false)
                return false;

            MobFaction faction = FactionOf(source);

            return IsKnown(faction) && FactionOf(candidate) == faction;
        }

        public static MobFactionRelation GetRelation(GameEntity source, GameEntity target)
        {
            return TryGetRelation(source, target, out MobFactionRelation relation) ? relation : MobFactionRelation.Hostile;
        }

        public static bool TryGetRelation(GameEntity source, GameEntity target, out MobFactionRelation relation)
        {
            relation = MobFactionRelation.Neutral;
            MobFaction sourceFaction = FactionOf(source);
            MobFaction targetFaction = FactionOf(target);
            bool haveKnownFactions = IsKnown(sourceFaction) && IsKnown(targetFaction);

            if (haveKnownFactions == false)
                return false;

            if (source.isPlayer && target.isPlayer)
                return true;

            GameEntity owner = source.isPlayer ? target : source;
            MobFaction otherFaction = source.isPlayer ? MobFaction.Players : targetFaction;

            if (owner.hasMobFaction == false)
                return false;

            relation = RelationFromMasks(otherFaction, owner.mobFaction.FriendlyFactions, owner.mobFaction.HostileFactions);

            return true;
        }

        public static MobFactionRelation RelationFromMasks(MobFaction faction, ulong friendlyFactions, ulong hostileFactions)
        {
            if (IsKnown(faction) == false)
                return MobFactionRelation.Hostile;

            ulong factionBit = BitOf(faction);

            if ((hostileFactions & factionBit) != 0)
                return MobFactionRelation.Hostile;

            return (friendlyFactions & factionBit) != 0 ? MobFactionRelation.Friendly : MobFactionRelation.Neutral;
        }

        public static ulong BitOf(MobFaction faction)
        {
            return IsKnown(faction) ? 1UL << (int)faction : 0UL;
        }

        public static bool IsKnown(MobFaction faction)
        {
            return faction == MobFaction.Players || faction == MobFaction.Creatures || faction == MobFaction.Wildlife;
        }

        public static bool IsKnownRelation(MobFactionRelation relation)
        {
            return relation == MobFactionRelation.Neutral || relation == MobFactionRelation.Friendly || relation == MobFactionRelation.Hostile;
        }
    }
}
