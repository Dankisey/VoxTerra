using System;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Characters.Stage
{
    // Built on first show and kept until the session ends, so reopening the editor is instant.
    public sealed class CharacterStage : ILateTickable, IDisposable
    {
        private const string ROOT_NAME = "Character Stage";
        private const string CAMERA_NAME = "Stage Camera";
        private const string PODIUM_NAME = "Podium";
        private const float FACING_CAMERA_DEGREES = 180f;
        // Draws over the gameplay camera, which keeps rendering the world behind the stage.
        private const float CAMERA_DEPTH = 10f;
        private const float NEAR_CLIP = 0.1f;
        private const float FAR_CLIP = 50f;

        private readonly CharacterStageSettings _settings;
        private readonly Material _material;
        private readonly DiContainer _container;
        private readonly GameObjectFactory _objects;
        private readonly CharacterAssembler _assembler;
        private readonly CharacterAnimationSettings _animation;
        private readonly CharacterRigConstants _rigConstants;
        private readonly BoneBlender _boneBlender;
        private readonly CharacterProportionCalculator _proportions;
        private readonly MovementStep _movementStep;
        private readonly StagePodiumBuilder _podiumBuilder;
        private readonly StageCameraFraming _cameraFraming;

        private GameObject _root;
        private UnityEngine.Camera _camera;
        private Mesh _podiumMesh;
        private StageCharacter _character;
        private float _yawDegrees;
        private float _distance;

        public CharacterStage(
            CharacterStageSettings settings,
            Material material,
            DiContainer container,
            GameObjectFactory objects,
            CharacterAssembler assembler,
            CharacterAnimationSettings animation,
            CharacterRigConstants rigConstants,
            BoneBlender boneBlender,
            CharacterProportionCalculator proportions,
            MovementStep movementStep,
            StagePodiumBuilder podiumBuilder
        )
        {
            _settings = settings;
            _material = material;
            _container = container;
            _objects = objects;
            _assembler = assembler;
            _animation = animation;
            _rigConstants = rigConstants;
            _boneBlender = boneBlender;
            _proportions = proportions;
            _movementStep = movementStep;
            _podiumBuilder = podiumBuilder;
            _cameraFraming = new StageCameraFraming(settings);
        }

        public bool IsShown => _root != null && _root.activeSelf;

        private Vector3 Feet => _settings.Position;

        public void Show(AppearanceSet appearance)
        {
            bool isNew = _root == null;

            if (isNew)
                Build();

            if (isNew || IsShown == false)
                ResetView();

            _root.SetActive(true);
            _character.Show(appearance);
        }

        public void Hide()
        {
            if (_root != null)
                _root.SetActive(false);
        }

        public void Turn(float pixels)
        {
            _yawDegrees -= pixels * _settings.TurnDegreesPerPixel;
        }

        public void Zoom(float steps)
        {
            float distance = _distance - steps * _settings.ZoomStep;
            _distance = Mathf.Clamp(distance, _settings.MinDistance, _settings.MaxDistance);
        }

        public void LateTick()
        {
            if (IsShown == false)
                return;

            Quaternion facing = Quaternion.Euler(0f, FACING_CAMERA_DEGREES + _yawDegrees, 0f);
            _character.Drive(Feet, facing, Time.deltaTime);
            PlaceCamera();
        }

        public void Dispose()
        {
            _character?.Destroy();
            _character = null;

            if (_root != null)
                Object.Destroy(_root);

            if (_podiumMesh != null)
                Object.Destroy(_podiumMesh);
        }

        private void Build()
        {
            _root = new GameObject(ROOT_NAME);
            _camera = CreateCamera();
            CreatePodium();
            _character = new StageCharacter(_root.transform, _settings, _container, _objects, _assembler,
                _animation, _rigConstants, _boneBlender, _proportions, _movementStep
            );
        }

        private UnityEngine.Camera CreateCamera()
        {
            GameObject cameraObject = new GameObject(CAMERA_NAME);
            cameraObject.transform.SetParent(_root.transform, false);
            UnityEngine.Camera camera = cameraObject.AddComponent<UnityEngine.Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = _settings.BackgroundColor;
            camera.depth = CAMERA_DEPTH;
            camera.fieldOfView = _settings.FieldOfView;
            camera.nearClipPlane = NEAR_CLIP;
            camera.farClipPlane = FAR_CLIP;

            return camera;
        }

        private void CreatePodium()
        {
            _podiumMesh = _podiumBuilder.Build(_settings);
            GameObject podium = new GameObject(PODIUM_NAME);
            podium.transform.SetParent(_root.transform, false);
            podium.transform.position = Feet;
            podium.AddComponent<MeshFilter>().sharedMesh = _podiumMesh;
            podium.AddComponent<MeshRenderer>().sharedMaterial = _material;
        }

        private void ResetView()
        {
            _yawDegrees = _settings.StartYawDegrees;
            _distance = _settings.StartDistance;
        }

        // The camera looks along +Z; shifting it left puts the character right of the panel.
        private void PlaceCamera()
        {
            Vector3 focus = Feet + _cameraFraming.FocusAt(_distance);
            Vector3 position = focus + Vector3.back * _distance;
            _camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
        }
    }
}
