using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Zenject;
using _Project.Code.Editor.Content;

namespace _Project.Code.Editor.Poses.Plays
{
    public sealed class PoseClimbRecording
    {
        private readonly AuthoringComposition _composition = new AuthoringComposition();
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const int MAX_TICKS = 180;
        private const int AFTER_TICKS = 15;
        private const float FULL_STAMINA = 100f;
        private const float START_X = 0.5f;
        private const float START_Z = 0.5f;
        private const float LANDING_Z = 2.5f;
        private const float STOP_DISTANCE = 0.4f;
        private const float FULL_SPEED = 1f;
        private const uint NETWORK_ID = 1u;

        private readonly List<PoseClimbTick> _ticks = new List<PoseClimbTick>();
        private readonly List<PosePhaseMark> _phases = new List<PosePhaseMark>();
        private readonly ClimbTrackPhaseReader _climbTrackPhaseReader;
        private readonly PlayerSimulationStep _playerSimulationStep;

        public PoseClimbRecording(PoseClimbCourse course, bool isGoblin)
        {
            _climbTrackPhaseReader = _composition.Get<ClimbTrackPhaseReader>();
            _playerSimulationStep = _composition.Get<PlayerSimulationStep>();
            using (PoseClimbSimulationSettings settings = new PoseClimbSimulationSettings())
            {
                if (isGoblin)
                    RecordGoblin(course, settings);
                else
                    RecordPlayer(course, settings);
            }

            FindPhases();
        }

        public MovementBody Shape { get; private set; }
        public int TickCount => _ticks.Count;
        public IReadOnlyList<PosePhaseMark> Phases => _phases;

        public PoseClimbTick At(int tick)
        {
            return _ticks[Mathf.Clamp(tick, 0, _ticks.Count - 1)];
        }

        private void RecordPlayer(PoseClimbCourse course, PoseClimbSimulationSettings settings)
        {
            Shape = settings.PlayerBody;
            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState { Position = new float3(START_X, 0f, START_Z), Rotation = quaternion.identity, IsGrounded = true },
                Stamina = new StaminaState { Current = FULL_STAMINA }
            };
            PlayerCombatContent combat = new PlayerCombatContent(new DodgeDefinition());
            bool sawTransition = false;
            bool passedUp = false;
            bool isDone = false;
            int after = 0;

            for (uint tick = 1; tick <= MAX_TICKS; tick++)
            {
                bool goesDown = course.Kind == PoseClimbCourseKind.OverhangDown && passedUp;
                float2 axis = isDone ? float2.zero : new float2(0f, goesDown ? -1f : 1f);
                InputCommand input = new InputCommand(tick, axis, 0f, 0f, isDone == false);
                ClimbMode previous = state.Climb.Mode;
                state = _playerSimulationStep.Execute(state, input, Shape, course, settings.Movement, combat);
                _ticks.Add(new PoseClimbTick(state.Movement.Position, state.Movement.Rotation, state.Movement.IsGrounded, state.Climb));
                bool wasPassingUp = previous == ClimbMode.PassingOverhang && state.Climb.Mode == ClimbMode.Climbing;
                passedUp |= wasPassingUp;
                bool isWanted = IsWantedTransition(course.Kind, state.Climb);
                sawTransition |= isWanted;

                if (sawTransition && isWanted == false)
                    isDone = true;

                if (isDone)
                    after++;

                if (after >= AFTER_TICKS)
                    break;
            }
        }

        private void RecordGoblin(PoseClimbCourse course, PoseClimbSimulationSettings settings)
        {
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(GOBLIN_PATH);
            Shape = new MovementBody { Radius = species.Radius, Height = species.Height };
            Contexts contexts = new Contexts();
            DiContainer container = _composition.Container.CreateSubContainer();
            container.Bind<Contexts>().FromInstance(contexts).AsSingle();
            container.Bind<IWorld>().FromInstance(course).AsSingle();
            container.Bind<MovementSettings>().FromInstance(settings.Movement).AsSingle();
            container.Bind<SystemsFactory>().AsSingle();
            SystemsFactory factory = container.Resolve<SystemsFactory>();
            ApplyMobClimbSystem climb = factory.Get<ApplyMobClimbSystem>();
            MarkGroundedSystem ground = factory.Get<MarkGroundedSystem>();
            GameEntity mob = contexts.game.CreateEntity();
            float3 start = new float3(START_X, 0f, PoseClimbCourse.WALL_Z - Shape.Radius);
            float3 goal = new float3(START_X, PoseClimbCourse.LEDGE_HEIGHT, LANDING_Z);
            mob.AddNetworkId(NETWORK_ID);
            mob.isMob = true;
            mob.isAlive = true;
            mob.isCanMove = true;
            mob.AddPosition(start);
            mob.AddRotation(quaternion.identity);
            mob.AddVelocity(float3.zero);
            mob.AddCapsuleShape(Shape.Radius, Shape.Height);
            mob.AddDirection(math.forward());
            mob.AddPathAgent(species.ToPathAgent());
            mob.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);
            mob.AddMobSteering(FULL_SPEED, 1, 0u, 0u, start, 0u);
            mob.AddPath(new[] { new PathWaypoint { Feet = start }, new PathWaypoint { Feet = goal, Move = PathMove.Climb } }, goal, true, PathFailure.None, 0, 0u);
            bool sawMantle = false;
            int after = 0;

            for (int tick = 0; tick < MAX_TICKS; tick++)
            {
                contexts.game.ReplaceSimulationTick(tick);
                climb.Execute();
                ground.Execute();
                ClimbState state = mob.hasClimb ? mob.climb.Value : default(ClimbState);
                _ticks.Add(new PoseClimbTick(mob.position.Value, mob.rotation.Value, mob.isGrounded, state));
                sawMantle |= state.Mode == ClimbMode.Mantling;

                if (sawMantle && state.Mode == ClimbMode.None)
                    after++;

                if (after >= AFTER_TICKS)
                    break;
            }

            contexts.game.DestroyAllEntities();
        }

        private void FindPhases()
        {
            int start = 0;

            while (start < _ticks.Count)
            {
                ClimbState climb = _ticks[start].Climb;
                int end = start + 1;

                while (end < _ticks.Count && _ticks[end].Climb.Mode == climb.Mode)
                    end++;

                int index = climb.Mode == ClimbMode.None ? -1 : _climbTrackPhaseReader.TrackPhaseOf(climb.Mode);
                string label = climb.Mode == ClimbMode.None ? (start == 0 ? "Approach wall" : "Release") : climb.Mode.ToString();

                if (climb.Mode == ClimbMode.PassingOverhang)
                    label = climb.TransitionTo.y >= climb.TransitionFrom.y ? "Overhang up" : "Overhang down";

                _phases.Add(new PosePhaseMark(label, index, start, end - start));
                start = end;
            }
        }

        private bool IsWantedTransition(PoseClimbCourseKind kind, ClimbState climb)
        {
            return kind switch
            {
                PoseClimbCourseKind.Mantle => climb.Mode == ClimbMode.Mantling,
                PoseClimbCourseKind.Slip => climb.Mode == ClimbMode.Slipping,
                PoseClimbCourseKind.OverhangDown => climb.Mode == ClimbMode.PassingOverhang && climb.TransitionTo.y < climb.TransitionFrom.y,
                _ => climb.Mode == ClimbMode.PassingOverhang
            };
        }
    }
}
