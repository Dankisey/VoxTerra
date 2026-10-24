using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    [DisallowMultipleComponent]
    public sealed class CharacterGizmos : MonoBehaviour
    {
        private const float FOOT_MARKER_RADIUS = 0.03f;
        private const float HOME_MARKER_RADIUS = 0.05f;
        private const float HIP_MARKER_RADIUS = 0.04f;
        private const int SECTOR_SEGMENTS = 16;
        private const float HALF = 0.5f;

        private readonly Color _hipColor = new Color(1f, 0.4f, 1f, 1f);
        private readonly Color _homeColor = new Color(0.3f, 0.8f, 1f, 1f);
        private readonly Color _probeColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        private readonly Color _plantedColor = new Color(0.3f, 1f, 0.4f, 1f);
        private readonly Color _steppingColor = new Color(1f, 0.4f, 0.3f, 1f);
        private readonly Color _windupColor = new Color(1f, 0.85f, 0.2f, 1f);
        private readonly Color _activeColor = new Color(1f, 0.2f, 0.2f, 1f);
        private readonly Color _recoveryColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        private readonly Color _visibilityColor = new Color(0.3f, 1f, 0.7f, 1f);
        private readonly Color _blockedVisibilityColor = new Color(1f, 0.2f, 0.2f, 1f);
        private readonly Color _releasePointColor = new Color(0.4f, 0.8f, 1f, 1f);

        [Tooltip("Show foot targets, probes, support and the hip marker.")]
        [SerializeField] private bool _showFootPlacement;

        [Tooltip("Show the active katana sector and its visibility probe.")]
        [SerializeField] private bool _showActiveAttack;

        private CharacterView _character;
        private CharacterAnimationSettings _settings;
        private CombatCatalog _combatCatalog;
        private IWorld _world;
        private StrikeVolumeFinder _strikeVolumeFinder;
        private VoxelRaycast _voxelRaycast;
        [Zenject.Inject]
        public void InjectCalculators(StrikeVolumeFinder strikeVolumeFinderDependency, VoxelRaycast voxelRaycastDependency)
        {
            _strikeVolumeFinder = strikeVolumeFinderDependency;
            _voxelRaycast = voxelRaycastDependency;
        }

        public void Bind(CharacterView character, CharacterAnimationSettings settings, CombatCatalog combatCatalog, IWorld world)
        {
            _character = character;
            _settings = settings;
            _combatCatalog = combatCatalog;
            _world = world;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_character == null || _character.ExistsInScene == false || _settings == null)
                return;

            if (_showFootPlacement)
            {
                DrawHip();
                DrawFoot(_character.Pose.Feet.LeftHome, _character.Pose.Feet.LeftFoot, _character.Pose.Feet.IsLeftPlanted);
                DrawFoot(_character.Pose.Feet.RightHome, _character.Pose.Feet.RightFoot, _character.Pose.Feet.IsRightPlanted);
            }

            if (_showActiveAttack)
                DrawActiveAttack();
        }

        private void DrawHip()
        {
            Vector3 hip = _character.Pose.Feet.Hip;

            Gizmos.color = _hipColor;
            Gizmos.DrawLine(transform.position, hip);
            Gizmos.DrawWireSphere(hip, HIP_MARKER_RADIUS);
            Gizmos.DrawLine(hip, _character.Pose.Feet.LeftFoot);
            Gizmos.DrawLine(hip, _character.Pose.Feet.RightFoot);
        }

        private void DrawActiveAttack()
        {
            if (_combatCatalog == null)
                return;

            if (_character.TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float yaw) == false)
                return;

            if (actionId != (ushort)CombatActionId.Katana)
                return;

            MeleeWeaponDefinition katana = _combatCatalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana);

            CombatActionDefinition strike = katana == null ? null : katana.StrikeActionAt(comboIndex);
            CombatHitShapeDefinition volume = _strikeVolumeFinder.FindFirst(strike);

            if (volume == null || volume.Type != CombatHitShapeType.YawSector)
                return;

            CombatHitShape shape = volume.ToWorld(transform.position, yaw);
            Vector3 origin = new Vector3(
                shape.Position.x,
                shape.Position.y + shape.Height * HALF,
                shape.Position.z
            );
            float halfAngleDegrees = volume.HalfAngleDegrees;

            Gizmos.color = PhaseColor((CombatActionPhase)phaseIndex);
            DrawSector(origin, yaw, shape.Radius, halfAngleDegrees);
            DrawVisibility(origin, yaw, shape.Radius);
        }

        private void DrawSector(Vector3 origin, float yawRadians, float radius, float halfAngleDegrees)
        {
            Quaternion rotation = Quaternion.Euler(0f, yawRadians * Mathf.Rad2Deg, 0f);
            Vector3 previous = origin + rotation * DirectionAt(-halfAngleDegrees) * radius;

            Gizmos.DrawLine(origin, previous);

            for (int segment = 1; segment <= SECTOR_SEGMENTS; segment++)
            {
                float progress = segment / (float)SECTOR_SEGMENTS;
                float angle = Mathf.Lerp(-halfAngleDegrees, halfAngleDegrees, progress);
                Vector3 current = origin + rotation * DirectionAt(angle) * radius;

                Gizmos.DrawLine(previous, current);
                previous = current;
            }

            Gizmos.DrawLine(origin, previous);
        }

        private void DrawVisibility(Vector3 origin, float yawRadians, float radius)
        {
            Vector3 direction = Quaternion.Euler(0f, yawRadians * Mathf.Rad2Deg, 0f) * Vector3.forward;
            float distance = radius;
            float hitDistance = radius;
            bool isBlocked = _world != null && _voxelRaycast.TryFirstSolid(_world, origin, direction, radius, out hitDistance);

            if (isBlocked)
                distance = hitDistance;

            Vector3 endpoint = origin + direction * distance;

            Gizmos.color = isBlocked ? _blockedVisibilityColor : _visibilityColor;
            Gizmos.DrawLine(origin, endpoint);
            Gizmos.color = _releasePointColor;
            Gizmos.DrawWireSphere(endpoint, HOME_MARKER_RADIUS);
        }

        private Vector3 DirectionAt(float degrees)
        {
            return Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
        }

        private Color PhaseColor(CombatActionPhase phase)
        {
            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return _windupColor;

                case CombatActionPhase.Active:
                    return _activeColor;

                default:
                    return _recoveryColor;
            }
        }

        private void DrawFoot(Vector3 home, Vector3 foot, bool isPlanted)
        {
            Gizmos.color = _homeColor;
            Gizmos.DrawWireSphere(home, HOME_MARKER_RADIUS);

            Gizmos.color = _probeColor;
            Gizmos.DrawLine(home + Vector3.up * _settings.Legs.GroundProbeUp, home - Vector3.up * _settings.Legs.GroundProbeDown);

            Gizmos.color = isPlanted ? _plantedColor : _steppingColor;
            Gizmos.DrawSphere(foot, FOOT_MARKER_RADIUS);
            Gizmos.DrawLine(home, foot);
        }
#endif
    }
}
