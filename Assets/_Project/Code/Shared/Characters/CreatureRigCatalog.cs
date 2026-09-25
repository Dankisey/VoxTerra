using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Shared.Characters
{
    /// <summary>
    /// Все арматуры, которые бывают у существ.
    /// </summary>
    /// <remarks>
    /// Каталог нужен по той же причине, что боевой: арматура, не перечисленная в нём,
    /// для игры не существует — её номер никто не найдёт, и валидатор её не проверит.
    /// Поиск по номеру — обычный перебор: видов существ десятки, а не тысячи.
    /// </remarks>
    [CreateAssetMenu(fileName = "CreatureRigCatalog", menuName = "CubePG/Creature Rig Catalog")]
    public sealed class CreatureRigCatalog : ScriptableObject
    {
        [Tooltip("Every rig a creature may be built on.")]
        [SerializeField] private List<CreatureRigDefinition> _rigs = new List<CreatureRigDefinition>();

        public IReadOnlyList<CreatureRigDefinition> Rigs => _rigs;

        public bool TryGetRig(byte id, out CreatureRigDefinition rig)
        {
            for (int i = 0; i < _rigs.Count; i++)
            {
                if (_rigs[i] == null || _rigs[i].Id != id)
                    continue;

                rig = _rigs[i];

                return true;
            }

            rig = null;

            return false;
        }
    }
}
