using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public enum RenderPartKind
    {
        Body,
        Attachment,
        Weapon,
        Glider,
        Model,
        Outline
    }

    /// <summary>Видимая часть и её назначение; кость описывает текущее крепление, а не боевую форму.</summary>
    public readonly struct CombatantRenderPart
    {
        public readonly Renderer Renderer;
        public readonly RenderPartKind Kind;
        public readonly CreatureBone Bone;

        public CombatantRenderPart(Renderer renderer, RenderPartKind kind, CreatureBone bone)
        {
            Renderer = renderer;
            Kind = kind;
            Bone = bone;
        }
    }
}
