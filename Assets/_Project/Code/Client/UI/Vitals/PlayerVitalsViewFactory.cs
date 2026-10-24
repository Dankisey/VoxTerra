using UnityEngine;

namespace _Project.Code.Client.UI.Vitals
{
    public sealed class PlayerVitalsViewFactory
    {
        public PlayerVitalsView Create(string objectName)
        {
            GameObject instance = new(objectName);
            return instance.AddComponent<PlayerVitalsView>();
        }
    }
}
