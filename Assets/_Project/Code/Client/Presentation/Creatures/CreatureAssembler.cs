using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Собирает существо: кладёт модель арматуры под пустой корень, привязывает вью и вешает части на кости.</summary>
    /// <remarks>
    /// Путь тот же, что у игрока, на тех же <see cref="CharacterRigView"/> и <see cref="BonePlacement"/>.
    /// Отличие одно: у игрока вью лежит в сетевом префабе, а существо собирается кодом, поэтому вью
    /// привязывается к арматуре явно, когда модель уже легла внутрь.
    /// </remarks>
    public sealed class CreatureAssembler
    {
        /// <summary>Существа собираются в натуральную величину: масштаб корня — единица.</summary>
        private const float NATURAL_SCALE = 1f;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly Material _material;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public CreatureAssembler(Material material)
        {
            _material = material;
        }

        public CreatureBody Assemble(CreatureSpecies species, Vector3 feetPosition, Quaternion rotation)
        {
            GameObject root = new GameObject(species.SpeciesName);
            root.transform.SetPositionAndRotation(feetPosition, rotation);

            CharacterRigView rig = root.AddComponent<CharacterRigView>();
            Object.Instantiate(species.Model, root.transform, false);
            rig.Bind(species.Rig);

            foreach (CreaturePart part in species.Parts)
                CreatePart(rig, part);

            LegPairLayout[] pairs = CreatureLegLayout.PairsOf(
                rig,
                NATURAL_SCALE,
                species.Animation,
                species.BodyFront,
                species.BodyBack,
                species.BodyHalfWidth,
                out CreatureBone[] footBones
            );

            FootPlacement feet = new FootPlacement(species.Gaits);
            int rearPair = pairs.Length - 1;
            Vector3 rearJoint = CreatureLegLayout.JointRestOf(rig, rearPair);
            CreatureBody body = new CreatureBody(species, root, rig, feet, pairs, footBones, rearJoint);
            List<CreatureLimb> wings = WingsOf(species.Rig);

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
        private static Vector3 WingRootsMiddleOf(CharacterRigView rig, List<CreatureLimb> wings)
        {
            Vector3 sum = Vector3.zero;

            foreach (CreatureLimb wing in wings)
                sum += rig.RestPositionOf(wing.Root);

            return sum / wings.Count;
        }

        /// <remarks>Цвет — через <see cref="MaterialPropertyBlock"/>: тонировка у материала персонажа instanced.</remarks>
        private void CreatePart(CharacterRigView rig, CreaturePart part)
        {
            Transform bone = rig.BoneOf(part.Bone);

            if (bone == null)
                return;

            GameObject partObject = new GameObject(part.Name);
            MeshRenderer renderer = partObject.AddComponent<MeshRenderer>();

            partObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            renderer.sharedMaterial = _material;

            _properties.Clear();
            _properties.SetColor(TintId, part.Tint);
            renderer.SetPropertyBlock(_properties);

            BonePlacement.Apply(partObject.transform, bone, rig.RestRotationOf(part.Bone), part.Offset, part.Rotation);
        }
    }
}
