using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Net;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.Server.Features.Combat
{
    /// <summary>Меняет команду, флаг PvP и способности в слотах по отладочному запросу игрока.</summary>
    /// <remarks>
    /// На сервере, потому что кто кому враг решает он: иначе два игрока разошлись бы в том,
    /// идёт ли между ними бой. Набор способностей рассылается полями моста, чтобы зритель
    /// рисовал ту способность, которую применили. Существует до окна выбора команды и способностей.
    /// </remarks>
    public sealed class CombatDebugAuthority : IInitializable, IDisposable
    {
        private const int NO_SLOT = -1;
        private const int FIRST_SLOT = 0;
        private const int SECOND_SLOT = 1;
        private const int THIRD_SLOT = 2;
        private const ushort EMPTY_SLOT_ID = 0;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalog _catalog;
        private readonly PlayerTeamPicker _teams;

        public CombatDebugAuthority(NetworkManager network, Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
        {
            _network = network;
            _game = contexts.game;
            _objects = objects;
            _catalog = catalog;
            _teams = new PlayerTeamPicker(contexts);
        }

        public void Initialize()
        {
            _network.ServerManager.RegisterBroadcast<CombatDebugRequestMessage>(OnRequested);
        }

        public void Dispose()
        {
            _network.ServerManager.UnregisterBroadcast<CombatDebugRequestMessage>(OnRequested);
        }

        private void OnRequested(NetworkConnection connection, CombatDebugRequestMessage message, Channel channel)
        {
            GameEntity entity = _game.GetEntityWithOwnerConnectionId(connection.ClientId);

            if (entity == null)
                return;

            int slot = SlotOf(message.Request);

            if (slot != NO_SLOT)
                SwapAbility(entity, slot);
            else
                ChangeTeam(entity, message.Request);
        }

        private void ChangeTeam(GameEntity entity, CombatDebugRequest request)
        {
            bool hasTeam = entity.hasTeamId && entity.hasPvPEnabled;

            if (hasTeam == false)
                return;

            byte teamId = entity.teamId.Value;
            bool isPvPEnabled = entity.pvPEnabled.Value;

            if (request == CombatDebugRequest.NextTeam)
                teamId = _teams.NextTeamFor(entity);
            else
                isPvPEnabled = isPvPEnabled == false;

            entity.ReplaceTeamId(teamId);
            entity.ReplacePvPEnabled(isPvPEnabled);

            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge))
                bridge.WriteTeam(teamId, isPvPEnabled);
        }

        /// <remarks>
        /// Пустой слот участвует в переборе: игрок начнёт игру именно с такими слотами.
        /// В бою запрос молча пропадает, а заряды и откат новой способности решает <see cref="AbilitySlotSwapper"/>.
        /// </remarks>
        private void SwapAbility(GameEntity entity, int slot)
        {
            IReadOnlyList<AbilityDefinition> abilities = _catalog.Definitions.Abilities;
            bool canSwap = entity.hasAbilityLoadout && entity.hasNetworkId && _game.hasSimulationTick && abilities.Count > 0;

            if (canSwap == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;

            if (AbilitySlotSwapper.CanSwap(entity, tick) == false)
                return;

            ushort nextId = NextAbilityId(abilities, IdAt(entity.abilityLoadout, slot));
            AbilityDefinition next = _catalog.Definitions.AbilityById(nextId);

            AbilitySlotSwapper.PutInSlot(entity, slot, next, tick);

            AbilityLoadoutComponent loadout = entity.abilityLoadout;

            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge))
                bridge.WriteAbilityLoadout(new AbilityLoadout(loadout.AbilityOneId, loadout.AbilityTwoId, loadout.AbilityThreeId));
        }

        /// <summary>Следующий номер по списку каталога; за последним идёт пустой слот.</summary>
        private static ushort NextAbilityId(IReadOnlyList<AbilityDefinition> abilities, ushort current)
        {
            ushort firstId = IdOf(abilities[0]);

            if (current == EMPTY_SLOT_ID)
                return firstId;

            for (int index = 0; index < abilities.Count; index++)
            {
                bool isCurrent = abilities[index] != null && abilities[index].Id == current;

                if (isCurrent == false)
                    continue;

                int nextIndex = index + 1;
                bool isLast = nextIndex >= abilities.Count;

                return isLast ? EMPTY_SLOT_ID : IdOf(abilities[nextIndex]);
            }

            return firstId;
        }

        private static ushort IdOf(AbilityDefinition ability)
        {
            return ability == null ? EMPTY_SLOT_ID : ability.Id;
        }

        private static ushort IdAt(AbilityLoadoutComponent loadout, int slot)
        {
            return slot switch
            {
                FIRST_SLOT => loadout.AbilityOneId,

                SECOND_SLOT => loadout.AbilityTwoId,

                _ => loadout.AbilityThreeId
            };
        }

        private static int SlotOf(CombatDebugRequest request)
        {
            return request switch
            {
                CombatDebugRequest.NextAbilityInFirstSlot => FIRST_SLOT,

                CombatDebugRequest.NextAbilityInSecondSlot => SECOND_SLOT,

                CombatDebugRequest.NextAbilityInThirdSlot => THIRD_SLOT,

                _ => NO_SLOT
            };
        }
    }
}
