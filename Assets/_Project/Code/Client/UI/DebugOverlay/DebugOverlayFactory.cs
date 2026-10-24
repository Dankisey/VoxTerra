using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.UI.DebugOverlay
{
    public sealed class DebugOverlayFactory
    {
        private readonly List<DebugOverlayView> _views = new();
        internal IReadOnlyList<DebugOverlayView> Views => _views;

        public DebugOverlayView Create(string objectName, int lineCount, int width, DebugOverlayCorner corner)
        {
            GameObject instance = new(objectName);
            DebugOverlayView view = instance.AddComponent<DebugOverlayView>();
            view.Configure(this, lineCount, width, corner);
            _views.Add(view);
            return view;
        }

        internal void Remove(DebugOverlayView view)
        {
            _views.Remove(view);
        }
    }
}
