using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Сообщает о боевом объекте без косметики один раз на номер.</summary>
    /// <remarks>Объект без записи не рисуется, но молчать об этом нельзя: это битый контент, а не обычный случай.</remarks>
    public sealed class MissingVisualLog
    {
        private readonly HashSet<ushort> _reportedIds = new HashSet<ushort>();
        private readonly string _kind;

        public MissingVisualLog(string kind)
        {
            _kind = kind;
        }

        public void Report(ushort id)
        {
            bool isFirstReport = _reportedIds.Add(id);

            if (isFirstReport)
                Debug.LogError($"{_kind} {id} нет в каталоге отображения");
        }
    }
}
