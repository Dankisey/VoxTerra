using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Собирает персонажа из частей каталога: вешает меши на кости и красит их тонировкой.</summary>
    /// <remarks>
    /// Только отображение: какая внешность у персонажа, решает сервер. Цвет — через
    /// <see cref="MaterialPropertyBlock"/>: тонировка instanced, и шесть частей разных цветов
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

        /// <summary>Строит персонажа по набору внешности. Сборку надо уничтожить при смене.</summary>
        /// <remarks>
        /// Незнакомый номер части молча пропускается: набор уже проверил сервер, и такое бывает
        /// только при расхождении версий — лучше без одной части, чем без персонажа.
        /// </remarks>
        public CharacterAssembly Assemble(CreatureRigView view, AppearanceSet appearance)
        {
            BindRig(view);
            List<GameObject> objects = new List<GameObject>();
            List<MeshRenderer> renderers = new List<MeshRenderer>();
            Transform torso = null;

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                if (_catalog.TryGetPart(appearance.MainPart(slot), out CharacterPart part) == false)
                    continue;

                Color tint = appearance.MainTint(slot);

                if (part.Slot == CharacterSlot.Torso)
                    torso = CreateTorso(view, part, tint, objects, renderers);
                else
                    CreateOnBone(view, part, tint, objects, renderers);
            }

            for (int index = 0; index < appearance.AttachmentCount; index++)
            {
                if (_catalog.TryGetPart(appearance.Attachment(index), out CharacterPart part) == false)
                    continue;

                CreateOnBone(view, part, Color.white, objects, renderers);
            }

            CharacterAssembly assembly = new CharacterAssembly(view, objects, renderers, torso);
            assembly.FitTorso();

            return assembly;
        }

        private void CreateOnBone(
            CreatureRigView view,
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers
        )
        {
            Transform bone = view.BoneOf(part.Bone);

            if (bone == null)
                return;

            GameObject partObject = CreatePartObject(part, tint, objects, renderers);
            BonePlacement.Apply(partObject.transform, bone, view.RestRotationOf(part.Bone), part.Offset, part.Rotation);
        }

        /// <remarks>Торс — ребёнок арматуры, а не кости: его растягивают каждый кадр между тазом и верхом груди.</remarks>
        private Transform CreateTorso(
            CreatureRigView view,
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers
        )
        {
            GameObject partObject = CreatePartObject(part, tint, objects, renderers);
            partObject.transform.SetParent(view.transform, false);

            return partObject.transform;
        }

        private GameObject CreatePartObject(
            CharacterPart part,
            Color tint,
            List<GameObject> objects,
            List<MeshRenderer> renderers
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

            return partObject;
        }
    }
}
