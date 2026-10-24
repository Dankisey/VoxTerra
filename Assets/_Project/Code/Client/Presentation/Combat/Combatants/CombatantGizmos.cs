using UnityEngine;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using UnityCamera = UnityEngine.Camera;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    [DisallowMultipleComponent]
    public sealed class CombatantGizmos : MonoBehaviour
    {
        private const float LABEL_HEIGHT = 0.15f;

#if UNITY_EDITOR
        private readonly CombatantShapeLines _lines = new CombatantShapeLines(bodyHitboxFinderDependency: new BodyHitboxFinder());
#endif

        [Tooltip("Yellow: the world-aligned box used for collisions with voxel blocks.")]
        [SerializeField] private bool _showVoxelCollision = true;

        [Tooltip("Cyan: the full-height cylinder used to separate characters. It has flat ends.")]
        [SerializeField] private bool _showSeparation;

        [Tooltip("Orange torso / red head: BodyHitbox zones from ECS, with the same yaw as combat queries.")]
        [SerializeField] private bool _showCombatZones = true;

        [Tooltip("Move combat zones to the visible model root, keeping their ECS size and yaw. Voxel collision and separation always stay at the simulation position.")]
        [SerializeField] private bool _followDisplayedModel;

        [Tooltip("Show a legend for the selected character only.")]
        [SerializeField] private bool _showLabels = true;

        private ICombatantView _view;
        private GameContext _game;
        private BodyHitboxFinder _bodyHitboxFinder;
        [Zenject.Inject]
        public void InjectCalculators(BodyHitboxFinder bodyHitboxFinderDependency)
        {
            _bodyHitboxFinder = bodyHitboxFinderDependency;
        }

        public void Bind(ICombatantView view, GameContext game)
        {
            _view = view;
            _game = game;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            bool isGameCamera = UnityCamera.current != null && UnityCamera.current.cameraType == CameraType.Game;
            bool hasView = _view != null && _view.ExistsInScene && _game != null;

            if (isGameCamera || hasView == false)
                return;

            GameEntity body = _game.GetEntityWithNetworkId(_view.NetworkId);
            bool hasBody = body != null && body.isEnabled && body.hasPosition;

            if (hasBody == false)
                return;

            Transform displayedBody = _view.VisibleBody;
            Vector3 feet = body.position.Value;
            bool hasDisplayedBody = displayedBody != null;
            bool showsHitboxes = _showCombatZones && (_followDisplayedModel == false || hasDisplayedBody);
            Vector3 combatFeet = _followDisplayedModel && hasDisplayedBody ? displayedBody.position : feet;
            _lines.Clear();

            if (_showVoxelCollision)
                _lines.AddVoxelCollision(body, feet);

            if (_showSeparation)
                _lines.AddSeparation(body, feet);

            if (showsHitboxes)
                _lines.AddHitboxes(body, combatFeet, _bodyHitboxFinder.RotationOf(body));

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;

            try
            {
                Gizmos.matrix = Matrix4x4.identity;

                foreach (CombatantShapeLines.Line line in _lines.Lines)
                {
                    Gizmos.color = line.Color;
                    Gizmos.DrawLine(line.Start, line.End);
                }

                Transform selected = UnityEditor.Selection.activeTransform;
                bool isSelected = selected != null && (selected.IsChildOf(transform) || transform.IsChildOf(selected));

                if (_showLabels && isSelected && _lines.Lines.Count > 0)
                    DrawLabel(body, combatFeet, showsHitboxes);
            }
            finally
            {
                Gizmos.matrix = previousMatrix;
                Gizmos.color = previousColor;
            }
        }

        private void DrawLabel(GameEntity body, Vector3 feet, bool showsHitboxes)
        {
            float height = body.hasCapsuleShape ? body.capsuleShape.Height : 0f;
            string label = string.Empty;

            if (showsHitboxes)
            {
                label = _followDisplayedModel ? "Hitboxes at displayed model" : "Hitboxes at simulation feet";
                label += body.hasBodyHitbox ? "\nHitboxes: torso orange / head red" : "\nHitbox: movement box fallback";
            }

            if (body.hasCapsuleShape)
            {
                if (_showVoxelCollision)
                    label += "\nVoxel collision: yellow box (simulation)";

                if (_showSeparation)
                    label += "\nBody separation: cyan cylinder (simulation)";
            }

            Matrix4x4 previousMatrix = UnityEditor.Handles.matrix;

            try
            {
                UnityEditor.Handles.matrix = Matrix4x4.identity;
                UnityEditor.Handles.Label(feet + Vector3.up * (height + LABEL_HEIGHT), label.TrimStart('\n'));
            }
            finally
            {
                UnityEditor.Handles.matrix = previousMatrix;
            }
        }
#endif
    }
}
