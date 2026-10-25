using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Humanoids;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class CharacterAssembler
    {
        private readonly int _tintId = Shader.PropertyToID(ShaderPropertyNames.TINT);

        private readonly CharacterPartCatalog _catalog;
        private readonly Material _material;
        private readonly CreatureRigDefinition _rig;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly BonePlacement _bonePlacement;
        private readonly DamageFlashPainter _damageFlashPainter;
        private readonly HumanRestSizeReader _humanRestSizeReader;

        public CharacterAssembler(CharacterPartCatalog catalog, Material material,
            BonePlacement bonePlacementDependency,
            DamageFlashPainter damageFlashPainterDependency,
            HumanRestSizeReader humanRestSizeReaderDependency,
            CreatureRigDefinition rig = null)
        {
            _bonePlacement = bonePlacementDependency;
            _damageFlashPainter = damageFlashPainterDependency;
            _humanRestSizeReader = humanRestSizeReaderDependency;
            _catalog = catalog;
            _material = material;
            _rig = rig;
        }

        public void BindRig(CreatureRigView view)
        {
            bool needsBinding = view.Definition == null && _rig != null;

            if (needsBinding)
                view.Bind(_rig);
        }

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

            CharacterAssembly assembly = new CharacterAssembly(view: view,
                objects: objects, renderers: renderers,
                torso: torso, renderParts: renderParts,
                damageFlashPainterDependency: _damageFlashPainter,
                humanRestSizeReaderDependency: _humanRestSizeReader
            );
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
            _bonePlacement.Apply(partObject.transform, bone, view.RestRotationOf(part.Bone), part.Offset, part.Rotation);
        }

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
            _properties.SetColor(_tintId, tint);
            renderer.SetPropertyBlock(_properties);

            objects.Add(partObject);
            renderers.Add(renderer);
            renderParts.Add(renderer, kind, part.Bone);

            return partObject;
        }
    }
}
