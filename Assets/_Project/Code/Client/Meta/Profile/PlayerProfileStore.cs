using System;
using System.Globalization;
using System.IO;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Session;
using R3;
using UnityEngine;

namespace _Project.Code.Client.Meta.Profile
{
    public sealed class PlayerProfileStore
    {
        private const string DEFAULT_NICKNAME_PREFIX = "Player";
        private const int DEFAULT_NICKNAME_NUMBER_LIMIT = 10000;
        private const string DEFAULT_NICKNAME_NUMBER_FORMAT = "D4";

        private readonly ProfileFileLocator _files;
        private readonly NicknameRules _nicknames;
        private readonly ProfileIdRules _profileIds;

        private PlayerProfileData _profile;
        private ReactiveProperty<string> _nickname;
        private string _path;

        public PlayerProfileStore(ProfileFileLocator files, NicknameRules nicknames, ProfileIdRules profileIds)
        {
            _files = files;
            _nicknames = nicknames;
            _profileIds = profileIds;
        }

        public string ProfileId => Profile.ProfileId;
        public ReadOnlyReactiveProperty<string> Nickname => NicknameValue;
        public string LastAddress => Profile.LastAddress;
        public int LastPort => Profile.LastPort;
        public AppearanceSet LastAppearance => Profile.LastAppearance.ToAppearance();

        private PlayerProfileData Profile => _profile ??= Load();
        private ReactiveProperty<string> NicknameValue => _nickname ??= new ReactiveProperty<string>(Profile.Nickname);

        public bool TryRename(string nickname)
        {
            if (_nicknames.IsValid(nickname) == false)
                return false;

            Profile.Nickname = nickname;
            Save();
            NicknameValue.Value = nickname;

            return true;
        }

        public void RememberAddress(string address, ushort port)
        {
            Profile.LastAddress = address;
            Profile.LastPort = port;
            Save();
        }

        public void RememberAppearance(AppearanceSet appearance)
        {
            Profile.LastAppearance = new ProfileAppearance(appearance);
            Save();
        }

        private PlayerProfileData Load()
        {
            _path = _files.PathFor(Environment.GetCommandLineArgs());
            PlayerProfileData profile = ReadFile() ?? new PlayerProfileData();
            bool isRepaired = RepairIfNeeded(profile);
            _profile = profile;

            if (isRepaired)
                Save();

            return profile;
        }

        private PlayerProfileData ReadFile()
        {
            if (File.Exists(_path) == false)
                return null;

            try
            {
                return JsonUtility.FromJson<PlayerProfileData>(File.ReadAllText(_path));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Profile] {_path} could not be read and will be replaced: {exception.Message}");

                return null;
            }
        }

        private bool RepairIfNeeded(PlayerProfileData profile)
        {
            bool isRepaired = false;

            if (_profileIds.IsValid(profile.ProfileId) == false)
            {
                profile.ProfileId = _profileIds.Create();
                isRepaired = true;
            }

            if (_nicknames.IsValid(profile.Nickname) == false)
            {
                profile.Nickname = DefaultNickname();
                isRepaired = true;
            }

            return isRepaired;
        }

        private string DefaultNickname()
        {
            int number = new System.Random().Next(DEFAULT_NICKNAME_NUMBER_LIMIT);

            return DEFAULT_NICKNAME_PREFIX + number.ToString(DEFAULT_NICKNAME_NUMBER_FORMAT, CultureInfo.InvariantCulture);
        }

        private void Save()
        {
            File.WriteAllText(_path, JsonUtility.ToJson(Profile, true));
        }
    }
}
