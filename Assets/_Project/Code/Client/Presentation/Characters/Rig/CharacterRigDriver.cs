using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.World;
using FishNet.Managing;
using UnityEngine;
using Zenject;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class CharacterRigDriver : ILateTickable
    {
        private readonly CharacterViewRegistry _characters;
        private readonly GameContext _game;
        private readonly NetworkManager _network;
        private readonly CombatContentState _combatContent;
        private readonly IWorld _world;
        private readonly HumanoidPoseDriver _poseDriver;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly MovementStep _movementStep;
        private readonly StaggerPresentationRules _staggerPresentationRules;
        private readonly BoneBlender _boneBlender;

        public CharacterRigDriver(
            CharacterViewRegistry characters,
            Contexts contexts,
            IWorld world,
            CharacterAnimationSettings settings,
            NetworkManager network,
            CombatContentState combatContent,
            CharacterProportionCalculator characterProportionCalculatorDependency,
            MovementStep movementStepDependency,
            StaggerPresentationRules staggerPresentationRulesDependency,
            BoneBlender boneBlenderDependency
        )
        {
            _boneBlender = boneBlenderDependency;
            _characterProportionCalculator = characterProportionCalculatorDependency;
            _movementStep = movementStepDependency;
            _staggerPresentationRules = staggerPresentationRulesDependency;
            _characters = characters;
            _game = contexts.game;
            _network = network;
            _combatContent = combatContent;
            _world = world;
            _poseDriver = new HumanoidPoseDriver(world, settings,
                boneBlenderDependency: _boneBlender,
                characterProportionCalculatorDependency: _characterProportionCalculator,
                movementStepDependency: _movementStep
            );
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
            if (character.IsReady == false)
                return;

            HumanoidPoseInput input = character.ReadPoseInput(clock, _world, _combatContent);
            GameEntity entity = _game.GetEntityWithNetworkId(character.NetworkId);
            input.IsStaggered = _staggerPresentationRules.IsActiveAt(entity, clock.Tick, out input.IsDead);

            _poseDriver.Drive(character.Pose, input);
        }
    }
}
