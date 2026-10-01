using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Health;
using FishNet.Managing.Object;
using FishNet.Object;

namespace _Project.Code.Shared.Net
{
    /// <summary>Отвечает шагу владельца, годится ли тот, кто под перекрестием, — игрок или существо, — в цель способности.</summary>
    /// <remarks>
    /// Стороны берутся из полей мостов, а не из <c>TeamId</c> сущностей: у зеркал клиента
    /// <c>TeamId</c> не синхронизируется, и клиент с сервером разошлись бы в том, стартовала ли
    /// метка. Поля моста одни на обе стороны: их пишет сервер, а зритель читает. Союзник — та же
    /// команда, и это то же правило, что <c>TeamRelation</c> считает по сущностям на сервере;
    /// ляжет ли эффект на чужого, решает то же <c>PlayerInteraction</c>, что у эмиттера эффектов.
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
            bool hasOwnTeam = _owner.TryGetTeam(out byte ownTeam, out bool isOwnPvPEnabled);

            if (hasOwnTeam == false || TryFindLivingOther(targetNetworkId, out CombatParty target) == false)
                return false;

            CombatParty own = CombatParty.Player(ownTeam, isOwnPvPEnabled);
            bool areAllies = TeamRelation.AreAllies(own.TeamId, target.TeamId);

            if (areAllies)
                return side != CombatTargetSide.Enemies;

            if (side == CombatTargetSide.Allies)
                return false;

            return PlayerInteraction.CanAffect(own, target);
        }

        /// <remarks>
        /// Перебор всех заспавненных объектов, а не словарь по номеру: спрашивают это только
        /// на старте таргетной способности, а объектов в сессии единицы и десятки.
        /// </remarks>
        private bool TryFindLivingOther(uint networkId, out CombatParty party)
        {
            party = default(CombatParty);

            foreach (NetworkObject networkObject in SpawnedObjects().Spawned.Values)
            {
                if (networkObject == null)
                    continue;

                if (networkObject.TryGetComponent(out PlayerNetworkBridge player) && player.NetworkId == networkId)
                    return TryGetLivingOtherPlayer(player, out party);

                if (networkObject.TryGetComponent(out MobNetworkBridge mob) && mob.NetworkId == networkId)
                    return TryGetLivingMob(mob, out party);
            }

            return false;
        }

        private bool TryGetLivingOtherPlayer(PlayerNetworkBridge player, out CombatParty party)
        {
            bool hasTeam = player.TryGetTeam(out byte teamId, out bool isPvPEnabled);
            bool isLivingOther = player != _owner && player.IsDead == false && hasTeam;
            party = CombatParty.Player(teamId, isPvPEnabled);

            return isLivingOther;
        }

        private static bool TryGetLivingMob(MobNetworkBridge mob, out CombatParty party)
        {
            party = mob.Party;

            return mob.IsDead == false;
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
