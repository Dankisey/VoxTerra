using System;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Модель одного снаряда.</summary>
    /// <remarks>
    /// Меш направлен вдоль Y; расстояние до наконечника берётся из bounds, независимо от пивота.
    /// В блоке снаряд сидит в серверной точке на <see cref="RestEmbedDepth"/>, в теле — по <see cref="BodyRest"/>.
    /// </remarks>
    [Serializable]
    public sealed class ProjectileVisual
    {
        public const float DEFAULT_REST_EMBED_DEPTH = 0.38f;

        [Tooltip("Projectile from the combat catalog this model belongs to.")]
        [SerializeField] private ProjectileDefinition _projectile;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Mesh of the projectile. Its colour comes from the vertex colour.")]
        [SerializeField] private Mesh _mesh;

        [Tooltip("How far the mesh tip sinks past the impact point, in meters. Cosmetic only; does not change the hit.")]
        [Min(0f)] [SerializeField] private float _restEmbedDepth = DEFAULT_REST_EMBED_DEPTH;

        [Tooltip("How the projectile sits when it sticks in a body: spot, angle, turn and depth. Blocks keep the impact point.")]
        [SerializeField] private BodyRestLook _bodyRest = new BodyRestLook();

        public ProjectileVisual()
        {
        }

        public ProjectileVisual(ProjectileDefinition projectile, string name, Mesh mesh)
        {
            _projectile = projectile;
            _name = name;
            _mesh = mesh;
        }

        /// <summary>Ключ поиска: сущность знает номер снаряда, а не ссылку.</summary>
        public ushort ProjectileId => CombatDefinition.IdOf(_projectile);

        public string Name => _name;
        public Mesh Mesh => _mesh;

        /// <summary>Глубина погружения видимого наконечника за серверную точку контакта.</summary>
        public float RestEmbedDepth => _restEmbedDepth;

        /// <summary>Косметическое место и наклон снаряда, застрявшего в теле.</summary>
        public BodyRestLook BodyRest => _bodyRest ?? new BodyRestLook();

        public ProjectileVisual WithRestEmbedDepth(float depth)
        {
            _restEmbedDepth = Mathf.Max(depth, 0f);

            return this;
        }
    }
}
