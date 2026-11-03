using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Editing
{
    public sealed class PoseTrackEditPanel
    {
        private const float MIN_EASE = 0.25f;
        private const float MAX_EASE = 4f;
        private const float MAX_HOLD = 0.9f;
        private const float MIN_LEAN = -90f;
        private const float MAX_LEAN = 90f;
        private const float MIN_TURN = -180f;
        private const float MAX_TURN = 180f;
        private const float MIN_HEIGHT = 0.5f;
        private const float MAX_HEIGHT = 1f;
        private const float MIN_HORIZONTAL = 1e-4f;
        private const float MIN_TURN_CHANGE = 1e-3f;

        private readonly string[] _keys = { "From", "To" };

        private readonly PoseTrackCyclePanel _cycles = new PoseTrackCyclePanel();

        private int _key;
        private Object _rotationTrack;
        private string _rotationPath;
        private float _weaponTurn;
        private bool _showDirection;
        private bool _showPlacement;
        private readonly PosePartCapabilities _posePartCapabilities = new PosePartCapabilities();

        public bool Draw(PoseTrackEdit edit, int phaseIndex, int partIndex, PosePartMotion motion, bool hasWeapon, bool isBow, bool isAnchoredMotion = false)
        {
            edit.Update();
            SerializedProperty phase = edit.PhaseAt(phaseIndex);
            bool isCycle = phase.FindPropertyRelative(PoseTrackPhase.IS_CYCLE_FIELD).boolValue;
            bool hasPhaseCurve = isAnchoredMotion == false || HasPhaseCurve(phase);

            if (isCycle == false && hasPhaseCurve)
            {
                EditorGUILayout.LabelField("Phase motion", EditorStyles.boldLabel);
                Slider(phase, PoseTrackPhase.EASE_FIELD, "Ease", MIN_EASE, MAX_EASE);
                Slider(phase, PoseTrackPhase.HOLD_SHARE_FIELD, "Hold", 0f, MAX_HOLD);
            }

            if (isAnchoredMotion && hasPhaseCurve == false)
                EditorGUILayout.HelpBox("These parts use their own progress curves. Phase Ease and Hold are not used.", MessageType.None);

            if (motion == null)
                return edit.Apply();

            PosePart part = motion.Part;
            SerializedProperty piece = edit.PartAt(phaseIndex, partIndex);
            bool hasPoint = _posePartCapabilities.HasPoint(part);
            bool isWeaponHand = hasWeapon && part == PosePart.WeaponHand;
            bool isStringHand = isBow && part == PosePart.FreeHand;
            bool hasPlacement = isCycle || isAnchoredMotion;
            bool hasTurn = hasPlacement || motion.Space != PoseSpace.Look;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(isCycle ? "Cycle base" : "Key", EditorStyles.boldLabel);

            if (isCycle == false)
                _key = GUILayout.Toolbar(_key, _keys);

            string keyName = isCycle || _key == 0 ? PosePartMotion.FROM_FIELD : PosePartMotion.TO_FIELD;
            SerializedProperty key = piece.FindPropertyRelative(keyName);
            bool hasHeadOffset = part == PosePart.Head && hasPlacement == false && motion.Space == PoseSpace.Body;

            if (hasHeadOffset)
                Field(key, PosePartKey.POINT_FIELD, "Head offset, body axes");

            if (hasPoint)
            {
                bool hasLegUnits = piece.FindPropertyRelative(PosePartMotion.POINT_SCALE_FIELD).intValue == (int)PosePointScale.Leg;
                Field(key, PosePartKey.POINT_FIELD, hasLegUnits && hasPlacement ? "Point, leg axes" : "Point, meters");
            }

            if (isWeaponHand)
            {
                DrawWeaponRotation(key, isBow);
            }
            else if (isStringHand == false)
            {
                Slider(key, PosePartKey.LEAN_DEGREES_FIELD, _posePartCapabilities.IsFoot(part) ? "Toe lean" : "Lean", MIN_LEAN, MAX_LEAN);

                if (hasTurn)
                    Slider(key, PosePartKey.TWIST_DEGREES_FIELD, "Turn", MIN_TURN, MAX_TURN);

                if (_posePartCapabilities.IsHand(part))
                    Slider(key, PosePartKey.ROLL_DEGREES_FIELD, "Roll", MIN_TURN, MAX_TURN);
            }

            bool hasHeight = part == PosePart.Torso && hasPlacement == false;

            if (hasHeight)
                Slider(key, PosePartKey.HEIGHT_SHARE_FIELD, "Height", MIN_HEIGHT, MAX_HEIGHT);

            if (hasPoint && isCycle == false)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Path, meters", EditorStyles.boldLabel);
                Field(piece, PosePartMotion.ARC_FIELD, "Arc");

                if (isWeaponHand)
                    Field(piece, PosePartMotion.TIP_ARC_FIELD, isBow ? "Up arc" : "Tip arc");

                bool hasNativeReach = hasPlacement == false && (_posePartCapabilities.IsFoot(part) || (_posePartCapabilities.IsHand(part) && isStringHand == false));

                if (hasNativeReach)
                    Field(piece, PosePartMotion.HAS_REACH_LIMIT_FIELD, "Limit reach");

                if (_posePartCapabilities.IsFoot(part) && hasPlacement == false)
                    Field(piece, PosePartMotion.KEEPS_WALKER_STANCE_FIELD, "Walker heading");

                if (hasPlacement == false)
                    EditorGUILayout.LabelField("Space", motion.Space.ToString());
                string direction = isWeaponHand
                    ? (isBow ? "Drag an up point to turn the bow." : "Drag a tip to turn the weapon.")
                    : string.Empty;
                EditorGUILayout.HelpBox("Drag From, To or Arc on the model. Arc marks the middle of the path. " + direction, MessageType.None);
            }

            if (isWeaponHand && isBow)
                EditorGUILayout.HelpBox("Up points edit the track's reference direction, not the tips of the bow mesh.", MessageType.None);

            if (isStringHand)
                EditorGUILayout.HelpBox("This point sets draw length and side. The game places the string hand on the arrow nock.", MessageType.Info);

            bool hasRotation = isWeaponHand == false && isStringHand == false;

            if (hasPlacement)
            {
                if (isAnchoredMotion)
                    DrawProgress(piece, hasPoint, hasRotation);

                DrawPlacement(piece, part, hasPoint, hasRotation, isAnchoredMotion);
                _cycles.Draw(piece, hasPoint, hasRotation, hasTurn, isAnchoredMotion);
            }

            return edit.Apply();
        }

        private void DrawPlacement(SerializedProperty piece, PosePart part, bool hasPoint, bool hasRotation, bool isAnchoredMotion)
        {
            EditorGUILayout.Space();
            _showPlacement = EditorGUILayout.Foldout(_showPlacement, "Placement", true);

            if (_showPlacement == false)
                return;

            if (hasRotation && part != PosePart.Torso)
                Field(piece, PosePartMotion.LEAN_INPUT_SHARE_FIELD, "Dynamic lean share");

            if (part == PosePart.Head && isAnchoredMotion)
                Field(piece, PosePartMotion.HEAD_MODE_FIELD, "Head placement");

            if (hasPoint == false)
                return;

            Field(piece, PosePartMotion.ANCHOR_FIELD, "Anchor");

            if (isAnchoredMotion)
            {
                Field(piece, PosePartMotion.HAS_TO_ANCHOR_FIELD, "Separate To anchor");

                if (piece.FindPropertyRelative(PosePartMotion.HAS_TO_ANCHOR_FIELD).boolValue)
                    Field(piece, PosePartMotion.TO_ANCHOR_FIELD, "To anchor");

                Field(piece, PosePartMotion.FROM_FALLBACK_FIELD, "No From contact");

                if (piece.FindPropertyRelative(PosePartMotion.FROM_FALLBACK_FIELD).intValue == (int)PosePointFallback.PoseBeneath)
                    EditorGUILayout.HelpBox("From edits the foothold probe. If it finds no contact, the foot starts from the pose below this layer; the From handle is not that fallback position.", MessageType.None);
            }

            Field(piece, PosePartMotion.POINT_FRAME_FIELD, "Point axes");

            if (hasRotation)
                Field(piece, PosePartMotion.ROTATION_FRAME_FIELD, "Rotation axes");

            Field(piece, PosePartMotion.POINT_SCALE_FIELD, "Point units");
            SerializedProperty pointScale = piece.FindPropertyRelative(PosePartMotion.POINT_SCALE_FIELD);

            if (pointScale.intValue == (int)PosePointScale.Leg)
            {
                Field(piece, PosePartMotion.AXIS_Y_FIELD, "Y axis");
                Field(piece, PosePartMotion.GRAVITY_Y_FIELD, "World down share");
                EditorGUILayout.HelpBox("X uses the stance half width, Y uses the leg length, and Z is in meters. Y axis and world down are combined before normalization.", MessageType.None);
            }

            if (_posePartCapabilities.IsFoot(part))
            {
                Field(piece, PosePartMotion.PIVOT_FIELD, "Pivot");
                SerializedProperty pivot = piece.FindPropertyRelative(PosePartMotion.PIVOT_FIELD);

                if (pivot.intValue == (int)PosePointPivot.Ankle)
                    Field(piece, PosePartMotion.ANKLE_BACK_FIELD, "Ankle back, meters");
            }

            if (part != PosePart.Hips)
            {
                Field(piece, PosePartMotion.REACH_MODE_FIELD, "Reach limit");

                if (piece.FindPropertyRelative(PosePartMotion.REACH_MODE_FIELD).intValue != (int)PoseReachMode.None)
                {
                    Field(piece, PosePartMotion.REACH_DISTANCE_FIELD, "Reach, meters");
                    EditorGUILayout.HelpBox("Zero reach uses the natural limb length.", MessageType.None);
                }
            }
        }

        private void DrawProgress(SerializedProperty piece, bool hasPoint, bool hasRotation)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Motion progress", EditorStyles.boldLabel);

            if (hasPoint)
                DrawProgressOf(piece.FindPropertyRelative(PosePartMotion.POINT_PROGRESS_FIELD), "Point");

            if (hasRotation)
                DrawProgressOf(piece.FindPropertyRelative(PosePartMotion.ANGLE_PROGRESS_FIELD), "Rotation");

            EditorGUILayout.HelpBox("Main and Secondary come from the game owner. Mantle uses actual rise / forward travel; overhangs use the shown transition progress.", MessageType.None);
        }

        private void DrawProgressOf(SerializedProperty progress, string label)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            Field(progress, PoseProgress.SOURCE_FIELD, "Source");
            Slider(progress, PoseProgress.START_FIELD, "Start", 0f, 1f);
            Slider(progress, PoseProgress.END_FIELD, "End", 0f, 1f);
            Field(progress, PoseProgress.CURVE_FIELD, "Curve");
        }

        private bool HasPhaseCurve(SerializedProperty phase)
        {
            SerializedProperty parts = phase.FindPropertyRelative(PoseTrackPhase.PARTS_FIELD);

            for (int index = 0; index < parts.arraySize; index++)
            {
                SerializedProperty part = parts.GetArrayElementAtIndex(index);
                PosePart kind = (PosePart)part.FindPropertyRelative(PosePartMotion.PART_FIELD).intValue;
                int pointCurve = part.FindPropertyRelative(PosePartMotion.POINT_PROGRESS_FIELD).FindPropertyRelative(PoseProgress.CURVE_FIELD).intValue;
                int angleCurve = part.FindPropertyRelative(PosePartMotion.ANGLE_PROGRESS_FIELD).FindPropertyRelative(PoseProgress.CURVE_FIELD).intValue;
                bool readsPoint = _posePartCapabilities.HasPoint(kind) && pointCurve == (int)PoseProgressCurve.Phase;
                bool readsAngle = angleCurve == (int)PoseProgressCurve.Phase;

                if (readsPoint || readsAngle)
                    return true;
            }

            return false;
        }

        private void DrawWeaponRotation(SerializedProperty key, bool isBow)
        {
            SerializedProperty direction = key.FindPropertyRelative(PosePartKey.WEAPON_DIRECTION_FIELD);
            Object track = key.serializedObject.targetObject;
            bool isNewKey = track != _rotationTrack || key.propertyPath != _rotationPath;

            if (isNewKey)
            {
                _rotationTrack = track;
                _rotationPath = key.propertyPath;
                _weaponTurn = 0f;
            }

            Vector3 point = direction.vector3Value;
            float horizontal = new Vector2(point.x, point.z).magnitude;

            // Preserve heading at vertical aim so tilting can recover the chosen direction.
            if (horizontal > MIN_HORIZONTAL)
            {
                float turn = Mathf.Atan2(point.x, point.z) * Mathf.Rad2Deg;
                bool hasNewTurn = isNewKey || Mathf.Abs(Mathf.DeltaAngle(_weaponTurn, turn)) > MIN_TURN_CHANGE;

                if (hasNewTurn)
                    _weaponTurn = turn;
            }

            float tilt = Mathf.Atan2(point.y, horizontal) * Mathf.Rad2Deg;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Rotation, degrees", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            _weaponTurn = EditorGUILayout.Slider("Direction turn", _weaponTurn, MIN_TURN, MAX_TURN);
            tilt = EditorGUILayout.Slider("Direction tilt", tilt, MIN_LEAN, MAX_LEAN);

            if (EditorGUI.EndChangeCheck())
            {
                float turnRadians = _weaponTurn * Mathf.Deg2Rad;
                float tiltRadians = tilt * Mathf.Deg2Rad;
                float radius = Mathf.Cos(tiltRadians);
                direction.vector3Value = new Vector3(
                    Mathf.Sin(turnRadians) * radius,
                    Mathf.Sin(tiltRadians),
                    Mathf.Cos(turnRadians) * radius
                );
            }

            Slider(key, PosePartKey.WEAPON_ROLL_DEGREES_FIELD, isBow ? "Bow roll" : "Weapon roll", MIN_TURN, MAX_TURN);
            _showDirection = EditorGUILayout.Foldout(_showDirection, "Direction vector", true);

            if (_showDirection)
                Field(key, PosePartKey.WEAPON_DIRECTION_FIELD, isBow ? "Bow up" : "Weapon direction");
        }

        private void Slider(SerializedProperty parent, string name, string label, float min, float max)
        {
            EditorGUILayout.Slider(parent.FindPropertyRelative(name), min, max, new GUIContent(label));
        }

        private void Field(SerializedProperty parent, string name, string label)
        {
            EditorGUILayout.PropertyField(parent.FindPropertyRelative(name), new GUIContent(label));
        }
    }
}
