namespace _Project.Code.Shared.Net.Bridges
{
    internal static class SyncedFieldWriter
    {
        public static void WriteNetworkIdIfLinked(GameEntity entity, uint networkId)
        {
            if (networkId == 0u || IsAlive(entity) == false)
                return;

            if (entity.hasNetworkId == false)
            {
                entity.AddNetworkId(networkId);

                return;
            }

            if (entity.networkId.Value != networkId)
                entity.ReplaceNetworkId(networkId);
        }

        private static bool IsAlive(GameEntity entity)
        {
            return entity != null && entity.isEnabled;
        }
    }
}
