#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public sealed class CombatantShapeViewFactory
    {
        public CombatantShapeView Create(Material material)
        {
            GameObject instance = new GameObject(CombatantShapeView.OBJECT_NAME);
            CombatantShapeView view = instance.AddComponent<CombatantShapeView>();
            view.Configure(material);
            return view;
        }
    }
}
#endif

