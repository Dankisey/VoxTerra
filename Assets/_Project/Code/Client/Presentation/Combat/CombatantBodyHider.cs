using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Прячет и возвращает всё, что нарисовано на теле бойца: части, оружие, крыло, обводку.</summary>
    /// <remarks>
    /// Прячет через <c>forceRenderingOff</c>, а не <c>enabled</c> и не выключением объекта: обводку каждый
    /// кадр включает свой сервис, а объекты тела нужны арматуре, камере и сглаживанию и мёртвому.
    /// Отрисовщики перечитываются при каждом вызове: сборка тела может смениться, пока боец мёртв.
    /// </remarks>
    public sealed class CombatantBodyHider
    {
        private readonly List<Renderer> _renderers = new List<Renderer>();

        public void Hide(Transform body)
        {
            SetHidden(body, true);
        }

        public void Show(Transform body)
        {
            SetHidden(body, false);
        }

        private void SetHidden(Transform body, bool isHidden)
        {
            if (body == null)
                return;

            body.GetComponentsInChildren(true, _renderers);

            foreach (Renderer renderer in _renderers)
                renderer.forceRenderingOff = isHidden;
        }
    }
}
