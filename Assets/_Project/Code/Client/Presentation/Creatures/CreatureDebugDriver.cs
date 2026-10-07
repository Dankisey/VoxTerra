using System;
using System.Collections.Generic;
using System.Text;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Отладочный водитель: спавнит существо рядом с игроком и гоняет его по миру без ИИ.</summary>
    /// <remarks>
    /// Способ принять походку глазами до ИИ вехи M7, поэтому живёт в обычной сборке, а не в редакторе.
    /// F11 — следующий вид, после последнего существо убирается; F12 — следующий режим; минус и равно —
    /// скорость. Существо только у этого клиента: в симуляции и сети его нет — это граница вехи.
    /// </remarks>
    public sealed class CreatureDebugDriver : IInitializable, ITickable, ILateTickable, IDisposable
    {
        private const string OVERLAY_NAME = "CreatureDebugOverlay";
        private const int OVERLAY_LINES = 6;
        private const int OVERLAY_WIDTH = 400;
        private const float VITALS_SPACE = 60f;
        private const int NO_SPECIES = -1;

        /// <summary>Во сколько раз шире обычного шага ищется земля под новым существом.</summary>
        private const float SPAWN_GROUND_SEARCH_SCALE = 2f;

        private static readonly CreatureDebugMode[] Modes = (CreatureDebugMode[])Enum.GetValues(typeof(CreatureDebugMode));

        private readonly CreatureDebugSettings _settings;
        private readonly CreatureAssembler _assembler;
        private readonly CharacterViewRegistry _characters;
        private readonly IWorld _world;
        private readonly StringBuilder _text = new StringBuilder();
        private readonly List<string> _errors = new List<string>();

        private DebugOverlayView _overlay;
        private CreatureBody _body;
        private CreatureDebugMotion _motion;
        private int _speciesIndex = NO_SPECIES;
        private int _modeIndex;
        private int _speedIndex;
        private float3 _crosshairTarget;

        public CreatureDebugDriver(
            CreatureDebugSettings settings,
            CreatureAssembler assembler,
            CharacterViewRegistry characters,
            IWorld world
        )
        {
            _settings = settings;
            _assembler = assembler;
            _characters = characters;
            _world = world;
        }

        private CreatureDebugMode Mode => Modes[_modeIndex];

        private float Speed => _settings.Speeds.Count == 0 ? 0f : _settings.Speeds[_speedIndex];

        public void Initialize()
        {
            _overlay = DebugOverlayView.Create(OVERLAY_NAME, OVERLAY_LINES, OVERLAY_WIDTH, DebugOverlayCorner.BottomLeft)
                .WithVerticalOffset(VITALS_SPACE);
        }

        public void Tick()
        {
            ReadKeys();

            if (_body == null)
                return;

            float3 target = TargetOf(Mode);

            _motion.Step(Mode, target, Speed, Time.deltaTime, _world, _settings);
            _body.Root.transform.SetPositionAndRotation(_motion.RenderedPosition, _motion.Rotation);
        }

        /// <remarks>
        /// Поза — в позднем проходе, после движения корня: шагатель берёт скорость тела по его смещению,
        /// и в обычном проходе увидел бы прошлый кадр.
        /// </remarks>
        public void LateTick()
        {
            if (_body == null)
                return;

            // Крылатое в M6 не садится: оно всегда в воздухе, а ходячее — всегда на земле.
            bool isGrounded = _motion.IsFlying == false;

            CreaturePoser.Pose(_body, isGrounded, Time.deltaTime, _world);
            _overlay.SetText(BuildText());
        }

        public void Dispose()
        {
            _body?.Destroy();

            if (_overlay != null)
                Object.Destroy(_overlay.gameObject);
        }

        private void ReadKeys()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (keyboard.f11Key.wasPressedThisFrame)
                SpawnNextSpecies();

            if (_body == null)
                return;

            if (keyboard.f12Key.wasPressedThisFrame)
                SwitchToNextMode();

            if (keyboard.minusKey.wasPressedThisFrame)
                _speedIndex = math.max(_speedIndex - 1, 0);

            if (keyboard.equalsKey.wasPressedThisFrame)
                _speedIndex = math.min(_speedIndex + 1, math.max(_settings.Speeds.Count - 1, 0));
        }

        private void SwitchToNextMode()
        {
            _modeIndex = (_modeIndex + 1) % Modes.Length;
            _motion.Restart(_settings);
        }

        /// <summary>Спавнит следующий вид перед игроком. После последнего — убирает существо.</summary>
        private void SpawnNextSpecies()
        {
            RemoveCreature();
            _speciesIndex++;

            bool hasRunOutOfSpecies = _speciesIndex >= _settings.Species.Count;

            if (hasRunOutOfSpecies)
            {
                _speciesIndex = NO_SPECIES;
                HideOverlay();

                return;
            }

            CreatureSpecies species = _settings.Species[_speciesIndex];

            if (IsAssemblable(species) == false)
                return;

            if (TryGetPlayer(out float3 playerFeet, out float playerYaw))
                SpawnInFrontOfPlayer(species, playerFeet, playerYaw);
        }

        private void RemoveCreature()
        {
            _body?.Destroy();
            _body = null;
        }

        private bool IsAssemblable(CreatureSpecies species)
        {
            _errors.Clear();

            if (CreatureSpeciesValidator.TryValidate(species, _errors))
                return true;

            string errors = string.Join("\n", _errors);
            Debug.LogError("Существо не собрано:\n" + errors);

            return false;
        }

        /// <remarks>Лицом к игроку: так на первом же шаге видно и морду, и ноги.</remarks>
        private void SpawnInFrontOfPlayer(CreatureSpecies species, float3 playerFeet, float playerYaw)
        {
            float3 forward = new float3(math.sin(playerYaw), 0f, math.cos(playerYaw));
            float3 spot = playerFeet + forward * _settings.SpawnDistance;
            float searchUp = _settings.MaxStepUp * SPAWN_GROUND_SEARCH_SCALE;
            float searchDown = _settings.MaxStepDown * SPAWN_GROUND_SEARCH_SCALE;

            if (FootStepper.TryFindGround(_world, spot, searchUp, searchDown, out float ground))
                spot.y = ground;

            float yawTowardsPlayer = playerYaw + math.PI;
            bool isFlying = species.Wings != null;

            if (isFlying)
                spot.y += _settings.HoverHeight;

            _motion = new CreatureDebugMotion(spot, yawTowardsPlayer, isFlying);
            _motion.Restart(_settings);
            _body = _assembler.Assemble(species, spot, _motion.Rotation);

            if (_overlay.IsVisible == false)
                _overlay.Toggle();
        }

        private void HideOverlay()
        {
            if (_overlay.IsVisible)
                _overlay.Toggle();
        }

        private float3 TargetOf(CreatureDebugMode mode)
        {
            if (mode == CreatureDebugMode.FollowPlayer && TryGetPlayer(out float3 playerFeet, out float _))
                return playerFeet;

            if (mode == CreatureDebugMode.ToCrosshair)
                UpdateCrosshairTarget();

            return _crosshairTarget;
        }

        /// <summary>Точка блока под прицелом. Прицел смотрит в небо — остаётся прошлая цель.</summary>
        private void UpdateCrosshairTarget()
        {
            UnityEngine.Camera camera = UnityEngine.Camera.main;

            if (camera == null)
                return;

            float3 origin = camera.transform.position;
            float3 direction = camera.transform.forward;

            if (VoxelRaycast.TryFirstSolid(_world, origin, direction, _settings.CrosshairDistance, out float distance))
                _crosshairTarget = origin + direction * distance;
        }

        private bool TryGetPlayer(out float3 feet, out float yaw)
        {
            foreach (CharacterView character in _characters.Views)
            {
                if (character.IsOwner == false)
                    continue;

                Vector3 forward = character.Rig.transform.forward;
                feet = character.FeetPosition;
                yaw = math.atan2(forward.x, forward.z);

                return true;
            }

            feet = float3.zero;
            yaw = 0f;

            return false;
        }

        private string FlightLineOf()
        {
            string height = _motion.HeightAboveGround(_world, _settings).ToString("0.0");

            return "Flying " + height + " m above the ground";
        }

        private string BuildText()
        {
            Gait gait = _body.Species.Gaits[_body.Feet.GaitIndex];
            string speed = Speed.ToString("0.0");
            string blockedLine = _motion.IsBlocked ? "Blocked by a wall or a cliff" : string.Empty;

            _text.Clear();
            _text.AppendLine("Creature " + _body.Species.SpeciesName + " · F11 next / remove");
            _text.AppendLine("Mode " + Mode + " · F12 next");
            _text.AppendLine("Speed " + speed + " m/s · - / = change");
            _text.AppendLine(_motion.IsFlying ? FlightLineOf() : "Gait: " + gait.Name);
            _text.AppendLine(blockedLine);

            return _text.ToString();
        }
    }
}
