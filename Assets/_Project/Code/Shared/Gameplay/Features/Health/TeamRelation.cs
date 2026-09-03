using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Кто кому союзник и кого при таком отношении берёт способность.</summary>
    /// <remarks>
    /// Отношение выводится только из команды: одинаковый <c>TeamId</c> — союзники, разный —
    /// враги. Сущность без команды не союзник никому, поэтому моб для игрока всегда враг,
    /// а лечащая способность его не задевает.
    ///
    /// <b>Фильтр урона по PvP считает край иначе, и это сознательно.</b> Там отсутствие
    /// команды у любой из сторон блокирует урон между игроками: не бить, пока непонятно, —
    /// безопасное умолчание для авторитета. Здесь же речь о выборе целей, и умолчание
    /// обратное: не считать союзником того, про кого ничего не известно.
    /// </remarks>
    public static class TeamRelation
    {
        public static bool AreAllies(GameEntity left, GameEntity right)
        {
            if (left == null || right == null)
                return false;

            if (left == right)
                return true;

            return left.hasTeamId && right.hasTeamId && left.teamId.Value == right.teamId.Value;
        }

        /// <summary>Подходит ли кандидат под сторону, которую выбирает способность.</summary>
        public static bool Matches(GameEntity source, GameEntity candidate, CombatTargetSide side)
        {
            if (side == CombatTargetSide.Everyone)
                return true;

            bool areAllies = AreAllies(source, candidate);

            return side == CombatTargetSide.Allies ? areAllies : areAllies == false;
        }
    }
}
