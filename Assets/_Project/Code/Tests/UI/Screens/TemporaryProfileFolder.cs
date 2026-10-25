using System;
using System.IO;
using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Tests.UI.Screens
{
    // Keeps test profiles and server lists away from the real Editor profile.
    public sealed class TemporaryProfileFolder : IDisposable
    {
        private const string TESTS_FOLDER = "VoxTerraTests";
        private const string FOLDER_NAME_FORMAT = "N";

        private readonly string _folder = Path.Combine(Path.GetTempPath(), TESTS_FOLDER, Guid.NewGuid().ToString(FOLDER_NAME_FORMAT));
        private readonly ProfileFileLocator _files;

        public TemporaryProfileFolder()
        {
            Directory.CreateDirectory(_folder);
            _files = new ProfileFileLocator(_folder);
        }

        public PlayerProfileStore CreateProfile()
        {
            return new PlayerProfileStore(_files, new NicknameRules(), new ProfileIdRules());
        }

        public SavedServerStore CreateServerList()
        {
            return new SavedServerStore(_files);
        }

        public void Dispose()
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
