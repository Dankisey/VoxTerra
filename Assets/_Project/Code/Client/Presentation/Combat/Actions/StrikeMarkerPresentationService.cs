using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Рисует метку удара на земле у бойцов, чьё действие в каталоге отображения просит её, весь замах.</summary>
    /// <remarks>
    /// Круг — объём поиска целей того же действия (<see cref="StrikeVolumeFinder"/>), каким его судит сервер; время — из
    /// реплицированного состояния действия. У действия с прыжком круг весь замах стоит там, куда тело упадёт: на
    /// земле он идёт за телом и курсом, а с отрыва (<see cref="ActionLeap.FlightShareAt"/>) стоит в запомненной
    /// точке — от летящего тела он поднимался бы с ним и дрожал между тиками. Своего сетевого сообщения у метки нет.
    /// </remarks>
    public sealed class StrikeMarkerPresentationService : IInitializable, ILateTickable, IDisposable
    {
        private const int INITIAL_CAPACITY = 16;

        private readonly NetworkManager _network;
        private readonly CombatantViews _views;
        private readonly ActionPresentationCatalog _presentation;
        private readonly CombatVisualCatalog _visuals;
        private readonly MovementSettings _movement;
        private readonly Material _material;
        private readonly List<ICombatantView> _visible = new List<ICombatantView>(INITIAL_CAPACITY);
        private readonly Dictionary<ICombatantView, StrikeMarker> _markers = new Dictionary<ICombatantView, StrikeMarker>();
        private readonly Dictionary<ICombatantView, LeapLanding> _landings = new Dictionary<ICombatantView, LeapLanding>();
        private readonly HashSet<ushort> _reportedActions = new HashSet<ushort>();

        public StrikeMarkerPresentationService(
            NetworkManager network,
            CombatantViews views,
            ActionPresentationCatalog presentation,
            CombatVisualCatalog visuals,
            MovementSettings movement,
            Material material
        )
        {
            _network = network;
            _views = views;
            _presentation = presentation;
            _visuals = visuals;
            _movement = movement;
            _material = material;
        }

        public void Initialize()
        {
            _views.Removed += OnViewRemoved;
        }

        public void Dispose()
        {
            _views.Removed -= OnViewRemoved;

            foreach (StrikeMarker marker in _markers.Values)
                marker.Destroy();

            _markers.Clear();
            _landings.Clear();
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;
            _views.CollectInto(_visible);

            foreach (ICombatantView view in _visible)
                Present(view, tick);
        }

        private void Present(ICombatantView view, uint tick)
        {
            bool hasMarker = _markers.TryGetValue(view, out StrikeMarker marker);

            if (TryGetCircle(view, tick, out Vector3 center, out float radius, out float fillShare) == false)
            {
                if (hasMarker)
                    marker.Hide();

                return;
            }

            if (hasMarker == false)
            {
                marker = new StrikeMarker(_visuals.StrikeMarker, _material);
                _markers.Add(view, marker);
            }

            marker.Show(center, radius, fillShare);
        }

        private bool TryGetCircle(ICombatantView view, uint tick, out Vector3 center, out float radius, out float fillShare)
        {
            center = Vector3.zero;
            radius = 0f;
            fillShare = 0f;
            if (view.ExistsInScene == false || view.TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition) == false)
                return false;

            bool isMarked = _presentation != null && _presentation.TryGetPresentation(definition, out ActionPresentation presentation) && presentation.ShowsStrikeMarker;

            if (isMarked == false || StrikeMarkerTiming.TryGetFillShare(action, tick, out fillShare) == false)
                return false;

            CombatHitShapeDefinition volume = StrikeVolumeFinder.FindTargetVolume(definition);

            if (IsRound(volume) == false)
            {
                ReportUnmarkable(definition);

                return false;
            }

            Transform body = view.VisibleBody;
            float yaw = body != null ? math.radians(body.eulerAngles.y) : 0f;
            Vector3 landing = LandingOf(view, action, definition, tick, yaw);
            CombatHitShape shape = volume.ToWorld(landing, yaw);
            center = new Vector3(shape.Position.x, landing.y, shape.Position.z);
            radius = volume.Radius;

            return true;
        }

        /// <summary>Ступни, над которыми ударит действие: свои, а у прыжка — там, куда тело упадёт.</summary>
        private Vector3 LandingOf(ICombatantView view, in VisibleCombatAction action, CombatActionDefinition definition, uint tick, float yaw)
        {
            Vector3 feet = view.VisibleFeetPosition;

            if (definition.HasLeap == false)
            {
                _landings.Remove(view);

                return feet;
            }

            bool hasLanding = _landings.TryGetValue(view, out LeapLanding landing) && landing.ActionInstanceId == action.InstanceId;
            float flightShare = ActionLeap.FlightShareAt(action.StartedAtTick, definition, _movement.Gravity, tick);
            bool isGrounded = flightShare <= 0f;

            if (hasLanding && isGrounded == false)
                return landing.Point;

            // Увиденный уже в полёте прыжок досчитывается по остатку полёта от нынешнего тела.
            float distanceLeft = definition.LeapDistance * (1f - flightShare);
            Vector3 point = feet + Quaternion.Euler(0f, math.degrees(yaw), 0f) * new Vector3(0f, 0f, distanceLeft);
            _landings[view] = new LeapLanding(action.InstanceId, point);

            return point;
        }

        private static bool IsRound(CombatHitShapeDefinition volume)
        {
            return volume != null && (volume.Type == CombatHitShapeType.Capsule || volume.Type == CombatHitShapeType.Sphere);
        }

        /// <remarks>Битая запись каталога: метка не рисуется, ошибка — один раз на действие, а не каждый кадр.</remarks>
        private void ReportUnmarkable(CombatActionDefinition definition)
        {
            if (_reportedActions.Add(definition.Id))
                Debug.LogError($"Strike marker needs a round strike volume: {definition.name}");
        }

        private void OnViewRemoved(ICombatantView view)
        {
            _landings.Remove(view);

            if (_markers.Remove(view, out StrikeMarker marker))
                marker.Destroy();
        }
    }
}
