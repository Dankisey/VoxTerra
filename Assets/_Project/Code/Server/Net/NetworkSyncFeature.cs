using _Project.Code.Server.Net.Systems;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Server.Net
{
    /// <summary>
    /// Слой синхронизации сервера: раскладывает результат симуляции по сетевым объектам.
    /// Регистрируется в раннере последней — после всех фич, которые меняют состояние.
    /// </summary>
    public sealed class NetworkSyncFeature : Feature
    {
        public NetworkSyncFeature(SystemsFactory systems) : base(nameof(NetworkSyncFeature))
        {
            Add(systems.Get<WriteEntityStateToTransformSystem>());
            Add(systems.Get<WriteEntityStateToBridgeSystem>());
            Add(systems.Get<SynchronizeProjectileVisualsSystem>());
            Add(systems.Get<SynchronizeZoneVisualsSystem>());
            Add(systems.Get<SynchronizeCombatFeedbackSystem>());
        }
    }
}
