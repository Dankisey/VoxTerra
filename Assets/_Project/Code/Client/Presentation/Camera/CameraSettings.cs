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
        [Tooltip("Высота точки, вокруг которой свободная камера вращается, над ступнями персонажа.")]
        [Min(0f)] [SerializeField] private float _freePivotHeight = 1.4f;
        [Tooltip("Ближняя граница расстояния свободной камеры.")]
        [Min(0f)] [SerializeField] private float _freeMinDistance = 3f;
        [Tooltip("Дальняя граница расстояния свободной камеры.")]
        [Min(0f)] [SerializeField] private float _freeMaxDistance = 12f;
        [Tooltip("На сколько метров меняется расстояние за одно деление колеса в свободном режиме.")]
        [Min(0f)] [SerializeField] private float _freeZoomStep = 1f;

        [Header("Combat transition")]
        [Min(0)] [SerializeField] private int _combatTransitionTicks = 6;
        [Min(0f)] [SerializeField] private float _combatZoomStep = 2f;

        [Header("Presentation")]
        [Tooltip("Скорость, с которой точка камеры догоняет персонажа. Больше — жёстче следует, меньше — сильнее отстаёт.")]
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
