using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Randomness
{
    [TestFixture]
    public sealed class SimulationRandomnessBanTests
    {
        private const string CODE_ROOT = "_Project/Code";
        private const string GENERATED_FOLDER = "Generated";

        private readonly string[] _simulationFolders = { "Shared", "Server" };

        private readonly string[] _engineRandomPatterns = { "UnityEngine.Random", "Random.Range(", "Random.value", "Random.insideUnit" };

        private readonly string[] _systemRandomPatterns = { "new System.Random(", "new Random(" };

        private readonly string[] _systemRandomAllowedFiles = { "WorldSeedBroadcaster.cs" };

        [Test]
        public void Simulation_NeverUsesEngineRandom()
        {
            List<string> offenders = FindFilesContaining(_engineRandomPatterns, new string[0]);

            Assert.That(offenders, Is.Empty, "Simulation uses UnityEngine.Random");
        }

        [Test]
        public void Simulation_NeverUsesSystemRandom()
        {
            List<string> offenders = FindFilesContaining(_systemRandomPatterns, _systemRandomAllowedFiles);

            Assert.That(offenders, Is.Empty, "Simulation uses System.Random");
        }

        private List<string> FindFilesContaining(string[] patterns, string[] allowedFiles)
        {
            List<string> offenders = new List<string>();
            string codeRoot = Path.Combine(Application.dataPath, CODE_ROOT);

            foreach (string folder in _simulationFolders)
            {
                string[] files = Directory.GetFiles(Path.Combine(codeRoot, folder), "*.cs", SearchOption.AllDirectories);

                foreach (string file in files)
                {
                    bool isSkipped = IsGenerated(file) || IsAllowed(file, allowedFiles);

                    if (isSkipped == false && ContainsAny(File.ReadAllText(file), patterns))
                        offenders.Add(file);
                }
            }

            return offenders;
        }

        private bool IsGenerated(string file)
        {
            string generatedSegment = Path.DirectorySeparatorChar + GENERATED_FOLDER + Path.DirectorySeparatorChar;

            return file.Replace('/', Path.DirectorySeparatorChar).Contains(generatedSegment);
        }

        private bool IsAllowed(string file, string[] allowedFiles)
        {
            string name = Path.GetFileName(file);

            foreach (string allowed in allowedFiles)
            {
                if (name == allowed)
                    return true;
            }

            return false;
        }

        private bool ContainsAny(string text, string[] patterns)
        {
            foreach (string pattern in patterns)
            {
                if (ContainsWholeName(text, pattern))
                    return true;
            }

            return false;
        }

        private bool ContainsWholeName(string text, string pattern)
        {
            int index = text.IndexOf(pattern, StringComparison.Ordinal);

            while (index >= 0)
            {
                bool isPartOfLongerName = index > 0 && IsNameCharacter(text[index - 1]);

                if (isPartOfLongerName == false)
                    return true;

                index = text.IndexOf(pattern, index + 1, StringComparison.Ordinal);
            }

            return false;
        }

        private bool IsNameCharacter(char character)
        {
            return char.IsLetterOrDigit(character) || character == '_';
        }
    }
}
