using _Project.Code.Shared.Net.Messages;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Zones
{
    /// <summary>Одна область на экране: кучка кубиков со своим сроком и, может быть, предмет в середине.</summary>
    /// <remarks>
    /// Меш у каждой области свой: раскладка кубиков зависит от ключа зоны, а общий меш сделал бы
    /// все облака одинаковыми.
    /// </remarks>
    public sealed class ZoneArea
    {
        private const float FULLY_SHOWN = 1f;

        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int GhostId = Shader.PropertyToID("_Ghost");

        private readonly GameObject _object;
        private readonly Mesh _mesh;
        private readonly MeshRenderer _renderer;
        private readonly MeshRenderer _propRenderer;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly ZoneVisual _visual;
        private readonly float _lifetimeSeconds;

        private float _elapsedSeconds;

        public ZoneArea(ZoneVisualMessage message, ZoneVisual visual, Material material, Material propMaterial)
        {
            _visual = visual;
            _lifetimeSeconds = message.LifetimeSeconds;
            _mesh = BuildMesh(message, visual);

            _object = new GameObject("ZoneArea");
            _object.transform.position = message.Position;
            _renderer = AddRenderer(_object, _mesh, material);
            _propRenderer = CreateProp(visual.PropMesh, propMaterial);

            ApplyVisibility(FULLY_SHOWN);
        }

        /// <summary>Возвращает <c>true</c>, когда область пора убрать по своему сроку.</summary>
        public bool IsFinished => _elapsedSeconds >= _lifetimeSeconds;

        public void Advance(float deltaTime)
        {
            _elapsedSeconds += deltaTime;

            _object.transform.Rotate(Vector3.up, _visual.SpinDegreesPerSecond * deltaTime, Space.World);
            _object.transform.position += Vector3.up * (_visual.RiseMetersPerSecond * deltaTime);
            ApplyVisibility(VisibilityNow());
        }

        public void Destroy()
        {
            Object.Destroy(_object);
            Object.Destroy(_mesh);
        }

        private static Mesh BuildMesh(ZoneVisualMessage message, ZoneVisual visual)
        {
            if (visual.Shape == ZoneVisualShape.Ring)
                return AreaMesh.Ring(message.Radius, visual.CubeSize, visual.CubeCount);

            return AreaMesh.Cloud(message.Radius, message.Height, visual.CubeSize, visual.CubeCount, message.Key);
        }

        /// <remarks>
        /// Предмет рисуется материалом персонажей, а не области: область — unlit-подсветка,
        /// а шайба ловушки — вещь в мире. Поднят на половину высоты: пивот модели в середине,
        /// а позиция зоны — пол.
        /// </remarks>
        private MeshRenderer CreateProp(Mesh mesh, Material material)
        {
            if (mesh == null || material == null)
                return null;

            GameObject prop = new GameObject("ZoneProp");
            prop.transform.SetParent(_object.transform, false);
            prop.transform.localPosition = new Vector3(0f, mesh.bounds.extents.y, 0f);

            return AddRenderer(prop, mesh, material);
        }

        private static MeshRenderer AddRenderer(GameObject owner, Mesh mesh, Material material)
        {
            owner.AddComponent<MeshFilter>().sharedMesh = mesh;

            MeshRenderer renderer = owner.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return renderer;
        }

        /// <remarks>Гаснет только в конце: область, тающая с первой секунды, выглядит уже исчезающей.</remarks>
        private float VisibilityNow()
        {
            float fadeSeconds = _lifetimeSeconds * _visual.FadeShare;

            if (fadeSeconds <= 0f)
                return FULLY_SHOWN;

            float remainingSeconds = _lifetimeSeconds - _elapsedSeconds;

            if (remainingSeconds >= fadeSeconds)
                return FULLY_SHOWN;

            return Mathf.Max(0f, remainingSeconds / fadeSeconds);
        }

        /// <remarks>
        /// Область гаснет альфой, а предмет — растворением, как персонаж в невидимости: он сплошной,
        /// и общая альфа сделала бы шайбу призраком.
        /// </remarks>
        private void ApplyVisibility(float visibility)
        {
            Color color = _visual.Color;
            color.a = _visual.Color.a * visibility;
            _properties.SetColor(TintId, color);
            _renderer.SetPropertyBlock(_properties);

            if (_propRenderer == null)
                return;

            _properties.SetColor(TintId, Color.white);
            _properties.SetFloat(GhostId, 1f - Mathf.Clamp01(visibility));
            _propRenderer.SetPropertyBlock(_properties);
        }
    }
}
