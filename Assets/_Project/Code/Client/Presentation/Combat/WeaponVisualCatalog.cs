using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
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
        [Tooltip("Model set for every weapon of the combat catalog.")]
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
        [Tooltip("Weapon from the combat catalog these models belong to.")]
        [SerializeField] private WeaponDefinition _weapon;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        /// <remarks>
        /// Остаётся ли оружие убранным, пока персонаж просто стоит в боевой стойке.
        /// У катаны — да: стойка это рука на рукояти и клинок в ножнах, наружу он выходит
        /// только в вынимающем ударе. У лука — нет: лук либо в руке, либо за спиной,
        /// и ножен у него не существует.
        ///
        /// Флаг нужен ровно потому, что раньше ответ выводился из анимации действия, а действия
        /// в стойке нет. Отсутствие анимации читалось как «убрано», и лук не попадал в руку
        /// вообще никогда: он оставался на спине даже в натяжении.
        /// </remarks>
        [Tooltip("Whether the weapon stays put away while the character stands in the combat guard. True for a katana, which waits in its sheath; false for a bow, which has no sheath at all.")]
        [SerializeField] private bool _stowsInGuard;

        [Tooltip("Separate pieces the weapon is drawn from: blade, sheath, quiver, arrow.")]
        [SerializeField] private List<WeaponVisualPiece> _pieces = new List<WeaponVisualPiece>();

        public WeaponVisual()
        {
        }

        public WeaponVisual(WeaponDefinition weapon, string name, params WeaponVisualPiece[] pieces)
            : this(weapon, name, false, pieces)
        {
        }

        public WeaponVisual(WeaponDefinition weapon, string name, bool stowsInGuard, params WeaponVisualPiece[] pieces)
        {
            _weapon = weapon;
            _name = name;
            _stowsInGuard = stowsInGuard;
            _pieces = new List<WeaponVisualPiece>(pieces);
        }

        /// <summary>Оружие, к которому относится этот набор моделей.</summary>
        public WeaponDefinition Weapon => _weapon;

        /// <summary>Номер оружия. Ключ поиска: сущность знает номер, а не ссылку.</summary>
        public ushort WeaponId => CombatDefinition.IdOf(_weapon);

        /// <summary>Имя для инспектора и сообщений об ошибках. На игру не влияет.</summary>
        public string Name => _name;

        /// <summary>Остаётся ли оружие убранным в боевой стойке. У лука — нет.</summary>
        public bool StowsInGuard => _stowsInGuard;

        public IReadOnlyList<WeaponVisualPiece> Pieces => _pieces;
    }

    /// <summary>Один кусок оружия: своя модель и своё место в руке и в убранном виде.</summary>
    [Serializable]
    public sealed class WeaponVisualPiece
    {
        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Mesh of this piece. Its colour comes from the vertex colour.")]
        [SerializeField] private Mesh _mesh;

        [Tooltip("Where the piece sits while the weapon is in hand.")]
        [SerializeField] private WeaponVisualPlacement _held = new WeaponVisualPlacement();

        [Tooltip("Where the piece sits while the weapon is put away.")]
        [SerializeField] private WeaponVisualPlacement _holstered = new WeaponVisualPlacement();

        /// <remarks>
        /// Фазы, в которых кусок вообще существует на экране. Так на тетиве появляется стрела:
        /// она принадлежит луку, но видна только пока его натягивают и держат.
        ///
        /// <b>Пустой набор читается как «во всех фазах».</b> Правило нужно ради ассетов,
        /// сохранённых до появления этого поля: Unity отдаёт им ноль, а ноль в маске значит
        /// «ни в одной», и все куски оружия молча исчезли бы с экрана.
        /// </remarks>
        [Tooltip("Action phases during which the piece exists at all. The arrow on the string uses this: it is there while the bow is drawn and held, and gone otherwise.")]
        [SerializeField] private CombatActionPhaseMask _visibleInPhases = CombatActionPhaseMask.Everything;

        /// <remarks>
        /// На сколько метров вниз по рукояти от пивота лежит хват второй руки. Ноль означает
        /// одноручное оружие.
        ///
        /// <b>Вторую кисть ставит код, а не клип, и это принципиально.</b> Кисти у персонажа —
        /// отдельные кубики без локтя, и держать их на рукояти ключами в каждом кадре каждого
        /// клипа значит гарантированно однажды разъехаться. Точка хвата известна из модели
        /// точно, поэтому вторая кисть просто приезжает в неё — как стопа приезжает в найденную
        /// точку земли.
        /// </remarks>
        [Tooltip("How far along the piece the second hand grips it, in meters. Zero means this piece is not held with two hands.")]
        [SerializeField, Min(0f)] private float _offHandGripDistance;

        /// <remarks>
        /// Ведёт ли этот кусок поза действия. Такой кусок в оружии ровно один: у катаны
        /// клинок, у лука сам лук — то есть та вещь, чьё направление задаёт рисунок удара
        /// или натяжения, и по чьему довороту на кости считается поворот кисти.
        ///
        /// Флаг отдельный, а не «двуручный» — им пользовались раньше. Лук держат одной
        /// рукой, но ведёт его поза; катану держат двумя, но вторая кисть просто лежит
        /// на рукояти. Это два разных свойства, и совпадали они только пока оружие было одно.
        /// </remarks>
        [Tooltip("Whether the pose code moves this piece, rather than the placement above pinning it to a bone.")]
        [SerializeField] private bool _isPosed;

        /// <remarks>
        /// Следует ли кусок за точкой натяжения лука. Сейчас это стрела на тетиве:
        /// её пивот стоит на хвосте, поэтому код ставит его ровно в тянущую кисть
        /// и направляет древко по линии выстрела.
        /// </remarks>
        [Tooltip("Whether the piece rides the bow string, so it is pulled back with the draw.")]
        [SerializeField] private bool _followsBowString;

        /// <remarks>
        /// Где держать оружие в боевой стойке, в осях персонажа от его ступней. Точка нужна
        /// потому, что процедурная стойка про оружие ничего не знает и парковала кисть сбоку
        /// от тела — а двуручный меч держат перед собой. Отсюда же начинаются и клипы ударов:
        /// стойка и первый кадр замаха обязаны совпадать, иначе на входе в удар рука прыгает.
        /// </remarks>
        [Tooltip("Where the hand holds this piece while the character stands in the combat guard, relative to the piece.")]
        [SerializeField] private Vector3 _guardHandLocalPosition;

        /// <remarks>
        /// Куда встаёт свободная кисть, когда её не зовут на рукоять: у катаны это ножны.
        /// Задаётся точкой в осях персонажа, как и стойка руки с оружием, — брать её
        /// из трансформа ножен нельзя, потому что держаться надо за устье, а начало модели
        /// стоит у другого её конца.
        /// </remarks>
        [Tooltip("Where the second hand rests on this piece when it is not on the grip, relative to the piece.")]
        [SerializeField] private Vector3 _offHandRestLocalPosition;

        public WeaponVisualPiece()
        {
        }

        public WeaponVisualPiece(string name, Mesh mesh, WeaponVisualPlacement held, WeaponVisualPlacement holstered)
            : this(name, mesh, held, holstered, CombatActionPhaseMask.Everything)
        {
        }

        public WeaponVisualPiece(
            string name,
            Mesh mesh,
            WeaponVisualPlacement held,
            WeaponVisualPlacement holstered,
            CombatActionPhaseMask visibleInPhases)
        {
            _name = name;
            _mesh = mesh;
            _held = held;
            _holstered = holstered;
            _visibleInPhases = visibleInPhases;
        }

        public string Name => _name;

        public Mesh Mesh => _mesh;

        public WeaponVisualPlacement Held => _held;

        public WeaponVisualPlacement Holstered => _holstered;

        /// <summary>Расстояние вниз по рукояти до хвата второй руки. Ноль — оружие одноручное.</summary>
        public float OffHandGripDistance => _offHandGripDistance;

        /// <summary>Держат ли этот кусок двумя руками.</summary>
        public bool IsTwoHanded => _offHandGripDistance > 0f;

        /// <summary>Ведёт ли этот кусок поза действия. Такой кусок в оружии один.</summary>
        public bool IsPosed => _isPosed;

        /// <summary>Следует ли пивот куска за тянущей кистью лука.</summary>
        public bool FollowsBowString => _followsBowString;

        /// <summary>Точка боевой стойки в осях персонажа от ступней. Ноль означает «стойки нет».</summary>
        public Vector3 GuardHandLocalPosition => _guardHandLocalPosition;

        /// <summary>Задана ли для оружия боевая стойка.</summary>
        public bool HasGuard => _guardHandLocalPosition != Vector3.zero;

        /// <summary>Точка покоя свободной кисти в осях персонажа.</summary>
        public Vector3 OffHandRestLocalPosition => _offHandRestLocalPosition;

        /// <summary>Задана ли точка покоя свободной кисти.</summary>
        public bool HasOffHandRest => _offHandRestLocalPosition != Vector3.zero;

        /// <summary>Набор фаз, в которых кусок виден. Пустой означает «во всех».</summary>
        public CombatActionPhaseMask VisibleInPhases =>
            _visibleInPhases == CombatActionPhaseMask.None ? CombatActionPhaseMask.Everything : _visibleInPhases;

        /// <summary>Где кусок лежит при вынутом или убранном оружии.</summary>
        public WeaponVisualPlacement PlacementOf(bool isDrawn)
        {
            return isDrawn ? _held : _holstered;
        }

        /// <summary>Существует ли кусок на экране в этой фазе действия.</summary>
        public bool IsVisibleIn(CombatActionPhase phase)
        {
            return CombatActionPhases.Contains(VisibleInPhases, phase);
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
        [Tooltip("Whether the piece is drawn at all in this state.")]
        [SerializeField] private bool _isVisible;

        [Tooltip("Bone the piece hangs from in this state.")]
        [SerializeField] private CreatureBone _bone = CreatureBone.Hips;

        [Tooltip("Offset from the bone, in meters.")]
        [SerializeField] private Vector3 _offset;

        [Tooltip("Rotation relative to the bone, in degrees.")]
        [SerializeField] private Vector3 _rotation;

        public WeaponVisualPlacement()
        {
        }

        public WeaponVisualPlacement(bool isVisible, CreatureBone bone, Vector3 offset, Vector3 rotation)
        {
            _isVisible = isVisible;
            _bone = bone;
            _offset = offset;
            _rotation = rotation;
        }

        /// <summary>Виден ли кусок в этом состоянии оружия.</summary>
        public bool IsVisible => _isVisible;

        public CreatureBone Bone => _bone;

        /// <summary>Смещение от кости в осях персонажа, метры.</summary>
        public Vector3 Offset => _offset;

        /// <summary>Поворот относительно позы покоя в осях персонажа, градусы.</summary>
        public Vector3 Rotation => _rotation;
    }
}
