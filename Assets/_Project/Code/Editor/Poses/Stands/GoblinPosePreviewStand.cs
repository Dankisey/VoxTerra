using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Poses.Plays;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Stands
{
    /// <summary>Связывает сценарий гоблина с его штатным стендом позы.</summary>
    public sealed class GoblinPosePreviewStand : IPosePreviewStand
    {
        private readonly GoblinTrackPlay _play;
        private readonly GoblinPoseStand _stand;
        private readonly GoblinPoseStand.FrameChange _write;

        private uint _startTick;

        public GoblinPosePreviewStand(GoblinTrackPlay play, IWorld world)
        {
            _play = play;
            _stand = new GoblinPoseStand(world);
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

        private void WriteInput(uint tick, ref GoblinPoseFrame frame)
        {
            _play.Write(tick, _startTick, _stand.Root, ref frame);
        }
    }
}
