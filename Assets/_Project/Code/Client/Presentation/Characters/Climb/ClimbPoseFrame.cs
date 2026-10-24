using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    internal readonly struct ClimbPoseFrame
    {
        private const float BODY_INSIDE_MARGIN = 0.1f;

        public ClimbPoseFrame(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            ClimbState climb,
            float shownProgress,
            Vector3 facing,
            MovementBody shape,
            IWorld world
        )
        {
            Rig = rig;
            Body = body;
            Settings = settings;
            Climb = climb;
            ShownProgress = shownProgress;
            Root = rig.transform.position;
            Facing = facing;
            Right = Vector3.Cross(Vector3.up, facing);
            Rotation = Quaternion.LookRotation(facing, Vector3.up);
            Radius = shape.Radius;
            Height = shape.Height;
            HandReach = settings.HandReach * body.Scale;
            World = world;
        }

        public CreatureRigView Rig { get; }

        public CharacterProportions Body { get; }

        public CharacterClimbPoseSettings Settings { get; }

        public ClimbState Climb { get; }

        public float ShownProgress { get; }

        public Vector3 Root { get; }

        public Vector3 Facing { get; }

        public Vector3 Right { get; }

        public Quaternion Rotation { get; }

        public float Radius { get; }

        public float Height { get; }

        public float HandReach { get; }

        public IWorld World { get; }

        public Vector3 BodyCenterAt(float height)
        {
            float inside = Mathf.Clamp(height, Root.y + BODY_INSIDE_MARGIN, Root.y + Height - BODY_INSIDE_MARGIN);

            return new Vector3(Root.x, inside, Root.z);
        }
    }
}
