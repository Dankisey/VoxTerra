using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Stands
{
    /// <summary>Связывает сценарий моба с его штатным стендом позы.</summary>
    public sealed class MobPosePreviewStand : IPosePreviewStand
    {
        private readonly MobTrackPlay _play;
        private readonly MobPoseStand _stand;
        private readonly MobPoseStand.FrameChange _write;

        private uint _startTick;

        public MobPosePreviewStand(MobTrackPlay play, IWorld world)
        {
            _play = play;
            _stand = new MobPoseStand(world, play.Body);
            _write = WriteInput;
        }

        public GameObject Root => _stand.Root.gameObject;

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

        private void WriteInput(uint tick, ref MobStandFrame frame)
        {
            _play.Write(tick, _startTick, _stand.Root, ref frame);
        }
    }
}
