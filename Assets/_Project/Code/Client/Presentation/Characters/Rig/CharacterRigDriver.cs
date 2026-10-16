using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.World;
using FishNet.Managing;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters.Rig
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
        private readonly IWorld _world;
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
            _world = world;
            _poseDriver = new HumanoidPoseDriver(world, settings);
        }

        public void LateTick()
        {
            PoseClock clock = new PoseClock(
                _network.TimeManager.Tick,
                (float)_network.TimeManager.GetTickPercentAsDouble(),
                Time.deltaTime,
                Time.unscaledTime
            );

            foreach (CharacterView character in _characters.Views)
                DriveIfInScene(character, clock);
        }

        private void DriveIfInScene(CharacterView character, in PoseClock clock)
        {
            if (character.ExistsInScene == false)
                return;

            HumanoidPoseInput input = character.ReadPoseInput(clock, _world, _combatContent);
            GameEntity entity = _game.GetEntityWithNetworkId(character.NetworkId);
            input.IsStaggered = StaggerPresentationRules.IsActiveAt(character, entity, clock.Tick, out input.IsDead);

            _poseDriver.Drive(character.Pose, input);
        }
    }
}
