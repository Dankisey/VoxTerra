using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace _Project.Code.Client.Meta.Profile
{
    // -profile N gives each window on one machine its own player; the Editor keeps a profile of its own.
    public sealed class ProfileFileLocator
    {
        private const string PROFILE_ARGUMENT = "-profile";
        private const string PROFILE_FILE = "profile";
        private const string SERVER_LIST_FILE = "servers";
        private const string EDITOR_SUFFIX = "-editor";
        private const string NUMBER_SUFFIX_FORMAT = "-{0}";
        private const string FILE_EXTENSION = ".json";

        private readonly string _folder;

        public ProfileFileLocator(string folder)
        {
            _folder = folder;
        }

        public string PathFor(string[] arguments)
        {
            return PathOf(PROFILE_FILE, arguments);
        }

        public string ServerListPathFor(string[] arguments)
        {
            return PathOf(SERVER_LIST_FILE, arguments);
        }

        private string PathOf(string baseName, string[] arguments)
        {
            string fileName = baseName + SuffixFor(arguments) + FILE_EXTENSION;

            return Path.Combine(_folder, fileName);
        }

        private string SuffixFor(string[] arguments)
        {
            int argumentIndex = Array.IndexOf(arguments, PROFILE_ARGUMENT);
            int valueIndex = argumentIndex + 1;
            bool hasValue = argumentIndex >= 0 && valueIndex < arguments.Length;
            int number = 0;
            bool hasNumber = hasValue && int.TryParse(arguments[valueIndex], NumberStyles.None, CultureInfo.InvariantCulture, out number);

            if (hasNumber)
                return string.Format(CultureInfo.InvariantCulture, NUMBER_SUFFIX_FORMAT, number);

            return Application.isEditor ? EDITOR_SUFFIX : string.Empty;
        }
    }
}
