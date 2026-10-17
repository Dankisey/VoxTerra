using _Project.Code.Client.Presentation.Characters.Locomotion;
using UnityEditor;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Стартовые числа тяжёлой походки тролля поверх копий настроек игрока. Дальше их подбирают в инспекторе.</summary>
    /// <remarks>Все длины — в обычном росте: масштаб арматуры тролля увеличивает их сам.</remarks>
    public static class TrollGaitSettings
    {
        // Ноги: широкая стойка под тазом, редкие длинные шаги, стопа поднимается выше.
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

        // Руки висят шире толстого корпуса и качаются меньше.
        private const float HAND_CLEARANCE = 0.85f;
        private const float HAND_SWING_DEGREES = 30f;

        // Корпус: таз подбрасывает сильнее и сильнее переваливает с боку на бок — от этого прыгает пузо.
        private const float BOB_HEIGHT = 0.07f;
        private const float ROLL_DEGREES = 7f;

        public static void ApplyHeavyGait(LegAnimationSettings legs, ArmAnimationSettings arms, BodyAnimationSettings body)
        {
            SerializedObject legSettings = new SerializedObject(legs);
            legSettings.FindProperty("_stanceHalfWidth").floatValue = STANCE_HALF_WIDTH;
            legSettings.FindProperty("_minFootSeparation").floatValue = MIN_FOOT_SEPARATION;
            legSettings.FindProperty("_maxFootSideways").floatValue = MAX_FOOT_SIDEWAYS;
            legSettings.FindProperty("_legReachShare").floatValue = LEG_REACH_SHARE;
            legSettings.FindProperty("_maxStepsPerSecond").floatValue = MAX_STEPS_PER_SECOND;
            legSettings.FindProperty("_minStepsPerSecond").floatValue = MIN_STEPS_PER_SECOND;
            legSettings.FindProperty("_swingShare").floatValue = SWING_SHARE;
            legSettings.FindProperty("_maxSwingTicks").intValue = MAX_SWING_TICKS;
            legSettings.FindProperty("_minSwingTicks").intValue = MIN_SWING_TICKS;
            legSettings.FindProperty("_swingArcHeight").floatValue = SWING_ARC_HEIGHT;
            Save(legSettings);

            SerializedObject armSettings = new SerializedObject(arms);
            armSettings.FindProperty("_handClearance").floatValue = HAND_CLEARANCE;
            armSettings.FindProperty("_handSwingDegrees").floatValue = HAND_SWING_DEGREES;
            Save(armSettings);

            SerializedObject bodySettings = new SerializedObject(body);
            bodySettings.FindProperty("_bobHeight").floatValue = BOB_HEIGHT;
            bodySettings.FindProperty("_rollDegrees").floatValue = ROLL_DEGREES;
            Save(bodySettings);
        }

        private static void Save(SerializedObject settings)
        {
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings.targetObject);
            AssetDatabase.SaveAssetIfDirty(settings.targetObject);
        }
    }
}
