using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Настройки отладочного водителя существ: кого он спавнит и как гоняет.</summary>
    /// <remarks>Скорости — точки проверки походок, а не игровые скорости существ: те появятся у мобов M7.</remarks>
    [CreateAssetMenu(fileName = "CreatureDebugSettings", menuName = "CubePG/Creatures/Creature Debug Settings")]
    public sealed class CreatureDebugSettings : ScriptableObject
    {
        [Tooltip("Species the debug key cycles through.")]
        [SerializeField] private List<CreatureSpecies> _species = new List<CreatureSpecies>();

        [Tooltip("Speeds the speed keys cycle through, in m/s.")]
        [SerializeField] private float[] _speeds = { 1.2f, 2f, 3.5f, 5f };

        [Tooltip("How fast the creature turns towards where it wants to go, in degrees per second.")]
        [Min(1f)]
        [SerializeField] private float _turnDegreesPerSecond = 180f;

        [Tooltip("Share of the speed kept while facing away from where the creature wants to go. Lower turns more on the spot.")]
        [Range(0f, 1f)]
        [SerializeField] private float _turningSpeedShare = 0.1f;

        [Tooltip("Radius of the circle mode, in meters.")]
        [Min(1f)]
        [SerializeField] private float _circleRadius = 6f;

        [Tooltip("Length of the back and forth line, in meters.")]
        [Min(1f)]
        [SerializeField] private float _lineLength = 16f;

        [Tooltip("How close to the target the creature stops, in meters.")]
        [Min(0.1f)]
        [SerializeField] private float _stopDistance = 2.5f;

        [Tooltip("How much farther than the stop distance the target has to move before a creature that has arrived sets off again, in meters.")]
        [Min(0f)]
        [SerializeField] private float _restartMargin = 0.75f;

        [Tooltip("How far before the stop distance the creature starts slowing down, in meters.")]
        [Min(0.1f)]
        [SerializeField] private float _arrivalDistance = 2f;

        [Tooltip("How quickly the creature speeds up and slows down, in m/s².")]
        [Min(0.1f)]
        [SerializeField] private float _acceleration = 8f;

        [Tooltip("How far in front of the player a new creature appears, in meters.")]
        [Min(1f)]
        [SerializeField] private float _spawnDistance = 4f;

        [Tooltip("Highest ledge the creature walks up, in meters. Anything higher is a wall.")]
        [Min(0f)]
        [SerializeField] private float _maxStepUp = 1.05f;

        [Tooltip("Deepest drop the creature walks down, in meters. Anything deeper is a cliff.")]
        [Min(0f)]
        [SerializeField] private float _maxStepDown = 3.05f;

        [Tooltip("How quickly the body follows a change of ground height, in seconds. Zero snaps.")]
        [Min(0f)]
        [SerializeField] private float _heightTimeConstant = 0.08f;

        [Tooltip("How far the crosshair ray looks for ground, in meters.")]
        [Min(1f)]
        [SerializeField] private float _crosshairDistance = 60f;

        [Header("Flight")]
        [Tooltip("How high a winged creature keeps its feet above the ground, in meters.")]
        [Min(0f)]
        [SerializeField] private float _hoverHeight = 2.5f;

        [Tooltip("Lowest a winged creature ever gets its feet above the ground right under it, in meters.")]
        [Min(0f)]
        [SerializeField] private float _minClearance = 1f;

        [Tooltip("How far ahead a winged creature looks for rising ground, in meters. It climbs before it gets there.")]
        [Min(0f)]
        [SerializeField] private float _flightLookAhead = 4f;

        [Tooltip("How quickly a winged creature follows a change of flight height, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _climbTimeConstant = 0.3f;

        public IReadOnlyList<CreatureSpecies> Species => _species;
        public IReadOnlyList<float> Speeds => _speeds;
        public float TurnDegreesPerSecond => _turnDegreesPerSecond;

        /// <summary>Доля скорости, пока существо смотрит мимо цели: меньше — больше разворачивается на месте.</summary>
        public float TurningSpeedShare => _turningSpeedShare;

        public float CircleRadius => _circleRadius;
        public float LineLength => _lineLength;
        public float StopDistance => _stopDistance;
        public float RestartMargin => _restartMargin;
        public float ArrivalDistance => _arrivalDistance;
        public float Acceleration => _acceleration;
        public float SpawnDistance => _spawnDistance;
        public float MaxStepUp => _maxStepUp;
        public float MaxStepDown => _maxStepDown;
        public float HeightTimeConstant => _heightTimeConstant;
        public float CrosshairDistance => _crosshairDistance;
        public float HoverHeight => _hoverHeight;
        public float MinClearance => _minClearance;
        public float FlightLookAhead => _flightLookAhead;
        public float ClimbTimeConstant => _climbTimeConstant;

        /// <summary>Добавляет вид в перебор отладочной клавиши, если его там ещё нет. Только для авторинга.</summary>
        public void AddSpeciesForAuthoring(CreatureSpecies species)
        {
            if (species != null && _species.Contains(species) == false)
                _species.Add(species);
        }
    }
}
