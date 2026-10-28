using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Stage
{
    [CreateAssetMenu(fileName = "CharacterStageSettings", menuName = "VoxTerra/Character Stage Settings")]
    public sealed class CharacterStageSettings : ScriptableObject
    {
        [Tooltip("Character model with its armature, the same one the player prefab uses.")]
        [SerializeField] private GameObject _rigModel;

        [Tooltip("Top of the podium in world blocks. Far from the playable world, so the world is never in view.")]
        [SerializeField] private Vector3Int _position = new Vector3Int(0, 2000, 0);

        [Tooltip("Body radius for the pose, in meters. Matches the player capsule radius.")]
        [SerializeField] private float _bodyRadius = 0.4f;

        [Header("Podium")]
        [Tooltip("Podium radius in blocks of BlockSize.")]
        [SerializeField] private int _radiusInBlocks = 5;

        [Tooltip("Size of one podium block, in meters.")]
        [SerializeField] private float _blockSize = 0.5f;

        [SerializeField] private Color _topColor = new Color(0.55f, 0.5f, 0.42f);
        [SerializeField] private Color _secondTopColor = new Color(0.5f, 0.45f, 0.38f);
        [SerializeField] private Color _backgroundColor = new Color(0.106f, 0.125f, 0.161f);

        [Header("Camera")]
        [Tooltip("Height above the podium for the full-body view, in meters.")]
        [SerializeField] private float _focusHeight = 1.6f;

        [Tooltip("Height above the podium for the face close-up, in meters.")]
        [SerializeField] private float _faceFocusHeight = 1.65f;

        [SerializeField] private float _startDistance = 4f;
        [SerializeField] private float _minDistance = 1.2f;
        [SerializeField] private float _maxDistance = 6f;

        [Tooltip("Meters per wheel step.")]
        [SerializeField] private float _zoomStep = 0.25f;

        [Tooltip("Moves the character right of the screen center at StartDistance, in meters. Scales with zoom to keep its screen position.")]
        [SerializeField] private float _sideShift = 0.8f;

        [Tooltip("Degrees of character turn per screen pixel of mouse drag.")]
        [SerializeField] private float _turnDegreesPerPixel = 0.4f;

        [Tooltip("Starting character turn away from facing the camera, in degrees.")]
        [SerializeField] private float _startYawDegrees = 20f;

        [SerializeField] private float _fieldOfView = 40f;

        public GameObject RigModel => _rigModel;
        public Vector3Int Position => _position;
        public float BodyRadius => _bodyRadius;
        public int RadiusInBlocks => _radiusInBlocks;
        public float BlockSize => _blockSize;
        public Color TopColor => _topColor;
        public Color SecondTopColor => _secondTopColor;
        public Color BackgroundColor => _backgroundColor;
        public float FocusHeight => _focusHeight;
        public float FaceFocusHeight => _faceFocusHeight;
        public float StartDistance => _startDistance;
        public float MinDistance => _minDistance;
        public float MaxDistance => _maxDistance;
        public float ZoomStep => _zoomStep;
        public float SideShift => _sideShift;
        public float TurnDegreesPerPixel => _turnDegreesPerPixel;
        public float StartYawDegrees => _startYawDegrees;
        public float FieldOfView => _fieldOfView;

        public void ApplyRigModelForAuthoring(GameObject rigModel)
        {
            _rigModel = rigModel;
        }
    }
}
