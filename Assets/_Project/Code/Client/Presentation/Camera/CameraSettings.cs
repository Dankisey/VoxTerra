using UnityEngine;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Локальные параметры свободной камеры и перехода в боевой режим.</summary>
    /// <remarks>
    /// Геометрия боевой камеры — pivot, плечо, границы zoom и запас до блока — живёт в
    /// <c>CombatAimParams</c>: её должен разделять сервер при построении aim ray. Здесь
    /// остаются только визуальные параметры, которые на геймплей не влияют.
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
        public float FollowResponsiveness => _followResponsiveness;
    }
}
