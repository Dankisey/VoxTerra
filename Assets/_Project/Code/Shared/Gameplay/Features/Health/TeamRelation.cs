using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Союзники — одинаковый <c>TeamId</c>; сущность без команды не союзник никому.</summary>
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

            return left.hasTeamId && right.hasTeamId && AreAllies(left.teamId.Value, right.teamId.Value);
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

            bool areAllies = AreAllies(source, candidate);

            return side == CombatTargetSide.Allies ? areAllies : areAllies == false;
        }
    }
}
