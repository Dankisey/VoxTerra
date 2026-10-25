using System;
using UnityEngine;

namespace _Project.Code.Client.Meta.Profile
{
    [Serializable]
    public sealed class PlayerProfileData
    {
        [SerializeField] private string _profileId;
        [SerializeField] private string _nickname;
        [SerializeField] private string _lastAddress;
        [SerializeField] private int _lastPort;
        [SerializeField] private ProfileAppearance _lastAppearance = new ProfileAppearance();

        public string ProfileId
        {
            get => _profileId;
            set => _profileId = value;
        }

        public string Nickname
        {
            get => _nickname;
            set => _nickname = value;
        }

        public string LastAddress
        {
            get => _lastAddress;
            set => _lastAddress = value;
        }

        public int LastPort
        {
            get => _lastPort;
            set => _lastPort = value;
        }

        public ProfileAppearance LastAppearance
        {
            get => _lastAppearance ??= new ProfileAppearance();
            set => _lastAppearance = value;
        }
    }
}
