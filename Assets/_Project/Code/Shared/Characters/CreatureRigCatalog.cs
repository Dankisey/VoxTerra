using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    [CreateAssetMenu(fileName = "CreatureRigCatalog", menuName = "VoxTerra/Creature Rig Catalog")]
    public sealed class CreatureRigCatalog : ScriptableObject
    {
        [Tooltip("Every rig a creature may be built on.")]
        [SerializeField] private List<CreatureRigDefinition> _rigs = new List<CreatureRigDefinition>();

        public IReadOnlyList<CreatureRigDefinition> Rigs => _rigs;

        public bool TryGetRig(byte id, out CreatureRigDefinition rig)
        {
            for (int index = 0; index < _rigs.Count; index++)
            {
                CreatureRigDefinition candidate = _rigs[index];

                if (candidate == null || candidate.Id != id)
                    continue;

                rig = candidate;

                return true;
            }

            rig = null;

            return false;
        }

        public void AddRigForAuthoring(CreatureRigDefinition rig)
        {
            if (rig != null && _rigs.Contains(rig) == false)
                _rigs.Add(rig);
        }
    }
}
