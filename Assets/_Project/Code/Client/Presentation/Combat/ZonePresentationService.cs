using System;
using System.Collections.Generic;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает области зон: облако дыма и кольцо ловушки.</summary>
    /// <remarks>
    /// Симуляции здесь нет никакой. Зона живёт на сервере, а сюда приезжают два события:
    /// «появилась вот такая вот здесь» и «исчезла». Всё, что делает сервис, — держит на месте
    /// кучку кубиков и гасит их на исходе срока.
    ///
    /// Срок жизни приезжает в сообщении, и по нему область убирается сама, даже если сообщение
    /// об исчезновении потеряется: у зоны нет потока состояния, и брошенная область осталась бы
    /// стоять навсегда.
    ///
    /// Устройство повторяет <see cref="ProjectilePresentationService"/> — подписка на мосты
    /// игроков, словарь живых visual, кадровый проход. Общего предка у них нет намеренно: пять
    /// строк подписки дешевле, чем базовый класс, в который потом полезет чужая логика.
    /// </remarks>
    public sealed class ZonePresentationService : IInitializable, IDisposable, ITickable
    {
        private static readonly int _tintId = Shader.PropertyToID("_Tint");
        private static readonly int _ghostId = Shader.PropertyToID("_Ghost");

        private readonly NetworkManager _network;
        private readonly CombatVisualCatalog _catalog;
        private readonly Material _material;
        private readonly Material _propMaterial;
        private readonly Dictionary<int, PlayerNetworkBridge> _bridges = new Dictionary<int, PlayerNetworkBridge>();
        private readonly Dictionary<uint, ZoneArea> _areas = new Dictionary<uint, ZoneArea>();
        private readonly List<uint> _expiredKeys = new List<uint>();

        public ZonePresentationService(
            NetworkManager network,
            CombatVisualCatalog catalog,
            Material material,
            Material propMaterial)
        {
            _network = network;
            _catalog = catalog;
            _material = material;
            _propMaterial = propMaterial;
        }

        public void Initialize()
        {
            _network.ClientManager.Objects.OnSpawnedAdd += OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove += OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear += OnSpawnedClear;

            foreach (KeyValuePair<int, NetworkObject> pair in _network.ClientManager.Objects.Spawned)
                OnSpawnedAdd(pair.Key, pair.Value);
        }

        public void Dispose()
        {
            _network.ClientManager.Objects.OnSpawnedAdd -= OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove -= OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear -= OnSpawnedClear;

            foreach (KeyValuePair<int, PlayerNetworkBridge> pair in _bridges)
                Unsubscribe(pair.Value);

            _bridges.Clear();
            DestroyAll();
        }

        public void Tick()
        {
            float deltaTime = Time.deltaTime;

            if (deltaTime <= 0f)
                return;

            _expiredKeys.Clear();

            foreach (KeyValuePair<uint, ZoneArea> pair in _areas)
            {
                if (pair.Value.Advance(deltaTime) == false)
                    continue;

                _expiredKeys.Add(pair.Key);
            }

            for (int index = 0; index < _expiredKeys.Count; index++)
                RemoveArea(_expiredKeys[index]);
        }

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            if (networkObject == null || _bridges.ContainsKey(objectId))
                return;

            if (networkObject.TryGetComponent(out PlayerNetworkBridge bridge) == false)
                return;

            _bridges.Add(objectId, bridge);
            bridge.ZoneSpawned += OnZoneSpawned;
            bridge.ZoneRemoved += OnZoneRemoved;
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_bridges.TryGetValue(objectId, out PlayerNetworkBridge bridge) == false)
                return;

            Unsubscribe(bridge);
            _bridges.Remove(objectId);
        }

        private void OnSpawnedClear()
        {
            foreach (KeyValuePair<int, PlayerNetworkBridge> pair in _bridges)
                Unsubscribe(pair.Value);

            _bridges.Clear();
            DestroyAll();
        }

        private void OnZoneSpawned(ZoneVisualMessage message)
        {
            if (_areas.ContainsKey(message.Key))
                return;

            if (_catalog.TryGetZone(message.DefinitionId, out ZoneVisual visual) == false)
                return;

            _areas.Add(message.Key, new ZoneArea(message, visual, _material, _propMaterial));
        }

        private void OnZoneRemoved(uint key)
        {
            RemoveArea(key);
        }

        private void RemoveArea(uint key)
        {
            if (_areas.TryGetValue(key, out ZoneArea area) == false)
                return;

            area.Destroy();
            _areas.Remove(key);
        }

        private void DestroyAll()
        {
            foreach (KeyValuePair<uint, ZoneArea> pair in _areas)
                pair.Value.Destroy();

            _areas.Clear();
            _expiredKeys.Clear();
        }

        private void Unsubscribe(PlayerNetworkBridge bridge)
        {
            bridge.ZoneSpawned -= OnZoneSpawned;
            bridge.ZoneRemoved -= OnZoneRemoved;
        }

        /// <summary>Одна область на экране: кучка кубиков со своим сроком.</summary>
        private sealed class ZoneArea
        {
            private readonly GameObject _object;
            private readonly Mesh _mesh;
            private readonly MeshRenderer _renderer;
            private readonly MeshRenderer _propRenderer;
            private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
            private readonly ZoneVisual _visual;
            private readonly float _lifetimeSeconds;

            private float _elapsedSeconds;

            /// <remarks>
            /// Меш строится на каждую область свой: раскладка кубиков зависит от ключа зоны,
            /// и общий меш сделал бы все облака одинаковыми. Меш маленький — три десятка
            /// кубиков, — а зоны появляются редко, так что делить его не за что.
            /// </remarks>
            public ZoneArea(ZoneVisualMessage message, ZoneVisual visual, Material material, Material propMaterial)
            {
                _visual = visual;
                _lifetimeSeconds = message.LifetimeSeconds;
                _mesh = visual.Shape == ZoneVisualShape.Ring
                    ? AreaMesh.Ring(message.Radius, visual.CubeSize, visual.CubeCount)
                    : AreaMesh.Cloud(message.Radius, message.Height, visual.CubeSize, visual.CubeCount, message.Key);

                _object = new GameObject("ZoneArea");
                _object.transform.position = message.Position;
                _object.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _renderer = _object.AddComponent<MeshRenderer>();
                _renderer.sharedMaterial = material;
                _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _renderer.receiveShadows = false;
                _propRenderer = CreateProp(visual.PropMesh, propMaterial);
                ApplyTint(1f);
            }

            /// <summary>
            /// Кладёт в середину области её предмет — у ловушки это шайба, которая долетела.
            /// </summary>
            /// <remarks>
            /// Отдельным объектом, а не куском общего меша: у предмета свой меш из <c>.vox</c>,
            /// и переписывать его вершины ради одной области незачем. Поднимается он на
            /// половину своей высоты, потому что позиция зоны — это пол, а пивот модели
            /// стоит в середине: иначе шайба наполовину уходит в землю.
            /// </remarks>
            private GameObject CreatePropObject(Mesh mesh)
            {
                GameObject prop = new GameObject("ZoneProp");
                prop.transform.SetParent(_object.transform, false);
                prop.transform.localPosition = new Vector3(0f, mesh.bounds.extents.y, 0f);

                return prop;
            }

            /// <remarks>
            /// Материал у предмета <b>не тот же, что у области</b>: область — это подсветка,
            /// она unlit и полупрозрачная, а шайба ловушки лежит в мире и обязана выглядеть
            /// предметом. Ей достаётся обычный материал персонажей и оружия — тот же, которым
            /// она рисовалась в полёте, — а гаснет она на исходе срока тем же растворением,
            /// каким уходит в невидимость персонаж.
            /// </remarks>
            private MeshRenderer CreateProp(Mesh mesh, Material material)
            {
                if (mesh == null || material == null)
                    return null;

                GameObject prop = CreatePropObject(mesh);
                prop.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = prop.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                return renderer;
            }

            /// <summary>Возвращает <c>true</c>, когда область пора убрать по своему сроку.</summary>
            public bool Advance(float deltaTime)
            {
                _elapsedSeconds += deltaTime;

                _object.transform.Rotate(Vector3.up, _visual.SpinDegreesPerSecond * deltaTime, Space.World);
                _object.transform.position += Vector3.up * (_visual.RiseMetersPerSecond * deltaTime);
                ApplyTint(FadeOf());

                return _elapsedSeconds >= _lifetimeSeconds;
            }

            public void Destroy()
            {
                UnityEngine.Object.Destroy(_object);
                UnityEngine.Object.Destroy(_mesh);
            }

            /// <summary>Во сколько раз область прозрачнее к этому моменту жизни.</summary>
            /// <remarks>
            /// Гаснет она только в конце: область, тающая с первой секунды, читается как
            /// уже исчезающая, и игрок перестаёт ей верить.
            /// </remarks>
            private float FadeOf()
            {
                float fadeSeconds = _lifetimeSeconds * _visual.FadeShare;

                if (fadeSeconds <= 0f)
                    return 1f;

                float remaining = _lifetimeSeconds - _elapsedSeconds;

                return remaining >= fadeSeconds ? 1f : Mathf.Max(0f, remaining / fadeSeconds);
            }

            /// <summary>Ставит область и её предмет на заданную долю видимости.</summary>
            /// <remarks>
            /// <b>Предмет области сплошной, а сама область — нет.</b> Кольцо и облако задуманы
            /// полупрозрачными, у них своя альфа в каталоге; шайба ловушки — это предмет,
            /// который лежит на земле, и просвечивать он не должен. Общая альфа отдавала ему
            /// прозрачность кольца, и шайба выглядела призраком.
            ///
            /// Гаснет предмет не альфой, а тем же растворением, каким уходит в невидимость
            /// персонаж: материал у него непрозрачный, и альфы в нём просто нет.
            /// </remarks>
            private void ApplyTint(float fade)
            {
                Color color = _visual.Color;
                color.a = _visual.Color.a * fade;
                _properties.SetColor(_tintId, color);
                _renderer.SetPropertyBlock(_properties);

                if (_propRenderer == null)
                    return;

                _properties.SetColor(_tintId, Color.white);
                _properties.SetFloat(_ghostId, 1f - Mathf.Clamp01(fade));
                _propRenderer.SetPropertyBlock(_properties);
            }
        }
    }
}
