using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Как должно выглядеть тело бойца в этот кадр: обводка и призрак невидимости.</summary>
    public readonly struct CombatantBodyLook
    {
        private const float NO_OUTLINE = 0f;
        private const float NOT_GHOST = 0f;

        public readonly float OutlineWidth;
        public readonly Color OutlineColor;
        public readonly float Ghost;

        public CombatantBodyLook(float outlineWidth, Color outlineColor, float ghost)
        {
            OutlineWidth = outlineWidth;
            OutlineColor = outlineColor;
            Ghost = ghost;
        }

        public bool HasOutline => OutlineWidth > NO_OUTLINE;

        public bool SameAs(in CombatantBodyLook other)
        {
            return OutlineWidth == other.OutlineWidth && OutlineColor == other.OutlineColor && Ghost == other.Ghost;
        }

        public static CombatantBodyLook Of(GameEntity combatant, CombatCatalogData definitions, uint tick, CombatFeedbackSettings feedback)
        {
            CombatantOutline outline = CombatantOutlinePicker.Pick(combatant, definitions, tick);
            bool hasOutline = outline != CombatantOutline.None;
            float outlineWidth = hasOutline ? feedback.StateOutlineWidth : NO_OUTLINE;
            bool isHidden = CombatInvisibility.IsHidden(combatant, definitions, tick);
            float ghost = isHidden ? feedback.InvisibleGhost : NOT_GHOST;

            return new CombatantBodyLook(outlineWidth, ColorOf(outline, feedback), ghost);
        }

        private static Color ColorOf(CombatantOutline outline, CombatFeedbackSettings feedback)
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
