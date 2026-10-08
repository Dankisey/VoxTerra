using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Из каких видимых частей тела нарисована зона попадания: голова или торс.</summary>
    /// <remarks>
    /// Голова — всё, что висит на кости головы, вместе с челюстью, лицом и навесным. Торс — части прямо на костях
    /// корпуса (таз, спина, грудь, шея) и цельный гуманоидный торс, который стоит прямо под арматурой. Руки, ноги,
    /// крылья и хвост сидят на своих костях и в зону не входят: застрявшее в них уехало бы от кости зоны.
    /// Чистый выбор по иерархии без состояния, поэтому статика: его делят вью игрока и существа.
    /// </remarks>
    public static class BodyZoneMeshes
    {
        private static readonly CreatureBone[] TorsoBones =
        {
            CreatureBone.Hips,
            CreatureBone.Spine,
            CreatureBone.Chest,
            CreatureBone.UpperChest,
            CreatureBone.Neck
        };

        /// <summary>Кладёт в список меши видимых частей зоны <paramref name="zone"/>; список не очищается.</summary>
        public static void AddTo(byte zone, CreatureRigView rig, IReadOnlyList<MeshRenderer> parts, List<MeshFilter> meshes)
        {
            if (rig == null || parts == null)
                return;

            Transform head = rig.BoneOf(CreatureBone.Head);
            bool isHeadZone = zone == BodyHitbox.HEAD_ZONE;

            foreach (MeshRenderer part in parts)
            {
                if (IsDrawn(part) == false)
                    continue;

                bool isInZone = isHeadZone ? IsOnHead(part, head) : IsOnTorso(part, rig);
                bool hasMesh = part.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null;

                if (isInZone && hasMesh)
                    meshes.Add(filter);
            }
        }

        private static bool IsDrawn(MeshRenderer part)
        {
            return part != null
                && part.enabled
                && part.forceRenderingOff == false
                && part.gameObject.activeInHierarchy;
        }

        private static bool IsOnHead(MeshRenderer part, Transform head)
        {
            return head != null && part.transform.IsChildOf(head);
        }

        private static bool IsOnTorso(MeshRenderer part, CreatureRigView rig)
        {
            Transform holder = part.transform.parent;
            bool isFittedTorso = holder == rig.transform;

            if (isFittedTorso)
                return true;

            foreach (CreatureBone bone in TorsoBones)
            {
                Transform torsoBone = rig.BoneOf(bone);

                if (torsoBone != null && torsoBone == holder)
                    return true;
            }

            return false;
        }
    }
}
