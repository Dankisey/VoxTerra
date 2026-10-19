using System;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Client.Presentation.Combat.Weapons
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
        [FormerlySerializedAs("_followsBowString")] [SerializeField] private bool _isOnBowString;

        [Tooltip("Where the hand holds this piece while the character stands in the combat guard, in character space from the feet.")]
        [SerializeField] private Vector3 _guardHandLocalPosition;

        [Tooltip("Where the hand holds this piece while it is put away but stays in the hand, in character space from the feet. Zero means the arm swings freely.")]
        [SerializeField] private Vector3 _calmHandLocalPosition;

        // Точкой, а не трансформом ножен: держаться надо за устье, а начало модели у другого конца.
        [Tooltip("Where the second hand rests on this piece when it is not on the grip, in character space from the feet.")]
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

        public float OffHandGripDistance => _offHandGripDistance;

        public bool IsTwoHanded => _offHandGripDistance > 0f;

        /// <summary>Клинок у катаны, сам лук у лука; такой кусок один.</summary>
        public bool IsPosed => _isPosed;

        /// <summary>Стрела на тетиве: пивот на хвосте, код ставит его в тянущую кисть.</summary>
        public bool IsOnBowString => _isOnBowString;

        /// <summary>В осях персонажа от ступней.</summary>
        public Vector3 GuardHandLocalPosition => _guardHandLocalPosition;

        public bool HasGuard => _guardHandLocalPosition != Vector3.zero;

        /// <summary>В осях персонажа от ступней; кисть держит убранное оружие, которое не уходит из руки.</summary>
        public Vector3 CalmHandLocalPosition => _calmHandLocalPosition;

        public bool HasCalmHand => _calmHandLocalPosition != Vector3.zero;

        /// <summary>В осях персонажа; у катаны это ножны.</summary>
        public Vector3 OffHandRestLocalPosition => _offHandRestLocalPosition;

        public bool HasOffHandRest => _offHandRestLocalPosition != Vector3.zero;

        /// <summary>Пустой набор — во всех.</summary>
        /// <remarks>Ассету без этого поля Unity отдаёт ноль, и без правила куски молча исчезли бы.</remarks>
        public CombatActionPhaseMask VisibleInPhases =>
            _visibleInPhases == CombatActionPhaseMask.None ? CombatActionPhaseMask.Everything : _visibleInPhases;

        public WeaponVisualPiece WithIsPosed(bool isPosed = true)
        {
            _isPosed = isPosed;

            return this;
        }

        public WeaponVisualPiece WithOffHandGripDistance(float distance)
        {
            _offHandGripDistance = distance;

            return this;
        }

        public WeaponVisualPiece WithGuardHandLocalPosition(Vector3 position)
        {
            _guardHandLocalPosition = position;

            return this;
        }

        public WeaponVisualPiece WithCalmHandLocalPosition(Vector3 position)
        {
            _calmHandLocalPosition = position;

            return this;
        }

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
