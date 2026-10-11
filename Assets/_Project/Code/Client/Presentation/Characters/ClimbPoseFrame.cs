using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Всё о теле у стены в этом кадре: оси относительно стены, форма, переход и настройки позы.</summary>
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

        /// <summary>Последнее состояние у стены: на отпускании поза гаснет у той же стены.</summary>
        public ClimbState Climb { get; }

        /// <summary>Доля перехода, сглаженная по кадрам: симуляция меняет её раз в тик.</summary>
        public float ShownProgress { get; }

        public Vector3 Root { get; }

        /// <summary>Курс тела по горизонтали, единичный вектор: лицом к стене, у угла — в угол.</summary>
        public Vector3 Facing { get; }

        public Vector3 Right { get; }

        public Quaternion Rotation { get; }

        public float Radius { get; }

        public float Height { get; }

        /// <summary>Как далеко кисть может быть от плеча: дальше кости.</summary>
        public float HandReach { get; }

        /// <summary><c>null</c> — ставить на плоскость стены без проверки.</summary>
        public IWorld World { get; }

        /// <summary>Таз без рывка: над ступнями, сдвинут к стене.</summary>
        public Vector3 HipsAt()
        {
            return Root + Vector3.up * Body.HipHeight + Facing * (Settings.HipsToWall * Body.Scale);
        }

        public Vector3 BodyCenterAt(float height)
        {
            float inside = Mathf.Clamp(height, Root.y + BODY_INSIDE_MARGIN, Root.y + Height - BODY_INSIDE_MARGIN);

            return new Vector3(Root.x, inside, Root.z);
        }
    }
}
