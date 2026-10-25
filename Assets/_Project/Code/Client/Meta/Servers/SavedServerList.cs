using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Meta.Servers
{
    // JsonUtility cannot write a bare list, so the list has a wrapper.
    [Serializable]
    public sealed class SavedServerList
    {
        [SerializeField] private List<SavedServer> _servers = new();

        public List<SavedServer> Servers => _servers;
    }
}
