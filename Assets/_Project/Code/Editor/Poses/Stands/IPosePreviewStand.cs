using System;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Stands
{
    public interface IPosePreviewStand : IDisposable
    {
        GameObject Root { get; }

        HumanoidPose Pose { get; }

        PoseFrame PreviewFrame { get; }

        uint Tick { get; }

        void RunFrame(uint startTick);
    }
}
