using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>
    /// Как выглядит оружие на персонаже: из каких кусков собрано и где каждый из них лежит
    /// в руке и в ножнах.
    /// </summary>
    /// <remarks>
    /// Каталог целиком клиентский и <b>в хэш боевого контента не входит</b>: модель, кость
    /// и смещение не меняют ни одного правила боя. Симуляция знает про оружие только его
    /// номер, и по этому же номеру отображение находит здесь свою запись.
    ///
    /// Номер записи совпадает с <c>WeaponDefinition.Id</c> из боевого каталога — иначе
    /// отображение не нашло бы оружие, которое симуляция считает надетым. Совпадение
    /// проверяется тестом, а не надеждой.
    /// </remarks>
    [CreateAssetMenu(fileName = "WeaponVisualCatalog", menuName = "CubePG/Combat/Weapon Visual Catalog")]
    public sealed class WeaponVisualCatalog : ScriptableObject
    {
        [SerializeField] private List<WeaponVisual> _weapons = new List<WeaponVisual>();

        public IReadOnlyList<WeaponVisual> Weapons => _weapons;

        public bool TryGetWeapon(ushort id, out WeaponVisual weapon)
        {
            for (int index = 0; index < _weapons.Count; index++)
            {
                if (_weapons[index].WeaponId != id)
                    continue;

                weapon = _weapons[index];

                return true;
            }

            weapon = null;

            return false;
        }
    }

    /// <summary>Одно оружие целиком: клинок, ножны, колчан — всё, что появляется вместе с ним.</summary>
    /// <remarks>
    /// Кусков несколько потому, что оружие живёт сразу в двух местах: катана вынута в руке,
    /// но ножны при этом остаются на поясе, а колчан не уходит со спины, даже когда лук убран.
    /// Одна модель на оружие такого показать не может.
    /// </remarks>
    [Serializable]
    public sealed class WeaponVisual
    {
        [SerializeField] private ushort _weaponId;
        [SerializeField] private string _name;
        [SerializeField] private List<WeaponVisualPiece> _pieces = new List<WeaponVisualPiece>();

        public WeaponVisual()
        {
        }

        public WeaponVisual(ushort weaponId, string name, params WeaponVisualPiece[] pieces)
        {
            _weaponId = weaponId;
            _name = name;
            _pieces = new List<WeaponVisualPiece>(pieces);
        }

        /// <summary>Номер оружия из боевого каталога. Ноль означает «оружия нет».</summary>
        public ushort WeaponId => _weaponId;

        /// <summary>Имя для инспектора и сообщений об ошибках. На игру не влияет.</summary>
        public string Name => _name;

        public IReadOnlyList<WeaponVisualPiece> Pieces => _pieces;
    }

    /// <summary>Один кусок оружия: своя модель и своё место в руке и в убранном виде.</summary>
    [Serializable]
    public sealed class WeaponVisualPiece
    {
        [SerializeField] private string _name;
        [SerializeField] private Mesh _mesh;
        [SerializeField] private WeaponVisualPlacement _held = new WeaponVisualPlacement();
        [SerializeField] private WeaponVisualPlacement _holstered = new WeaponVisualPlacement();

        public WeaponVisualPiece()
        {
        }

        public WeaponVisualPiece(string name, Mesh mesh, WeaponVisualPlacement held, WeaponVisualPlacement holstered)
        {
            _name = name;
            _mesh = mesh;
            _held = held;
            _holstered = holstered;
        }

        public string Name => _name;

        public Mesh Mesh => _mesh;

        public WeaponVisualPlacement Held => _held;

        public WeaponVisualPlacement Holstered => _holstered;

        /// <summary>Где кусок лежит при вынутом или убранном оружии.</summary>
        public WeaponVisualPlacement PlacementOf(bool isDrawn)
        {
            return isDrawn ? _held : _holstered;
        }
    }

    /// <summary>
    /// Место куска на скелете: кость, смещение и поворот <b>в осях персонажа</b>.
    /// </summary>
    /// <remarks>
    /// Оси те же, что у частей тела: Y вверх, Z вперёд. В систему координат кости их
    /// переводит <c>BonePlacement</c> по позе покоя — руками такие числа не набираются.
    ///
    /// Невидимое место остаётся записью, а не пропуском: у колчана обе записи видимы
    /// и одинаковы, у клинка обе видимы и разные, а вот у стрелы на тетиве видима только
    /// одна. Флаг делает это различие явным.
    /// </remarks>
    [Serializable]
    public sealed class WeaponVisualPlacement
    {
        [SerializeField] private bool _isVisible;
        [SerializeField] private HumanBodyBones _bone = HumanBodyBones.Hips;
        [SerializeField] private Vector3 _offset;
        [SerializeField] private Vector3 _rotation;

        public WeaponVisualPlacement()
        {
        }

        public WeaponVisualPlacement(bool isVisible, HumanBodyBones bone, Vector3 offset, Vector3 rotation)
        {
            _isVisible = isVisible;
            _bone = bone;
            _offset = offset;
            _rotation = rotation;
        }

        /// <summary>Виден ли кусок в этом состоянии оружия.</summary>
        public bool IsVisible => _isVisible;

        public HumanBodyBones Bone => _bone;

        /// <summary>Смещение от кости в осях персонажа, метры.</summary>
        public Vector3 Offset => _offset;

        /// <summary>Поворот относительно позы покоя в осях персонажа, градусы.</summary>
        public Vector3 Rotation => _rotation;
    }
}
