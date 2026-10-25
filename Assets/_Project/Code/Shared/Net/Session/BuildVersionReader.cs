using UnityEngine;

namespace _Project.Code.Shared.Net.Session
{
    // The Editor writes this resource before Play and before every build.
    public sealed class BuildVersionReader
    {
        public const string RESOURCE_NAME = "BuildVersion";
        public const string UNKNOWN_VERSION = "unknown";

        public string Read()
        {
            TextAsset stamp = Resources.Load<TextAsset>(RESOURCE_NAME);
            bool hasStamp = stamp != null;

            if (hasStamp == false)
                return UNKNOWN_VERSION;

            string version = stamp.text.Trim();
            Resources.UnloadAsset(stamp);

            return version.Length > 0 ? version : UNKNOWN_VERSION;
        }
    }
}
