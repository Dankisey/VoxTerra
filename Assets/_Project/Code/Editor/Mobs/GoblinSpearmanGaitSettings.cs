using _Project.Code.Client.Presentation.Characters.Locomotion;
using UnityEditor;

namespace _Project.Code.Editor.Mobs
{
    public static class GoblinSpearmanGaitSettings
    {
        private const float BOB_HEIGHT = 0.13f;
        private const float ROLL_DEGREES = 10f;
        private const float RUN_LEAN_DEGREES = 14f;

        public static void ApplyLivelyWalk(BodyAnimationSettings body)
        {
            SerializedObject bodySettings = new SerializedObject(body);
            bodySettings.FindProperty("_bobHeight").floatValue = BOB_HEIGHT;
            bodySettings.FindProperty("_rollDegrees").floatValue = ROLL_DEGREES;
            bodySettings.FindProperty("_runLeanDegrees").floatValue = RUN_LEAN_DEGREES;
            bodySettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(body);
            AssetDatabase.SaveAssetIfDirty(body);
        }
    }
}
