using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class HandBonePicker
    {
        public CreatureBone OppositeHandOf(CreatureBone hand)
        {
            return hand == CreatureBone.LeftHand ? CreatureBone.RightHand : CreatureBone.LeftHand;
        }
    }
}
