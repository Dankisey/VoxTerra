using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Собирает существо: кладёт модель арматуры под пустой корень, привязывает к ней вью
    /// и вешает части тела на кости.
    /// </summary>
    /// <remarks>
    /// Путь тот же, что у игрока, и держится на тех же классах: кости ищет
    /// <see cref="CharacterRigView"/> по описанию арматуры, часть на кость ставит
    /// <see cref="BonePlacement"/>. Отличие одно — у игрока вью и арматура лежат в сетевом
    /// префабе, а существо собирается кодом целиком, поэтому вью привязывается к арматуре
    /// явно, после того как модель легла внутрь.
    ///
    /// Цвет части ставится через <see cref="MaterialPropertyBlock"/>, как у частей игрока:
    /// у материала персонажа тонировка объявлена instanced.
    /// </remarks>
    public sealed class CreatureAssembler
    {
        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly Material _material;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public CreatureAssembler(Material material)
        {
            _material = material;
        }

        /// <summary>Собирает существо в точке ступней с заданным курсом.</summary>
        public CreatureBody Assemble(CreatureSpecies species, Vector3 feetPosition, Quaternion rotation)
        {
            GameObject root = new GameObject(species.SpeciesName);

            root.transform.SetPositionAndRotation(feetPosition, rotation);

            CharacterRigView rig = root.AddComponent<CharacterRigView>();

            Object.Instantiate(species.Model, root.transform, false);
            rig.Bind(species.Rig);

            for (int i = 0; i < species.Parts.Count; i++)
                CreatePart(rig, species.Parts[i]);

            LegPairLayout[] pairs = CreatureLegLayout.PairsOf(
                rig,
                1f,
                species.Animation,
                species.BodyFront,
                species.BodyBack,
                species.BodyHalfWidth,
                out CreatureBone[] footBones);
            FootPlacement feet = new FootPlacement(species.Gaits);
            Vector3 rearJoint = CreatureLegLayout.JointRestOf(rig, pairs.Length - 1);

            return new CreatureBody(species, root, rig, feet, pairs, footBones, rearJoint);
        }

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
