using System;
using UnityEngine;

namespace _Project.Code.Client.Meta.Servers
{
    [Serializable]
    public sealed class SavedServer
    {
        [SerializeField] private string _name;
        [SerializeField] private string _address;
        [SerializeField] private int _port;

        public SavedServer(string name, string address, ushort port)
        {
            _name = name;
            _address = address;
            _port = port;
        }

        public string Name => _name;
        public string Address => _address;
        public ushort Port => (ushort)_port;
    }
}
