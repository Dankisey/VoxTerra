#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public enum CombatantShapeMode : byte
    {
        Off,
        Hitboxes,
        Collision,
        All
    }

    /// <summary>F3+B перебирает формы всех бойцов прямо поверх игры.</summary>
    public sealed class CombatantShapeDisplay : IInitializable, ILateTickable, IDisposable
    {
        private const int VIEW_CAPACITY = 32;
        private const string PANEL_NAME = "CombatantShapesMode";
        private const int PANEL_LINES = 2;
        private const int PANEL_WIDTH = 440;

        private static readonly Color _idleColor = Color.white;
        private static readonly Color _activeColor = Color.red;

        private readonly List<ICombatantView> _buffer = new List<ICombatantView>(VIEW_CAPACITY);
        private readonly CombatantShapeLines _lines = new CombatantShapeLines();
        private readonly CombatantViews _views;
        private readonly GameContext _game;
        private readonly CombatCatalog _combat;
        private readonly Material _material;

        private CombatantShapeView _view;
        private DebugOverlayView _panel;

        public CombatantShapeDisplay(CombatantViews views, Contexts contexts, CombatCatalog combat, Material material)
        {
            _views = views;
            _game = contexts.game;
            _combat = combat;
            _material = material;
        }

        public CombatantShapeMode Mode { get; private set; }

        public void Initialize()
        {
            _view = CombatantShapeView.Create(_material);
            _panel = DebugOverlayView.Create(PANEL_NAME, PANEL_LINES, PANEL_WIDTH, DebugOverlayCorner.TopLeft);
        }

        public void LateTick()
        {
            if (DesktopKeyBindings.IsF3ChordPressed(Keyboard.current, Key.B))
                CycleMode();

            if (Mode == CombatantShapeMode.Off)
            {
                _view.Hide();

                return;
            }

            _lines.Clear();
            _views.CollectInto(_buffer);

            foreach (ICombatantView view in _buffer)
            {
                if (view.ExistsInScene == false)
                    continue;

                GameEntity body = _game.GetEntityWithNetworkId(view.NetworkId);
                bool hasBody = body != null && body.isEnabled && body.hasPosition;

                if (hasBody)
                {
                    _lines.AddBody(body, Mode, view.VisibleBody);
                    AddStrikeVolume(body, view.VisibleBody);
                }
            }

            _view.Show(_lines.Lines);
        }

        /// <remarks>
        /// Объём ставится от ступней по закреплённому курсу удара — так же его ставит сервер. Всё действие он белый
        /// и едет за доворотом, в активной фазе — красный.
        /// </remarks>
        private void AddStrikeVolume(GameEntity body, Transform displayedBody)
        {
            bool hasAction = body.hasCombatActionState && _combat != null;
            CombatActionState action = hasAction ? body.combatActionState.Value : default(CombatActionState);
            CombatActionDefinition definition = hasAction ? _combat.Definitions.ActionById(action.DefinitionId) : null;
            CombatHitShapeDefinition volume = StrikeVolumeFinder.FindTargetVolume(definition);

            if (volume == null || action.ActionId == (ushort)CombatActionId.None)
                return;

            float3 feet = displayedBody != null ? (float3)displayedBody.position : body.position.Value;
            CombatHitShape shape = volume.ToWorld(feet, action.LockedYaw);
            bool isActive = (CombatActionPhase)action.PhaseIndex == CombatActionPhase.Active;
            _lines.AddStrikeVolume(shape, isActive ? _activeColor : _idleColor);
        }

        public void CycleMode()
        {
            switch (Mode)
            {
                case CombatantShapeMode.Off:
                    Mode = CombatantShapeMode.Hitboxes;
                    break;
                case CombatantShapeMode.Hitboxes:
                    Mode = CombatantShapeMode.Collision;
                    break;
                case CombatantShapeMode.Collision:
                    Mode = CombatantShapeMode.All;
                    break;
                default:
                    Mode = CombatantShapeMode.Off;
                    break;
            }

            bool showsShapes = Mode != CombatantShapeMode.Off;

            if (_panel.IsVisible != showsShapes)
                _panel.Toggle();

            switch (Mode)
            {
                case CombatantShapeMode.Hitboxes:
                    _panel.SetText("F3+B · Hitboxes · follows model\nTorso orange · head red · strike white, red when it hits");
                    break;
                case CombatantShapeMode.Collision:
                    _panel.SetText("F3+B · Collision · follows model\nVoxel collision yellow · strike white, red when it hits");
                    break;
                case CombatantShapeMode.All:
                    _panel.SetText("F3+B · All shapes · follows model\nHitboxes orange/red · collision yellow · separation cyan · strike white, red when it hits");
                    break;
            }
        }

        public void Dispose()
        {
            if (_view != null)
                Object.Destroy(_view.gameObject);

            if (_panel != null)
                Object.Destroy(_panel.gameObject);
        }
    }
}
#endif
