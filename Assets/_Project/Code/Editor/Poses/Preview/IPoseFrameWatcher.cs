using UnityEngine;

namespace _Project.Code.Editor.Poses.Preview
{
    /// <summary>Тот, кто смотрит на кадры стенда: запись эталонов в тестах, окно предпросмотра.</summary>
    public interface IPoseFrameWatcher
    {
        /// <param name="frame">Номер кадра с начала работы стенда.</param>
        /// <param name="root">Корень тела после постановки кадра.</param>
        void CaptureIfDue(int frame, Transform root);
    }
}
