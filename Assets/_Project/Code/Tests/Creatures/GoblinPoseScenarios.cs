using System;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Creatures
{
    /// <summary>Сценарии кадра гоблина, по которым записаны эталоны его поз.</summary>
    /// <remarks>Числа сценариев менять только вместе с перезаписью эталонов.</remarks>
    internal static class GoblinPoseScenarios
    {
        private const int IDLE_TICKS = 30;
        private const int SETTLE_TICKS = 5;
        private const int RELEASE_TICKS = 15;
        private const int WALK_TICKS = 40;
        private const int STOP_TICKS = 20;
        private const float WALK_SPEED = 3f;
        private const float BACK_AWAY_SPEED = 1.5f;
        private const int SWIM_TICKS = 30;
        private const float SWIM_SPEED = 2f;
        private const int CLIMB_TICKS = 60;
        private const float CLIMB_SPEED = 2f;
        private const int STAGGER_TICKS = 30;
        private const float FAR_AIM = 10f;

        private static readonly float3 SideTarget = new float3(4f, 1.4f, 10f);
        private static readonly float3 HighLead = new float3(0f, 3f, 12f);
        private static readonly float3 TargetBehind = new float3(0f, 1.4f, -10f);

        private static readonly Scenario[] _scenarios =
        {
            new Scenario("GoblinIdle", new FlatWorld(), PlayIdle),
            new Scenario("GoblinShotAtSideTarget", new FlatWorld(), PlayShotAtSideTarget),
            new Scenario("GoblinShotWhileBackingAway", new FlatWorld(), PlayShotWhileBackingAway),
            new Scenario("GoblinWalkAndStop", new FlatWorld(), PlayWalkAndStop),
            new Scenario("GoblinSwimAndShoot", new FlatWorld(), PlaySwimAndShoot),
            new Scenario("GoblinClimb", new WallWorld(), PlayClimb),
            new Scenario("GoblinStagger", new FlatWorld(), PlayStagger)
        };

        public static System.Collections.Generic.IEnumerable<string> Names
        {
            get
            {
                foreach (Scenario scenario in _scenarios)
                    yield return scenario.Name;
            }
        }

        public static HumanoidPoseRecording Record(string name)
        {
            Scenario scenario = ScenarioNamed(name);
            HumanoidPoseRecording recording = new HumanoidPoseRecording();

            using (GoblinPoseStand stand = new GoblinPoseStand(scenario.World))
                scenario.Play(stand, recording);

            return recording;
        }

        private static Scenario ScenarioNamed(string name)
        {
            foreach (Scenario scenario in _scenarios)
            {
                if (scenario.Name == name)
                    return scenario;
            }

            throw new ArgumentException($"нет сценария «{name}»");
        }

        private static void PlayIdle(GoblinPoseStand stand, HumanoidPoseRecording recording)
        {
            stand.RunTicks(IDLE_TICKS, (uint tick, ref GoblinPoseFrame frame) => StandAiming(stand, ref frame), recording);
        }

        private static void PlayShotAtSideTarget(GoblinPoseStand stand, HumanoidPoseRecording recording)
        {
            Shoot(stand, recording, HighLead, SideTarget, Vector3.zero);
        }

        /// <remarks>Корень тела смотрит прочь от цели и отходит: грудь с луком довёрнута к цели, голова смотрит на неё.</remarks>
        private static void PlayShotWhileBackingAway(GoblinPoseStand stand, HumanoidPoseRecording recording)
        {
            stand.Root.rotation = Quaternion.identity;
            Shoot(stand, recording, TargetBehind, TargetBehind, Vector3.forward * BACK_AWAY_SPEED);
        }

        private static void PlayWalkAndStop(GoblinPoseStand stand, HumanoidPoseRecording recording)
        {
            stand.RunTicks(
                WALK_TICKS,
                (uint tick, ref GoblinPoseFrame frame) =>
                {
                    MoveRoot(stand, Vector3.forward * WALK_SPEED);
                    StandAiming(stand, ref frame);
                },
                recording
            );
            stand.RunTicks(STOP_TICKS, (uint tick, ref GoblinPoseFrame frame) => StandAiming(stand, ref frame), recording);
        }

        /// <remarks>Выстрел выпрямляет пловца и освобождает руки, ноги продолжают плыть.</remarks>
        private static void PlaySwimAndShoot(GoblinPoseStand stand, HumanoidPoseRecording recording)
        {
            Vector3 swim = Vector3.forward * SWIM_SPEED;

            stand.RunTicks(SWIM_TICKS, (uint tick, ref GoblinPoseFrame frame) => SwimAiming(stand, swim, ref frame), recording);
            ShotScript shot = ShotScript.Starting(stand, stand.Tick + 1);
            stand.RunTicks(
                shot.Ticks,
                (uint tick, ref GoblinPoseFrame frame) =>
                {
                    SwimAiming(stand, swim, ref frame);
                    frame.Action = shot.StateAt(tick);
                },
                recording
            );
            stand.RunTicks(SWIM_TICKS, (uint tick, ref GoblinPoseFrame frame) => SwimAiming(stand, swim, ref frame), recording);
        }

        private static void PlayClimb(GoblinPoseStand stand, HumanoidPoseRecording recording)
        {
            stand.Root.position = new Vector3(0.5f, 1f, 1f - GoblinPoseStand.Shape.Radius);
            ClimbState climb = new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ };

            stand.RunTicks(
                CLIMB_TICKS,
                (uint tick, ref GoblinPoseFrame frame) =>
                {
                    MoveRoot(stand, Vector3.up * CLIMB_SPEED);
                    StandAiming(stand, ref frame);
                    frame.IsGrounded = false;
                    frame.Climb = climb;
                },
                recording
            );
        }

        private static void PlayStagger(GoblinPoseStand stand, HumanoidPoseRecording recording)
        {
            stand.RunTicks(
                STAGGER_TICKS,
                (uint tick, ref GoblinPoseFrame frame) =>
                {
                    StandAiming(stand, ref frame);
                    frame.IsStaggered = true;
                    frame.Action = new CombatActionState { PhaseIndex = (byte)CombatActionPhase.Stagger };
                },
                recording
            );
            stand.RunTicks(RELEASE_TICKS, (uint tick, ref GoblinPoseFrame frame) => StandAiming(stand, ref frame), recording);
        }

        private static void Shoot(GoblinPoseStand stand, HumanoidPoseRecording recording, float3 aimPoint, float3 lookPoint, Vector3 velocity)
        {
            stand.RunTicks(SETTLE_TICKS, (uint tick, ref GoblinPoseFrame frame) => AimAt(stand, velocity, aimPoint, lookPoint, ref frame), recording);
            ShotScript shot = ShotScript.Starting(stand, stand.Tick + 1);
            stand.RunTicks(
                shot.Ticks,
                (uint tick, ref GoblinPoseFrame frame) =>
                {
                    AimAt(stand, velocity, aimPoint, lookPoint, ref frame);
                    frame.Action = shot.StateAt(tick);
                },
                recording
            );
            stand.RunTicks(RELEASE_TICKS, (uint tick, ref GoblinPoseFrame frame) => AimAt(stand, velocity, aimPoint, lookPoint, ref frame), recording);
        }

        private static void AimAt(GoblinPoseStand stand, Vector3 velocity, float3 aimPoint, float3 lookPoint, ref GoblinPoseFrame frame)
        {
            MoveRoot(stand, velocity);
            frame = default(GoblinPoseFrame);
            frame.IsGrounded = true;
            frame.AimPoint = aimPoint;
            frame.LookPoint = lookPoint;
        }

        /// <summary>Без цели прицел смотрит вперёд, как у <c>MobView</c>.</summary>
        private static void StandAiming(GoblinPoseStand stand, ref GoblinPoseFrame frame)
        {
            float3 ahead = (float3)stand.Root.position + new float3(0f, 1f, 0f) + (float3)stand.Root.forward * FAR_AIM;
            frame = default(GoblinPoseFrame);
            frame.IsGrounded = true;
            frame.AimPoint = ahead;
            frame.LookPoint = ahead;
        }

        private static void SwimAiming(GoblinPoseStand stand, Vector3 velocity, ref GoblinPoseFrame frame)
        {
            MoveRoot(stand, velocity);
            StandAiming(stand, ref frame);
            frame.IsGrounded = false;
            frame.IsSwimming = true;
        }

        private static void MoveRoot(GoblinPoseStand stand, Vector3 velocity)
        {
            stand.Root.position += velocity / 30f;
        }

        private readonly struct Scenario
        {
            public Scenario(string name, IWorld world, Action<GoblinPoseStand, HumanoidPoseRecording> play)
            {
                Name = name;
                World = world;
                Play = play;
            }

            public string Name { get; }

            public IWorld World { get; }

            public Action<GoblinPoseStand, HumanoidPoseRecording> Play { get; }
        }

        /// <summary>Выстрел гоблина: замах, выпуск и отход с границами фаз из определения.</summary>
        private sealed class ShotScript
        {
            private readonly uint _start;
            private readonly int _windup;
            private readonly int _active;
            private readonly int _recovery;

            private ShotScript(uint start, CombatActionDefinition shot)
            {
                _start = start;
                _windup = shot.WindupTicks;
                _active = shot.ActiveTicks;
                _recovery = shot.RecoveryTicks;
            }

            public int Ticks => _windup + _active + _recovery;

            public static ShotScript Starting(GoblinPoseStand stand, uint start)
            {
                return new ShotScript(start, stand.Combat.Definitions.ActionById(GoblinPoseStand.SHOT_ID));
            }

            public CombatActionState StateAt(uint tick)
            {
                uint activeStart = _start + (uint)_windup;
                uint recoveryStart = activeStart + (uint)_active;
                uint end = recoveryStart + (uint)_recovery;

                if (tick < activeStart)
                    return Phase(CombatActionPhase.Windup, _start, activeStart);

                if (tick < recoveryStart)
                    return Phase(CombatActionPhase.Active, activeStart, recoveryStart);

                return Phase(CombatActionPhase.Recovery, recoveryStart, end);
            }

            private CombatActionState Phase(CombatActionPhase phase, uint from, uint to)
            {
                return new CombatActionState
                {
                    ActionId = (ushort)CombatActionId.CreatureAttack,
                    DefinitionId = GoblinPoseStand.SHOT_ID,
                    PhaseIndex = (byte)phase,
                    PhaseStartedAtTick = from,
                    PhaseEndsAtTick = to,
                    ActionStartedAtTick = _start,
                    ActionInstanceId = _start
                };
            }
        }

        private sealed class FlatWorld : IWorld
        {
            public bool IsResident(int3 chunkCoordinate) => true;
            public BlockType GetBlock(int3 position) => position.y < 0 ? BlockType.Stone : BlockType.Air;
            public bool IsSolid(int3 position) => position.y < 0;
        }

        private sealed class WallWorld : IWorld
        {
            public bool IsResident(int3 chunkCoordinate) => true;
            public BlockType GetBlock(int3 position) => IsSolid(position) ? BlockType.Stone : BlockType.Air;
            public bool IsSolid(int3 position) => position.y < 0 || position.z == 1;
        }
    }
}
