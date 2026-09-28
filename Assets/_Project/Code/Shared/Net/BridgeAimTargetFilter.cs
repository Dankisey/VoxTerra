using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Health;
using FishNet.Managing.Object;
using FishNet.Object;

namespace _Project.Code.Shared.Net
{
    /// <summary>Отвечает шагу владельца, годится ли игрок под перекрестием в цель способности.</summary>
    /// <remarks>
    /// Команды берутся из полей мостов, а не из <c>TeamId</c> сущностей: у зеркал клиента
    /// <c>TeamId</c> не синхронизируется, и клиент с сервером разошлись бы в том, стартовала ли
    /// метка. Поля моста одни на обе стороны: их пишет сервер, а зритель читает. Союзник — та же
    /// команда, и это то же правило, что <c>TeamRelation</c> считает по сущностям на сервере.
    /// </remarks>
    public sealed class BridgeAimTargetFilter : IAimTargetFilter
    {
        private readonly PlayerNetworkBridge _owner;

        public BridgeAimTargetFilter(PlayerNetworkBridge owner)
        {
            _owner = owner;
        }

        public bool Accepts(uint targetNetworkId, CombatTargetSide side)
        {
            if (TryFindLivingOther(targetNetworkId, out PlayerNetworkBridge target) == false)
                return false;

            bool areAllies = AreAllies(target);

            if (areAllies)
                return side != CombatTargetSide.Enemies;

            if (side == CombatTargetSide.Allies)
                return false;

            return IsMutualPvP(target);
        }

        /// <remarks>Чужой игрок без взаимного PvP целью не считается — то же правило, что <c>PlayerInteraction</c>.</remarks>
        private bool IsMutualPvP(PlayerNetworkBridge target)
        {
            bool hasOwnTeam = _owner.TryGetTeam(out _, out bool isOwnPvPEnabled);
            bool hasTargetTeam = target.TryGetTeam(out _, out bool isTargetPvPEnabled);

            return hasOwnTeam && hasTargetTeam && PlayerInteraction.IsMutualPvP(isOwnPvPEnabled, isTargetPvPEnabled);
        }

        private bool AreAllies(PlayerNetworkBridge target)
        {
            bool hasOwnTeam = _owner.TryGetTeam(out byte ownTeam, out _);
            bool hasTargetTeam = target.TryGetTeam(out byte targetTeam, out _);

            return hasOwnTeam && hasTargetTeam && TeamRelation.AreAllies(ownTeam, targetTeam);
        }

        /// <remarks>
        /// Перебор всех заспавненных объектов, а не словарь по номеру: спрашивают это только
        /// на старте таргетной способности, а игроков в сессии единицы и десятки.
        /// </remarks>
        private bool TryFindLivingOther(uint networkId, out PlayerNetworkBridge found)
        {
            found = null;

            foreach (NetworkObject networkObject in SpawnedObjects().Spawned.Values)
            {
                PlayerNetworkBridge bridge = BridgeOf(networkObject);
                bool isWanted = bridge != null && bridge.NetworkId == networkId;

                if (isWanted == false)
                    continue;

                bool isLivingOther = bridge != _owner && bridge.IsDead == false;
                found = isLivingOther ? bridge : null;

                return isLivingOther;
            }

            return false;
        }

        private static PlayerNetworkBridge BridgeOf(NetworkObject networkObject)
        {
            if (networkObject == null)
                return null;

            return networkObject.TryGetComponent(out PlayerNetworkBridge bridge) ? bridge : null;
        }

        /// <remarks>На хосте объекты сервера и клиента одни и те же, а шаг сервера обязан смотреть в свои.</remarks>
        private ManagedObjects SpawnedObjects()
        {
            if (_owner.IsServerInitialized)
                return _owner.NetworkManager.ServerManager.Objects;

            return _owner.NetworkManager.ClientManager.Objects;
        }
    }
}
