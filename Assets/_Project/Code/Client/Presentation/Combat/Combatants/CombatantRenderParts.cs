using System;
using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Состав отображения одного бойца. Сборщики сообщают изменения, эффекты подписываются на них.</summary>
    public sealed class CombatantRenderParts
    {
        public event Action Changed;

        private readonly List<CombatantRenderPart> _items = new List<CombatantRenderPart>();
        private readonly List<MeshRenderer> _bodyRenderers = new List<MeshRenderer>();

        public IReadOnlyList<CombatantRenderPart> Items => _items;

        /// <summary>Проекция частей тела и навесного для вспышки, головы и зон попадания.</summary>
        public IReadOnlyList<MeshRenderer> BodyRenderers => _bodyRenderers;

        public uint Revision { get; private set; }

        public void Add(Renderer renderer, RenderPartKind kind, CreatureBone bone = CreatureBone.None)
        {
            if (renderer == null)
                throw new ArgumentNullException(nameof(renderer));

            if (IndexOf(renderer) >= 0)
                throw new InvalidOperationException("The renderer already belongs to this combatant.");

            _items.Add(new CombatantRenderPart(renderer, kind, bone));
            bool isBody = kind == RenderPartKind.Body || kind == RenderPartKind.Attachment;

            if (isBody && renderer is MeshRenderer mesh)
                _bodyRenderers.Add(mesh);

            ReportChange();
        }

        public void Remove(Renderer renderer)
        {
            int index = IndexOf(renderer);

            if (index < 0)
                return;

            _items.RemoveAt(index);

            if (renderer is MeshRenderer mesh)
                _bodyRenderers.Remove(mesh);

            ReportChange();
        }

        public void ChangeBone(Renderer renderer, CreatureBone bone)
        {
            int index = IndexOf(renderer);

            if (index < 0)
                throw new InvalidOperationException("The renderer has not been registered.");

            CombatantRenderPart part = _items[index];

            if (part.Bone == bone)
                return;

            _items[index] = new CombatantRenderPart(part.Renderer, part.Kind, bone);
            ReportChange();
        }

        /// <summary>Откат незавершённой сборки, пока её корень ещё жив.</summary>
        public void RemoveDescendantsOf(Transform root)
        {
            for (int index = _items.Count - 1; index >= 0; index--)
            {
                Renderer renderer = _items[index].Renderer;
                bool isOwned = renderer != null && renderer.transform.IsChildOf(root);

                if (isOwned)
                    Remove(renderer);
            }
        }

        public void CollectMeshesInto(List<MeshRenderer> meshes)
        {
            meshes.Clear();

            foreach (CombatantRenderPart part in _items)
            {
                bool isSurface = part.Kind != RenderPartKind.Outline && part.Renderer != null;

                if (isSurface && part.Renderer is MeshRenderer mesh)
                    meshes.Add(mesh);
            }
        }

        private int IndexOf(Renderer renderer)
        {
            for (int index = 0; index < _items.Count; index++)
            {
                if (ReferenceEquals(_items[index].Renderer, renderer))
                    return index;
            }

            return -1;
        }

        private void ReportChange()
        {
            Revision++;
            Changed?.Invoke();
        }
    }
}
