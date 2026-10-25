using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public sealed class CombatantHeadTop
    {
        public Vector3 Of(Transform head, IReadOnlyList<MeshRenderer> bodyRenderers, Vector3 fallback)
        {
            if (head == null)
                return fallback;

            Vector3 top = head.position;

            if (bodyRenderers == null)
                return top;

            for (int i = 0; i < bodyRenderers.Count; i++)
            {
                MeshRenderer renderer = bodyRenderers[i];
                bool isVisible = renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy;

                if (isVisible == false || renderer.transform.IsChildOf(head) == false)
                    continue;

                top.y = Mathf.Max(top.y, renderer.bounds.max.y);
            }

            return top;
        }
    }
}
