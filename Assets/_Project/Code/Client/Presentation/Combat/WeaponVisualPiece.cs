using System;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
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

        [Tooltip("Action phases during which the piece exists at all. The arrow on the string uses this: it is there while the bow is drawn and held, and gone otherwise.")]
        [SerializeField] private CombatActionPhaseMask _visibleInPhases = CombatActionPhaseMask.Everything;

        // Вторую кисть на рукоять ставит код по этой точке: кисти без локтя, и ключами клипа её не удержать.
        [Tooltip("How far along the piece the second hand grips it, in meters. Zero means this piece is not held with two hands.")]
        [SerializeField, Min(0f)] private float _offHandGripDistance;

        // Отдельно от двуручности: лук держат одной рукой, но ведёт его поза.
        [Tooltip("Whether the pose code moves this piece, rather than the placement above pinning it to a bone.")]
        [SerializeField] private bool _isPosed;

        [Tooltip("Whether the piece rides the bow string, so it is pulled back with the draw.")]
        [SerializeField] private bool _followsBowString;

        [Tooltip("Where the hand holds this piece while the character stands in the combat guard, relative to the piece.")]
        [SerializeField] private Vector3 _guardHandLocalPosition;

        // Точкой, а не трансформом ножен: держаться надо за устье, а начало модели у другого конца.
        [Tooltip("Where the second hand rests on this piece when it is not on the grip, relative to the piece.")]
        [SerializeField] private Vector3 _offHandRestLocalPosition;

        public WeaponVisualPiece()
        {
        }

        public WeaponVisualPiece(
            string name,
            Mesh mesh,
            WeaponVisualPlacement held,
            WeaponVisualPlacement holstered,
            CombatActionPhaseMask visibleInPhases = CombatActionPhaseMask.Everything
        )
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

        /// <summary>Расстояние вниз по рукояти до хвата второй руки.</summary>
        public float OffHandGripDistance => _offHandGripDistance;

        public bool IsTwoHanded => _offHandGripDistance > 0f;

        /// <summary>Ведёт ли этот кусок поза действия: клинок у катаны, сам лук у лука. Такой кусок один.</summary>
        public bool IsPosed => _isPosed;

        /// <summary>Стрела на тетиве: пивот на хвосте, код ставит его в тянущую кисть.</summary>
        public bool FollowsBowString => _followsBowString;

        /// <summary>Точка боевой стойки в осях персонажа от ступней.</summary>
        public Vector3 GuardHandLocalPosition => _guardHandLocalPosition;

        public bool HasGuard => _guardHandLocalPosition != Vector3.zero;

        /// <summary>Точка покоя свободной кисти в осях персонажа: у катаны это ножны.</summary>
        public Vector3 OffHandRestLocalPosition => _offHandRestLocalPosition;

        public bool HasOffHandRest => _offHandRestLocalPosition != Vector3.zero;

        /// <summary>Фазы, в которых кусок виден. Пустой набор — во всех.</summary>
        /// <remarks>
        /// Ради ассетов, сохранённых до появления поля: Unity отдаёт им ноль, и без этого правила
        /// все куски оружия молча исчезли бы.
        /// </remarks>
        public CombatActionPhaseMask VisibleInPhases =>
            _visibleInPhases == CombatActionPhaseMask.None ? CombatActionPhaseMask.Everything : _visibleInPhases;

        public WeaponVisualPlacement PlacementOf(bool isDrawn)
        {
            return isDrawn ? _held : _holstered;
        }

        public bool IsVisibleIn(CombatActionPhase phase)
        {
            return CombatActionPhases.Contains(VisibleInPhases, phase);
        }
    }
}
