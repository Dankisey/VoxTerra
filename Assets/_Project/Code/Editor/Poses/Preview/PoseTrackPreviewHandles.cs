using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Editing;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Preview
{
    /// <summary>Рукоятки выбранной части в окне: точки и середины дуг, с перетаскиванием в плоскости камеры и Undo.</summary>
    public sealed class PoseTrackPreviewHandles
    {
        private const float RADIUS = 6f;
        private const float PICK_RADIUS = 12f;
        private const float HALF = 0.5f;
        private const float ARC_MULTIPLIER = 2f;
        private const int NO_HANDLE = -1;
        private const int LEFT_BUTTON = 0;
        private const float MIN_DIRECTION = 1e-6f;
        private const float LABEL_WIDTH = 80f;
        private const float LABEL_HEIGHT = 20f;
        private const int FROM_HANDLE = 0;
        private const int TO_HANDLE = 1;
        private const int ARC_HANDLE = 2;
        private const int FROM_WEAPON_HANDLE = 3;
        private const int TO_WEAPON_HANDLE = 4;
        private const int WEAPON_ARC_HANDLE = 5;

        private static readonly Color _pointColor = new Color(0.35f, 0.85f, 1f);
        private static readonly Color _arcColor = new Color(0.35f, 1f, 0.4f);
        private static readonly Color _tipColor = new Color(1f, 0.8f, 0.25f);

        private readonly List<HandlePoint> _points = new List<HandlePoint>();
        private readonly PoseTrackCycleCurve _curve = new PoseTrackCycleCurve();

        private int _drag = NO_HANDLE;
        private int _control;
        private int _undoGroup;
        private Plane _plane;
        private Vector3 _grabOffset;
        private PoseTrackPreviewSpace _dragSpace;
        private PoseTrackKey _dragKey;
        private int _phase;
        private int _part;

        private readonly struct HandlePoint
        {
            public HandlePoint(int id, string label, Vector3 authored, Color color)
            {
                Id = id;
                Label = label;
                Authored = authored;
                Color = color;
            }

            public int Id { get; }
            public string Label { get; }
            public Vector3 Authored { get; }
            public Color Color { get; }
        }

        public bool IsDragging => _drag != NO_HANDLE;

        public bool Draw(Rect view, Camera camera, PoseTrackEdit edit, int phase, int part, PosePartMotion motion, in PoseTrackPreviewSpace space, bool hasWeapon, bool isBow)
        {
            return Draw(view, camera, edit, phase, part, motion, space, hasWeapon, isBow, default(PoseTrackPreviewCycle));
        }

        public bool Draw(
            Rect view,
            Camera camera,
            PoseTrackEdit edit,
            int phase,
            int part,
            PosePartMotion motion,
            in PoseTrackPreviewSpace space,
            bool hasWeapon,
            bool isBow,
            in PoseTrackPreviewCycle cycle
        )
        {
            _control = GUIUtility.GetControlID(nameof(PoseTrackPreviewHandles).GetHashCode(), FocusType.Passive);
            PoseTrack track = (PoseTrack)edit.Source.targetObject;
            track.TryGetPhase(phase, out PoseTrackPhase selectedPhase);
            bool isCycle = selectedPhase != null && selectedPhase.IsCycle;
            BuildPoints(motion, hasWeapon, isBow, isCycle);
            Event input = Event.current;

            if (input.type == EventType.Repaint)
                DrawPoints(view, camera, motion, selectedPhase, space, cycle, hasWeapon);

            if (input.type == EventType.MouseDown && input.button == LEFT_BUTTON && view.Contains(input.mousePosition))
                BeginDrag(view, camera, input, space, phase, part);

            if (IsDragging == false || GUIUtility.hotControl != _control)
                return false;

            if (input.type == EventType.MouseDrag)
            {
                Ray ray = RayOf(view, camera, input.mousePosition);

                if (_plane.Raycast(ray, out float distance))
                    WritePoint(edit, motion, _dragSpace.AuthoredPoint(ray.GetPoint(distance) + _grabOffset, _dragKey));

                input.Use();

                return true;
            }

            if (input.type == EventType.MouseUp)
            {
                EndDrag();
                input.Use();
            }

            return false;
        }

        public void EndDrag()
        {
            if (IsDragging == false)
                return;

            Undo.CollapseUndoOperations(_undoGroup);
            GUIUtility.hotControl = 0;
            _drag = NO_HANDLE;
        }

        private void BuildPoints(PosePartMotion motion, bool hasWeapon, bool isBow, bool isCycle)
        {
            _points.Clear();
            _points.Add(new HandlePoint(FROM_HANDLE, isCycle ? "Base" : "From", motion.From.Point, _pointColor));

            if (isCycle == false)
            {
                _points.Add(new HandlePoint(TO_HANDLE, "To", motion.To.Point, _pointColor));
                Vector3 middle = (motion.From.Point + motion.To.Point) * HALF + motion.Arc * HALF;
                _points.Add(new HandlePoint(ARC_HANDLE, "Arc", middle, _arcColor));
            }

            if (hasWeapon == false)
                return;

            Vector3 fromTip = motion.From.Point + motion.From.WeaponDirection * PoseTrackSampler.WEAPON_TIP_DISTANCE;
            Vector3 toTip = motion.To.Point + motion.To.WeaponDirection * PoseTrackSampler.WEAPON_TIP_DISTANCE;
            _points.Add(new HandlePoint(FROM_WEAPON_HANDLE, isBow ? "From up" : "From tip", fromTip, _tipColor));

            if (isCycle == false)
            {
                _points.Add(new HandlePoint(TO_WEAPON_HANDLE, isBow ? "To up" : "To tip", toTip, _tipColor));
                _points.Add(new HandlePoint(WEAPON_ARC_HANDLE, isBow ? "Up arc" : "Tip arc", (fromTip + toTip) * HALF + motion.TipArc * HALF, _tipColor));
            }
        }

        private void BeginDrag(Rect view, Camera camera, Event input, in PoseTrackPreviewSpace space, int phase, int part)
        {
            float best = PICK_RADIUS;
            int picked = NO_HANDLE;

            for (int index = 0; index < _points.Count; index++)
            {
                Vector3 world = space.WorldPoint(_points[index].Authored, KeyOf(_points[index].Id));
                Vector3 viewport = camera.WorldToViewportPoint(world);

                if (viewport.z <= 0f)
                    continue;

                float distance = Vector2.Distance(GuiPoint(view, viewport), input.mousePosition);

                if (distance < best)
                {
                    best = distance;
                    picked = index;
                }
            }

            if (picked == NO_HANDLE)
                return;

            _drag = _points[picked].Id;
            _phase = phase;
            _part = part;
            _dragSpace = space;
            _dragKey = KeyOf(_points[picked].Id);
            Vector3 point = space.WorldPoint(_points[picked].Authored, _dragKey);
            _plane = new Plane(camera.transform.forward, point);
            Ray ray = RayOf(view, camera, input.mousePosition);
            _plane.Raycast(ray, out float hit);
            _grabOffset = point - ray.GetPoint(hit);
            Undo.IncrementCurrentGroup();
            _undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Move pose " + _points[picked].Label);
            GUIUtility.hotControl = _control;
            input.Use();
        }

        private void WritePoint(PoseTrackEdit edit, PosePartMotion motion, Vector3 point)
        {
            switch (_drag)
            {
                case FROM_HANDLE:
                    edit.SetVector(_phase, _part, "_from", "_point", point);
                    break;

                case TO_HANDLE:
                    edit.SetVector(_phase, _part, "_to", "_point", point);
                    break;

                case ARC_HANDLE:
                    Vector3 middle = (motion.From.Point + motion.To.Point) * HALF;
                    edit.SetVector(_phase, _part, null, "_arc", (point - middle) * ARC_MULTIPLIER);
                    break;

                case FROM_WEAPON_HANDLE:
                case TO_WEAPON_HANDLE:
                    PosePartKey key = _drag == FROM_WEAPON_HANDLE ? motion.From : motion.To;
                    Vector3 direction = point - key.Point;

                    if (direction.sqrMagnitude >= MIN_DIRECTION)
                        edit.SetVector(_phase, _part, _drag == FROM_WEAPON_HANDLE ? "_from" : "_to", "_weaponDirection", direction.normalized);

                    break;

                case WEAPON_ARC_HANDLE:
                    Vector3 from = motion.From.Point + motion.From.WeaponDirection * PoseTrackSampler.WEAPON_TIP_DISTANCE;
                    Vector3 to = motion.To.Point + motion.To.WeaponDirection * PoseTrackSampler.WEAPON_TIP_DISTANCE;
                    edit.SetVector(_phase, _part, null, "_tipArc", (point - (from + to) * HALF) * ARC_MULTIPLIER);
                    break;
            }
        }

        private void DrawPoints(
            Rect view,
            Camera camera,
            PosePartMotion motion,
            PoseTrackPhase phase,
            in PoseTrackPreviewSpace space,
            in PoseTrackPreviewCycle cycle,
            bool hasWeapon
        )
        {
            Handles.BeginGUI();
            _curve.Draw(view, camera, motion.Part, phase, space, cycle, hasWeapon);

            if (cycle.IsActive)
                GUI.Label(new Rect(view.x + PICK_RADIUS, view.y + PICK_RADIUS, view.width, LABEL_HEIGHT), cycle.HasTimeline ? "Transition target path · current anchors" : "Cycle target path", EditorStyles.whiteMiniLabel);

            foreach (HandlePoint handle in _points)
            {
                Vector3 viewport = camera.WorldToViewportPoint(space.WorldPoint(handle.Authored, KeyOf(handle.Id)));
                Vector2 point = GuiPoint(view, viewport);

                if (viewport.z <= 0f || view.Contains(point) == false)
                    continue;

                EditorGUI.DrawRect(new Rect(point.x - RADIUS, point.y - RADIUS, RADIUS * 2f, RADIUS * 2f), handle.Color);
                GUI.Label(new Rect(point.x + RADIUS, point.y - RADIUS, LABEL_WIDTH, LABEL_HEIGHT), handle.Label, EditorStyles.whiteMiniLabel);
            }

            Handles.EndGUI();
        }

        private static PoseTrackKey KeyOf(int handle)
        {
            return handle switch
            {
                TO_HANDLE or TO_WEAPON_HANDLE => PoseTrackKey.To,
                ARC_HANDLE or WEAPON_ARC_HANDLE => PoseTrackKey.Arc,
                _ => PoseTrackKey.From
            };
        }

        private static Vector2 GuiPoint(Rect view, Vector3 viewport)
        {
            return new Vector2(view.x + viewport.x * view.width, view.y + (1f - viewport.y) * view.height);
        }

        private static Ray RayOf(Rect view, Camera camera, Vector2 point)
        {
            return camera.ViewportPointToRay(new Vector3((point.x - view.x) / view.width, 1f - (point.y - view.y) / view.height, 0f));
        }
    }
}
