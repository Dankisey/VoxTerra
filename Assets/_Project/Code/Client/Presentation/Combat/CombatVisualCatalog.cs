using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Как выглядит то, что бой ставит в мир: летящие снаряды, стоящие области, искры и кубики смерти.</summary>
    /// <remarks>
    /// Каталог клиентский и в хэш боевого контента не входит. Симуляция знает только номер, и по нему
    /// отображение находит запись. Записи нет — вещь просто не рисуется: ронять сессию из-за
    /// косметики не за что.
    /// </remarks>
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

        [Tooltip("Small cubes a dead combatant bursts into.")]
        [SerializeField] private DeathShatterVisual _deathShatter = new DeathShatterVisual();

        public IReadOnlyList<ProjectileVisual> Projectiles => _projectiles;

        /// <summary>За сколько снаряд, вылетевший из видимой руки, садится на серверную дугу.</summary>
        public float LaunchCatchUpSeconds => _launchCatchUpSeconds;

        /// <summary>Сколько своя стрела стоит у задетого на экране тела, ожидая серверного попадания.</summary>
        public float PredictedHitWaitSeconds => _predictedHitWaitSeconds;
        public IReadOnlyList<ZoneVisual> Zones => _zones;

        /// <summary>Искры удавшегося парирования. Одни на всех: своего номера у парирования нет.</summary>
        public SparkVisual ParrySparks => _parrySparks;

        /// <summary>Общий вид звёзд и следов ошеломления у игроков и существ.</summary>
        public StaggerStarsVisual StaggerStars => _staggerStars;

        /// <summary>Общий вид рассыпания на кубики у умерших игроков и существ.</summary>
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
