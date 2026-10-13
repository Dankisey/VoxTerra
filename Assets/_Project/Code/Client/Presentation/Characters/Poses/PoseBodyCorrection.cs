using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Поправка от мира: тело сдвигается или ослабляет наклон, авторская выборка остаётся исходной.</summary>
    public struct PoseBodyCorrection
    {
        public float LeanDeltaDegrees;
        public Vector3 WorldOffset;
    }
}
