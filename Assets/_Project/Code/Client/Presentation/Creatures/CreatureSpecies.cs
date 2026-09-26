using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Вид существа с точки зрения отображения: на какой арматуре оно собрано, из каких частей
    /// и как ходит.
    /// </summary>
    /// <remarks>
    /// Живёт в клиенте, потому что в вехе M6 существо целиком локальное: его нет ни в симуляции,
    /// ни в сети. Мобам вехи M7 понадобятся и серверные числа вида — здоровье, скорости, атаки, —
    /// и они лягут в свой ассет в <c>Shared</c>, а этот останется его картинкой.
    ///
    /// <b>Настройки анимации у вида свои.</b> Шагатель читает из них только ноги, но ноги
    /// у зверя другие: уже стойка, другая доля вылета, ниже дуга шага. Руки, корпус и боевые
    /// позы в них могут ссылаться на ассеты персонажа — их у существа никто не читает.
    /// </remarks>
    [CreateAssetMenu(fileName = "CreatureSpecies", menuName = "CubePG/Creatures/Creature Species")]
    public sealed class CreatureSpecies : ScriptableObject
    {
        [Tooltip("Name for the inspector and for debug output. Does not affect the game.")]
        [SerializeField] private string _speciesName;

        [Tooltip("Rig description: which bone of the model fills which slot and which limbs there are.")]
        [SerializeField] private CreatureRigDefinition _rig;

        [Tooltip("Rig model without meshes. Body parts are hung on its bones at runtime.")]
        [SerializeField] private GameObject _model;

        [Tooltip("Animation settings. The stepper reads only the legs part.")]
        [SerializeField] private CharacterAnimationSettings _animation;

        [Tooltip("Gaits from the slowest to the fastest. Legs go in the order of the rig limbs.")]
        [SerializeField] private GaitSet _gaits = new GaitSet();

        [Tooltip("Body parts hung on the bones.")]
        [SerializeField] private List<CreaturePart> _parts = new List<CreaturePart>();

        [Header("Body size")]
        [Tooltip("How far the body reaches in front of the root, in meters. The tip of the head.")]
        [SerializeField] private float _bodyFront = 1.1f;

        [Tooltip("How far the body reaches behind the root, in meters. Negative, the end of the torso.")]
        [SerializeField] private float _bodyBack = -0.7f;

        [Tooltip("Half the width of the body, in meters.")]
        [Min(0f)]
        [SerializeField] private float _bodyHalfWidth = 0.25f;

        public string SpeciesName => _speciesName;

        public CreatureRigDefinition Rig => _rig;

        public GameObject Model => _model;

        public CharacterAnimationSettings Animation => _animation;

        public GaitSet Gaits => _gaits;

        public IReadOnlyList<CreaturePart> Parts => _parts;

        /// <summary>
        /// Где кончается тело спереди, вдоль курса от корня. Под этим краем передний пояс
        /// ищет опору, чтобы голова не въезжала в уступ раньше пояса.
        /// </summary>
        public float BodyFront => _bodyFront;

        /// <summary>Где кончается тело сзади. Отрицательное число.</summary>
        public float BodyBack => _bodyBack;

        public float BodyHalfWidth => _bodyHalfWidth;
    }
}
