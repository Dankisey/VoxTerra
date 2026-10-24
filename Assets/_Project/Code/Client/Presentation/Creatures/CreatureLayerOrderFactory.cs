using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreatureLayerOrderFactory
    {
        public PoseLayerKind[] DefaultLayerOrder()
        {
            return new[]
            {
                PoseLayerKind.BodyMotion,
                PoseLayerKind.Tail,
                PoseLayerKind.Strike,
                PoseLayerKind.Idle,
                PoseLayerKind.StaggerHead,
                PoseLayerKind.Stepper,
                PoseLayerKind.Swim
            };
        }

        public PoseLayerKind[] DefaultWingLayerOrder()
        {
            return new[]
            {
                PoseLayerKind.BodyMotion,
                PoseLayerKind.Flight,
                PoseLayerKind.Wings,
                PoseLayerKind.FlyingStagger,
                PoseLayerKind.Tail,
                PoseLayerKind.Strike,
                PoseLayerKind.Idle,
                PoseLayerKind.StaggerHead,
                PoseLayerKind.GroundClearance,
                PoseLayerKind.Stepper,
                PoseLayerKind.Swim,
                PoseLayerKind.GroundSupport,
                PoseLayerKind.TransitionClearance
            };
        }
    }
}
