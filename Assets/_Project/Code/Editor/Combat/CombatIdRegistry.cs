using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Резервирует выданный номер за GUID навсегда, в том числе после удаления определения.</summary>
    public sealed class CombatIdRegistry : ScriptableObject
    {
        private const int FIRST_ID = 1;

        [SerializeField] private List<Reservation> _reservations = new List<Reservation>();

        public IReadOnlyList<Reservation> Reservations => _reservations;

        public bool TryFindAsset(string guid, out Reservation reservation)
        {
            foreach (Reservation item in _reservations)
            {
                if (item.Guid == guid)
                {
                    reservation = item;

                    return true;
                }
            }

            reservation = null;

            return false;
        }

        public bool IsReserved(CombatIdSpace space, ushort id)
        {
            foreach (Reservation item in _reservations)
            {
                bool matches = item.Space == space && item.Id == id;

                if (matches)
                    return true;
            }

            return false;
        }

        public bool TryReserve(CombatIdSpace space, ushort id, string guid, out string error)
        {
            bool isInvalid = id == 0 || string.IsNullOrEmpty(guid);

            if (isInvalid)
            {
                error = "A reservation needs a nonzero ID and an asset GUID.";

                return false;
            }

            if (TryFindAsset(guid, out Reservation existing))
            {
                bool matches = existing.Space == space && existing.Id == id;
                error = matches ? null : $"Asset {guid} already owns {existing.Space} ID {existing.Id}; its ID cannot change.";

                return matches;
            }

            if (IsReserved(space, id))
            {
                error = $"{space} ID {id} was already issued to another asset and cannot be reused.";

                return false;
            }

            _reservations.Add(new Reservation(space, id, guid));
            error = null;

            return true;
        }

        public bool TryFindFree(CombatIdSpace space, out ushort id)
        {
            HashSet<ushort> reserved = new HashSet<ushort>();

            foreach (Reservation item in _reservations)
            {
                if (item.Space == space)
                    reserved.Add(item.Id);
            }

            for (int candidate = FIRST_ID; candidate <= ushort.MaxValue; candidate++)
            {
                if (reserved.Contains((ushort)candidate) == false)
                {
                    id = (ushort)candidate;

                    return true;
                }
            }

            id = 0;

            return false;
        }

        public bool TryValidate(List<string> errors)
        {
            int previousCount = errors.Count;
            HashSet<string> guids = new HashSet<string>();
            HashSet<(CombatIdSpace, ushort)> numbers = new HashSet<(CombatIdSpace, ushort)>();

            foreach (Reservation item in _reservations)
            {
                bool isInvalid = item == null || item.Id == 0 || string.IsNullOrEmpty(item.Guid);

                if (isInvalid)
                {
                    errors.Add("Combat ID Registry contains an empty or invalid reservation.");

                    continue;
                }

                if (Enum.IsDefined(typeof(CombatIdSpace), item.Space) == false)
                    errors.Add($"Combat ID Registry contains an unknown space: {item.Space}.");

                if (guids.Add(item.Guid) == false)
                    errors.Add($"Combat ID Registry contains duplicate asset GUID: {item.Guid}.");

                if (numbers.Add((item.Space, item.Id)) == false)
                    errors.Add($"Combat ID Registry contains duplicate {item.Space} ID {item.Id}.");
            }

            return errors.Count == previousCount;
        }

        [Serializable]
        public sealed class Reservation
        {
            [SerializeField] private CombatIdSpace _space;
            [SerializeField] private ushort _id;
            [SerializeField] private string _guid;

            public Reservation(CombatIdSpace space, ushort id, string guid)
            {
                _space = space;
                _id = id;
                _guid = guid;
            }

            public CombatIdSpace Space => _space;
            public ushort Id => _id;
            public string Guid => _guid;
        }
    }
}
