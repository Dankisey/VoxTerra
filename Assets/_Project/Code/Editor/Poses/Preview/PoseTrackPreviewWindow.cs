using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Editor.Poses.Stands;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Preview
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
        private const float PANEL_WIDTH = 320f;
        private const float MIN_WINDOW_WIDTH = 720f;
        private const float MIN_WINDOW_HEIGHT = 480f;
        private const float WEAPON_LABEL_WIDTH = 55f;
        private const float PHASE_MIDDLE = 0.5f;
        private const float MIN_GLIDE_ANGLE = -60f;
        private const float MAX_GLIDE_ANGLE = 60f;
        private const float GLIDE_START_DISTANCE = 6.5f;
        private const float CLIMB_START_YAW = 20f;
        private const int ATTACK_PREVIEW_TICK = 36;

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
        [SerializeField] private int _phaseIndex;
        [SerializeField] private int _partIndex;
        [SerializeField] private bool _showUses;
        [SerializeField] private PoseMotionPreview _motionPreview = new PoseMotionPreview();

        private readonly List<PoseTrackPlay> _plays = new List<PoseTrackPlay>();
        private readonly PoseTrackEditPanel _panel = new PoseTrackEditPanel();
        private readonly PoseTrackPreviewHandles _handles = new PoseTrackPreviewHandles();
        private readonly List<string> _trackProblems = new List<string>();

        private PreviewRenderUtility _preview;
        private GameObject _ground;
        private Material _groundMaterial;
        private PoseTrackPreviewRunner _runner;
        private float _frame;
        private bool _isPlaying;
        private double _lastUpdateTime;
        private int _trackVersion;
        private PoseTrackPlayFinder _finder;
        private PoseTrackEdit _edit;
        private Vector2 _panelScroll;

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

                return Mathf.Max(MIN_VIEW_HEIGHT, position.height - 2f * EditorStyles.toolbar.fixedHeight - timeline);
            }
        }

        private int LastFrame => _runner == null ? 0 : _runner.ShownFrames - 1;

        private PoseTrackPlay CurrentPlay => _plays.Count == 0 ? null : _plays[Mathf.Clamp(_playIndex, 0, _plays.Count - 1)];

        private void OnEnable()
        {
            minSize = new Vector2(MIN_WINDOW_WIDTH, MIN_WINDOW_HEIGHT);
            CreatePreview();
            EditorApplication.update += OnEditorUpdate;
            Undo.undoRedoPerformed += OnUndoRedo;
            _lastUpdateTime = EditorApplication.timeSinceStartup;
            ShowTrack(_track);
        }

        private void OnDisable()
        {
            _handles.EndDrag();
            _edit?.Dispose();
            _edit = null;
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

            DrawWeaponToolbar();
            _runner.ShowFrame(Mathf.FloorToInt(_frame));

            using (new EditorGUILayout.HorizontalScope())
            {
                Rect view = GUILayoutUtility.GetRect(MIN_VIEW_HEIGHT, ViewHeight, GUILayout.ExpandWidth(true));
                PlaceCamera();
                DrawModel(view);
                DrawHandles(view);
                OrbitCamera(view);
                DrawEditPanel();
            }

            DrawTimeline();
        }

        private void ShowTrack(PoseTrack track)
        {
            _track = track;
            _handles.EndDrag();
            _edit?.Dispose();
            _edit = track == null ? null : new PoseTrackEdit(track);
            _finder = new PoseTrackPlayFinder().WithMotion(_motionPreview);
            _plays.Clear();

            if (track != null)
                _plays.AddRange(_finder.FindPlaysOf(track));

            _frame = 0f;
            _phaseIndex = 0;
            _partIndex = 0;
            _isPlaying = false;
            StartPlay();

            if (CurrentPlay?.MotionKind == PosePreviewMotionKind.Glide && Mathf.Approximately(_distance, START_DISTANCE))
                _distance = GLIDE_START_DISTANCE;

            if (CurrentPlay?.MotionKind == PosePreviewMotionKind.Climb && Mathf.Approximately(_yaw, START_YAW))
                _yaw = CLIMB_START_YAW;

            if (CurrentPlay != null && CurrentPlay.MotionKind != PosePreviewMotionKind.None)
            {
                SelectPlayablePhase();
                ShowSelectedPhase();
            }
        }

        private void StartPlay()
        {
            _runner?.Dispose();
            _runner = null;
            _playIndex = Mathf.Clamp(_playIndex, 0, Mathf.Max(_plays.Count - 1, 0));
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

            return "Nothing in the game plays this track yet. Link it to an action, a movement pose or the stagger seat to see it here.";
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
            _runner?.Restart();
            Repaint();
        }

        private void OnProjectChange()
        {
            _runner?.Restart();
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

                List<string> labels = UsageLabels();
                int selected = labels.IndexOf(CurrentPlay.Label);
                int chosen = EditorGUILayout.Popup(selected, labels.ToArray(), EditorStyles.toolbarPopup);

                if (chosen != selected)
                {
                    _handles.EndDrag();
                    _playIndex = _plays.FindIndex(play => play.Label == labels[chosen]);
                    StartPlay();

                    if (CurrentPlay.MotionKind == PosePreviewMotionKind.Climb)
                    {
                        SelectPlayablePhase();
                        ShowSelectedPhase();
                    }
                }
            }
        }

        private void DrawWeaponToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUILayout.LabelField("Weapon", GUILayout.Width(WEAPON_LABEL_WIDTH));
                PoseTrackPlay current = CurrentPlay;

                if (current is not PlayerTrackPlay)
                {
                    EditorGUILayout.LabelField("From creature species");

                    return;
                }

                List<int> indices = new List<int>();
                List<string> labels = new List<string>();

                for (int index = 0; index < _plays.Count; index++)
                {
                    if (_plays[index].Label != current.Label || _plays[index] is not PlayerTrackPlay player)
                        continue;

                    indices.Add(index);
                    labels.Add(_finder.WeaponNameOf(player.WeaponId));
                }

                int selected = indices.IndexOf(_playIndex);
                int chosen = EditorGUILayout.Popup(selected, labels.ToArray(), EditorStyles.toolbarPopup);

                if (chosen != selected)
                {
                    _handles.EndDrag();
                    _playIndex = indices[chosen];
                    StartPlay();
                }
            }
        }

        private List<string> UsageLabels()
        {
            List<string> labels = new List<string>();

            foreach (PoseTrackPlay play in _plays)
            {
                if (labels.Contains(play.Label) == false)
                    labels.Add(play.Label);
            }

            return labels;
        }

        private PosePartMotion SelectedMotion()
        {
            if (_track.TryGetPhase(Mathf.Clamp(_phaseIndex, 0, _track.PhaseCount - 1), out PoseTrackPhase phase) == false || phase.Parts.Length == 0)
                return null;

            return phase.Parts[Mathf.Clamp(_partIndex, 0, phase.Parts.Length - 1)];
        }

        private void DrawEditPanel()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(PANEL_WIDTH), GUILayout.Height(ViewHeight)))
            {
                _panelScroll = EditorGUILayout.BeginScrollView(_panelScroll);
                List<string> usages = UsageLabels();
                EditorGUILayout.HelpBox("Editing shared track: " + _track.name + ". Changes affect every use below.", MessageType.Info);
                _showUses = EditorGUILayout.Foldout(_showUses, "Used by " + usages.Count + " actions / actors", true);

                if (_showUses)
                {
                    foreach (string usage in usages)
                        EditorGUILayout.LabelField(usage, EditorStyles.wordWrappedMiniLabel);
                }

                if (GUILayout.Button("Select track asset"))
                    Selection.activeObject = _track;

                DrawSaveButtons();
                DrawMotionPreview();
                DrawPartSelection();
                DrawTrackProblems();

                if (_track.PhaseCount > 0)
                {
                    PosePartMotion motion = SelectedMotion();
                    bool hasWeapon = CurrentPlay.HasWeaponPose;

                    if (_panel.Draw(_edit, _phaseIndex, _partIndex, motion, hasWeapon, _runner.IsBow, _runner.HasAnchoredMotion))
                    {
                        _isPlaying = false;
                        RestartIfTrackChanged();
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawMotionPreview()
        {
            PoseTrackPlay play = CurrentPlay;

            if (play.MotionKind == PosePreviewMotionKind.None)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Preview conditions", EditorStyles.boldLabel);
            bool wasShowingAttack = _motionPreview.ShowsAttack;
            EditorGUI.BeginChangeCheck();

            if (play.MotionKind == PosePreviewMotionKind.Swim)
            {
                _motionPreview.SwimSpeed = EditorGUILayout.Slider("Swim speed, m/s", _motionPreview.SwimSpeed, 0f, play.FullSwimSpeed);
                _motionPreview.IsUnderWater = EditorGUILayout.Toggle("Under water", _motionPreview.IsUnderWater);
                _motionPreview.ShowsAttack = EditorGUILayout.Toggle("Attack while swimming", _motionPreview.ShowsAttack);
                PoseTrackPreviewCycle cycle = _runner.Cycle;

                if (cycle.IsActive)
                    EditorGUILayout.LabelField("Tread / stroke blend", cycle.Blend.ToString("0.00"));
            }
            else if (play.MotionKind == PosePreviewMotionKind.Glide)
            {
                _motionPreview.PitchDegrees = EditorGUILayout.Slider("Nose up, degrees", _motionPreview.PitchDegrees, MIN_GLIDE_ANGLE, MAX_GLIDE_ANGLE);
                _motionPreview.BankDegrees = EditorGUILayout.Slider("Bank right, degrees", _motionPreview.BankDegrees, MIN_GLIDE_ANGLE, MAX_GLIDE_ANGLE);
                EditorGUILayout.LabelField("Main drives the sway. Secondary stays at its starting phase.", EditorStyles.wordWrappedMiniLabel);
            }
            else if (play.ClimbRecording != null)
            {
                int tick = Mathf.FloorToInt(_frame / HumanoidPoseStand.FRAMES_PER_TICK);
                PoseClimbTick observed = play.ClimbRecording.At(tick);
                EditorGUILayout.LabelField("Simulation mode", observed.Climb.Mode.ToString());
                EditorGUILayout.LabelField("Transition progress", observed.Climb.TransitionProgress.ToString("0.00"));
                PoseTrackPreviewTime time = _runner.ShownTime;
                EditorGUILayout.LabelField("Shown Main / Secondary", time.Clocks.Main.ToString("0.00") + " / " + time.Clocks.Secondary.ToString("0.00"));
                EditorGUILayout.HelpBox("Movement and contacts come from the game simulation. Choose a course above to preview mantle, overhang up / down, or slipping.", MessageType.None);
            }

            if (EditorGUI.EndChangeCheck())
            {
                _isPlaying = false;

                if (wasShowingAttack == false && _motionPreview.ShowsAttack && play.MotionKind == PosePreviewMotionKind.Swim)
                    _frame = ATTACK_PREVIEW_TICK * HumanoidPoseStand.FRAMES_PER_TICK;

                _runner.Restart();
                Repaint();
            }
        }

        private void DrawTrackProblems()
        {
            _trackProblems.Clear();
            PoseTrackValidator.AddProblemsOf(_track, _trackProblems);

            if (CurrentPlay.MotionKind == PosePreviewMotionKind.Swim)
                PoseTrackValidator.AddBlendProblemsOf(_track, 0, 1, _trackProblems);

            PosePartMotion motion = SelectedMotion();

            if (motion != null && motion.Anchor == PoseAnchor.GliderBar && CurrentPlay.MotionKind != PosePreviewMotionKind.Glide)
                _trackProblems.Add("Glider grip anchors are available only during gliding.");

            foreach (string problem in _trackProblems)
                EditorGUILayout.HelpBox(problem, MessageType.Error);
        }

        private void DrawSaveButtons()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Save track", "Save this track only. This becomes the new saved version.")))
                    AssetDatabase.SaveAssetIfDirty(_track);

                using (new EditorGUI.DisabledScope(_edit.CanRestoreSaved == false))
                {
                    if (GUILayout.Button(new GUIContent("Revert saved", "Restore the whole track from its last save on disk. Undo can bring your edits back.")))
                    {
                        _handles.EndDrag();

                        if (_edit.TryRestoreSaved())
                        {
                            _isPlaying = false;
                            RestartIfTrackChanged();
                            Repaint();
                            GUIUtility.ExitGUI();
                        }
                    }
                }
            }
        }

        private void DrawPartSelection()
        {
            if (_track.PhaseCount == 0)
                return;

            string[] names = new string[_track.PhaseCount];

            for (int index = 0; index < names.Length; index++)
                names[index] = _track.TryGetPhase(index, out PoseTrackPhase phase) ? phase.Name : "Missing phase";

            _phaseIndex = Mathf.Clamp(_phaseIndex, 0, names.Length - 1);
            int chosen = EditorGUILayout.Popup("Edit phase", _phaseIndex, names);

            if (chosen != _phaseIndex)
            {
                _handles.EndDrag();
                _phaseIndex = chosen;
                _partIndex = 0;
                ShowSelectedPhase();
            }

            if (_track.TryGetPhase(_phaseIndex, out PoseTrackPhase selected) == false || selected.Parts.Length == 0)
                return;

            string[] parts = new string[selected.Parts.Length];

            for (int index = 0; index < parts.Length; index++)
                parts[index] = selected.Parts[index]?.Part.ToString() ?? "Missing part";

            _partIndex = Mathf.Clamp(_partIndex, 0, parts.Length - 1);
            _partIndex = EditorGUILayout.Popup("Edit part", _partIndex, parts);

            bool hasPhase = TryGetSelectedPhase(out PosePhaseMark _);

            using (new EditorGUI.DisabledScope(hasPhase == false))
            {
                if (GUILayout.Button("Show phase on model"))
                    ShowSelectedPhase();
            }

            if (hasPhase == false)
                EditorGUILayout.HelpBox("This phase is not played by the selected action.", MessageType.Info);
        }

        private void ShowSelectedPhase()
        {
            _isPlaying = false;

            if (CurrentPlay.MotionKind == PosePreviewMotionKind.Swim)
            {
                _motionPreview.SwimSpeed = _phaseIndex == 0 ? 0f : CurrentPlay.FullSwimSpeed;
                _runner.Restart();
            }

            if (TryGetSelectedPhase(out PosePhaseMark phase) == false)
                return;

            _frame = (phase.StartTick + phase.Ticks * PHASE_MIDDLE) * HumanoidPoseStand.FRAMES_PER_TICK;
            Repaint();
        }

        private bool TryGetSelectedPhase(out PosePhaseMark selected)
        {
            return CurrentPlay.TryGetTrackPhase(_phaseIndex, out selected);
        }

        private void SelectPlayablePhase()
        {
            if (CurrentPlay.TryGetTrackPhase(_phaseIndex, out PosePhaseMark _))
                return;

            foreach (PosePhaseMark phase in CurrentPlay.Phases)
            {
                if (phase.HasTrackPhase == false || phase.TrackPhaseIndex < 0)
                    continue;

                _phaseIndex = phase.TrackPhaseIndex;
                _partIndex = 0;

                return;
            }
        }

        private void DrawHandles(Rect view)
        {
            PosePartMotion motion = SelectedMotion();

            if (motion == null || PoseTrackEdit.HasPoint(motion.Part) == false)
                return;

            PoseTrackPreviewCycle cycle = _runner.Cycle;
            bool isMotionHidden = CurrentPlay.MotionKind != PosePreviewMotionKind.None && cycle.IsActive == false;

            if (isMotionHidden)
                return;

            bool isAnotherTransition = _runner.HasAnchoredMotion
                && _track.TryGetPhase(_phaseIndex, out PoseTrackPhase selected)
                && _runner.ShownTime.Phase != selected;

            if (isAnotherTransition)
                return;

            if (_runner.TryGetSpaceOf(_track, motion, out PoseTrackPreviewSpace space) == false)
                return;

            bool hasWeapon = CurrentPlay.HasWeaponPose && motion.Part == PosePart.WeaponHand;

            if (_handles.Draw(view, _preview.camera, _edit, _phaseIndex, _partIndex, motion, space, hasWeapon, _runner.IsBow, cycle))
            {
                _isPlaying = false;
                RestartIfTrackChanged();
                Repaint();
            }

            if (_handles.IsDragging)
                _isPlaying = false;
        }

        private void OrbitCamera(Rect view)
        {
            Event input = Event.current;
            bool isInView = view.Contains(input.mousePosition);

            if (input.type == EventType.MouseDrag && input.button == LEFT_MOUSE_BUTTON && isInView && GUIUtility.hotControl == 0)
            {
                _yaw += input.delta.x * ORBIT_DEGREES_PER_PIXEL;
                _pitch = Mathf.Clamp(_pitch + input.delta.y * ORBIT_DEGREES_PER_PIXEL, MIN_PITCH, MAX_PITCH);
                input.Use();
                Repaint();
            }

            if (input.type == EventType.ScrollWheel && isInView)
            {
                _distance = Mathf.Clamp(_distance * (1f + input.delta.y * ZOOM_PER_SCROLL), MIN_DISTANCE, MAX_DISTANCE);
                input.Use();
                Repaint();
            }
        }

        private void DrawModel(Rect view)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            _preview.BeginPreview(view, GUIStyle.none);
            _preview.Render(true);
            _preview.EndAndDrawPreview(view);
        }

        private void PlaceCamera()
        {
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            _preview.camera.transform.SetPositionAndRotation(_runner.FocusPoint + orbit * new Vector3(0f, 0f, -_distance), orbit);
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
                    return (phase.Label ?? play.PhaseNameOf(phase.Phase)) + ", tick";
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
                GUI.Label(segment, phase.Label ?? play.PhaseNameOf(phase.Phase), EditorStyles.miniLabel);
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
