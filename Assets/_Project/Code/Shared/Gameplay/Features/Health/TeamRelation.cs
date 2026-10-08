using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Сторону моба определяют фракции, сторону двух игроков — их отдельные команды PvP.</summary>
    /// <remarks>
    /// Фильтр PvP считает край наоборот — без команды урон между игроками блокируется. Там умолчание
    /// «не бить, пока непонятно», здесь — «не считать союзником того, про кого ничего не известно».
    /// </remarks>
    public static class TeamRelation
    {
        public static bool AreAllies(GameEntity left, GameEntity right)
        {
            if (left == null || right == null)
                return false;

            if (left == right)
                return true;

            bool isBetweenPlayers = left.isPlayer && right.isPlayer;

            if (isBetweenPlayers == false && MobFactionRules.TryGetRelation(left, right, out MobFactionRelation relation))
                return relation == MobFactionRelation.Friendly;

            return left.hasTeamId && right.hasTeamId && AreAllies(left.teamId.Value, right.teamId.Value);
        }

        /// <summary>Враги по сторонам или по провокации: существо мстит нейтралу, который его ударил.</summary>
        public static bool AreEnemies(GameEntity source, GameEntity target)
        {
            if (source == target)
                return false;

            if (MobProvocation.IsProvokedBy(source, target))
                return true;

            return AreEnemiesBySide(source, target);
        }

        /// <summary>Враги только по сторонам — фракциям мобов или командам PvP, без провокации.</summary>
        public static bool AreEnemiesBySide(GameEntity source, GameEntity target)
        {
            if (source == target)
                return false;

            bool isBetweenPlayers = source != null && target != null && source.isPlayer && target.isPlayer;

            if (isBetweenPlayers == false && MobFactionRules.TryGetRelation(source, target, out MobFactionRelation relation))
                return relation == MobFactionRelation.Hostile;

            return AreAllies(source, target) == false;
        }

        /// <summary>Та же проверка для тех, кто знает команды из полей моста, а не из сущностей.</summary>
        public static bool AreAllies(byte leftTeam, byte rightTeam)
        {
            return leftTeam == rightTeam;
        }

        public static bool Matches(GameEntity source, GameEntity candidate, CombatTargetSide side)
        {
            if (side == CombatTargetSide.Everyone)
                return true;

            return side == CombatTargetSide.Allies ? AreAllies(source, candidate) : AreEnemies(source, candidate);
        }
    }
}
