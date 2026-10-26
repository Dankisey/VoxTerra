using System;
using _Project.Code.Client.Presentation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Poses.Preview
{
    internal sealed class PoseTrackPreviewScene : IDisposable
    {
        private const float FIELD_OF_VIEW = 30f;
        private const float NEAR_CLIP = 0.05f;
        private const float FAR_CLIP = 100f;
        private const float GROUND_SIZE = 8f;
        private const float KEY_LIGHT_INTENSITY = 1.2f;
        private const float FILL_LIGHT_INTENSITY = 0.6f;

        private readonly Vector3 _keyLightAngles = new Vector3(40f, 40f, 0f);
        private readonly Color _ambient = new Color(0.35f, 0.35f, 0.38f);
        private readonly Color _groundColor = new Color(0.36f, 0.37f, 0.35f);

        private readonly PreviewRenderUtility _preview;
        private GameObject _ground;
        private Material _groundMaterial;

        public PoseTrackPreviewScene(Color background)
        {
            _preview = new PreviewRenderUtility();
            _preview.camera.fieldOfView = FIELD_OF_VIEW;
            _preview.camera.nearClipPlane = NEAR_CLIP;
            _preview.camera.farClipPlane = FAR_CLIP;
            _preview.camera.clearFlags = CameraClearFlags.SolidColor;
            _preview.camera.backgroundColor = background;
            _preview.lights[0].intensity = KEY_LIGHT_INTENSITY;
            _preview.lights[0].transform.rotation = Quaternion.Euler(_keyLightAngles);
            _preview.lights[1].intensity = FILL_LIGHT_INTENSITY;
            _preview.ambientColor = _ambient;
            CreateGround();
        }

        public Camera Camera => _preview.camera;

        public void Add(GameObject root)
        {
            _preview.AddSingleGO(root);
        }

        public void PlaceCamera(Vector3 focus, float pitch, float yaw, float distance)
        {
            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            _preview.camera.transform.SetPositionAndRotation(focus + orbit * new Vector3(0f, 0f, -distance), orbit);
        }

        public void Draw(Rect view)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            _preview.BeginPreview(view, GUIStyle.none);
            _preview.Render(true);
            _preview.EndAndDrawPreview(view);
        }

        public Texture2D RenderStill(int width, int height)
        {
            _preview.BeginStaticPreview(new Rect(0f, 0f, width, height));
            _preview.Render(true);

            return _preview.EndStaticPreview();
        }

        public void Dispose()
        {
            if (_ground != null)
                Object.DestroyImmediate(_ground);

            if (_groundMaterial != null)
                Object.DestroyImmediate(_groundMaterial);

            _preview.Cleanup();
        }

        private void CreateGround()
        {
            _groundMaterial = new Material(Shader.Find(ShaderNames.LIT)) { hideFlags = HideFlags.HideAndDontSave };
            _groundMaterial.color = _groundColor;

            _ground = EditorUtility.CreateGameObjectWithHideFlags("Ground", HideFlags.HideAndDontSave, typeof(MeshFilter), typeof(MeshRenderer));
            _ground.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            _ground.GetComponent<MeshRenderer>().sharedMaterial = _groundMaterial;
            _ground.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            _ground.transform.localScale = Vector3.one * GROUND_SIZE;
            _preview.AddSingleGO(_ground);
        }
    }
}
