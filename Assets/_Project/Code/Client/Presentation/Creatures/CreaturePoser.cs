using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    public sealed class CreaturePoser
    {
        public void Pose(
            CreatureBody body,
            bool isGrounded,
            float deltaTime,
            IWorld world,
            bool isStaggered = false,
            StaggerHeadSettings headSettings = null,
            bool isSwimming = false
        )
        {
            PoseClock clock = new PoseClock(0u, 0f, deltaTime, Time.unscaledTime);
            Pose(body, isGrounded, clock, world, isStaggered, headSettings, isSwimming);
        }

        public void Pose(
            CreatureBody body,
            bool isGrounded,
            in PoseClock clock,
            IWorld world,
            bool isStaggered = false,
            StaggerHeadSettings headSettings = null,
            bool isSwimming = false
        )
        {
            body.Pose.Drive(isGrounded, clock, world, isStaggered, headSettings, isSwimming);
        }
    }
}
