using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    public abstract class CombatDefinition : ScriptableObject
    {
        internal const string ID_FIELD = nameof(_id);

        [Tooltip("Stable number this definition is known by on the wire. Set once when the asset is created and never changed.")]
        [SaintsField.ReadOnly] [SerializeField] private ushort _id;

        public ushort Id => _id;

        protected void SetId(ushort id)
        {
            _id = id;
        }
    }
}
