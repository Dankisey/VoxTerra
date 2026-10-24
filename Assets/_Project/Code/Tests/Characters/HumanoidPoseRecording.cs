using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Editor.Poses.Preview;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    internal sealed class HumanoidPoseRecording : IPoseFrameWatcher
    {
        public const int RECORD_EVERY_FRAMES = 4;
        public const float POSITION_TOLERANCE = 1e-4f;
        public const float ROTATION_TOLERANCE_DEGREES = 0.01f;

        private const char PATH_SEPARATOR = '/';
        private readonly List<RecordedPoseFrame> _frames = new List<RecordedPoseFrame>();

        public int FrameCount => _frames.Count;

        public void CaptureIfDue(int frame, Transform root)
        {
            if (frame % RECORD_EVERY_FRAMES != 0)
                return;

            RecordedPoseFrame recorded = new RecordedPoseFrame(frame, new List<string>());
            AddDescendants(root, root.name, recorded);

            bool hasPrevious = _frames.Count > 0;

            if (hasPrevious)
                recorded.SharePathsIfSame(_frames[_frames.Count - 1]);

            _frames.Add(recorded);
        }

        public string ToText()
        {
            return HumanoidPoseText.Write(_frames);
        }

        public static HumanoidPoseRecording Parse(string text)
        {
            HumanoidPoseRecording recording = new HumanoidPoseRecording();
            recording._frames.AddRange(HumanoidPoseText.Parse(text));

            return recording;
        }

        public string FirstDifferenceFrom(HumanoidPoseRecording expected)
        {
            return HumanoidPoseComparison.FirstDifferenceFrom(_frames, expected._frames);
        }

        private static void AddDescendants(Transform transform, string path, RecordedPoseFrame frame)
        {
            frame.Add(path, transform.position, transform.rotation);

            if (transform.GetComponent<GliderModel>() != null)
                return;

            for (int index = 0; index < transform.childCount; index++)
            {
                Transform child = transform.GetChild(index);
                AddDescendants(child, path + PATH_SEPARATOR + child.name, frame);
            }
        }
    }
}
