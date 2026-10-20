using _Project.Code.Client.Presentation.Characters.Locomotion;
using UnityEditor;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Стартовые числа живой походки копейщика поверх копии настроек корпуса. Дальше их подбирают в инспекторе.</summary>
    /// <remarks>Все длины — в обычном росте: масштаб арматуры гоблина уменьшает их сам.</remarks>
    public static class GoblinSpearmanGaitSettings
    {
        // Подпрыгивает на каждом шаге, переваливается с боку на бок и на бегу рвётся вперёд, пригнувшись.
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
