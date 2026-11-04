using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    public sealed class HumanoidLayerOrderFactory
    {
        public PoseLayerKind[] DefaultLayerOrder()
        {
            return new[]
            {
                PoseLayerKind.Stepper,
                PoseLayerKind.BodyMotion,
                PoseLayerKind.Tail,
                PoseLayerKind.Strike,
                PoseLayerKind.OffHand,
                PoseLayerKind.Bow,
                PoseLayerKind.DamageLean,
                PoseLayerKind.Fall,
                PoseLayerKind.Climb,
                PoseLayerKind.Swim,
                PoseLayerKind.Glide,
                PoseLayerKind.Carried,
                PoseLayerKind.HandReach,
                PoseLayerKind.StaggerSeat,
                PoseLayerKind.StaggerHead,
                PoseLayerKind.Belly,
                PoseLayerKind.HandShape
            };
        }
    }
}
