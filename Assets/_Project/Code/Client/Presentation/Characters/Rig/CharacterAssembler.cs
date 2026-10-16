using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    /// <remarks>
    /// Цвет — через <see cref="MaterialPropertyBlock"/>: тонировка instanced, и шесть частей разных цветов
    /// уходят одним инстансовым вызовом.
    /// </remarks>
    public sealed class CharacterAssembler
    {
        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly CharacterPartCatalog _catalog;
        private readonly Material _material;
        private readonly CreatureRigDefinition _rig;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public CharacterAssembler(CharacterPartCatalog catalog, Material material, CreatureRigDefinition rig = null)
        {
            _catalog = catalog;
            _material = material;
            _rig = rig;
        }

        /// <summary>Привязывает загруженное описание до первого кадрового движения и получения внешности по сети.</summary>
        public void BindRig(CreatureRigView view)
        {
            bool needsBinding = view.Definition == null && _rig != null;

            if (needsBinding)
                view.Bind(_rig);
        }

        /// <summary>Сборку надо уничтожить при смене внешности.</summary>
        /// <remarks>
        /// Незнакомый номер части молча пропускается: набор уже проверил сервер, и такое бывает
        /// только при расхождении версий — лучше без одной части, чем без персонажа.
        /// </remarks>
        public CharacterAssembly Assemble(CreatureRigView view, AppearanceSet appearance, CombatantRenderParts renderParts = null)
        {
            BindRig(view);
            renderParts ??= new CombatantRenderParts();
            List<GameObject> objects = new List<GameObject>();
            List<MeshRenderer> renderers = new List<MeshRenderer>();
            Transform torso = null;

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                if (_catalog.TryGetPart(appearance.MainPart(slot), out CharacterPart part) == false)
                    continue;

                Color tint = appearance.MainTint(slot);

                if (part.Slot == CharacterSlot.Torso)
                    torso = CreateTorso(view, part, tint, objects, renderers, renderParts);
                else
                    CreateOnBone(view, part, tint, objects, renderers, renderParts, RenderPartKind.Body);
            }

            for (int index = 0; index < appearance.AttachmentCount; index++)
            {
                if (_catalog.TryGetPart(appearance.Attachment(index), out CharacterPart part) == false)
                    continue;

                CreateOnBone(view, part, Color.white, objects, renderers, renderParts, RenderPartKind.Attachment);
            }

            CharacterAssembly assembly = new CharacterAssembly(view, objects, renderers, torso, renderParts);
            assembly.FitTorso();

            return assembly;
        }

        private void CreateOnBone(
            CreatureRigView view,
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            CombatantRenderParts renderParts,
            RenderPartKind kind
        )
        {
            Transform bone = view.BoneOf(part.Bone);

            if (bone == null)
                return;

            GameObject partObject = CreatePartObject(part, tint, objects, renderers, renderParts, kind);
            BonePlacement.Apply(partObject.transform, bone, view.RestRotationOf(part.Bone), part.Offset, part.Rotation);
        }

        /// <remarks>Торс — ребёнок арматуры, а не кости: его растягивают каждый кадр между тазом и верхом груди.</remarks>
        private Transform CreateTorso(
            CreatureRigView view,
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            CombatantRenderParts renderParts
        )
        {
            GameObject partObject = CreatePartObject(part, tint, objects, renderers, renderParts, RenderPartKind.Body);
            partObject.transform.SetParent(view.transform, false);

            return partObject.transform;
        }

        private GameObject CreatePartObject(
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            CombatantRenderParts renderParts,
            RenderPartKind kind
        )
        {
            GameObject partObject = new GameObject(part.Name);
            MeshRenderer renderer = partObject.AddComponent<MeshRenderer>();

            partObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            renderer.sharedMaterial = _material;

            _properties.Clear();
            _properties.SetColor(TintId, tint);
            renderer.SetPropertyBlock(_properties);

            objects.Add(partObject);
            renderers.Add(renderer);
            renderParts.Add(renderer, kind, part.Bone);

            return partObject;
        }
    }
}
