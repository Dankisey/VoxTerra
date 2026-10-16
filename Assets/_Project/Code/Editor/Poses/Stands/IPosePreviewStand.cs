using System;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Poses.Stands
{
    /// <summary>Тело предпросмотра с общим кадром позы и видовым входом внутри стенда.</summary>
    public interface IPosePreviewStand : IDisposable
    {
        GameObject Root { get; }

        HumanoidPose Pose { get; }

        PoseFrame PreviewFrame { get; }

        uint Tick { get; }

        void RunFrame(uint startTick);
    }
}
