using UnityEngine;

namespace _Project.Code.Client.UI.Crosshair
{
    public sealed class CrosshairViewFactory
    {
        public CrosshairView Create(string objectName)
        {
            GameObject instance = new(objectName);
            return instance.AddComponent<CrosshairView>();
        }
    }
}
