using System;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using PlayerSettings = _Project.Code.Server.Features.Players.PlayerSettings;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Изолированные настройки симуляционного стенда: ни предпросмотр, ни сброс не меняют игровые ассеты.</summary>
    public sealed class PoseClimbSimulationSettings : IDisposable
    {
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const string PLAYER_PATH = "Assets/_Project/Settings/Players/PlayerSettings.asset";

        private readonly ClimbSettings _climb;

        public PoseClimbSimulationSettings()
        {
            MovementSettings source = AssetDatabase.LoadAssetAtPath<MovementSettings>(MOVEMENT_PATH);
            Movement = Object.Instantiate(source);
            Movement.hideFlags = HideFlags.HideAndDontSave;
            _climb = Object.Instantiate(source.Climb);
            _climb.hideFlags = HideFlags.HideAndDontSave;
            Movement.ApplyClimbForAuthoring(_climb);
            PlayerSettings player = AssetDatabase.LoadAssetAtPath<PlayerSettings>(PLAYER_PATH);
            PlayerBody = new MovementBody
            {
                Radius = player.CapsuleRadius,
                Height = player.CapsuleHeight,
                Speed = player.Speed,
                JumpSpeed = player.JumpSpeed,
                StepHeight = player.StepHeight,
                StepSpeed = player.StepSpeed
            };
        }

        public MovementSettings Movement { get; }
        public MovementBody PlayerBody { get; }

        public void Dispose()
        {
            Object.DestroyImmediate(_climb);
            Object.DestroyImmediate(Movement);
        }
    }
}
