using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Humanoids;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class CharacterAssembler
    {
        private readonly CharacterPartCatalog _catalog;
        private readonly Material _material;
        private readonly CreatureRigDefinition _rig;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly PickedAppearance _picked = new PickedAppearance();
        private readonly BonePlacement _bonePlacement;
        private readonly DamageFlashPainter _damageFlashPainter;
        private readonly HumanRestSizeReader _humanRestSizeReader;
        private readonly AppearancePartPicker _partPicker;
        private readonly ColorGroupPainter _colorGroupPainter;

        public CharacterAssembler(CharacterPartCatalog catalog, Material material,
            BonePlacement bonePlacementDependency,
            DamageFlashPainter damageFlashPainterDependency,
            HumanRestSizeReader humanRestSizeReaderDependency,
            AppearancePartPicker partPicker,
            ColorGroupPainter colorGroupPainter,
            CreatureRigDefinition rig = null)
        {
            _bonePlacement = bonePlacementDependency;
            _damageFlashPainter = damageFlashPainterDependency;
            _humanRestSizeReader = humanRestSizeReaderDependency;
            _partPicker = partPicker;
            _colorGroupPainter = colorGroupPainter;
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
            view.SetTailChainPresent(false);
            view.Hands.Clear();

            if (_partPicker.TryPick(appearance, _catalog, _picked) == false)
                Debug.LogError($"Appearance of race {appearance.RaceId} is outside the character catalog; built without parts.");
            else
                torso = CreateParts(view, objects, renderers, renderParts);

            CharacterAssembly assembly = new CharacterAssembly(view: view,
                objects: objects, renderers: renderers,
                torso: torso, renderParts: renderParts,
                damageFlashPainterDependency: _damageFlashPainter,
                humanRestSizeReaderDependency: _humanRestSizeReader
            );
            assembly.FitTorso();

            return assembly;
        }

        private Transform CreateParts(CreatureRigView view, List<GameObject> objects, List<MeshRenderer> renderers, CombatantRenderParts renderParts)
        {
            Transform torso = null;
            bool hasMiddle = false;
            bool hasTip = false;

            for (int slot = 0; slot < CharacterCatalogLimits.MAIN_SLOT_COUNT; slot++)
            {
                if (_catalog.TryGetPart(_picked.MainParts[slot], out CharacterPart part) == false)
                    continue;

                if (part.Slot == CharacterSlot.Torso)
                    torso = CreateTorso(view, part, objects, renderers, renderParts);
                else
                    CreateOnBone(view, part, objects, renderers, renderParts, RenderPartKind.Body);
            }

            for (int index = 0; index < _picked.Attachments.Count; index++)
            {
                if (_catalog.TryGetPart(_picked.Attachments[index], out CharacterPart part) == false)
                    continue;

                CreateOnBone(view, part, objects, renderers, renderParts, RenderPartKind.Attachment);
                hasMiddle |= IsOnBone(part, CreatureBone.TailMiddle);
                hasTip |= IsOnBone(part, CreatureBone.TailTip);
            }

            view.SetTailChainPresent(hasMiddle && hasTip);

            return torso;
        }

        private void CreateOnBone(
            CreatureRigView view,
            CharacterPart part,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            CombatantRenderParts renderParts,
            RenderPartKind kind
        )
        {
            Transform bone = view.BoneOf(part.Bone);

            if (bone == null)
                return;

            GameObject partObject = CreatePartObject(part.Name, part.Mesh, part.Bone, objects, renderers, renderParts, kind);
            _bonePlacement.Apply(partObject.transform, bone, view.RestRotationOf(part.Bone), part.Offset, part.Rotation);
            SetThumbTurnIfHand(view, part);

            foreach (CharacterPartPiece piece in part.Pieces)
                CreatePieceIfBoneExists(view, piece, objects, renderers, renderParts, kind);
        }

        private bool IsOnBone(CharacterPart part, CreatureBone bone)
        {
            if (part.Bone == bone)
                return true;

            foreach (CharacterPartPiece piece in part.Pieces)
            {
                if (piece.Bone == bone)
                    return true;
            }

            return false;
        }

        private void SetThumbTurnIfHand(CreatureRigView view, CharacterPart part)
        {
            bool isHand = part.Slot == CharacterSlot.HandLeft || part.Slot == CharacterSlot.HandRight;

            if (isHand)
                view.Hands.SetThumbTurn(part.Slot == CharacterSlot.HandLeft, part.ThumbTurn);
        }

        private void CreatePieceIfBoneExists(
            CreatureRigView view,
            CharacterPartPiece piece,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            CombatantRenderParts renderParts,
            RenderPartKind kind
        )
        {
            Transform bone = view.BoneOf(piece.Bone);

            if (bone == null)
                return;

            GameObject pieceObject = CreatePartObject(piece.Name, piece.Mesh, piece.Bone, objects, renderers, renderParts, kind);
            _bonePlacement.Apply(pieceObject.transform, bone, view.RestRotationOf(piece.Bone), piece.Offset, Vector3.zero);

            if (piece.IsClaw)
                view.Hands.AddClaw(pieceObject.transform);
        }

        private Transform CreateTorso(
            CreatureRigView view,
            CharacterPart part,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            CombatantRenderParts renderParts
        )
        {
            GameObject partObject = CreatePartObject(part.Name, part.Mesh, part.Bone, objects, renderers, renderParts, RenderPartKind.Body);
            partObject.transform.SetParent(view.transform, false);

            return partObject.transform;
        }

        private GameObject CreatePartObject(
            string name,
            Mesh mesh,
            CreatureBone bone,
            List<GameObject> objects,
            List<MeshRenderer> renderers,
            CombatantRenderParts renderParts,
            RenderPartKind kind
        )
        {
            GameObject partObject = new GameObject(name);
            MeshRenderer renderer = partObject.AddComponent<MeshRenderer>();

            partObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer.sharedMaterial = _material;

            _properties.Clear();
            _colorGroupPainter.Write(_picked, _properties);
            renderer.SetPropertyBlock(_properties);

            objects.Add(partObject);
            renderers.Add(renderer);
            renderParts.Add(renderer, kind, bone);

            return partObject;
        }
    }
}
