using _Project.Code.Client.Presentation.Characters.Locomotion;
using UnityEditor;

namespace _Project.Code.Editor.Mobs
{
    public sealed class GoblinSpearmanGaitSettings
    {
        private const float BOB_HEIGHT = 0.13f;
        private const float ROLL_DEGREES = 10f;
        private const float RUN_LEAN_DEGREES = 14f;

        public void ApplyLivelyWalk(BodyAnimationSettings body)
        {
            SerializedObject bodySettings = new SerializedObject(body);
            bodySettings.FindProperty(BodyAnimationSettings.BOB_HEIGHT_FIELD).floatValue = BOB_HEIGHT;
            bodySettings.FindProperty(BodyAnimationSettings.ROLL_DEGREES_FIELD).floatValue = ROLL_DEGREES;
            bodySettings.FindProperty(BodyAnimationSettings.RUN_LEAN_DEGREES_FIELD).floatValue = RUN_LEAN_DEGREES;
            bodySettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(body);
            AssetDatabase.SaveAssetIfDirty(body);
        }
    }
}
