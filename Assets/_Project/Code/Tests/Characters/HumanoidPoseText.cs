using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    internal static class HumanoidPoseText
    {
        private const string FRAME_PREFIX = "frame ";
        private const string PATHS_PREFIX = "paths ";
        private const string NUMBER_FORMAT = "F6";
        private const int NUMBERS_PER_LINE = 7;
        private const char LINE_END = '\n';
        private const char RETURN = '\r';

        public static string Write(IReadOnlyList<RecordedPoseFrame> frames)
        {
            StringBuilder text = new StringBuilder();
            List<string> writtenPaths = null;

            foreach (RecordedPoseFrame frame in frames)
            {
                if (frame.Paths != writtenPaths)
                {
                    writtenPaths = frame.Paths;
                    text.Append(PATHS_PREFIX).Append(writtenPaths.Count).Append(LINE_END);

                    foreach (string path in writtenPaths)
                        text.Append(path).Append(LINE_END);
                }

                text.Append(FRAME_PREFIX).Append(frame.Index).Append(LINE_END);

                for (int index = 0; index < frame.Positions.Count; index++)
                    AppendLine(text, frame.Positions[index], frame.Rotations[index]);
            }

            return text.ToString();
        }

        public static List<RecordedPoseFrame> Parse(string text)
        {
            List<RecordedPoseFrame> frames = new List<RecordedPoseFrame>();
            string[] lines = text.Split(LINE_END, StringSplitOptions.RemoveEmptyEntries);
            List<string> paths = new List<string>();
            int line = 0;

            while (line < lines.Length)
            {
                string header = lines[line++].TrimEnd(RETURN);

                if (header.StartsWith(PATHS_PREFIX, StringComparison.Ordinal))
                {
                    int pathCount = int.Parse(header.Substring(PATHS_PREFIX.Length), CultureInfo.InvariantCulture);
                    paths = new List<string>();

                    for (int index = 0; index < pathCount; index++)
                        paths.Add(lines[line++].TrimEnd(RETURN));

                    continue;
                }

                int frameIndex = int.Parse(header.Substring(FRAME_PREFIX.Length), CultureInfo.InvariantCulture);
                RecordedPoseFrame frame = new RecordedPoseFrame(frameIndex, paths);

                for (int index = 0; index < paths.Count; index++)
                    AddFromLine(frame, lines[line++]);

                frames.Add(frame);
            }

            return frames;
        }

        private static void AppendLine(StringBuilder text, Vector3 position, Quaternion rotation)
        {
            AppendNumber(text, position.x).Append(' ');
            AppendNumber(text, position.y).Append(' ');
            AppendNumber(text, position.z).Append(' ');
            AppendNumber(text, rotation.x).Append(' ');
            AppendNumber(text, rotation.y).Append(' ');
            AppendNumber(text, rotation.z).Append(' ');
            AppendNumber(text, rotation.w).Append(LINE_END);
        }

        private static StringBuilder AppendNumber(StringBuilder text, float value)
        {
            return text.Append(value.ToString(NUMBER_FORMAT, CultureInfo.InvariantCulture));
        }

        private static void AddFromLine(RecordedPoseFrame frame, string line)
        {
            string[] parts = line.TrimEnd(RETURN).Split(' ');

            if (parts.Length != NUMBERS_PER_LINE)
                throw new FormatException($"frame {frame.Index}: line «{line}» does not contain {NUMBERS_PER_LINE} numbers");

            Vector3 position = new Vector3(NumberAt(parts, 0), NumberAt(parts, 1), NumberAt(parts, 2));
            Quaternion rotation = new Quaternion(NumberAt(parts, 3), NumberAt(parts, 4), NumberAt(parts, 5), NumberAt(parts, 6));
            frame.Add(position, rotation);
        }

        private static float NumberAt(string[] parts, int index)
        {
            return float.Parse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
