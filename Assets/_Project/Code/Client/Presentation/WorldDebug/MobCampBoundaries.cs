#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using Entitas;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.WorldDebug
{
    /// <summary>Фиолетовые рамки защищённой области лагеря: его чанки плюс <c>PROTECTION_MARGIN_CHUNKS</c> по каждой оси.</summary>
    /// <remarks>Компоненты доступны на хосте; на отдельном клиенте серверные границы не выдумываются.</remarks>
    public sealed class MobCampBoundaries
    {
        private const int PROTECTION_MARGIN_CHUNKS = 1;

        private static readonly Color _color = new(0.8f, 0.3f, 1f, 0.8f);

        private readonly IGroup<GameEntity> _places;
        private readonly List<GameEntity> _buffer = new();
        private readonly Dictionary<MobSpawnKey, ChunkBoundaryView> _views = new();
        private readonly HashSet<MobSpawnKey> _shown = new();
        private readonly List<MobSpawnKey> _gone = new();
        private readonly Material _material;

        public MobCampBoundaries(GameContext game, Material material)
        {
            _places = game.GetGroup(GameMatcher.MobSpawnBounds);
            _material = material;
        }

        public void Show()
        {
            _shown.Clear();

            foreach (GameEntity place in _places.GetEntities(_buffer))
                Show(place);

            RemoveGone();
        }

        public void Hide()
        {
            foreach (ChunkBoundaryView view in _views.Values)
            {
                if (view != null)
                    view.Hide();
            }
        }

        public void Dispose()
        {
            foreach (ChunkBoundaryView view in _views.Values)
            {
                if (view != null)
                    Object.Destroy(view.gameObject);
            }

            _views.Clear();
        }

        private void Show(GameEntity place)
        {
            bool hasKey = place.hasMobSpawnGroupKey || place.hasMobSpawnKey;

            if (hasKey == false)
                return;

            MobSpawnKey key = place.hasMobSpawnGroupKey ? place.mobSpawnGroupKey.Value : place.mobSpawnKey.Value.ToGroupKey();

            bool isNewCamp = key.Kind == MobSpawnKind.Camp && _shown.Add(key);

            if (isNewCamp == false)
                return;

            if (_views.TryGetValue(key, out ChunkBoundaryView view) == false)
            {
                view = ChunkBoundaryView.Create(_material).WithGrid(false).WithColor(_color);
                _views.Add(key, view);
            }

            MobSpawnBounds bounds = place.mobSpawnBounds.Value;
            view.ShowBounds(bounds.MinChunk - PROTECTION_MARGIN_CHUNKS, bounds.MaxChunk + PROTECTION_MARGIN_CHUNKS);
        }

        private void RemoveGone()
        {
            _gone.Clear();

            foreach (MobSpawnKey key in _views.Keys)
            {
                if (_shown.Contains(key) == false)
                    _gone.Add(key);
            }

            foreach (MobSpawnKey key in _gone)
            {
                ChunkBoundaryView view = _views[key];

                if (view != null)
                    Object.Destroy(view.gameObject);

                _views.Remove(key);
            }
        }
    }
}
#endif
