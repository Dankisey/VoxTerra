using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Как выглядит то, что бой ставит в мир: летящие снаряды, стоящие области и искры.</summary>
    /// <remarks>
    /// Каталог клиентский и в хэш боевого контента не входит. Симуляция знает только номер, и по нему
    /// отображение находит запись. Записи нет — вещь просто не рисуется: ронять сессию из-за
    /// косметики не за что.
    /// </remarks>
    [CreateAssetMenu(fileName = "CombatVisualCatalog", menuName = "CubePG/Combat/Visual Catalog")]
    public sealed class CombatVisualCatalog : ScriptableObject
    {
        [Tooltip("Model of every projectile of the combat catalog.")]
        [SerializeField] private List<ProjectileVisual> _projectiles = new List<ProjectileVisual>();

        [Tooltip("Look of every zone of the combat catalog.")]
        [SerializeField] private List<ZoneVisual> _zones = new List<ZoneVisual>();

        [Tooltip("Sparks that fly when a parry catches a strike.")]
        [SerializeField] private SparkVisual _parrySparks = new SparkVisual();

        [Tooltip("Orbiting gold cubes and their trails above a staggered combatant.")]
        [SerializeField] private StaggerStarsVisual _staggerStars = new StaggerStarsVisual();

        public IReadOnlyList<ProjectileVisual> Projectiles => _projectiles;
        public IReadOnlyList<ZoneVisual> Zones => _zones;

        /// <summary>Искры удавшегося парирования. Одни на всех: своего номера у парирования нет.</summary>
        public SparkVisual ParrySparks => _parrySparks;

        /// <summary>Общий вид звёзд и следов ошеломления у игроков и существ.</summary>
        public StaggerStarsVisual StaggerStars => _staggerStars;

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
