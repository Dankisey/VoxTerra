using UnityEngine;

namespace _Project.Code.Shared.Combat.Definitions
{
    public enum CombatStatKind : byte
    {
        None,
        Health,
        Stamina,
        MoveSpeed,
        DamageDealt,
        DamageTaken,
        SwimSpeedShare,
        MaxBreath
    }

    [CreateAssetMenu(fileName = "Stat", menuName = "VoxTerra/Combat/Stat")]
    public sealed class StatDefinition : CombatDefinition
    {
        [Tooltip("What this stat means to the simulation. None is a plain number nothing reads yet.")]
        [SerializeField] private CombatStatKind _kind;

        [Tooltip("Value before any modifier is applied.")]
        [SerializeField] private float _baseValue;

        public CombatStatKind Kind => _kind;
        public float BaseValue => _baseValue;

        public static StatDefinition Create(ushort id, CombatStatKind kind, float baseValue)
        {
            StatDefinition definition = CreateInstance<StatDefinition>();
            definition.SetId(id);
            definition._kind = kind;
            definition._baseValue = baseValue;

            return definition;
        }
    }
}
