using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.World;
using FishNet.Managing;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>
    /// Сервис с явным порядком в кадре, а не <c>MonoBehaviour</c>: шагатель обязан идти до подтяжки торса.
    /// Вход кадра собирается до постановки, поэтому сам кадр не знает про сеть.
    /// </remarks>
    public sealed class CharacterRigDriver : ILateTickable
    {
        private readonly CharacterViewRegistry _characters;
        private readonly GameContext _game;
        private readonly NetworkManager _network;
        private readonly CombatContentState _combatContent;
        private readonly HumanoidPoseDriver _poseDriver;

        public CharacterRigDriver(
            CharacterViewRegistry characters,
            Contexts contexts,
            IWorld world,
            CharacterAnimationSettings settings,
            NetworkManager network,
            CombatContentState combatContent
        )
        {
            _characters = characters;
            _game = contexts.game;
            _network = network;
            _combatContent = combatContent;
            _poseDriver = new HumanoidPoseDriver(world, settings);
        }

        public void LateTick()
        {
            HumanoidPoseClock clock = new HumanoidPoseClock(
                _network.TimeManager.Tick,
                (float)_network.TimeManager.GetTickPercentAsDouble(),
                Time.deltaTime,
                Time.unscaledTime
            );

            foreach (CharacterView character in _characters.Views)
                DriveIfInScene(character, clock);
        }

        private void DriveIfInScene(CharacterView character, in HumanoidPoseClock clock)
        {
            if (character.ExistsInScene == false)
                return;

            HumanoidPoseInput input = character.ReadPoseInput(clock);
            GameEntity entity = _game.GetEntityWithNetworkId(character.NetworkId);
            input.IsStaggered = StaggerPresentationRules.IsActiveAt(character, entity, clock.Tick, out input.IsDead);
            input.HasAim = _combatContent.IsValidated;
            input.Aim = _combatContent.Aim;

            _poseDriver.Drive(character.Pose, input);
        }
    }
}
