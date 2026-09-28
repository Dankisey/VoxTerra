using System;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Модель одного снаряда.</summary>
    /// <remarks>Меш вдоль своей оси Y с пивотом в середине: так все воксельные модели приходят из импортёра.</remarks>
    [Serializable]
    public sealed class ProjectileVisual
    {
        [Tooltip("Projectile from the combat catalog this model belongs to.")]
        [SerializeField] private ProjectileDefinition _projectile;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Mesh of the projectile. Its colour comes from the vertex colour.")]
        [SerializeField] private Mesh _mesh;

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
    }
}
