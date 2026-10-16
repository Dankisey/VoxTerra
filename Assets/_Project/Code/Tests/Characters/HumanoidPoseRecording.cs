using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Editor.Poses.Preview;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>Мировые точки и повороты всех объектов арматуры на каждом записанном кадре сценария.</summary>
    /// <remarks>
    /// Текстом, а не хэшем: при расхождении видно, какая кость и на сколько уехала. Пишется каждый
    /// <see cref="RECORD_EVERY_FRAMES"/>-й кадр, чтобы файлы оставались читаемыми в диффе. Состав объектов
    /// меняется законно — клинок уходит из ножен в руку, — и список путей пишется заново, когда сменился.
    /// </remarks>
    internal sealed class HumanoidPoseRecording : IPoseFrameWatcher
    {
        public const int RECORD_EVERY_FRAMES = 4;

        /// <summary>Сдвиг точки, который ещё считается тем же кадром, м.</summary>
        public const float POSITION_TOLERANCE = 1e-4f;

        /// <summary>Разница поворота, которая ещё считается тем же кадром, градусы.</summary>
        public const float ROTATION_TOLERANCE_DEGREES = 0.01f;

        private const string FRAME_PREFIX = "frame ";
        private const string PATHS_PREFIX = "paths ";
        private const string NUMBER_FORMAT = "F6";
        private const int NUMBERS_PER_LINE = 7;
        private const char PATH_SEPARATOR = '/';
        private const char LINE_END = '\n';
        private const char RETURN = '\r';

        private readonly List<RecordedFrame> _frames = new List<RecordedFrame>();

        public int FrameCount => _frames.Count;

        public void CaptureIfDue(int frame, Transform root)
        {
            if (frame % RECORD_EVERY_FRAMES != 0)
                return;

            RecordedFrame recorded = new RecordedFrame(frame, new List<string>());
            AddDescendants(root, root.name, recorded);

            bool hasPrevious = _frames.Count > 0;

            if (hasPrevious)
                recorded.SharePathsIfSame(_frames[_frames.Count - 1]);

            _frames.Add(recorded);
        }

        public string ToText()
        {
            StringBuilder text = new StringBuilder();
            List<string> writtenPaths = null;

            foreach (RecordedFrame frame in _frames)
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

        public static HumanoidPoseRecording Parse(string text)
        {
            HumanoidPoseRecording recording = new HumanoidPoseRecording();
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
                RecordedFrame frame = new RecordedFrame(frameIndex, paths);

                for (int index = 0; index < paths.Count; index++)
                    frame.AddFromLine(lines[line++]);

                recording._frames.Add(frame);
            }

            return recording;
        }

        /// <summary>Первое расхождение с эталоном словами; <c>null</c>, если кадры совпали.</summary>
        public string FirstDifferenceFrom(HumanoidPoseRecording expected)
        {
            if (_frames.Count != expected._frames.Count)
                return $"записано {_frames.Count} кадров, в эталоне {expected._frames.Count}";

            for (int frame = 0; frame < _frames.Count; frame++)
            {
                string difference = _frames[frame].FirstDifferenceFrom(expected._frames[frame]);

                if (difference != null)
                    return difference;
            }

            return null;
        }

        private static void AddDescendants(Transform transform, string path, RecordedFrame frame)
        {
            frame.Add(path, transform.position, transform.rotation);

            // Внутренние части сменной модели и точки хвата не являются костями позы.
            // Положение крыла сравнивается здесь; геометрию и реальные хваты проверяет GliderModelTests.
            if (transform.GetComponent<GliderModel>() != null)
                return;

            for (int index = 0; index < transform.childCount; index++)
            {
                Transform child = transform.GetChild(index);
                AddDescendants(child, path + PATH_SEPARATOR + child.name, frame);
            }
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

        private static bool SamePaths(List<string> paths, List<string> otherPaths)
        {
            if (paths.Count != otherPaths.Count)
                return false;

            for (int index = 0; index < paths.Count; index++)
            {
                if (paths[index] != otherPaths[index])
                    return false;
            }

            return true;
        }

        private sealed class RecordedFrame
        {
            public RecordedFrame(int index, List<string> paths)
            {
                Index = index;
                Paths = paths;
            }

            public int Index { get; }

            /// <summary>Общий список у соседних кадров одного состава: по ссылке видно, где он сменился.</summary>
            public List<string> Paths { get; private set; }

            public List<Vector3> Positions { get; } = new List<Vector3>();

            public List<Quaternion> Rotations { get; } = new List<Quaternion>();

            public void Add(string path, Vector3 position, Quaternion rotation)
            {
                Paths.Add(path);
                Add(position, rotation);
            }

            public void SharePathsIfSame(RecordedFrame previous)
            {
                if (SamePaths(Paths, previous.Paths))
                    Paths = previous.Paths;
            }

            public void AddFromLine(string line)
            {
                string[] parts = line.TrimEnd(RETURN).Split(' ');

                if (parts.Length != NUMBERS_PER_LINE)
                    throw new FormatException($"кадр {Index}: в строке «{line}» не {NUMBERS_PER_LINE} чисел");

                Vector3 position = new Vector3(NumberAt(parts, 0), NumberAt(parts, 1), NumberAt(parts, 2));
                Quaternion rotation = new Quaternion(NumberAt(parts, 3), NumberAt(parts, 4), NumberAt(parts, 5), NumberAt(parts, 6));
                Add(position, rotation);
            }

            public string FirstDifferenceFrom(RecordedFrame expected)
            {
                if (Index != expected.Index)
                    return $"кадр {Index} записан там, где в эталоне кадр {expected.Index}";

                if (SamePaths(Paths, expected.Paths) == false)
                    return $"кадр {Index}: состав объектов арматуры другой — {Paths.Count} против {expected.Paths.Count} в эталоне";

                for (int index = 0; index < Positions.Count; index++)
                {
                    float shift = Vector3.Distance(Positions[index], expected.Positions[index]);
                    double turn = AngleDegrees(Rotations[index], expected.Rotations[index]);
                    bool isSame = shift <= POSITION_TOLERANCE && turn <= ROTATION_TOLERANCE_DEGREES;

                    if (isSame == false)
                        return $"кадр {Index}, {Paths[index]}: сдвиг {shift:F6} м, поворот {turn:F4}°";
                }

                return null;
            }

            private void Add(Vector3 position, Quaternion rotation)
            {
                Positions.Add(position);
                Rotations.Add(rotation);
            }

            private static float NumberAt(string[] parts, int index)
            {
                return float.Parse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            /// <remarks>
            /// Свой расчёт вместо <c>Quaternion.Angle</c>: тот считает одинаковыми повороты ближе десятой
            /// доли градуса, а допуск много меньше.
            /// </remarks>
            private static double AngleDegrees(Quaternion actual, Quaternion expected)
            {
                Quaternion difference = Quaternion.Inverse(expected) * actual;
                double vectorLength = Math.Sqrt(
                    (double)difference.x * difference.x
                    + (double)difference.y * difference.y
                    + (double)difference.z * difference.z
                );
                double halfAngle = Math.Atan2(vectorLength, Math.Abs((double)difference.w));

                return 2.0 * halfAngle * (180.0 / Math.PI);
            }
        }
    }
}
