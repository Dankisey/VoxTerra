using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Randomness
{
    /// <summary>Симуляция берёт случайность только из <c>DeterministicRandom</c>.</summary>
    /// <remarks>
    /// Глобальный генератор движка и <c>System.Random</c> хранят состояние: выпавший бросок при
    /// переигрывании тика исчезнет, а у сервера и клиента выйдет разный лут. Проверяется исходник,
    /// потому что компилятор такой запрет не выразит.
    /// </remarks>
    [TestFixture]
    public sealed class SimulationRandomnessBanTests
    {
        private const string CODE_ROOT = "_Project/Code";
        private const string GENERATED_FOLDER = "Generated";

        private static readonly string[] SimulationFolders = { "Shared", "Server" };

        private static readonly string[] EngineRandomPatterns = { "UnityEngine.Random", "Random.Range(", "Random.value", "Random.insideUnit" };

        private static readonly string[] SystemRandomPatterns = { "new System.Random(", "new Random(" };

        /// <summary>Сид сессии выбирается до симуляции и в неё не входит — генератор тут законен.</summary>
        private static readonly string[] SystemRandomAllowedFiles = { "WorldSeedBroadcaster.cs" };

        [Test]
        public void Simulation_NeverUsesEngineRandom()
        {
            List<string> offenders = FindFilesContaining(EngineRandomPatterns, new string[0]);

            Assert.That(offenders, Is.Empty, "в симуляции встретился UnityEngine.Random");
        }

        [Test]
        public void Simulation_NeverUsesSystemRandom()
        {
            List<string> offenders = FindFilesContaining(SystemRandomPatterns, SystemRandomAllowedFiles);

            Assert.That(offenders, Is.Empty, "в симуляции встретился System.Random");
        }

        private static List<string> FindFilesContaining(string[] patterns, string[] allowedFiles)
        {
            List<string> offenders = new List<string>();
            string codeRoot = Path.Combine(Application.dataPath, CODE_ROOT);

            foreach (string folder in SimulationFolders)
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

        private static bool IsGenerated(string file)
        {
            string generatedSegment = Path.DirectorySeparatorChar + GENERATED_FOLDER + Path.DirectorySeparatorChar;

            return file.Replace('/', Path.DirectorySeparatorChar).Contains(generatedSegment);
        }

        private static bool IsAllowed(string file, string[] allowedFiles)
        {
            string name = Path.GetFileName(file);

            foreach (string allowed in allowedFiles)
            {
                if (name == allowed)
                    return true;
            }

            return false;
        }

        private static bool ContainsAny(string text, string[] patterns)
        {
            foreach (string pattern in patterns)
            {
                if (ContainsWholeName(text, pattern))
                    return true;
            }

            return false;
        }

        /// <remarks>
        /// Образец ищется как начало имени: <c>DeterministicRandom.Range(</c> — законный бросок,
        /// и <c>Random.Range(</c> внутри него не нарушение.
        /// </remarks>
        private static bool ContainsWholeName(string text, string pattern)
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

        private static bool IsNameCharacter(char character)
        {
            return char.IsLetterOrDigit(character) || character == '_';
        }
    }
}
