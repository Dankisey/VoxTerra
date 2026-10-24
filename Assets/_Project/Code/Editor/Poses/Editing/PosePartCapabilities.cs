using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Poses.Editing
{
    public sealed class PosePartCapabilities
    {
        public bool HasPoint(PosePart part)
        {
            return part != PosePart.Torso && part != PosePart.Head;
        }

        public bool IsFoot(PosePart part)
        {
            return part == PosePart.LeftFoot || part == PosePart.RightFoot;
        }

        public bool IsHand(PosePart part)
        {
            return part == PosePart.LeftHand || part == PosePart.RightHand || part == PosePart.WeaponHand || part == PosePart.FreeHand;
        }
    }
}
