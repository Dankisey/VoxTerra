using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Окно предпросмотра дорожки: её хозяин играет её на настоящей модели, время — ползунком или кнопкой.</summary>
    /// <remarks>
    /// Модель живёт в своей сцене предпросмотра, а не в открытой: окно не делает сцену изменённой. Правка дорожки
    /// в инспекторе видна сразу — окно замечает изменённый ассет и проходит путь до нынешнего кадра заново.
    /// </remarks>
    public sealed class PoseTrackPreviewWindow : EditorWindow
    {
        private const string TITLE = "Pose Track";
        private const float FRAMES_PER_SECOND = 1f / HumanoidPoseStand.FRAME_SECONDS;
        private const float MIN_SPEED = 0.1f;
        private const float MAX_SPEED = 2f;
        private const float NORMAL_SPEED = 1f;
        private const float PHASE_BAR_HEIGHT = 18f;
        private const int TIMELINE_LINES = 2;
        private const float TIMELINE_PADDING = 28f;
        private const float MIN_VIEW_HEIGHT = 100f;
        private const float ORBIT_DEGREES_PER_PIXEL = 0.4f;
        private const float ZOOM_PER_SCROLL = 0.08f;
        private const float MIN_DISTANCE = 1.2f;
        private const float MAX_DISTANCE = 12f;
        private const float MIN_PITCH = -10f;
        private const float MAX_PITCH = 80f;
        private const float FIELD_OF_VIEW = 30f;
        private const float NEAR_CLIP = 0.05f;
        private const float FAR_CLIP = 100f;
        private const float GROUND_SIZE = 8f;
        private const int LEFT_MOUSE_BUTTON = 0;
        private const float TRACK_FIELD_WIDTH = 220f;
        private const float PLAY_BUTTON_WIDTH = 70f;
        private const float CURSOR_WIDTH = 2f;
        private const float KEY_LIGHT_INTENSITY = 1.2f;
        private const float FILL_LIGHT_INTENSITY = 0.6f;
        private const float START_YAW = 200f;
        private const float START_PITCH = 12f;
        private const float START_DISTANCE = 4.5f;

        private static readonly Vector3 KeyLightAngles = new Vector3(40f, 40f, 0f);
        private static readonly Color Ambient = new Color(0.35f, 0.35f, 0.38f);

        private static readonly Color Background = new Color(0.2f, 0.21f, 0.23f);
        private static readonly Color GroundColor = new Color(0.36f, 0.37f, 0.35f);
        private static readonly Color[] PhaseColors =
        {
            new Color(0.35f, 0.55f, 0.85f),
            new Color(0.9f, 0.45f, 0.3f),
            new Color(0.45f, 0.75f, 0.45f),
            new Color(0.75f, 0.6f, 0.9f)
        };

        [SerializeField] private PoseTrack _track;
        [SerializeField] private int _playIndex;
        [SerializeField] private float _speed = NORMAL_SPEED;
        [SerializeField] private float _yaw = START_YAW;
        [SerializeField] private float _pitch = START_PITCH;
        [SerializeField] private float _distance = START_DISTANCE;

        private readonly List<PoseTrackPlay> _plays = new List<PoseTrackPlay>();

        private PreviewRenderUtility _preview;
        private GameObject _ground;
        private Material _groundMaterial;
        private PoseTrackPreviewRunner _runner;
        private float _frame;
        private bool _isPlaying;
        private double _lastUpdateTime;
        private int _trackVersion;

        [MenuItem("CubePG/Poses/Pose Track Preview")]
        public static void OpenEmpty()
        {
            GetWindow<PoseTrackPreviewWindow>(TITLE);
        }

        public static void Open(PoseTrack track)
        {
            PoseTrackPreviewWindow window = GetWindow<PoseTrackPreviewWindow>(TITLE);
            window.ShowTrack(track);
        }

        /// <summary>Модели остаётся высота окна без панели сверху и блока времени снизу: иначе он уходит за край.</summary>
        private float ViewHeight
        {
            get
            {
                float line = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                float timeline = PHASE_BAR_HEIGHT + TIMELINE_LINES * line + TIMELINE_PADDING;

                return Mathf.Max(MIN_VIEW_HEIGHT, position.height - EditorStyles.toolbar.fixedHeight - timeline);
            }
        }

        private int LastFrame => _runner == null ? 0 : _runner.ShownFrames - 1;

        private PoseTrackPlay CurrentPlay => _plays.Count == 0 ? null : _plays[Mathf.Clamp(_playIndex, 0, _plays.Count - 1)];

        private void OnEnable()
        {
            CreatePreview();
            EditorApplication.update += OnEditorUpdate;
            Undo.undoRedoPerformed += OnUndoRedo;
            _lastUpdateTime = EditorApplication.timeSinceStartup;
            ShowTrack(_track);
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            Undo.undoRedoPerformed -= OnUndoRedo;
            _runner?.Dispose();
            _runner = null;

            if (_ground != null)
                DestroyImmediate(_ground);

            if (_groundMaterial != null)
                DestroyImmediate(_groundMaterial);

            _preview?.Cleanup();
            _preview = null;
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (_runner == null)
            {
                EditorGUILayout.HelpBox(EmptyMessage(), MessageType.Info);

                return;
            }

            Rect view = GUILayoutUtility.GetRect(position.width, ViewHeight, GUILayout.ExpandWidth(true));
            OrbitCamera(view);
            DrawModel(view);
            DrawTimeline();
        }

        private void ShowTrack(PoseTrack track)
        {
            _track = track;
            _plays.Clear();

            if (track != null)
                _plays.AddRange(new PoseTrackPlayFinder().FindPlaysOf(track));

            _frame = 0f;
            _isPlaying = false;
            StartPlay();
        }

        private void StartPlay()
        {
            _runner?.Dispose();
            _runner = null;
            PoseTrackPlay play = CurrentPlay;

            if (play != null && _preview != null)
                _runner = new PoseTrackPreviewRunner(play, root => _preview.AddSingleGO(root));

            _frame = Mathf.Clamp(_frame, 0f, LastFrame);
            _trackVersion = _track == null ? 0 : EditorUtility.GetDirtyCount(_track);
            Repaint();
        }

        private string EmptyMessage()
        {
            if (_track == null)
                return "Pick a pose track to preview.";

            return "Nothing in the game plays this track yet. Link it to a strike, an ability, a bow shot or the stagger seat to see it here.";
        }

        private void OnEditorUpdate()
        {
            double now = EditorApplication.timeSinceStartup;
            float deltaTime = (float)(now - _lastUpdateTime);
            _lastUpdateTime = now;

            RestartIfTrackChanged();

            if (_isPlaying == false || _runner == null)
                return;

            _frame += deltaTime * FRAMES_PER_SECOND * _speed;

            if (_frame > LastFrame)
                _frame = 0f;

            Repaint();
        }

        private void OnUndoRedo()
        {
            RestartIfTrackChanged();
            Repaint();
        }

        /// <remarks>Правка дорожки меняет весь путь до нынешнего кадра, поэтому он проходится заново.</remarks>
        private void RestartIfTrackChanged()
        {
            if (_track == null || _runner == null)
                return;

            int version = EditorUtility.GetDirtyCount(_track);

            if (version == _trackVersion)
                return;

            _trackVersion = version;
            _runner.Restart();
            Repaint();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                PoseTrack track = (PoseTrack)EditorGUILayout.ObjectField(_track, typeof(PoseTrack), false, GUILayout.Width(TRACK_FIELD_WIDTH));

                if (track != _track)
                    ShowTrack(track);

                if (_plays.Count == 0)
                    return;

                string[] labels = new string[_plays.Count];

                for (int index = 0; index < _plays.Count; index++)
                    labels[index] = _plays[index].Label;

                int playIndex = EditorGUILayout.Popup(Mathf.Clamp(_playIndex, 0, _plays.Count - 1), labels, EditorStyles.toolbarPopup);

                if (playIndex != _playIndex)
                {
                    _playIndex = playIndex;
                    StartPlay();
                }
            }
        }

        private void OrbitCamera(Rect view)
        {
            Event input = Event.current;
            bool isInView = view.Contains(input.mousePosition);

            if (input.type == EventType.MouseDrag && input.button == LEFT_MOUSE_BUTTON && isInView)
            {
                _yaw += input.delta.x * ORBIT_DEGREES_PER_PIXEL;
                _pitch = Mathf.Clamp(_pitch + input.delta.y * ORBIT_DEGREES_PER_PIXEL, MIN_PITCH, MAX_PITCH);
                input.Use();
            }

            if (input.type == EventType.ScrollWheel && isInView)
            {
                _distance = Mathf.Clamp(_distance * (1f + input.delta.y * ZOOM_PER_SCROLL), MIN_DISTANCE, MAX_DISTANCE);
                input.Use();
            }
        }

        private void DrawModel(Rect view)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            _runner.ShowFrame(Mathf.FloorToInt(_frame));

            Camera camera = _preview.camera;
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            camera.transform.SetPositionAndRotation(_runner.FocusPoint + orbit * new Vector3(0f, 0f, -_distance), orbit);

            _preview.BeginPreview(view, GUIStyle.none);
            _preview.Render(true);
            _preview.EndAndDrawPreview(view);
        }

        private void DrawTimeline()
        {
            PoseTrackPlay play = CurrentPlay;
            int shownTicks = play.ShownTicks;
            float framesPerTick = HumanoidPoseStand.FRAMES_PER_TICK;
            float lastTick = LastFrame / framesPerTick;

            DrawPhaseBar(play, shownTicks);
            float tick = EditorGUILayout.Slider(PhaseNameAt(play, _frame / framesPerTick), _frame / framesPerTick, 0f, lastTick);
            _frame = tick * framesPerTick;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_isPlaying ? "Pause" : "Play", GUILayout.Width(PLAY_BUTTON_WIDTH)))
                    _isPlaying = _isPlaying == false;

                _speed = EditorGUILayout.Slider("Speed", _speed, MIN_SPEED, MAX_SPEED);
            }
        }

        /// <summary>Подпись ползунка: фаза под меткой времени, после действия — возврат в стойку.</summary>
        private static string PhaseNameAt(PoseTrackPlay play, float tick)
        {
            foreach (PosePhaseMark phase in play.Phases)
            {
                bool isInPhase = tick >= phase.StartTick && tick < phase.EndTick;

                if (isInPhase)
                    return phase.Phase + ", tick";
            }

            return "Back to stance, tick";
        }

        /// <remarks>После последней фазы остаётся серый хвост: поза уходит в стойку.</remarks>
        private void DrawPhaseBar(PoseTrackPlay play, int shownTicks)
        {
            Rect bar = GUILayoutUtility.GetRect(position.width, PHASE_BAR_HEIGHT);
            EditorGUI.DrawRect(bar, Background);

            for (int index = 0; index < play.Phases.Count; index++)
            {
                PosePhaseMark phase = play.Phases[index];
                float start = bar.x + bar.width * phase.StartTick / shownTicks;
                float width = bar.width * phase.Ticks / shownTicks;
                Rect segment = new Rect(start, bar.y, width, bar.height);

                EditorGUI.DrawRect(segment, PhaseColors[index % PhaseColors.Length]);
                GUI.Label(segment, phase.Phase.ToString(), EditorStyles.miniLabel);
            }

            float cursor = bar.x + bar.width * _frame / Mathf.Max(LastFrame, 1);
            EditorGUI.DrawRect(new Rect(cursor - CURSOR_WIDTH / 2f, bar.y, CURSOR_WIDTH, bar.height), Color.white);
        }

        private void CreatePreview()
        {
            _preview = new PreviewRenderUtility();
            _preview.camera.fieldOfView = FIELD_OF_VIEW;
            _preview.camera.nearClipPlane = NEAR_CLIP;
            _preview.camera.farClipPlane = FAR_CLIP;
            _preview.camera.clearFlags = CameraClearFlags.SolidColor;
            _preview.camera.backgroundColor = Background;
            _preview.lights[0].intensity = KEY_LIGHT_INTENSITY;
            _preview.lights[0].transform.rotation = Quaternion.Euler(KeyLightAngles);
            _preview.lights[1].intensity = FILL_LIGHT_INTENSITY;
            _preview.ambientColor = Ambient;

            CreateGround();
        }

        /// <remarks>Скрытый объект без сохранения: созданный обычно, он попал бы в открытую сцену и сделал её изменённой.</remarks>
        private void CreateGround()
        {
            _groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
            _groundMaterial.color = GroundColor;

            _ground = EditorUtility.CreateGameObjectWithHideFlags("Ground", HideFlags.HideAndDontSave, typeof(MeshFilter), typeof(MeshRenderer));
            _ground.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            _ground.GetComponent<MeshRenderer>().sharedMaterial = _groundMaterial;
            _ground.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            _ground.transform.localScale = Vector3.one * GROUND_SIZE;
            _preview.AddSingleGO(_ground);
        }
    }
}
