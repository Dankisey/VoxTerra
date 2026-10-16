namespace _Project.Code.Shared.Net.Messages
{
    public interface ICombatVisualSender
    {
        void BroadcastProjectile(ProjectileVisualMessage message);
        void CancelProjectile(ProjectileCancelMessage message);
        void RestProjectile(ProjectileRestMessage message);
        void BroadcastZone(ZoneVisualMessage message);
        void RemoveZone(ZoneRemovedMessage message);
        bool CanSendToPlayer(uint networkId);
        bool TrySendZoneSnapshot(uint networkId, ZoneVisualMessage message);
        bool TrySendProjectileRestSnapshot(uint networkId, ProjectileRestMessage message);
    }
}
