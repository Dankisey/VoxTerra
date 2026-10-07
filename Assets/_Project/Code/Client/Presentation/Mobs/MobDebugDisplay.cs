using System;
using System.Collections.Generic;
using System.Text;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Navigation;
using _Project.Code.Shared.Gameplay.Features.Pack;
using Entitas;
using FishNet.Managing;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Ctrl+F2: пути, короткие подписи и компактные данные ближайших существ и лагеря у края экрана.</summary>
    /// <remarks>
    /// Только на хосте: путь и поведение живут в серверных сущностях и не реплицируются, отдельный клиент
    /// их не видит, и подписей у него нет. Читает компоненты и ничего в них не пишет. Зелёный путь доходит
    /// до цели, красный обрывается у ближайшего достижимого места.
    /// </remarks>
    public sealed class MobDebugDisplay : IInitializable, ILateTickable, IDisposable
    {
        private const string OBJECT_NAME = "MobDebugDisplay";
        private const float LINE_WIDTH = 0.08f;
        private const float LINE_LIFT = 0.15f;
        private const float LABEL_HEIGHT = 0.6f;
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const int MAX_PANEL_MOBS = 4;
        private const int SMALL_PANEL_MOBS = 2;
        private const int SMALL_SCREEN_HEIGHT = 650;
        private const int PANEL_LINES = 13;
        private const int PANEL_WIDTH = 430;
        private const float VITALS_SPACE = 60f;
        private const float REFRESH_INTERVAL_SECONDS = 0.1f;

        private static readonly Color ReachingColor = new Color(0.3f, 1f, 0.4f, 0.9f);
        private static readonly Color FailingColor = new Color(1f, 0.35f, 0.3f, 0.9f);

        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Dictionary<uint, LineRenderer> _lines = new Dictionary<uint, LineRenderer>();
        private readonly HashSet<uint> _shown = new HashSet<uint>();
        private readonly List<uint> _gone = new List<uint>();
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly StringBuilder _text = new();
        private readonly IGroup<GameEntity> _mobs;
        private readonly Material _lineMaterial;
        private readonly MobSettings _settings;
        private readonly NetworkManager _network;
        private readonly MobCampDebugText _campText;

        private GameObject _root;
        private MobDebugLabels _labels;
        private DebugOverlayView _panel;
        private bool _isVisible;
        private float _refreshCountdown;
        private Vector3 _cameraPosition;
        private int _page;

        public MobDebugDisplay(Contexts contexts, NetworkManager network, Material lineMaterial, [InjectOptional] MobSettings settings)
        {
            _mobs = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.NetworkId, GameMatcher.Position));
            _lineMaterial = lineMaterial;
            _settings = settings;
            _network = network;
            _campText = new MobCampDebugText(contexts.game);
        }

        private int MobsPerPage => Screen.height < SMALL_SCREEN_HEIGHT ? SMALL_PANEL_MOBS : MAX_PANEL_MOBS;

        public void Initialize()
        {
            _root = new GameObject(OBJECT_NAME);
            _labels = _root.AddComponent<MobDebugLabels>();
            _root.SetActive(false);
            _panel = DebugOverlayView.Create(OBJECT_NAME + "Panel", PANEL_LINES, PANEL_WIDTH, DebugOverlayCorner.BottomLeft)
                .WithVerticalOffset(VITALS_SPACE);
        }

        public void LateTick()
        {
            if (IsTogglePressed())
            {
                _isVisible = _isVisible == false;
                _root.SetActive(_isVisible);
                _panel.Toggle();
                _refreshCountdown = 0f;
            }

            if (_isVisible == false)
                return;

            _labels.Clear();
            _shown.Clear();

            foreach (GameEntity mob in _mobs.GetEntities(_buffer))
                Show(mob);

            HideGoneLines();
            HandlePageKeys();
            RefreshPanel();
        }

        public void Dispose()
        {
            if (_root != null)
                Object.Destroy(_root);

            if (_panel != null)
                Object.Destroy(_panel.gameObject);
        }

        private static bool IsTogglePressed()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || keyboard.f2Key.wasPressedThisFrame == false)
                return false;

            return keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
        }

        /// <remarks>Существо без состояния поведения — зеркало отдельного клиента: показывать нечего.</remarks>
        private void Show(GameEntity mob)
        {
            if (mob.hasMobBehaviourState == false)
                return;

            uint networkId = mob.networkId.Value;
            Vector3 head = (Vector3)mob.position.Value + Vector3.up * (HeightOf(mob) + LABEL_HEIGHT);
            _labels.Add(head, "#" + networkId + " " + StateNameOf(mob));

            if (mob.hasPath == false || mob.path.Waypoints == null || mob.path.Waypoints.Length == 0)
                return;

            _shown.Add(networkId);
            DrawPath(LineOf(networkId), mob);
        }

        private void DrawPath(LineRenderer line, GameEntity mob)
        {
            PathComponent path = mob.path;
            _points.Clear();
            _points.Add(Lifted(mob.position.Value));

            int first = mob.hasMobSteering ? Math.Max(mob.mobSteering.WaypointIndex, 1) : 1;

            for (int index = first; index < path.Waypoints.Length; index++)
                _points.Add(Lifted(path.Waypoints[index].Feet));

            Color color = path.ReachesGoal ? ReachingColor : FailingColor;
            line.startColor = color;
            line.endColor = color;
            line.positionCount = _points.Count;
            line.SetPositions(_points.ToArray());
            line.enabled = true;
        }

        private string LabelOf(GameEntity mob)
        {
            string state = StateNameOf(mob);
            string target = mob.hasMobTarget ? " → #" + mob.mobTarget.NetworkId + (mob.hasMobSight ? " seen" : " lost") : string.Empty;
            string speed = mob.hasMobSteering ? " · speed " + mob.mobSteering.SpeedShare.ToString("0.00") : string.Empty;
            string arrived = mob.isMobArrived ? " · arrived" : string.Empty;
            string pack = PackTextOf(mob);

            return "#" + mob.networkId.Value + " " + state + target + pack + "\n" + PathTextOf(mob) + speed + arrived;
        }

        private void RefreshPanel()
        {
            _refreshCountdown -= Time.unscaledDeltaTime;

            if (_refreshCountdown > 0f)
                return;

            _refreshCountdown = REFRESH_INTERVAL_SECONDS;

            if (_network.IsServerStarted == false)
            {
                _panel.SetText("Mobs · Ctrl+F2\nAI, paths, camp bounds and timers: server only");

                return;
            }

            UnityEngine.Camera camera = UnityEngine.Camera.main;
            _cameraPosition = camera != null ? camera.transform.position : Vector3.zero;
            _buffer.Sort(CompareDistance);
            int mobsPerPage = MobsPerPage;
            int pages = Math.Max((_buffer.Count + mobsPerPage - 1) / mobsPerPage, 1);
            _page = Math.Min(_page, pages - 1);
            int first = _page * mobsPerPage;
            int shownCount = Math.Min(_buffer.Count - first, mobsPerPage);
            _text.Clear();
            _text.AppendLine($"Mobs · Ctrl+F2 · {_page + 1}/{pages} · PgUp/PgDn · ←/→");

            for (int index = 0; index < shownCount; index++)
                _text.AppendLine(LabelOf(_buffer[first + index]));

            _text.Append(_campText.Build(_cameraPosition));
            _panel.SetText(_text.ToString());
        }

        private void HandlePageKeys()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            bool isPrevious = keyboard.pageUpKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
            bool isNext = keyboard.pageDownKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;

            if (isPrevious == false && isNext == false)
                return;

            int lastPage = Math.Max((_buffer.Count - 1) / MobsPerPage, 0);
            _page = Math.Max(0, Math.Min(_page + (isNext ? 1 : -1), lastPage));
            _refreshCountdown = 0f;
        }

        private int CompareDistance(GameEntity first, GameEntity second)
        {
            float firstDistance = ((Vector3)first.position.Value - _cameraPosition).sqrMagnitude;
            float secondDistance = ((Vector3)second.position.Value - _cameraPosition).sqrMagnitude;
            int comparison = firstDistance.CompareTo(secondDistance);

            return comparison != 0 ? comparison : first.networkId.Value.CompareTo(second.networkId.Value);
        }

        private string PackTextOf(GameEntity mob)
        {
            bool hasPack = mob.hasMobPackId && mob.mobPackId.Value != MobSpawn.NO_PACK;

            if (hasPack == false)
                return string.Empty;

            string turn = PackAttackPermissionRules.HasPermission(mob) ? "turn" : "wait";

            return " · pack #" + mob.mobPackId.Value + " · " + turn;
        }

        private string StateNameOf(GameEntity mob)
        {
            if (mob.hasMobBehaviourState == false || _settings == null)
                return "?";

            MobBehaviourDefinition behaviour = _settings.SpeciesById(mob.mobSpeciesId.Value)?.Behaviour;
            int index = mob.mobBehaviourState.StateIndex;

            return behaviour != null && behaviour.HasState(index) ? behaviour.StateAt(index).Name : "starting";
        }

        private static string PathTextOf(GameEntity mob)
        {
            if (mob.hasFindPathSelfRequest)
                return "path: searching";

            if (mob.hasPath == false)
                return "path: none";

            PathComponent path = mob.path;
            string answer = path.ReachesGoal ? "reaches goal" : "stops short: " + path.Failure;

            return "path " + answer + " · " + path.Waypoints.Length + " points · " + path.VisitedNodes + " cells";
        }

        private LineRenderer LineOf(uint networkId)
        {
            if (_lines.TryGetValue(networkId, out LineRenderer line))
                return line;

            GameObject lineObject = new GameObject("Path " + networkId);
            lineObject.transform.SetParent(_root.transform, false);
            line = lineObject.AddComponent<LineRenderer>();
            line.sharedMaterial = _lineMaterial;
            line.widthMultiplier = LINE_WIDTH;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            _lines[networkId] = line;

            return line;
        }

        private void HideGoneLines()
        {
            _gone.Clear();

            foreach (KeyValuePair<uint, LineRenderer> pair in _lines)
            {
                if (_shown.Contains(pair.Key) == false)
                    _gone.Add(pair.Key);
            }

            foreach (uint networkId in _gone)
            {
                Object.Destroy(_lines[networkId].gameObject);
                _lines.Remove(networkId);
            }
        }

        private static float HeightOf(GameEntity mob)
        {
            return mob.hasCapsuleShape ? mob.capsuleShape.Height : 1f;
        }

        private static Vector3 Lifted(Unity.Mathematics.float3 feet)
        {
            return (Vector3)feet + Vector3.up * LINE_LIFT;
        }
    }
}
