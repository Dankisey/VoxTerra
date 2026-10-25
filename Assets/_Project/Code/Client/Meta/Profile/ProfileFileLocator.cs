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
        private const string DEFAULT_FILE = "profile.json";
        private const string EDITOR_FILE = "profile-editor.json";
        private const string NUMBERED_FILE_FORMAT = "profile-{0}.json";

        public string PathFor(string[] arguments)
        {
            return Path.Combine(Application.persistentDataPath, FileNameFor(arguments));
        }

        private string FileNameFor(string[] arguments)
        {
            int argumentIndex = Array.IndexOf(arguments, PROFILE_ARGUMENT);
            int valueIndex = argumentIndex + 1;
            bool hasValue = argumentIndex >= 0 && valueIndex < arguments.Length;
            int number = 0;
            bool hasNumber = hasValue && int.TryParse(arguments[valueIndex], NumberStyles.None, CultureInfo.InvariantCulture, out number);

            if (hasNumber)
                return string.Format(CultureInfo.InvariantCulture, NUMBERED_FILE_FORMAT, number);

            return Application.isEditor ? EDITOR_FILE : DEFAULT_FILE;
        }
    }
}
