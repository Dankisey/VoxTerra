using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    /// <summary>Разделяет взаимную совместимость членов и направленную враждебность общей цели.</summary>
    /// <remarks>Чистое чтение переданной политики; общий расчёт используется владельцами состава, памяти и очереди.</remarks>
    public static class PackGroupRules
    {
        public static bool CanShare(GameEntity left, GameEntity right, IPackGroupRelations relations)
        {
            bool isLeftPeaceful = IsPeaceful(relations.GetRelation(left, right));
            bool isRightPeaceful = IsPeaceful(relations.GetRelation(right, left));

            return isLeftPeaceful && isRightPeaceful;
        }

        /// <remarks>
        /// Провокация делает обидчика врагом для цели и очереди, но не для состава (<see cref="CanShare"/>):
        /// ссора двух соседей по стае остаётся дуэлью, стая не делится и не мстит своему (пользователь 2026-10-08).
        /// </remarks>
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
