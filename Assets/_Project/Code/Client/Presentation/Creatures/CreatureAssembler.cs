using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <remarks>
    /// У игрока вью лежит в сетевом префабе, а существо собирается кодом, поэтому вью привязывается к арматуре явно,
    /// когда модель уже легла внутрь.
    /// </remarks>
    public sealed class CreatureAssembler
    {
        private const float NATURAL_SCALE = 1f;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly Material _material;
        private readonly GameObjectFactory _objects;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public CreatureAssembler(Material material, GameObjectFactory objects)
        {
            _material = material;
            _objects = objects ?? throw new ArgumentNullException(nameof(objects));
        }

        public CreatureBody Assemble(CreatureSpecies species, Vector3 feetPosition, Quaternion rotation, CombatantRenderParts renderParts = null)
        {
            renderParts ??= new CombatantRenderParts();
            GameObject root = new GameObject(species.SpeciesName);
            root.transform.SetPositionAndRotation(feetPosition, rotation);
            GameObjectLease model = null;

            try
            {
                model = _objects.Create(species.Model, root.transform);
                Renderer[] modelRenderers = model.Instance.GetComponentsInChildren<Renderer>(true);

                return AssembleBody(species, root, renderParts).WithModel(model, modelRenderers);
            }
            catch
            {
                renderParts.RemoveDescendantsOf(root.transform);
                model?.Dispose();

                if (Application.isPlaying)
                    Object.Destroy(root);
                else
                    Object.DestroyImmediate(root);

                throw;
            }
        }

        private CreatureBody AssembleBody(CreatureSpecies species, GameObject root, CombatantRenderParts renderParts)
        {
            CreatureRigView rig = root.AddComponent<CreatureRigView>();
            rig.Bind(species.Rig);

            List<MeshRenderer> renderers = new List<MeshRenderer>();
            Transform torso = null;

            foreach (CreaturePart part in species.Parts)
            {
                MeshRenderer renderer = CreatePart(rig, part, renderParts);

                if (renderer != null)
                {
                    renderers.Add(renderer);

                    if (part.Binding == CreaturePartBinding.FittedHumanoidTorso)
                        torso = renderer.transform;
                }
            }

            LegPairLayout[] pairs = CreatureLegLayout.PairsOf(
                rig,
                NATURAL_SCALE,
                species.Animation,
                species.BodyFront,
                species.BodyBack,
                species.BodyHalfWidth,
                out CreatureBone[] footBones
            );

            FootPlacement feet = new FootPlacement(species.Gaits, footBones);
            int rearPair = pairs.Length - 1;
            Vector3 rearJoint = CreatureLegLayout.JointRestOf(rig, rearPair);
            CreatureBody body = new CreatureBody(species, root, rig, feet, pairs, footBones, rearJoint, renderers, renderParts);

            if (torso != null)
            {
                body.WithTorso(new HumanoidTorsoBinding(rig, torso));
                body.FitTorso();
            }

            List<CreatureLimb> wings = WingsOf(species.Rig);
            bool hasTail = rig.BoneOf(CreatureBone.Tail) != null;

            if (hasTail)
                body.WithTail(new TailMotion());

            if (wings.Count == 0 || species.Wings == null)
                return body;

            WingMotion wingMotion = new WingMotion(species.Wings, wings);
            List<CreatureLimb> legs = CreatureLegLayout.LegsOf(species.Rig);
            FlightAttitude flight = new FlightAttitude(species.Wings, WingRootsMiddleOf(rig, wings), legs);

            return body.WithWings(wingMotion, flight);
        }

        public static List<CreatureLimb> WingsOf(CreatureRigDefinition rig)
        {
            List<CreatureLimb> wings = new List<CreatureLimb>();

            foreach (CreatureLimb limb in rig.Limbs)
            {
                if (limb.Kind == CreatureLimbKind.Wing)
                    wings.Add(limb);
            }

            return wings;
        }

        /// <summary>Середина между плечевыми суставами крыльев в позе покоя: вокруг неё кренится корпус в полёте.</summary>
        private static Vector3 WingRootsMiddleOf(CreatureRigView rig, List<CreatureLimb> wings)
        {
            Vector3 sum = Vector3.zero;

            foreach (CreatureLimb wing in wings)
                sum += rig.RestPositionOf(wing.Root);

            return sum / wings.Count;
        }

        /// <remarks>Цвет — через <see cref="MaterialPropertyBlock"/>: тонировка у материала персонажа instanced.</remarks>
        private MeshRenderer CreatePart(CreatureRigView rig, CreaturePart part, CombatantRenderParts renderParts)
        {
            Transform bone = rig.BoneOf(part.Bone);

            if (bone == null)
                return null;

            GameObject partObject = new GameObject(part.Name);
            MeshRenderer renderer = partObject.AddComponent<MeshRenderer>();

            partObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            renderer.sharedMaterial = _material;

            _properties.Clear();
            _properties.SetColor(TintId, part.Tint);
            renderer.SetPropertyBlock(_properties);

            if (part.Binding == CreaturePartBinding.FittedHumanoidTorso)
                partObject.transform.SetParent(rig.transform, false);
            else
                BonePlacement.Apply(partObject.transform, bone, rig.RestRotationOf(part.Bone), part.Offset, part.Rotation);

            renderParts.Add(renderer, RenderPartKind.Body, part.Bone);

            return renderer;
        }
    }
}
