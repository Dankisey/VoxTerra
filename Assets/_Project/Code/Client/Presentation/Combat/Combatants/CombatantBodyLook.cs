using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Health;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public readonly struct CombatantBodyLook
    {
        public readonly float OutlineWidth;
        public readonly Color OutlineColor;
        public readonly float Ghost;

        public CombatantBodyLook(float outlineWidth, Color outlineColor, float ghost)
        {
            OutlineWidth = outlineWidth;
            OutlineColor = outlineColor;
            Ghost = ghost;
        }

        public bool HasOutline => OutlineWidth > CombatantBodyLookReader.NO_OUTLINE;

        public bool SameAs(in CombatantBodyLook other)
        {
            return OutlineWidth == other.OutlineWidth && OutlineColor == other.OutlineColor && Ghost == other.Ghost;
        }
    }
        }
