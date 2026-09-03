using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Net;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.Server.Features.Combat
{
    /// <summary>
    /// Меняет команду, флаг PvP и способности в слотах по отладочному запросу игрока.
    /// </summary>
    /// <remarks>
    /// Живёт на сервере, потому что решение о том, кто кому враг, принимает он: фильтр PvP
    /// пропускает урон только когда у обоих игроков флаг включён и команды разные. Разреши
    /// клиенту менять это у себя — и два игрока разошлись бы в том, идёт между ними бой
    /// или нет.
    ///
    /// Команд ровно две, и этого достаточно: две команды покрывают обе проверяемые
    /// ситуации — свои и чужие. Третья не добавила бы ни одного нового случая.
    ///
    /// Перестановка способностей идёт тем же путём и по той же причине: набор принадлежит
    /// игроку, но назначает его сервер и рассылает полями моста — иначе зритель рисовал бы
    /// на чужом персонаже не ту способность, которую тот применил. Перебор идёт по списку
    /// каталога и включает <b>пустой слот</b>: пустой слот — рабочее состояние, и потрогать
    /// его надо уметь.
    ///
    /// Существует до полноценного выбора команды и окна способностей, которых в вехе M5 нет.
    /// </remarks>
    public sealed class CombatDebugAuthority : IInitializable, IDisposable
    {
        private const byte TEAM_COUNT = 2;
        private const int NO_SLOT = -1;

        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalog _catalog;

        public CombatDebugAuthority(
            NetworkManager network,
            Contexts contexts,
            NetworkObjectRegistry objects,
            CombatCatalog catalog)
        {
            _network = network;
            _game = contexts.game;
            _objects = objects;
            _catalog = catalog;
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
            {
                SwapAbility(entity, slot);

                return;
            }

            if (entity.hasTeamId == false || entity.hasPvPEnabled == false)
                return;

            byte teamId = entity.teamId.Value;
            bool isPvPEnabled = entity.pvPEnabled.Value;

            if (message.Request == CombatDebugRequest.NextTeam)
                teamId = (byte)((teamId + 1) % TEAM_COUNT);
            else
                isPvPEnabled = isPvPEnabled == false;

            entity.ReplaceTeamId(teamId);
            entity.ReplacePvPEnabled(isPvPEnabled);

            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge))
                bridge.WriteTeam(teamId, isPvPEnabled);
        }

        /// <summary>Ставит в слот следующую способность каталога; после последней — пустой слот.</summary>
        /// <remarks>
        /// Пустой слот участвует в переборе намеренно: игрок начнёт игру именно с такими
        /// слотами, потому что способности будут открываться постепенно, и «слот, который
        /// ничего не делает» обязан быть проверяемым состоянием, а не теоретическим.
        /// </remarks>
        private void SwapAbility(GameEntity entity, int slot)
        {
            if (entity.hasAbilityLoadout == false || entity.hasNetworkId == false)
                return;

            IReadOnlyList<AbilityDefinition> abilities = _catalog.Definitions.Abilities;

            if (abilities.Count == 0)
                return;

            AbilityLoadoutComponent loadout = entity.abilityLoadout;
            ushort current = IdAt(loadout, slot);
            ushort next = NextAbilityId(abilities, current);

            entity.ReplaceAbilityLoadout(
                slot == 0 ? next : loadout.AbilityOneId,
                slot == 1 ? next : loadout.AbilityTwoId,
                slot == 2 ? next : loadout.AbilityThreeId);

            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge) == false)
                return;

            AbilityLoadoutComponent updated = entity.abilityLoadout;

            bridge.WriteAbilityLoadout(new AbilityLoadout(
                updated.AbilityOneId,
                updated.AbilityTwoId,
                updated.AbilityThreeId));
        }

        /// <summary>Следующий номер по списку каталога. За последним идёт ноль — пустой слот.</summary>
        private static ushort NextAbilityId(IReadOnlyList<AbilityDefinition> abilities, ushort current)
        {
            if (current == 0u)
                return abilities[0] == null ? (ushort)0 : abilities[0].Id;

            for (int index = 0; index < abilities.Count; index++)
            {
                if (abilities[index] == null || abilities[index].Id != current)
                    continue;

                int next = index + 1;

                return next >= abilities.Count || abilities[next] == null
                    ? (ushort)0
                    : abilities[next].Id;
            }

            return abilities[0] == null ? (ushort)0 : abilities[0].Id;
        }

        private static ushort IdAt(AbilityLoadoutComponent loadout, int slot)
        {
            if (slot == 0)
                return loadout.AbilityOneId;

            return slot == 1 ? loadout.AbilityTwoId : loadout.AbilityThreeId;
        }

        private static int SlotOf(CombatDebugRequest request)
        {
            if (request == CombatDebugRequest.NextAbilityInFirstSlot)
                return 0;

            if (request == CombatDebugRequest.NextAbilityInSecondSlot)
                return 1;

            return request == CombatDebugRequest.NextAbilityInThirdSlot ? 2 : NO_SLOT;
        }
    }
}
