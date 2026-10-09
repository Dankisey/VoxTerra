using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace _Project.Code.Editor.Build
{
    /// <summary>Задаёт запас памяти для передачи графических команд Windows-клиента.</summary>
    public sealed class GraphicsRingBufferBuild : IPostprocessBuildWithReport
    {
        private const string BUFFER_KEY_PREFIX = "gfx-ring-buffer-size=";
        private const int BUFFER_SIZE_BYTES = 64 * 1024 * 1024;

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            BuildSummary summary = report.summary;

            if (summary.platform != BuildTarget.StandaloneWindows64)
                return;

            StandaloneBuildSubtarget subtarget = summary.GetSubtarget<StandaloneBuildSubtarget>();

            if (subtarget != StandaloneBuildSubtarget.Player)
                return;

            string outputDirectory = Path.GetDirectoryName(summary.outputPath);
            string playerName = Path.GetFileNameWithoutExtension(summary.outputPath);
            string dataDirectory = Path.Combine(outputDirectory, $"{playerName}_Data");
            string bootPath = Path.Combine(dataDirectory, "boot.config");
            List<string> lines = new List<string>(File.ReadAllLines(bootPath));

            lines.RemoveAll(line => line.StartsWith(BUFFER_KEY_PREFIX, StringComparison.Ordinal));

            // Unity 6000.3 читает байты; штатные 16 МиБ переполнялись при старте клиента рядом с Editor-host.
            string bufferSize = BUFFER_SIZE_BYTES.ToString(CultureInfo.InvariantCulture);
            string bufferEntry = $"{BUFFER_KEY_PREFIX}{bufferSize}";
            lines.Add(bufferEntry);
            File.WriteAllLines(bootPath, lines, new UTF8Encoding(false));
        }
    }
}
