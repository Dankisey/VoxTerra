using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    /// <summary>Единый вопрос о разрешении для снимка мозга и повторной проверки старта.</summary>
    /// <remarks>Чистое чтение данных: один расчёт используется несколькими системами.</remarks>
    public static class PackAttackPermissionRules
    {
        public static bool HasPermission(GameEntity mob)
        {
            bool hasPack = mob.hasMobPackId && mob.mobPackId.Value != MobSpawn.NO_PACK;

            if (hasPack == false)
                return true;

            bool matchesTarget = mob.hasMobTarget && mob.hasPackAttackPermission
                && mob.packAttackPermission.TargetNetworkId == mob.mobTarget.NetworkId;

            return matchesTarget;
        }
    }
}
