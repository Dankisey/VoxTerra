using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Zones;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Как выглядит то, что бой ставит в мир: летящие снаряды, стоящие области, искры и кубики смерти.</summary>
    /// <remarks>Записи нет — вещь не рисуется и пишет ошибку (<see cref="MissingVisualLog"/>): ронять сессию из-за косметики не за что.</remarks>
    [CreateAssetMenu(fileName = "CombatVisualCatalog", menuName = "CubePG/Combat/Visual Catalog")]
    public sealed class CombatVisualCatalog : ScriptableObject
    {
        private const float MIN_LAUNCH_CATCH_UP_SECONDS = 0.05f;
        private const float MAX_LAUNCH_CATCH_UP_SECONDS = 0.5f;
        private const float MAX_PREDICTED_HIT_WAIT_SECONDS = 1f;

        [Tooltip("Model of every projectile of the combat catalog.")]
        [SerializeField] private List<ProjectileVisual> _projectiles = new List<ProjectileVisual>();

        [Tooltip("Seconds for a projectile to fly from the visible hand onto its arc.")]
        [Range(MIN_LAUNCH_CATCH_UP_SECONDS, MAX_LAUNCH_CATCH_UP_SECONDS)]
        [SerializeField] private float _launchCatchUpSeconds = 0.18f;

        [Tooltip("Seconds your own arrow waits on the body it touched for the server to confirm the hit. Without an answer it flies on through that body.")]
        [Range(0f, MAX_PREDICTED_HIT_WAIT_SECONDS)]
        [SerializeField] private float _predictedHitWaitSeconds = 0.3f;

        [Tooltip("Look of every zone of the combat catalog.")]
        [SerializeField] private List<ZoneVisual> _zones = new List<ZoneVisual>();

        [Tooltip("Sparks that fly when a parry catches a strike.")]
        [SerializeField] private SparkVisual _parrySparks = new SparkVisual();

        [Tooltip("Orbiting gold cubes and their trails above a staggered combatant.")]
        [SerializeField] private StaggerStarsVisual _staggerStars = new StaggerStarsVisual();

        [Tooltip("Ring and growing fill on the ground under a long telegraphed strike.")]
        [SerializeField] private StrikeMarkerVisual _strikeMarker = new StrikeMarkerVisual();

        [Tooltip("Small cubes a dead combatant bursts into.")]
        [SerializeField] private DeathShatterVisual _deathShatter = new DeathShatterVisual();

        public IReadOnlyList<ProjectileVisual> Projectiles => _projectiles;

        public float LaunchCatchUpSeconds => _launchCatchUpSeconds;

        public float PredictedHitWaitSeconds => _predictedHitWaitSeconds;
        public IReadOnlyList<ZoneVisual> Zones => _zones;

        /// <summary>Одни на всех: своего номера у парирования нет.</summary>
        public SparkVisual ParrySparks => _parrySparks;

        public StaggerStarsVisual StaggerStars => _staggerStars;

        public StrikeMarkerVisual StrikeMarker => _strikeMarker;

        public DeathShatterVisual DeathShatter => _deathShatter;

        public bool TryGetProjectile(ushort id, out ProjectileVisual visual)
        {
            foreach (ProjectileVisual candidate in _projectiles)
            {
                if (candidate == null || candidate.ProjectileId != id)
                    continue;

                visual = candidate;

                return visual.Mesh != null;
            }

            visual = null;

            return false;
        }

        public bool TryGetZone(ushort id, out ZoneVisual visual)
        {
            foreach (ZoneVisual candidate in _zones)
            {
                if (candidate == null || candidate.ZoneId != id)
                    continue;

                visual = candidate;

                return true;
            }

            visual = null;

            return false;
        }
    }
}
