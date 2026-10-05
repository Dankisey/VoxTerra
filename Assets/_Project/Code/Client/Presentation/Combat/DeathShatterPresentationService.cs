using System;
using System.Collections.Generic;
using _Project.Code.Shared.World;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Рассыпает умершего бойца на кубики цвета его тела и прячет тело, пока он мёртв.</summary>
    /// <remarks>
    /// Смерть читается из компонентов, как у прочей косметики бойца: у своего персонажа — предсказанное
    /// состояние, у чужого и у существа — зеркало, у хоста — серверная сущность. Сетевого сообщения
    /// и игрового компонента для этого нет. Рассыпается только смерть, увиденная своими глазами:
    /// боец, пришедший уже мёртвым, просто не рисуется. Ожившее тело возвращается на экран.
    /// Выделенный сервер сервис не создаёт.
    /// </remarks>
    public sealed class DeathShatterPresentationService : IDisposable, ILateTickable
    {
        private const int INITIAL_CAPACITY = 16;
        private const uint NO_NETWORK_ID = 0u;
        private const uint SEED_MULTIPLIER = 2654435761u;

        private readonly GameContext _game;
        private readonly CombatantViews _views;
        private readonly CombatVisualCatalog _visuals;
        private readonly Material _bodyMaterial;
        private readonly ShatterCubeMover _mover;
        private readonly BodyShatterer _shatterer = new BodyShatterer();
        private readonly CombatantBodyHider _hider = new CombatantBodyHider();
        private readonly List<ICombatantView> _visible = new List<ICombatantView>(INITIAL_CAPACITY);
        private readonly HashSet<ICombatantView> _present = new HashSet<ICombatantView>();
        private readonly Dictionary<ICombatantView, bool> _deadByView = new Dictionary<ICombatantView, bool>();
        private readonly List<ICombatantView> _gone = new List<ICombatantView>(INITIAL_CAPACITY);
        private readonly List<MeshRenderer> _parts = new List<MeshRenderer>();
        private readonly List<ShatterCube> _cubes = new List<ShatterCube>();
        private readonly List<DeathShatter> _shatters = new List<DeathShatter>();

        private uint _shatterCount;

        public DeathShatterPresentationService(
            Contexts contexts,
            CombatantViews views,
            CombatVisualCatalog visuals,
            IWorld world,
            Material bodyMaterial
        )
        {
            _game = contexts.game;
            _views = views;
            _visuals = visuals;
            _bodyMaterial = bodyMaterial;
            _mover = new ShatterCubeMover(world, visuals.DeathShatter);
        }

        public void Dispose()
        {
            foreach (DeathShatter shatter in _shatters)
                shatter.Destroy();

            _shatters.Clear();
            _deadByView.Clear();
        }

        public void LateTick()
        {
            _views.CollectInto(_visible);
            _present.Clear();

            foreach (ICombatantView view in _visible)
            {
                _present.Add(view);
                Present(view);
            }

            ForgetGoneViews();
            AdvanceShatters(Time.deltaTime);
        }

        private void Present(ICombatantView view)
        {
            if (view.IsAlive == false)
                return;

            uint networkId = view.NetworkId;
            GameEntity combatant = networkId == NO_NETWORK_ID ? null : _game.GetEntityWithNetworkId(networkId);
            bool isStateKnown = combatant != null || view.IsOwner;

            // Пока сущность не приехала, жив боец или мёртв — неизвестно: запоминать нечего.
            if (isStateKnown == false)
                return;

            bool isDead = CombatantDeathRules.IsDead(view, combatant);
            bool wasSeen = _deadByView.TryGetValue(view, out bool wasDead);
            _deadByView[view] = isDead;
            Transform body = view.VisibleBody;

            if (isDead == false)
            {
                if (wasDead)
                    _hider.Show(body);

                return;
            }

            bool hasJustDied = wasSeen && wasDead == false;

            if (hasJustDied)
                Shatter(view, body);

            _hider.Hide(body);
        }

        private void Shatter(ICombatantView view, Transform body)
        {
            if (body == null)
                return;

            body.GetComponentsInChildren(false, _parts);
            uint seed = view.NetworkId * SEED_MULTIPLIER + _shatterCount;
            _shatterCount++;
            _shatterer.Shatter(_parts, _bodyMaterial, _visuals.DeathShatter, seed, _cubes);

            if (_cubes.Count == 0)
                return;

            _shatters.Add(new DeathShatter(_cubes, _mover, _visuals.DeathShatter, _bodyMaterial));
        }

        private void AdvanceShatters(float deltaTime)
        {
            for (int index = _shatters.Count - 1; index >= 0; index--)
            {
                bool isGone = _shatters[index].Advance(deltaTime);

                if (isGone == false)
                    continue;

                _shatters[index].Destroy();
                _shatters.RemoveAt(index);
            }
        }

        /// <remarks>Ушедший со сцены боец уносит тело с собой; его кубики догорают сами.</remarks>
        private void ForgetGoneViews()
        {
            _gone.Clear();

            foreach (ICombatantView view in _deadByView.Keys)
            {
                if (_present.Contains(view) == false)
                    _gone.Add(view);
            }

            foreach (ICombatantView view in _gone)
                _deadByView.Remove(view);
        }
    }
}
