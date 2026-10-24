using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    public sealed class PackAttackPermissionRules
    {
        public bool HasPermission(GameEntity mob)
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
