using _Project.Code.Server.Net.Systems;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Server.Net
{
    public sealed class NetworkSyncFeature : Feature
    {
        public NetworkSyncFeature(SystemsFactory systems) : base(nameof(NetworkSyncFeature))
        {
            Add(systems.Get<WriteEntityStateToTransformSystem>());
            Add(systems.Get<SynchronizeProjectileVisualsSystem>());
            Add(systems.Get<SynchronizeZoneVisualsSystem>());
            Add(systems.Get<SendLastingCombatVisualsToNewPlayersSystem>());
            Add(systems.Get<SynchronizeCombatFeedbackSystem>());
        }
    }
}
