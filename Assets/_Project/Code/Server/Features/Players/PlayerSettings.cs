using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using UnityEngine;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>
    /// Числа персонажа игрока, которые подбирают руками: подвижность, габариты и стартовый
    /// набор способностей.
    /// </summary>
    /// <remarks>
    /// Ассет серверный: игроков создаёт сервер, и клиент этих чисел не читает никогда.
    /// Скорость, прыжок и габариты приезжают к клиенту в компонентах сущности, а не из
    /// его собственной копии настроек.
    ///
    /// Поиск точки появления живёт отдельно, в <see cref="SpawnSettings"/>: он описывает
    /// расселение в мире, а не персонажа.
    ///
    /// <b>Радиус капсулы связан с масштабом меша в префабе, и связь эта ручная.</b>
    /// Встроенная капсула Unity имеет радиус 0.5, поэтому у объекта <c>Model</c> в
    /// <c>Player.prefab</c> стоит масштаб (0.8, 1, 0.8) под радиус 0.4. Меняешь радиус здесь —
    /// меняй и масштаб там: компилятор о расхождении не скажет, и увидеть его можно только
    /// глазами, когда персонаж встанет вплотную к стене.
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
        /// <b>Способности задаются здесь, а не выводятся из каталога.</b> Набор динамический:
        /// игрок сам решает, какую способность поставить в какой слот, и порядок definition
        /// в каталоге про его выбор не говорит ничего. Пока выбора нет, сервер раздаёт всем
        /// то, что стоит в этих трёх полях.
        ///
        /// <b>Пустой слот законен и это рабочее состояние.</b> Способности будут открываться
        /// постепенно, то есть нормальным стартовым набором станет пустой: слот без
        /// способности просто не запускается.
        /// </remarks>
        [Header("Starting abilities")]
        [Tooltip("Ability on the first slot. Leave empty for a slot the player starts without.")]
        [SerializeField] private AbilityDefinition _firstAbility;

        [Tooltip("Ability on the second slot. Leave empty for a slot the player starts without.")]
        [SerializeField] private AbilityDefinition _secondAbility;

        [Tooltip("Ability on the third slot. Leave empty for a slot the player starts without.")]
        [SerializeField] private AbilityDefinition _thirdAbility;

        /// <summary>Скорость бега по горизонтали.</summary>
        public float Speed => _speed;

        /// <summary>Вертикальная скорость, которую прыжок задаёт мгновенно.</summary>
        public float JumpSpeed => _jumpSpeed;

        /// <summary>
        /// Габарит персонажа по горизонтали. Даёт и радиус капсулы для столкновений между
        /// персонажами, и половину ширины коробки для столкновений с воксельной сеткой.
        /// </summary>
        /// <remarks>
        /// Ширина 0.8 меньше блока сознательно: коробка ровно в блок влезает в проём
        /// шириной в блок с нулевым зазором, и дальше поведение определяет знак округления.
        /// С запасом в 0.2 м этой проблемы нет.
        /// </remarks>
        public float CapsuleRadius => _capsuleRadius;

        /// <summary>Высота персонажа от ступней до макушки.</summary>
        public float CapsuleHeight => _capsuleHeight;

        /// <summary>Способности, с которыми игрок появляется в мире. Пустой слот — слот без способности.</summary>
        /// <remarks>
        /// Наружу набор уходит номерами, потому что дальше он едет по сети и ложится
        /// в компонент сущности, а туда ссылка на ассет не кладётся. Выбирает же его человек
        /// ссылками: номер в инспекторе не говорит, какая это способность.
        /// </remarks>
        public AbilityLoadout StartingAbilities =>
            new AbilityLoadout(
                CombatDefinition.IdOf(_firstAbility),
                CombatDefinition.IdOf(_secondAbility),
                CombatDefinition.IdOf(_thirdAbility));
    }
}
