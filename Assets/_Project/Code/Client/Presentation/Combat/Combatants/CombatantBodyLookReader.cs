using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public sealed class CombatantBodyLookReader
    {
        public const float NO_OUTLINE = 0f;
        public const float NOT_GHOST = 0f;
        private readonly CombatantOutlinePicker _combatantOutlinePicker;
        private readonly CombatInvisibility _combatInvisibility;
        public CombatantBodyLookReader(CombatantOutlinePicker combatantOutlinePickerDependency, CombatInvisibility combatInvisibilityDependency)
        {
            _combatantOutlinePicker = combatantOutlinePickerDependency;
            _combatInvisibility = combatInvisibilityDependency;
        }

        public CombatantBodyLook Of(GameEntity combatant, CombatCatalogData definitions, uint tick, CombatFeedbackSettings feedback)
        {
            CombatantOutline outline = _combatantOutlinePicker.Pick(combatant, definitions, tick);
            bool hasOutline = outline != CombatantOutline.None;
            float outlineWidth = hasOutline ? feedback.StateOutlineWidth : NO_OUTLINE;
            bool isHidden = _combatInvisibility.IsHidden(combatant, definitions, tick);
            float ghost = isHidden ? feedback.InvisibleGhost : NOT_GHOST;
            return new CombatantBodyLook(outlineWidth, ColorOf(outline, feedback), ghost);
        }

        private Color ColorOf(CombatantOutline outline, CombatFeedbackSettings feedback)
        {
            switch (outline)
            {
                case CombatantOutline.Invulnerable:
                    return feedback.InvulnerableOutlineColor;
                case CombatantOutline.Parrying:
                    return feedback.ParryOutlineColor;
                case CombatantOutline.Marked:
                    return feedback.MarkedOutlineColor;
                default:
                    return Color.clear;
            }
        }
    }
}
