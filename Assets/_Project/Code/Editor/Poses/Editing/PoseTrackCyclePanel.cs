using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Editing
{
    public sealed class PoseTrackCyclePanel
    {
        private const float BUTTON_WIDTH = 26f;
        private const float DEFAULT_FREQUENCY = 1f;

        private readonly string[] _angleFields = { "Lean", "Turn", "Roll" };

        private Object _track;
        private string _partPath;
        private int _pointIndex;
        private int _angleIndex;
        private bool _isOpen;

        public void Draw(SerializedProperty part, bool hasPoint, bool hasRotation, bool hasTurn, bool isTransition = false)
        {
            SerializedProperty points = part.FindPropertyRelative(PosePartMotion.POINT_CYCLES_FIELD);
            SerializedProperty angles = part.FindPropertyRelative(PosePartMotion.ANGLE_CYCLES_FIELD);
            int count = points.arraySize + angles.arraySize;
            bool isNewPart = part.serializedObject.targetObject != _track || part.propertyPath != _partPath;

            if (isNewPart)
            {
                _track = part.serializedObject.targetObject;
                _partPath = part.propertyPath;
                _pointIndex = 0;
                _angleIndex = 0;
                _isOpen = count > 0;
            }

            EditorGUILayout.Space();
            _isOpen = EditorGUILayout.Foldout(_isOpen, "Cycles (" + count + ")", true);

            if (_isOpen == false)
                return;

            if (hasPoint)
            {
                bool hasLegUnits = part.FindPropertyRelative(PosePartMotion.POINT_SCALE_FIELD).intValue == (int)PosePointScale.Leg;
                DrawChannels(points, "Point cycles", true, hasTurn, hasLegUnits, ref _pointIndex);
            }

            if (hasRotation)
                DrawChannels(angles, "Rotation cycles, degrees", false, hasTurn, false, ref _angleIndex);

            string clocks = isTransition
                ? "Main and Secondary come from the selected transition owner."
                : "Main follows the motion loop. Secondary follows the independent body sway.";
            EditorGUILayout.HelpBox(clocks + " Phase is measured in turns. Each amplitude multiplies its signed half of the wave.", MessageType.None);
        }

        private void DrawChannels(SerializedProperty channels, string label, bool isPoint, bool hasTurn, bool hasLegUnits, ref int selected)
        {
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            DrawSelection(channels, isPoint, ref selected);

            if (channels.arraySize == 0)
                return;

            selected = Mathf.Clamp(selected, 0, channels.arraySize - 1);
            SerializedProperty channel = channels.GetArrayElementAtIndex(selected);

            if (isPoint == false)
            {
                using (new EditorGUI.DisabledScope(hasTurn == false))
                {
                    SerializedProperty field = channel.FindPropertyRelative(PoseAngleCycle.CHANNEL_FIELD);
                    int index = Mathf.Clamp(field.enumValueIndex, 0, _angleFields.Length - 1);
                    EditorGUI.BeginChangeCheck();
                    int chosen = EditorGUILayout.Popup("Field", index, _angleFields);

                    if (EditorGUI.EndChangeCheck())
                        field.enumValueIndex = chosen;
                }
            }

            Field(channel, ClockFieldOf(isPoint), "Clock");
            Field(channel, WaveFieldOf(isPoint), "Wave");
            Field(channel, FrequencyFieldOf(isPoint), "Cycles per loop");
            Field(channel, OffsetFieldOf(isPoint), "Phase, turns");

            if (channel.FindPropertyRelative(WaveFieldOf(isPoint)).enumValueIndex == (int)PoseCycleWave.Pulse)
                Field(channel, PulseShareFieldOf(isPoint), "Pulse share of a cycle");
            else
                Field(channel, FirstHalfShareFieldOf(isPoint), "First half share of a cycle");

            if (isPoint)
                Field(channel, PosePointCycle.IN_WORLD_AXES_FIELD, "World axes");

            bool isWorld = isPoint && channel.FindPropertyRelative(PosePointCycle.IN_WORLD_AXES_FIELD).boolValue;

            if (isWorld)
                Field(channel, PosePointCycle.WEIGHT_FIELD, "Layer weight");

            string units = isPoint ? (hasLegUnits && isWorld == false ? "leg axes" : "meters") : "degrees";
            EditorGUILayout.LabelField("Amplitude, " + units, EditorStyles.miniLabel);
            Field(channel, PositiveAmplitudeFieldOf(isPoint), "Positive half");
            Field(channel, NegativeAmplitudeFieldOf(isPoint), "Negative half");
        }

        private void DrawSelection(SerializedProperty channels, bool isPoint, ref int selected)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (channels.arraySize == 0)
                    EditorGUILayout.LabelField("No channels", EditorStyles.miniLabel);
                else
                {
                    string[] names = ChannelNames(channels, isPoint);
                    selected = Mathf.Clamp(selected, 0, channels.arraySize - 1);
                    selected = EditorGUILayout.Popup(selected, names);
                }

                if (GUILayout.Button(new GUIContent("+", "Add a cycle channel to this part."), GUILayout.Width(BUTTON_WIDTH)))
                {
                    selected = channels.arraySize;
                    channels.InsertArrayElementAtIndex(selected);
                    ResetChannel(channels.GetArrayElementAtIndex(selected), isPoint);
                }

                using (new EditorGUI.DisabledScope(channels.arraySize == 0))
                {
                    if (GUILayout.Button(new GUIContent("−", "Remove the selected cycle channel."), GUILayout.Width(BUTTON_WIDTH)))
                    {
                        channels.DeleteArrayElementAtIndex(selected);
                        selected = Mathf.Max(0, selected - 1);
                    }
                }
            }
        }

        private string[] ChannelNames(SerializedProperty channels, bool isPoint)
        {
            string[] names = new string[channels.arraySize];

            for (int index = 0; index < channels.arraySize; index++)
            {
                SerializedProperty channel = channels.GetArrayElementAtIndex(index);
                int angle = isPoint ? 0 : Mathf.Clamp(channel.FindPropertyRelative(PoseAngleCycle.CHANNEL_FIELD).enumValueIndex, 0, _angleFields.Length - 1);
                string field = isPoint ? "Point" : _angleFields[angle];
                names[index] = (index + 1) + ": " + field + " · " + EnumName(channel, ClockFieldOf(isPoint)) + " · " + EnumName(channel, WaveFieldOf(isPoint));
            }

            return names;
        }

        private string EnumName(SerializedProperty parent, string name)
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            int index = Mathf.Clamp(property.enumValueIndex, 0, property.enumDisplayNames.Length - 1);

            return property.enumDisplayNames[index];
        }

        private void ResetChannel(SerializedProperty channel, bool isPoint)
        {
            channel.FindPropertyRelative(ClockFieldOf(isPoint)).enumValueIndex = 0;
            channel.FindPropertyRelative(WaveFieldOf(isPoint)).enumValueIndex = 0;
            channel.FindPropertyRelative(FrequencyFieldOf(isPoint)).floatValue = DEFAULT_FREQUENCY;
            channel.FindPropertyRelative(OffsetFieldOf(isPoint)).floatValue = 0f;
            channel.FindPropertyRelative(PulseShareFieldOf(isPoint)).floatValue = 1f;
            channel.FindPropertyRelative(FirstHalfShareFieldOf(isPoint)).floatValue = PoseTrackSampler.EVEN_FIRST_HALF_SHARE;
            SerializedProperty positive = channel.FindPropertyRelative(PositiveAmplitudeFieldOf(isPoint));
            SerializedProperty negative = channel.FindPropertyRelative(NegativeAmplitudeFieldOf(isPoint));

            if (isPoint)
            {
                positive.vector3Value = Vector3.zero;
                negative.vector3Value = Vector3.zero;
                channel.FindPropertyRelative(PosePointCycle.IN_WORLD_AXES_FIELD).boolValue = false;
                channel.FindPropertyRelative(PosePointCycle.WEIGHT_FIELD).enumValueIndex = 0;
            }
            else
            {
                channel.FindPropertyRelative(PoseAngleCycle.CHANNEL_FIELD).enumValueIndex = 0;
                positive.floatValue = 0f;
                negative.floatValue = 0f;
            }
        }

        private void Field(SerializedProperty parent, string name, string label)
        {
            EditorGUILayout.PropertyField(parent.FindPropertyRelative(name), new GUIContent(label));
        }

        private string ClockFieldOf(bool isPoint)
        {
            return isPoint ? PosePointCycle.CLOCK_FIELD : PoseAngleCycle.CLOCK_FIELD;
        }

        private string WaveFieldOf(bool isPoint)
        {
            return isPoint ? PosePointCycle.WAVE_FIELD : PoseAngleCycle.WAVE_FIELD;
        }

        private string FrequencyFieldOf(bool isPoint)
        {
            return isPoint ? PosePointCycle.FREQUENCY_FIELD : PoseAngleCycle.FREQUENCY_FIELD;
        }

        private string OffsetFieldOf(bool isPoint)
        {
            return isPoint ? PosePointCycle.OFFSET_FIELD : PoseAngleCycle.OFFSET_FIELD;
        }

        private string PulseShareFieldOf(bool isPoint)
        {
            return isPoint ? PosePointCycle.PULSE_SHARE_FIELD : PoseAngleCycle.PULSE_SHARE_FIELD;
        }

        private string FirstHalfShareFieldOf(bool isPoint)
        {
            return isPoint ? PosePointCycle.FIRST_HALF_SHARE_FIELD : PoseAngleCycle.FIRST_HALF_SHARE_FIELD;
        }

        private string PositiveAmplitudeFieldOf(bool isPoint)
        {
            return isPoint ? PosePointCycle.POSITIVE_AMPLITUDE_FIELD : PoseAngleCycle.POSITIVE_AMPLITUDE_FIELD;
        }

        private string NegativeAmplitudeFieldOf(bool isPoint)
        {
            return isPoint ? PosePointCycle.NEGATIVE_AMPLITUDE_FIELD : PoseAngleCycle.NEGATIVE_AMPLITUDE_FIELD;
        }
    }
}
