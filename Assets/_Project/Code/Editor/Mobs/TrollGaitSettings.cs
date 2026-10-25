using _Project.Code.Client.Presentation.Characters.Locomotion;
using UnityEditor;

namespace _Project.Code.Editor.Mobs
{
    public sealed class TrollGaitSettings
    {
        private const float STANCE_HALF_WIDTH = 0.32f;
        private const float MIN_FOOT_SEPARATION = 0.55f;
        private const float MAX_FOOT_SIDEWAYS = 0.8f;
        private const float LEG_REACH_SHARE = 2.2f;
        private const float MAX_STEPS_PER_SECOND = 4f;
        private const float MIN_STEPS_PER_SECOND = 0.8f;
        private const float SWING_SHARE = 0.4f;
        private const int MAX_SWING_TICKS = 12;
        private const int MIN_SWING_TICKS = 4;
        private const float SWING_ARC_HEIGHT = 0.12f;

        private const float HAND_CLEARANCE = 0.85f;
        private const float HAND_SWING_DEGREES = 30f;

        private const float BOB_HEIGHT = 0.07f;
        private const float ROLL_DEGREES = 7f;

        public void ApplyHeavyGait(LegAnimationSettings legs, ArmAnimationSettings arms, BodyAnimationSettings body)
        {
            SerializedObject legSettings = new SerializedObject(legs);
            legSettings.FindProperty(LegAnimationSettings.STANCE_HALF_WIDTH_FIELD).floatValue = STANCE_HALF_WIDTH;
            legSettings.FindProperty(LegAnimationSettings.MIN_FOOT_SEPARATION_FIELD).floatValue = MIN_FOOT_SEPARATION;
            legSettings.FindProperty(LegAnimationSettings.MAX_FOOT_SIDEWAYS_FIELD).floatValue = MAX_FOOT_SIDEWAYS;
            legSettings.FindProperty(LegAnimationSettings.LEG_REACH_SHARE_FIELD).floatValue = LEG_REACH_SHARE;
            legSettings.FindProperty(LegAnimationSettings.MAX_STEPS_PER_SECOND_FIELD).floatValue = MAX_STEPS_PER_SECOND;
            legSettings.FindProperty(LegAnimationSettings.MIN_STEPS_PER_SECOND_FIELD).floatValue = MIN_STEPS_PER_SECOND;
            legSettings.FindProperty(LegAnimationSettings.SWING_SHARE_FIELD).floatValue = SWING_SHARE;
            legSettings.FindProperty(LegAnimationSettings.MAX_SWING_TICKS_FIELD).intValue = MAX_SWING_TICKS;
            legSettings.FindProperty(LegAnimationSettings.MIN_SWING_TICKS_FIELD).intValue = MIN_SWING_TICKS;
            legSettings.FindProperty(LegAnimationSettings.SWING_ARC_HEIGHT_FIELD).floatValue = SWING_ARC_HEIGHT;
            Save(legSettings);

            SerializedObject armSettings = new SerializedObject(arms);
            armSettings.FindProperty(ArmAnimationSettings.HAND_CLEARANCE_FIELD).floatValue = HAND_CLEARANCE;
            armSettings.FindProperty(ArmAnimationSettings.HAND_SWING_DEGREES_FIELD).floatValue = HAND_SWING_DEGREES;
            Save(armSettings);

            SerializedObject bodySettings = new SerializedObject(body);
            bodySettings.FindProperty(BodyAnimationSettings.BOB_HEIGHT_FIELD).floatValue = BOB_HEIGHT;
            bodySettings.FindProperty(BodyAnimationSettings.ROLL_DEGREES_FIELD).floatValue = ROLL_DEGREES;
            Save(bodySettings);
        }

        private void Save(SerializedObject settings)
        {
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings.targetObject);
            AssetDatabase.SaveAssetIfDirty(settings.targetObject);
        }
    }
}
