using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>
    /// Как выглядит то, что бой ставит в мир: летящие снаряды и стоящие области.
    /// </summary>
    /// <remarks>
    /// Каталог целиком клиентский и <b>в хэш боевого контента не входит</b>: модель снаряда
    /// и цвет области не меняют ни одного правила боя. Симуляция знает про снаряд и зону только
    /// их номер, и по этому же номеру отображение находит здесь свою запись — связь идёт отсюда
    /// к бою, как у поз и у моделей оружия.
    ///
    /// Отдельно от <see cref="CombatAnimationCatalog"/> потому, что там лежат позы персонажа,
    /// а здесь — вещи, живущие в мире сами по себе, без костей и без владельца.
    ///
    /// Запись, которой нет, не считается ошибкой: снаряд без модели просто не рисуется,
    /// область без записи — тоже. Это косметика, и ронять из-за неё сессию не за что.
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

        public IReadOnlyList<ProjectileVisual> Projectiles => _projectiles;
        public IReadOnlyList<ZoneVisual> Zones => _zones;

        /// <summary>Искры удавшегося парирования. Одни на всех: своего номера у него нет.</summary>
        public SparkVisual ParrySparks => _parrySparks;

        /// <summary>Находит модель снаряда по его номеру из боевого каталога.</summary>
        public bool TryGetProjectile(ushort id, out ProjectileVisual visual)
        {
            for (int index = 0; index < _projectiles.Count; index++)
            {
                if (_projectiles[index] == null || _projectiles[index].ProjectileId != id)
                    continue;

                visual = _projectiles[index];

                return visual.Mesh != null;
            }

            visual = null;

            return false;
        }

        /// <summary>Находит вид области по номеру зоны из боевого каталога.</summary>
        public bool TryGetZone(ushort id, out ZoneVisual visual)
        {
            for (int index = 0; index < _zones.Count; index++)
            {
                if (_zones[index] == null || _zones[index].ZoneId != id)
                    continue;

                visual = _zones[index];

                return true;
            }

            visual = null;

            return false;
        }
    }

    /// <summary>Модель одного снаряда.</summary>
    /// <remarks>
    /// Меш рисуется вдоль своей оси Y и с пивотом в середине: отображение доворачивает снаряд
    /// по скорости через <c>FromToRotation(Vector3.up, velocity)</c>. Все воксельные модели
    /// оружия приходят из импортёра именно так.
    /// </remarks>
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

        /// <summary>Номер снаряда. Ключ поиска: сущность знает номер, а не ссылку.</summary>
        public ushort ProjectileId => CombatDefinition.IdOf(_projectile);

        public string Name => _name;
        public Mesh Mesh => _mesh;
    }

    /// <summary>Из чего собрана область зоны и как она живёт на экране.</summary>
    [Serializable]
    public sealed class ZoneVisual
    {
        private const float DEFAULT_CUBE_SIZE = 0.35f;
        private const int DEFAULT_CUBE_COUNT = 24;

        [Tooltip("Zone from the combat catalog this look belongs to.")]
        [SerializeField] private ZoneDefinition _zone;

        [Tooltip("Name for the inspector and for error messages. Does not affect the game.")]
        [SerializeField] private string _name;

        [Tooltip("Cloud fills the whole volume of the zone; ring marks its border on the ground.")]
        [SerializeField] private ZoneVisualShape _shape;

        [Tooltip("Colour and transparency of the area. Alpha below one lets the world through.")]
        [SerializeField] private Color _color = Color.white;

        [Tooltip("Size of one cube in meters.")]
        [Min(0.02f)] [SerializeField] private float _cubeSize = DEFAULT_CUBE_SIZE;

        [Tooltip("How many cubes the area is built from.")]
        [Range(1, 64)] [SerializeField] private int _cubeCount = DEFAULT_CUBE_COUNT;

        [Tooltip("How fast the whole area turns around its own axis, in degrees per second. Zero stands still.")]
        [SerializeField] private float _spinDegreesPerSecond;

        [Tooltip("How fast the area drifts upward, in meters per second. Smoke rises, a trap does not.")]
        [SerializeField] private float _riseMetersPerSecond;

        [Tooltip("Share of the lifetime spent fading out at the end. Zero disappears at once.")]
        [Range(0f, 1f)] [SerializeField] private float _fadeShare = 0.3f;

        [Tooltip("Model left lying in the middle of the area, like the body of a trap. Optional.")]
        [SerializeField] private Mesh _propMesh;

        public ZoneVisual()
        {
        }

        public ZoneVisual(
            ZoneDefinition zone,
            string name,
            ZoneVisualShape shape,
            Color color,
            float cubeSize,
            int cubeCount,
            float spinDegreesPerSecond,
            float riseMetersPerSecond,
            float fadeShare,
            Mesh propMesh = null)
        {
            _zone = zone;
            _name = name;
            _shape = shape;
            _color = color;
            _cubeSize = cubeSize;
            _cubeCount = cubeCount;
            _spinDegreesPerSecond = spinDegreesPerSecond;
            _riseMetersPerSecond = riseMetersPerSecond;
            _fadeShare = fadeShare;
            _propMesh = propMesh;
        }

        /// <summary>Номер зоны. Ключ поиска: сообщение приносит номер, а не ссылку.</summary>
        public ushort ZoneId => CombatDefinition.IdOf(_zone);

        public string Name => _name;
        public ZoneVisualShape Shape => _shape;
        public Color Color => _color;
        public float CubeSize => _cubeSize;
        public int CubeCount => _cubeCount;
        public float SpinDegreesPerSecond => _spinDegreesPerSecond;
        public float RiseMetersPerSecond => _riseMetersPerSecond;
        public float FadeShare => _fadeShare;

        /// <summary>
        /// Модель, лежащая в середине области. У ловушки это её собственная шайба.
        /// </summary>
        /// <remarks>
        /// Принадлежит области, а не снаряду, потому что живёт столько же, сколько зона:
        /// снаряд к этому моменту уже уничтожен, он только долетел. Гаснет она вместе
        /// с областью — тем же оттенком материала.
        /// </remarks>
        public Mesh PropMesh => _propMesh;
    }

    /// <summary>Вспышка искр: из чего она собрана и как живёт на экране.</summary>
    /// <remarks>
    /// Числа лежат здесь, а не в коде, потому что подбираются глазами: сколько искр читается
    /// вспышкой, а не мусором, и как быстро они гаснут, — видно только в игре.
    /// </remarks>
    [Serializable]
    public sealed class SparkVisual
    {
        [Tooltip("How many cubes the flash is built from.")]
        [Range(1, 48)] [SerializeField] private int _count = 12;

        [Tooltip("Size of one cube in meters.")]
        [Min(0.005f)] [SerializeField] private float _cubeSize = 0.06f;

        [Tooltip("Colour of the sparks. Alpha below one lets the world through.")]
        [SerializeField] private Color _color = new Color(1f, 0.85f, 0.25f, 1f);

        [Tooltip("Slowest spark, in meters per second.")]
        [Min(0f)] [SerializeField] private float _minSpeed = 2f;

        [Tooltip("Fastest spark, in meters per second.")]
        [Min(0f)] [SerializeField] private float _maxSpeed = 5f;

        [Tooltip("How fast the sparks fall, in meters per second squared.")]
        [Min(0f)] [SerializeField] private float _gravity = 9f;

        [Tooltip("How long the flash lives, in seconds.")]
        [Min(0.05f)] [SerializeField] private float _lifetimeSeconds = 0.4f;

        public int Count => _count;
        public float CubeSize => _cubeSize;
        public Color Color => _color;
        public float MinSpeed => _minSpeed;
        public float MaxSpeed => _maxSpeed;
        public float Gravity => _gravity;
        public float LifetimeSeconds => _lifetimeSeconds;
    }

    /// <summary>Чем область нарисована.</summary>
    public enum ZoneVisualShape
    {
        /// <summary>Кубики по всему объёму: облако дыма.</summary>
        Cloud = 0,

        /// <summary>Кубики по границе на земле: ловушка.</summary>
        Ring = 1
    }
}
