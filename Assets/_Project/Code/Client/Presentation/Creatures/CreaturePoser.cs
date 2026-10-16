using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Передаёт вход существа единому владельцу позы; колена и кости ставит общий сборщик.</summary>
    public static class CreaturePoser
    {
        public static void Pose(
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

        public static void Pose(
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
