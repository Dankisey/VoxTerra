using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public sealed class CombatantBodyHider
    {
        private readonly CombatantRenderParts _parts;

        private bool _isHidden;
        private bool _hasApplied;

        public CombatantBodyHider(CombatantRenderParts parts)
        {
            _parts = parts;
            _parts.Changed += OnPartsChanged;
        }

        public void Hide()
        {
            SetHidden(true);
        }

        public void Show()
        {
            SetHidden(false);
        }

        public void Destroy()
        {
            _parts.Changed -= OnPartsChanged;
        }

        private void SetHidden(bool isHidden)
        {
            bool isUnchanged = _hasApplied && _isHidden == isHidden;

            if (isUnchanged)
                return;

            _hasApplied = true;
            _isHidden = isHidden;
            ApplyVisibility();
        }

        private void OnPartsChanged()
        {
            if (_hasApplied)
                ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            foreach (CombatantRenderPart part in _parts.Items)
            {
                if (part.Renderer != null)
                    part.Renderer.forceRenderingOff = _isHidden;
            }
        }
    }
}
