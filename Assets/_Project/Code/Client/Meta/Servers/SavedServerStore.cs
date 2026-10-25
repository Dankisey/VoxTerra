using System;
using System.Collections.Generic;
using System.IO;
using _Project.Code.Client.Meta.Profile;
using R3;
using UnityEngine;

namespace _Project.Code.Client.Meta.Servers
{
    public sealed class SavedServerStore
    {
        private readonly ProfileFileLocator _files;
        private readonly Subject<Unit> _changed = new();

        private SavedServerList _list;
        private string _path;

        public SavedServerStore(ProfileFileLocator files)
        {
            _files = files;
        }

        public IReadOnlyList<SavedServer> Servers => List.Servers;
        public Observable<Unit> Changed => _changed;

        private SavedServerList List => _list ??= Load();

        public void Add(SavedServer server)
        {
            List.Servers.Add(server);
            Save();
        }

        public void Replace(int index, SavedServer server)
        {
            List.Servers[index] = server;
            Save();
        }

        public void Remove(int index)
        {
            List.Servers.RemoveAt(index);
            Save();
        }

        private SavedServerList Load()
        {
            _path = _files.ServerListPathFor(Environment.GetCommandLineArgs());

            if (File.Exists(_path) == false)
                return new SavedServerList();

            try
            {
                return JsonUtility.FromJson<SavedServerList>(File.ReadAllText(_path)) ?? new SavedServerList();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Servers] {_path} could not be read and will be replaced: {exception.Message}");

                return new SavedServerList();
            }
        }

        private void Save()
        {
            File.WriteAllText(_path, JsonUtility.ToJson(List, true));
            _changed.OnNext(Unit.Default);
        }
    }
}
