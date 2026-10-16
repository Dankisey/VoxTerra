using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Stands
{
    /// <summary>Связывает сценарий игрока с его штатным стендом позы.</summary>
    public sealed class PlayerPosePreviewStand : IPosePreviewStand
    {
        private readonly PlayerTrackPlay _play;
        private readonly HumanoidPoseStand _stand;
        private readonly HumanoidPoseStand.InputChange _write;

        private uint _startTick;

        public PlayerPosePreviewStand(PlayerTrackPlay play, IWorld world)
        {
            _play = play;
            _stand = new HumanoidPoseStand(world);
            _stand.AssembleBody();
            _write = WriteInput;
        }

        public GameObject Root => _stand.Root;

        public HumanoidPose Pose => _stand.Pose;

        public PoseFrame PreviewFrame => _stand.PreviewFrame;

        public uint Tick => _stand.Tick;

        public void RunFrame(uint startTick)
        {
            _startTick = startTick;
            _stand.RunFrame(_write, null);
        }

        public void Dispose()
        {
            _stand.Dispose();
        }

        private void WriteInput(uint tick, ref HumanoidPoseInput input)
        {
            _play.Write(tick, _startTick, ref input);
        }
    }
}
