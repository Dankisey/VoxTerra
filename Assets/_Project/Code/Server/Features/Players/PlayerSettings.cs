using _Project.Code.Shared.Gameplay.Features.Ability;
using UnityEngine;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>
    /// Числа игрока, которые подбирают руками: подвижность, габариты и поиск точки появления.
    /// </summary>
    /// <remarks>
    /// Ассет серверный: игроков создаёт сервер, и клиент этих чисел не читает никогда.
    /// Скорость, прыжок и габариты приезжают к клиенту в компонентах сущности, а не из
    /// его собственной копии настроек.
    ///
    /// <b>Радиус капсулы связан с масштабом меша в префабе, и связь эта ручная.</b>
    /// Встроенная капсула Unity имеет радиус 0.5, поэтому у объекта <c>Model</c> в
    /// <c>Player.prefab</c> стоит масштаб (0.8, 1, 0.8) под радиус 0.4. Меняешь радиус здесь —
    /// меняй и масштаб там: компилятор о расхождении не скажет, и увидеть его можно только
    /// глазами, когда персонаж встанет вплотную к стене.
    /// </remarks>
    [CreateAssetMenu(fileName = "PlayerSettings", menuName = "CubePG/Player Settings")]
    public sealed class PlayerSettings : ScriptableObject
    {
        [Header("Подвижность")]
        [SerializeField, Min(0f)] private float _speed = 6f;
        [SerializeField, Min(0f)] private float _jumpSpeed = 9f;

        [Header("Габариты")]
        [SerializeField, Min(0.1f)] private float _capsuleRadius = 0.4f;
        [SerializeField, Min(0.1f)] private float _capsuleHeight = 1.9375f;

        /// <remarks>
        /// <b>Способности задаются здесь, а не выводятся из каталога.</b> Набор динамический:
        /// игрок сам решает, какую способность поставить в какой слот, и порядок definition
        /// в каталоге про его выбор не говорит ничего. Пока выбора нет, сервер раздаёт всем
        /// то, что стоит в этих трёх полях.
        ///
        /// <b>Ноль — пустой слот, и это рабочее состояние.</b> Способности будут открываться
        /// постепенно, то есть нормальным стартовым набором станет пустой: слот без
        /// способности просто не запускается.
        /// </remarks>
        [Header("Стартовые способности")]
        [SerializeField] private ushort _firstAbilityId = 1;
        [SerializeField] private ushort _secondAbilityId = 2;
        [SerializeField] private ushort _thirdAbilityId = 3;

        [Header("Точка появления")]
        [SerializeField, Min(0f)] private float _spawnSpacing = 2f;
        [SerializeField, Min(1)] private int _spawnSearchSteps = 64;
        [SerializeField, Min(1f)] private float _spawnSearchStep = 16f;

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

        /// <summary>Способности, с которыми игрок появляется в мире. Ноль в слоте — слот пуст.</summary>
        public AbilityLoadout StartingAbilities =>
            new AbilityLoadout(_firstAbilityId, _secondAbilityId, _thirdAbilityId);

        /// <summary>Расстояние между точками появления соседних игроков, чтобы они не возникали друг в друге.</summary>
        public float SpawnSpacing => _spawnSpacing;

        /// <summary>Сколько точек по спирали пробуется, прежде чем сдаться и появиться на воде.</summary>
        public int SpawnSearchSteps => _spawnSearchSteps;

        /// <summary>Шаг спирали поиска суши в метрах. Крупный: соседние колонны почти всегда одной высоты.</summary>
        public float SpawnSearchStep => _spawnSearchStep;
    }
}
