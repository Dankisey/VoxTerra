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

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Отладочный водитель существ: спавнит существо рядом с игроком и гоняет его по миру
    /// без всякого ИИ.
    /// </summary>
    /// <remarks>
    /// Единственный способ увидеть результат вехи M6: ИИ появится только в M7, а походку
    /// четвероногого надо принять глазами раньше. Поэтому водитель делается до арматур,
    /// а не после, и живёт в обычной сборке, а не в редакторе — проверка идёт в билде.
    ///
    /// Клавиши: <b>F11</b> — следующий вид, после последнего существо убирается;
    /// <b>F12</b> — следующий режим; <b>минус</b> и <b>равно</b> — скорость ниже и выше.
    /// Оверлей в левом нижнем углу показывает вид, режим, скорость и идущую походку.
    ///
    /// Существо живёт только у этого клиента: в симуляции и в сети его нет, и второе окно
    /// его не видит. Это граница вехи, а не недосмотр.
    /// </remarks>
    public sealed class CreatureDebugDriver : IInitializable, ITickable, ILateTickable, IDisposable
    {
        private const string OVERLAY_NAME = "CreatureDebugOverlay";
        private const int OVERLAY_LINES = 6;
        private const int OVERLAY_WIDTH = 460;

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
        private int _speciesIndex = -1;
        private int _modeIndex;
        private int _speedIndex;
        private float3 _crosshairTarget;

        public CreatureDebugDriver(
            CreatureDebugSettings settings,
            CreatureAssembler assembler,
            CharacterViewRegistry characters,
            IWorld world)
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
            _overlay = DebugOverlayView.Create(OVERLAY_NAME, OVERLAY_LINES, OVERLAY_WIDTH, DebugOverlayCorner.BottomLeft);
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
        /// Позу существо получает в позднем проходе, после движения корня: шагатель считает
        /// скорость тела по смещению корня, и в обычном проходе он увидел бы прошлый кадр.
        /// </remarks>
        public void LateTick()
        {
            if (_body == null)
                return;

            CreaturePoser.Pose(_body, true, Time.deltaTime, _world);
            _overlay.SetText(BuildText());
        }

        public void Dispose()
        {
            _body?.Destroy();

            if (_overlay != null)
                UnityEngine.Object.Destroy(_overlay.gameObject);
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
            {
                _modeIndex = (_modeIndex + 1) % Modes.Length;
                _motion.Restart(_settings);
            }

            if (keyboard.minusKey.wasPressedThisFrame)
                _speedIndex = math.max(_speedIndex - 1, 0);

            if (keyboard.equalsKey.wasPressedThisFrame)
                _speedIndex = math.min(_speedIndex + 1, math.max(_settings.Speeds.Count - 1, 0));
        }

        /// <summary>Спавнит следующий вид перед игроком. После последнего — убирает существо.</summary>
        private void SpawnNextSpecies()
        {
            _body?.Destroy();
            _body = null;
            _speciesIndex++;

            if (_speciesIndex >= _settings.Species.Count)
            {
                _speciesIndex = -1;
                HideOverlay();

                return;
            }

            CreatureSpecies species = _settings.Species[_speciesIndex];

            _errors.Clear();

            if (CreatureSpeciesValidation.TryValidate(species, _errors) == false)
            {
                string errors = string.Join("\n", _errors);

                Debug.LogError("Существо не собрано:\n" + errors);

                return;
            }

            if (TryGetPlayer(out float3 playerFeet, out float playerYaw) == false)
                return;

            float3 forward = new float3(math.sin(playerYaw), 0f, math.cos(playerYaw));
            float3 spot = playerFeet + forward * _settings.SpawnDistance;

            if (FootStepper.TryFindGround(_world, spot, _settings.MaxStepUp * 2f, _settings.MaxStepDown * 2f, out float ground))
                spot.y = ground;

            // Существо ставится лицом к игроку: так на первом же шаге видно и морду, и ноги.
            float yaw = playerYaw + math.PI;

            _motion = new CreatureDebugMotion(spot, yaw);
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

                feet = character.FeetPosition;

                Vector3 forward = character.Rig.transform.forward;

                yaw = math.atan2(forward.x, forward.z);

                return true;
            }

            feet = float3.zero;
            yaw = 0f;

            return false;
        }

        private string BuildText()
        {
            Gait gait = _body.Species.Gaits[_body.Feet.GaitIndex];
            string speed = Speed.ToString("0.0");

            _text.Clear();
            _text.AppendLine("Creature: " + _body.Species.SpeciesName + "   (F11 next / remove)");
            _text.AppendLine("Mode: " + Mode + "   (F12 next)");
            _text.AppendLine("Speed: " + speed + " m/s   (- and = change)");
            _text.AppendLine("Gait: " + gait.Name);
            _text.AppendLine(_motion.IsBlocked ? "Blocked by a wall or a cliff" : string.Empty);

            return _text.ToString();
        }
    }
}
