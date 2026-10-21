using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Editing
{
    /// <summary>Компактные настройки выбранной части и ключа: показывает только поля, которые читает её игровой исполнитель.</summary>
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

        private static readonly string[] _keys = { "From", "To" };

        private readonly PoseTrackCyclePanel _cycles = new PoseTrackCyclePanel();

        private int _key;
        private Object _rotationTrack;
        private string _rotationPath;
        private float _weaponTurn;
        private bool _showDirection;
        private bool _showPlacement;

        public bool Draw(PoseTrackEdit edit, int phaseIndex, int partIndex, PosePartMotion motion, bool hasWeapon, bool isBow, bool isAnchoredMotion = false)
        {
            edit.Update();
            SerializedProperty phase = edit.PhaseAt(phaseIndex);
            bool isCycle = phase.FindPropertyRelative("_isCycle").boolValue;
            bool hasPhaseCurve = isAnchoredMotion == false || HasPhaseCurve(phase);

            if (isCycle == false && hasPhaseCurve)
            {
                EditorGUILayout.LabelField("Phase motion", EditorStyles.boldLabel);
                Slider(phase, "_ease", "Ease", MIN_EASE, MAX_EASE);
                Slider(phase, "_holdShare", "Hold", 0f, MAX_HOLD);
            }

            if (isAnchoredMotion && hasPhaseCurve == false)
                EditorGUILayout.HelpBox("These parts use their own progress curves. Phase Ease and Hold are not used.", MessageType.None);

            if (motion == null)
                return edit.Apply();

            PosePart part = motion.Part;
            SerializedProperty piece = edit.PartAt(phaseIndex, partIndex);
            bool hasPoint = PoseTrackEdit.HasPoint(part);
            bool isWeaponHand = hasWeapon && part == PosePart.WeaponHand;
            bool isStringHand = isBow && part == PosePart.FreeHand;
            bool hasPlacement = isCycle || isAnchoredMotion;
            bool hasTurn = hasPlacement || motion.Space != PoseSpace.Look;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(isCycle ? "Cycle base" : "Key", EditorStyles.boldLabel);

            if (isCycle == false)
                _key = GUILayout.Toolbar(_key, _keys);

            string keyName = isCycle || _key == 0 ? "_from" : "_to";
            SerializedProperty key = piece.FindPropertyRelative(keyName);
            bool hasHeadOffset = part == PosePart.Head && hasPlacement == false && motion.Space == PoseSpace.Body;

            if (hasHeadOffset)
                Field(key, "_point", "Head offset, body axes");

            if (hasPoint)
            {
                bool hasLegUnits = piece.FindPropertyRelative("_pointScale").intValue == (int)PosePointScale.Leg;
                Field(key, "_point", hasLegUnits && hasPlacement ? "Point, leg axes" : "Point, meters");
            }

            if (isWeaponHand)
            {
                DrawWeaponRotation(key, isBow);
            }
            else if (isStringHand == false)
            {
                Slider(key, "_leanDegrees", PoseTrackEdit.IsFoot(part) ? "Toe lean" : "Lean", MIN_LEAN, MAX_LEAN);

                if (hasTurn)
                    Slider(key, "_twistDegrees", "Turn", MIN_TURN, MAX_TURN);
            }

            bool hasHeight = part == PosePart.Torso && hasPlacement == false;

            if (hasHeight)
                Slider(key, "_heightShare", "Height", MIN_HEIGHT, MAX_HEIGHT);

            if (hasPoint && isCycle == false)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Path, meters", EditorStyles.boldLabel);
                Field(piece, "_arc", "Arc");

                if (isWeaponHand)
                    Field(piece, "_tipArc", isBow ? "Up arc" : "Tip arc");

                bool hasNativeReach = hasPlacement == false && (PoseTrackEdit.IsFoot(part) || (PoseTrackEdit.IsHand(part) && isStringHand == false));

                if (hasNativeReach)
                    Field(piece, "_hasReachLimit", "Limit reach");

                if (PoseTrackEdit.IsFoot(part) && hasPlacement == false)
                    Field(piece, "_keepsWalkerStance", "Walker heading");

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
                Field(piece, "_leanInputShare", "Dynamic lean share");

            if (part == PosePart.Head && isAnchoredMotion)
                Field(piece, "_headMode", "Head placement");

            if (hasPoint == false)
                return;

            Field(piece, "_anchor", "Anchor");

            if (isAnchoredMotion)
            {
                Field(piece, "_hasToAnchor", "Separate To anchor");

                if (piece.FindPropertyRelative("_hasToAnchor").boolValue)
                    Field(piece, "_toAnchor", "To anchor");

                Field(piece, "_fromFallback", "No From contact");

                if (piece.FindPropertyRelative("_fromFallback").intValue == (int)PosePointFallback.PoseBeneath)
                    EditorGUILayout.HelpBox("From edits the foothold probe. If it finds no contact, the foot starts from the pose below this layer; the From handle is not that fallback position.", MessageType.None);
            }

            Field(piece, "_pointFrame", "Point axes");

            if (hasRotation)
                Field(piece, "_rotationFrame", "Rotation axes");

            Field(piece, "_pointScale", "Point units");
            SerializedProperty pointScale = piece.FindPropertyRelative("_pointScale");

            if (pointScale.intValue == (int)PosePointScale.Leg)
            {
                Field(piece, "_axisY", "Y axis");
                Field(piece, "_gravityY", "World down share");
                EditorGUILayout.HelpBox("X uses the stance half width, Y uses the leg length, and Z is in meters. Y axis and world down are combined before normalization.", MessageType.None);
            }

            if (PoseTrackEdit.IsFoot(part))
            {
                Field(piece, "_pivot", "Pivot");
                SerializedProperty pivot = piece.FindPropertyRelative("_pivot");

                if (pivot.intValue == (int)PosePointPivot.Ankle)
                    Field(piece, "_ankleBack", "Ankle back, meters");
            }

            if (part != PosePart.Hips)
            {
                Field(piece, "_reachMode", "Reach limit");

                if (piece.FindPropertyRelative("_reachMode").intValue != (int)PoseReachMode.None)
                {
                    Field(piece, "_reachDistance", "Reach, meters");
                    EditorGUILayout.HelpBox("Zero reach uses the natural limb length.", MessageType.None);
                }
            }
        }

        private static void DrawProgress(SerializedProperty piece, bool hasPoint, bool hasRotation)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Motion progress", EditorStyles.boldLabel);

            if (hasPoint)
                DrawProgressOf(piece.FindPropertyRelative("_pointProgress"), "Point");

            if (hasRotation)
                DrawProgressOf(piece.FindPropertyRelative("_angleProgress"), "Rotation");

            EditorGUILayout.HelpBox("Main and Secondary come from the game owner. Mantle uses actual rise / forward travel; overhangs use the shown transition progress.", MessageType.None);
        }

        private static void DrawProgressOf(SerializedProperty progress, string label)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            Field(progress, "_source", "Source");
            Slider(progress, "_start", "Start", 0f, 1f);
            Slider(progress, "_end", "End", 0f, 1f);
            Field(progress, "_curve", "Curve");
        }

        private static bool HasPhaseCurve(SerializedProperty phase)
        {
            SerializedProperty parts = phase.FindPropertyRelative("_parts");

            for (int index = 0; index < parts.arraySize; index++)
            {
                SerializedProperty part = parts.GetArrayElementAtIndex(index);
                PosePart kind = (PosePart)part.FindPropertyRelative("_part").intValue;
                int pointCurve = part.FindPropertyRelative("_pointProgress").FindPropertyRelative("_curve").intValue;
                int angleCurve = part.FindPropertyRelative("_angleProgress").FindPropertyRelative("_curve").intValue;
                bool readsPoint = PoseTrackEdit.HasPoint(kind) && pointCurve == (int)PoseProgressCurve.Phase;
                bool readsAngle = angleCurve == (int)PoseProgressCurve.Phase;

                if (readsPoint || readsAngle)
                    return true;
            }

            return false;
        }

        private void DrawWeaponRotation(SerializedProperty key, bool isBow)
        {
            SerializedProperty direction = key.FindPropertyRelative("_weaponDirection");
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

            // У вертикального направления курс не определён: сохраняем выбранный, чтобы следующим движением наклона его проявить.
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

            Slider(key, "_weaponRollDegrees", isBow ? "Bow roll" : "Weapon roll", MIN_TURN, MAX_TURN);
            _showDirection = EditorGUILayout.Foldout(_showDirection, "Direction vector", true);

            if (_showDirection)
                Field(key, "_weaponDirection", isBow ? "Bow up" : "Weapon direction");
        }

        private static void Slider(SerializedProperty parent, string name, string label, float min, float max)
        {
            EditorGUILayout.Slider(parent.FindPropertyRelative(name), min, max, new GUIContent(label));
        }

        private static void Field(SerializedProperty parent, string name, string label)
        {
            EditorGUILayout.PropertyField(parent.FindPropertyRelative(name), new GUIContent(label));
        }
    }
}
