using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using UnityEngine;

namespace _Project.Code.Server.Features.Players
{
    /// <remarks>
    /// Ассет серверный: скорость, прыжок и габариты клиент получает в компонентах сущности,
    /// а не из своей копии настроек.
    /// </remarks>
    [CreateAssetMenu(fileName = "PlayerSettings", menuName = "CubePG/Player/Player Settings")]
    public sealed class PlayerSettings : ScriptableObject
    {
        [Header("Movement")]
        [Tooltip("Horizontal running speed in meters per second. The game has exactly one speed: the character either stands still or runs.")]
        [SerializeField, Min(0f)] private float _speed = 6f;

        [Tooltip("Upward speed a jump sets instantly, in meters per second.")]
        [SerializeField, Min(0f)] private float _jumpSpeed = 9f;

        [Header("Body size")]
        [Tooltip("Half the width of the character. Used both as the capsule radius against other characters and as half the box width against the voxel grid.")]
        [SerializeField, Min(0.1f)] private float _capsuleRadius = 0.4f;

        [Tooltip("Height of the character from feet to the top of the head, in meters. One voxel lower than the model, so a two block tall character still fits under a two block ceiling.")]
        [SerializeField, Min(0.1f)] private float _capsuleHeight = 1.9375f;

        /// <remarks>
        /// Набор задаётся здесь, а не выводится из каталога: способности в слоты расставляет
        /// игрок. Пустой слот законен — способности будут открываться постепенно.
        /// </remarks>
        [Header("Starting abilities")]
        [Tooltip("Ability on the first slot. Leave empty for a slot the player starts without.")]
        [SerializeField] private AbilityDefinition _firstAbility;

        [Tooltip("Ability on the second slot. Leave empty for a slot the player starts without.")]
        [SerializeField] private AbilityDefinition _secondAbility;

        [Tooltip("Ability on the third slot. Leave empty for a slot the player starts without.")]
        [SerializeField] private AbilityDefinition _thirdAbility;

        public float Speed => _speed;

        public float JumpSpeed => _jumpSpeed;

        public float CapsuleRadius => _capsuleRadius;

        public float CapsuleHeight => _capsuleHeight;

        /// <remarks>Наружу уходят номера: набор едет по сети и ложится в компонент.</remarks>
        public AbilityLoadout StartingAbilities => new(
            CombatDefinition.IdOf(_firstAbility),
            CombatDefinition.IdOf(_secondAbility),
            CombatDefinition.IdOf(_thirdAbility)
        );
    }
}
