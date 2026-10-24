using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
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
                Debug.LogError($"{_kind} {id} is missing from the visual catalog");
        }
    }
}
