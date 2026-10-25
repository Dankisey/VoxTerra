using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Presentation.Characters.Stage
{
    // A local, entity-free character posed by the shared frame assembler.
    public sealed class StageCharacter
    {
        private const string RIG_NAME = "Stage Character";

        private readonly CreatureRigView _rig;
        private readonly GameObjectLease _model;
        private readonly CharacterAppearanceBinding _appearance;
        private readonly HumanoidPose _pose;
        private readonly HumanoidPoseDriver _driver;
        private readonly MovementBody _body;

        private AppearanceSet _shownAppearance;

        public StageCharacter(
            Transform parent,
            CharacterStageSettings settings,
            DiContainer container,
            GameObjectFactory objects,
            CharacterAssembler assembler,
            CharacterAnimationSettings animation,
            CharacterRigConstants rigConstants,
            BoneBlender boneBlender,
            CharacterProportionCalculator proportions,
            MovementStep movementStep
        )
        {
            GameObject rigObject = new GameObject(RIG_NAME);
            rigObject.transform.SetParent(parent, false);
            _model = objects.Create(settings.RigModel, rigObject.transform);
            _rig = rigObject.AddComponent<CreatureRigView>();
            container.Inject(_rig);
            assembler.BindRig(_rig);

            CombatantRenderParts renderParts = new CombatantRenderParts();
            _appearance = new CharacterAppearanceBinding(_rig, assembler, rigConstants, renderParts);
            _pose = container.Instantiate<HumanoidPose>(new object[] { _rig, renderParts });
            _driver = new HumanoidPoseDriver(
                new StageGround(settings.Position.y),
                animation,
                boneBlenderDependency: boneBlender,
                characterProportionCalculatorDependency: proportions,
                movementStepDependency: movementStep
            );
            _body = new MovementBody
            {
                Radius = settings.BodyRadius,
                Height = CharacterRigConstants.SHAPE_HEIGHT
            };
        }

        public void Show(AppearanceSet appearance)
        {
            _shownAppearance = appearance;
        }

        public void Drive(Vector3 feet, Quaternion rotation, float deltaTime)
        {
            float time = Time.unscaledTime * SimulationTime.TICK_RATE;
            uint tick = (uint)time;
            HumanoidPoseInput input = new HumanoidPoseInput
            {
                Clock = new PoseClock(tick, time - tick, deltaTime, Time.unscaledTime),
                RootPosition = feet,
                RootRotation = rotation,
                NeedsOwnSmoothing = true,
                IsGrounded = true,
                Shape = _body
            };

            _appearance.Refresh(_body, _shownAppearance);
            _driver.Drive(_pose, input);
            _appearance.FitTorso();
        }

        public void Destroy()
        {
            _pose.Equipment.Destroy();
            _appearance.Destroy();
            _model.Dispose();

            if (_rig != null)
                Object.Destroy(_rig.gameObject);
        }
    }
}
