using UnityEngine;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <remarks>
    /// Только визуальные числа. Геометрия боевой камеры лежит в <c>CombatAimParams</c>:
    /// по ней сервер находит глаза персонажа. Камера прицела лука здесь: сервер её позы не строит,
    /// а положение камеры получает командой и только обрезает (<c>CombatAimOrigin</c>).
    /// </remarks>
    [CreateAssetMenu(fileName = "CameraSettings", menuName = "CubePG/Camera/Camera Settings")]
    public sealed class CameraSettings : ScriptableObject
    {
        [Header("Free camera")]
        [Tooltip("Height above the feet of the point the free camera orbits, in meters.")]
        [Min(0f)] [SerializeField] private float _freePivotHeight = 1.6593f;
        [Tooltip("Closest the free camera may sit behind the character, in meters.")]
        [Min(0f)] [SerializeField] private float _freeMinDistance = 3f;
        [Tooltip("Furthest the free camera may sit behind the character, in meters.")]
        [Min(0f)] [SerializeField] private float _freeMaxDistance = 12f;
        [Tooltip("Meters the free camera moves per notch of the mouse wheel.")]
        [Min(0f)] [SerializeField] private float _freeZoomStep = 30f;

        [Header("Combat transition")]
        [Tooltip("Ticks the camera takes to travel between the free pose and the combat pose over the shoulder.")]
        [Min(0)] [SerializeField] private int _combatTransitionTicks = 6;
        [Tooltip("Meters the combat camera moves per notch of the mouse wheel.")]
        [Min(0f)] [SerializeField] private float _combatZoomStep = 30f;

        [Header("Bow aim")]
        [Tooltip("How far behind the eyes the camera sits while the bow is drawn, in meters. The zoom does not change it.")]
        [Min(0f)] [SerializeField] private float _aimDistance = 1.5f;
        [Tooltip("Offset of the camera toward the right shoulder while the bow is drawn, in meters, in the axes of the look direction. Not scaled by the zoom.")]
        [SerializeField] private Vector3 _aimShoulderOffset = new Vector3(0.5f, 0.237f, 0f);
        [Tooltip("Ticks the camera takes to move close to the shoulder when the bow is drawn and back when it is released.")]
        [Min(0)] [SerializeField] private int _aimTransitionTicks = 6;

        [Header("Presentation")]
        [Tooltip("How fast the camera pivot chases the character. Higher follows tighter, lower lags further behind.")]
        [Min(0f)] [SerializeField] private float _followResponsiveness = 12f;

        public float FreePivotHeight => _freePivotHeight;
        public float FreeMinDistance => _freeMinDistance;
        public float FreeMaxDistance => _freeMaxDistance;
        public float FreeStartDistance => (_freeMinDistance + _freeMaxDistance) * 0.5f;
        public float FreeZoomStep => _freeZoomStep;
        public int CombatTransitionTicks => _combatTransitionTicks;
        public float CombatZoomStep => _combatZoomStep;
        public float AimDistance => _aimDistance;
        public Vector3 AimShoulderOffset => _aimShoulderOffset;
        public int AimTransitionTicks => _aimTransitionTicks;
        public float FollowResponsiveness => _followResponsiveness;
    }
}
