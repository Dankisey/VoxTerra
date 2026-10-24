using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    public abstract class CombatDefinition : ScriptableObject
    {
        private const ushort NO_ID = 0;

        [Tooltip("Stable number this definition is known by on the wire. Set once when the asset is created and never changed.")]
        [SaintsField.ReadOnly] [SerializeField] private ushort _id;

        public ushort Id => _id;

        public static ushort IdOf(CombatDefinition definition)
        {
            return definition == null ? NO_ID : definition.Id;
        }

        protected void SetId(ushort id)
        {
            _id = id;
        }
    }
}
