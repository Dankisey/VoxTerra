using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public abstract class ActionAnimation : ScriptableObject
    {
        public abstract bool HasMotion { get; }
    }
}
