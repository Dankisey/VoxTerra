using System;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    [Serializable]
    public sealed class ProjectileVisual
    {
        public const float DEFAULT_REST_EMBED_DEPTH = 0.38f;
        internal const string PROJECTILE_FIELD = nameof(_projectile);
        internal const string MESH_FIELD = nameof(_mesh);
        internal const string REST_EMBED_DEPTH_FIELD = nameof(_restEmbedDepth);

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

        public ushort ProjectileId => default(CombatDefinitionIdReader).IdOf(_projectile);

        public string Name => _name;
        public Mesh Mesh => _mesh;

        public float RestEmbedDepth => _restEmbedDepth;

        public BodyRestLook BodyRest => _bodyRest ?? new BodyRestLook();

        public ProjectileVisual WithRestEmbedDepth(float depth)
        {
            _restEmbedDepth = Mathf.Max(depth, 0f);

            return this;
        }
    }
}
