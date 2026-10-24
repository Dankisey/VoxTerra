using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public sealed class ClimbTrackPhaseReader
    {
        public const int BASE_PHASE = 0;
        public const int MANTLE_PHASE = 1;
        public const int OVERHANG_PHASE = 2;
        public const int SLIP_PHASE = 3;
        public int TrackPhaseOf(ClimbMode mode)
        {
            return mode switch
            {
                ClimbMode.Mantling => MANTLE_PHASE,
                ClimbMode.PassingOverhang => OVERHANG_PHASE,
                ClimbMode.Slipping => SLIP_PHASE,
                _ => BASE_PHASE
            };
        }
    }
}
