using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    internal sealed class HumanoidPoseScenarios
    {
        private readonly MovementBody _simulationShape = new MovementBody
        {
            Radius = MovementTestWorld.CHARACTER_RADIUS,
            Height = MovementTestWorld.CHARACTER_HEIGHT,
            Speed = WALK_SPEED,
            JumpSpeed = JUMP_SPEED,
            StepHeight = STEP_HEIGHT,
        };
        private const ushort KATANA_WEAPON_ID = 1;
        private const ushort BOW_WEAPON_ID = 2;
        private const ushort KICK_ABILITY_ID = 1;
        private const ushort NO_ABILITY_ID = 0;
        private const int KATANA_STRIKES = 3;
        private const float WALK_SPEED = 4f;
        private const float JUMP_SPEED = 9f;

        private const float STEP_HEIGHT = 1f;

        private const float FULL_STAMINA = 100f;
        private const float BOW_PITCH = 0.45f;
        private const float AIM_ASIDE = 6f;
        private const float AIM_RISE = 5f;
        private const float AIM_DISTANCE = 14f;
        private const int BOW_HOLD_TICKS = 20;
        private const int SETTLE_TICKS = 10;
        private const int RELEASE_TICKS = 15;
        private const int IDLE_TICKS = 45;
        private const int RUN_TICKS = 45;
        private const bool IS_RUNNING = true;
        private const bool IS_WALKING = false;
        private const int STOP_TICKS = 30;
        private const int STEP_Z = 6;
        private const int JUMP_TICKS = 40;
        private const int RUN_UP_TICKS = 20;
        private const int SWIM_STILL_TICKS = 30;
        private const int SWIM_MOVING_TICKS = 45;
        private const float SWIM_SPEED = 2.5f;
        private const float SWIM_HEIGHT = 0.6f;
        private const int WATER_DEPTH = 2;
        private const int WATER_HALF_SIZE = 8;
        private const int WATER_LENGTH = 40;
        private const int WALL_Z = 2;
        private const int WALL_HALF_WIDTH = 4;
        private const int WALL_DEPTH = 40;
        private const int LEDGE_HEIGHT = 3;
        private const int TALL_WALL_HEIGHT = 25;
        private const int OVERHANG_HEIGHT = 4;
        private const int MANTLE_TICKS = 100;
        private const int OVERHANG_TICKS = 120;
        private const float GLIDE_HEIGHT = 30f;
        private const float GLIDE_SPEED = 12f;
        private const float GLIDE_SINK_SPEED = 1.5f;
        private const float GLIDE_PITCH = -0.15f;
        private const float GLIDE_MAX_BANK = 0.5f;
        private const int GLIDE_TICKS = 60;
        private const int GLIDE_CLOSED_TICKS = 15;
        private const int STAGGER_TICKS = 30;
        private const int DEATH_TICKS = 20;
        private const int HIT_TICKS = 30;
        private const int HIT_AT_TICK = 5;
        private const float HIT_STOP_SECONDS = 0.1f;
        private const float SWIM_SPEED_SHARE = 0.8f;
        private const int POOL_DEPTH = 4;
        private const int POOL_HALF_WIDTH = 5;
        private const int POOL_NEAR_Z = -6;
        private const int POOL_FAR_Z = 6;
        private const int BANK_HEIGHT = 2;
        private const int BANK_LENGTH = 30;
        private const float SWIMMER_START_Z = 3.5f;

        private const float FLOAT_DEPTH_SHARE = 0.7f;

        private const int SWIM_FLOAT_TICKS = 10;
        private const int SWIM_TO_BANK_TICKS = 20;
        private const int LEAP_OUT_TICKS = 70;
        private const int CLIMB_BEFORE_DEATH_TICKS = 45;
        private const float GLIDE_LOW_HEIGHT = 4f;
        private const int GLIDE_BEFORE_STAGGER_TICKS = 30;
        private const int STAGGER_FALL_TICKS = 15;
        private const int STAGGER_SEAT_TICKS = 30;

        private readonly float2 _forward = new float2(0f, 1f);
        private readonly Vector3 _hitDirection = new Vector3(0.6f, 0f, 0.8f);

        private readonly Scenario[] _scenarios;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public HumanoidPoseScenarios()
        {
            _projectileLaunchPoint = _testComposition.Get<ProjectileLaunchPoint>();
            _scenarios = new Scenario[]
            {
            new Scenario("Idle", PlayIdle),
            new Scenario("RunOverStepAndStop", (stand, world, watcher) => PlayOverStepAndStop(stand, world, watcher, IS_RUNNING)),
            new Scenario("WalkOverStepAndStop", (stand, world, watcher) => PlayOverStepAndStop(stand, world, watcher, IS_WALKING)),
            new Scenario("JumpInPlaceAndRunning", PlayJumpInPlaceAndRunning),
            new Scenario("KatanaCombo", PlayKatanaCombo),
            new Scenario("Kick", PlayKick),
            new Scenario("BowAimedUp", (stand, world, watcher) => PlayBow(stand, world, watcher, BOW_PITCH)),
            new Scenario("BowAimedDown", (stand, world, watcher) => PlayBow(stand, world, watcher, -BOW_PITCH)),
            new Scenario("BowAtPointAsideAndUp", PlayBowAtPointAsideAndUp),
            new Scenario("SwimInPlaceAndForward", PlaySwim),
            new Scenario("ClimbAndMantle", PlayClimbAndMantle),
            new Scenario("ClimbUnderOverhang", PlayClimbUnderOverhang),
            new Scenario("GlideWithBank", PlayGlide),
            new Scenario("StaggerThenDeath", PlayStaggerThenDeath),
            new Scenario("HitStopAndDamageLean", PlayHitStopAndDamageLean),
            new Scenario("SwimToBankAndMantle", PlaySwimToBankAndMantle),
            new Scenario("GlideIntoStaggerSeat", PlayGlideIntoStaggerSeat),
            new Scenario("DeathOnTheWall", PlayDeathOnTheWall)
        };
        }

        public IEnumerable<string> Names
        {
            get
            {
                foreach (Scenario scenario in _scenarios)
                    yield return scenario.Name;
            }
        }

        public HumanoidPoseRecording Record(string name)
        {
            HumanoidPoseRecording recording = new HumanoidPoseRecording();
            Play(name, recording);

            return recording;
        }

        public void Play(string name, IPoseFrameWatcher watcher)
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
                ScenarioNamed(name).Play(stand, world, watcher);
        }

        public void PlayWithBody(string name, IPoseFrameWatcher watcher)
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                stand.AssembleBody(stand.DefaultAppearance);
                ScenarioNamed(name).Play(stand, world, watcher);
            }
        }

        private Scenario ScenarioNamed(string name)
        {
            foreach (Scenario scenario in _scenarios)
            {
                if (scenario.Name == name)
                    return scenario;
            }

            throw new ArgumentException($"unknown scenario «{name}»");
        }

        private void PlayIdle(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            stand.RunTicks(IDLE_TICKS, StandStill, watcher);
        }

        private void PlayOverStepAndStop(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher, bool isRunning)
        {
            int ground = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, ground, STEP_Z), new int3(WALL_HALF_WIDTH, ground, WALL_DEPTH), BlockType.Stone);
            SimulatedBody body = new SimulatedBody(world, new GroundPositionFinder().At(0.5f, 0.5f), this, _simulationShape);

            if (isRunning)
                body.StartRunning();

            stand.RunTicks(RUN_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, _forward, false, ref input), watcher);
            stand.RunTicks(STOP_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, float2.zero, false, ref input), watcher);
        }

        private void PlayJumpInPlaceAndRunning(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            SimulatedBody body = new SimulatedBody(world, new GroundPositionFinder().At(0.5f, 0.5f), this, _simulationShape);
            uint inPlaceJumpTick = stand.Tick + SETTLE_TICKS;

            stand.RunTicks(SETTLE_TICKS + JUMP_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, float2.zero, tick == inPlaceJumpTick, ref input), watcher);

            uint runningJumpTick = stand.Tick + RUN_UP_TICKS;
            body.StartRunning();

            stand.RunTicks(RUN_UP_TICKS + JUMP_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, _forward, tick == runningJumpTick, ref input), watcher);
            stand.RunTicks(STOP_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, float2.zero, false, ref input), watcher);
        }

        private void PlayKatanaCombo(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            AbilitySlots noAbilities = default(AbilitySlots);
            List<ActionScript> strikes = new List<ActionScript>();
            uint start = stand.Tick + SETTLE_TICKS + 1;

            for (byte combo = 0; combo < KATANA_STRIKES; combo++)
            {
                ActionScript strike = new ActionScript(stand.Combat, KATANA_WEAPON_ID, noAbilities, CombatActionId.Katana, combo, start);
                strikes.Add(strike);
                start = strike.EndTick;
            }

            int ticks = (int)(start - stand.Tick) + RELEASE_TICKS;

            stand.RunTicks(
                ticks,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    ArmWith(KATANA_WEAPON_ID, noAbilities, ref input.Action);

                    foreach (ActionScript strike in strikes)
                        strike.WriteIfRunning(tick, ref input.Action);
                },
                watcher
            );
        }

        private void PlayKick(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            AbilitySlots abilities = new AbilitySlots(stand.Combat.Definitions, KICK_ABILITY_ID, NO_ABILITY_ID, NO_ABILITY_ID);
            uint start = stand.Tick + SETTLE_TICKS + 1;
            ActionScript kick = new ActionScript(
                stand.Combat,
                KATANA_WEAPON_ID,
                abilities,
                CombatActionId.Ability,
                AbilityRules.FIRST_SLOT,
                start
            );
            int ticks = (int)(kick.EndTick - stand.Tick) + RELEASE_TICKS;

            stand.RunTicks(
                ticks,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    ArmWith(KATANA_WEAPON_ID, abilities, ref input.Action);
                    kick.WriteIfRunning(tick, ref input.Action);
                },
                watcher
            );
        }

        private void PlayBow(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher, float pitch)
        {
            AbilitySlots noAbilities = default(AbilitySlots);
            ActionScript shot = new ActionScript(stand.Combat, BOW_WEAPON_ID, BOW_HOLD_TICKS, stand.Tick + SETTLE_TICKS + 1);
            int ticks = (int)(shot.EndTick - stand.Tick) + RELEASE_TICKS;

            stand.RunTicks(
                ticks,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    ArmWith(BOW_WEAPON_ID, noAbilities, ref input.Action);
                    input.Look = new float2(0f, pitch);
                    shot.WriteIfRunning(tick, ref input.Action);
                },
                watcher
            );
        }

        private void PlayBowAtPointAsideAndUp(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            AbilitySlots noAbilities = default(AbilitySlots);
            CombatActionDefinition shotAction = stand.Combat.Definitions.BowWeaponById(BOW_WEAPON_ID).Shot;
            ProjectileDefinition arrow = ChargedShotProjectileOf(shotAction);
            ActionScript shot = new ActionScript(stand.Combat, BOW_WEAPON_ID, BOW_HOLD_TICKS, stand.Tick + SETTLE_TICKS + 1);
            int ticks = (int)(shot.EndTick - stand.Tick) + RELEASE_TICKS;
            float3 chest = _projectileLaunchPoint.AtChestOf(new GroundPositionFinder().At(0.5f, 0.5f), _simulationShape.Height);
            float3 aimPoint = chest + new float3(AIM_ASIDE, AIM_RISE, AIM_DISTANCE);

            stand.RunTicks(
                ticks,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    ArmWith(BOW_WEAPON_ID, noAbilities, ref input.Action);
                    shot.WriteIfRunning(tick, ref input.Action);
                    input.HasBowAim = input.Action.HasVisibleAction;
                    input.BowAimPoint = aimPoint;
                    input.BowProjectile = arrow;
                },
                watcher
            );
        }

        private ProjectileDefinition ChargedShotProjectileOf(CombatActionDefinition shotAction)
        {
            foreach (ActionInstructionData instruction in shotAction.Instructions)
            {
                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (effect is ChargedShotCombatEffectData shot)
                        return shot.Projectile;
                }
            }

            throw new InvalidOperationException("bow shot has no loaded projectile");
        }

        private void PlaySwim(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            int surface = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            world.PlaceBlocksInBox(
                new int3(-WATER_HALF_SIZE, surface, -WATER_HALF_SIZE),
                new int3(WATER_HALF_SIZE, surface + WATER_DEPTH - 1, WATER_LENGTH),
                BlockType.Water
            );
            Vector3 start = (Vector3)new GroundPositionFinder().At(0.5f, 0.5f) + Vector3.up * SWIM_HEIGHT;
            int movingTick = 0;

            stand.RunTicks(SWIM_STILL_TICKS, (uint tick, ref HumanoidPoseInput input) => Swim(start, ref input), watcher);
            stand.RunTicks(
                SWIM_MOVING_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    movingTick++;
                    Vector3 position = start + Vector3.forward * (SWIM_SPEED * movingTick / SimulationTime.TICK_RATE);
                    Swim(position, ref input);
                },
                watcher
            );
        }

        private void PlayClimbAndMantle(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            PlayClimb(stand, world, watcher, LEDGE_HEIGHT, false, MANTLE_TICKS);
        }

        private void PlayClimbUnderOverhang(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            PlayClimb(stand, world, watcher, TALL_WALL_HEIGHT, true, OVERHANG_TICKS);
        }

        private void PlayClimb(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher, int wallHeight, bool hasOverhang, int ticks)
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            world.PlaceBlocksInBox(
                new int3(-WALL_HALF_WIDTH, bottom, WALL_Z),
                new int3(WALL_HALF_WIDTH, bottom + wallHeight - 1, WALL_Z + WALL_DEPTH),
                BlockType.Stone
            );

            if (hasOverhang)
            {
                int layer = bottom + OVERHANG_HEIGHT;
                world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, layer, WALL_Z - 1), new int3(WALL_HALF_WIDTH, layer, WALL_Z - 1), BlockType.Stone);
            }

            ClimbSettings climb = ScriptableObject.CreateInstance<ClimbSettings>();

            try
            {
                world.MovementSettings.ApplyClimbForAuthoring(climb);
                SimulatedBody body = new SimulatedBody(world, new GroundPositionFinder().At(0.5f, 0.5f), this, _simulationShape);

                stand.RunTicks(ticks, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, _forward, true, ref input), watcher);
            }
            finally
            {
                Object.DestroyImmediate(climb);
            }
        }

        private void PlaySwimToBankAndMantle(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            int surface = MovementTestWorld.FLAT_SURFACE_HEIGHT;
            int poolBottom = surface - POOL_DEPTH + 1;
            world.PlaceBlocksInBox(
                new int3(-POOL_HALF_WIDTH, poolBottom, POOL_NEAR_Z),
                new int3(POOL_HALF_WIDTH, surface, POOL_FAR_Z),
                BlockType.Water
            );
            world.PlaceBlocksInBox(
                new int3(-POOL_HALF_WIDTH, surface + 1, POOL_FAR_Z + 1),
                new int3(POOL_HALF_WIDTH, surface + BANK_HEIGHT, POOL_FAR_Z + BANK_LENGTH),
                BlockType.Stone
            );

            float floatingFeet = MovementTestWorld.GROUND_HEIGHT - MovementTestWorld.CHARACTER_HEIGHT * FLOAT_DEPTH_SHARE;
            float3 start = new float3(0.5f, floatingFeet, SWIMMER_START_Z);

            RunWithClimbAndSwim(
                world,
                () =>
                {
                    SimulatedBody body = new SimulatedBody(world, start, this, _simulationShape);

                    stand.RunTicks(SWIM_FLOAT_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, float2.zero, false, ref input), watcher);
                    stand.RunTicks(SWIM_TO_BANK_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, _forward, false, ref input), watcher);
                    stand.RunTicks(LEAP_OUT_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, _forward, true, ref input), watcher);
                    stand.RunTicks(SETTLE_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, float2.zero, false, ref input), watcher);
                }
            );
        }

        private void PlayGlideIntoStaggerSeat(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            Vector3 ground = (Vector3)new GroundPositionFinder().At(0.5f, 0.5f);
            Vector3 start = ground + Vector3.up * GLIDE_LOW_HEIGHT;
            Vector3 position = start;
            int glideTick = 0;
            int fallTick = 0;

            stand.RunTicks(
                GLIDE_BEFORE_STAGGER_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    glideTick++;
                    float seconds = glideTick / (float)SimulationTime.TICK_RATE;
                    position = start + new Vector3(0f, -GLIDE_SINK_SPEED * seconds, GLIDE_SPEED * seconds);

                    StandStill(tick, ref input);
                    input.IsGrounded = false;
                    input.RootPosition = position;
                    input.Glide = new GlideState { IsOpen = true, Pitch = GLIDE_PITCH, Speed = GLIDE_SPEED };
                },
                watcher
            );

            Vector3 fallFrom = position;
            Vector3 landing = new Vector3(fallFrom.x, ground.y, fallFrom.z);

            stand.RunTicks(
                STAGGER_FALL_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    fallTick++;
                    StandStill(tick, ref input);
                    input.IsGrounded = false;
                    input.IsStaggered = true;
                    input.RootPosition = Vector3.Lerp(fallFrom, landing, fallTick / (float)STAGGER_FALL_TICKS);
                },
                watcher
            );
            stand.RunTicks(
                STAGGER_SEAT_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    input.IsStaggered = true;
                    input.RootPosition = landing;
                },
                watcher
            );
        }

        private void PlayDeathOnTheWall(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            world.PlaceBlocksInBox(
                new int3(-WALL_HALF_WIDTH, bottom, WALL_Z),
                new int3(WALL_HALF_WIDTH, bottom + TALL_WALL_HEIGHT - 1, WALL_Z + WALL_DEPTH),
                BlockType.Stone
            );

            RunWithClimbAndSwim(
                world,
                () =>
                {
                    SimulatedBody body = new SimulatedBody(world, new GroundPositionFinder().At(0.5f, 0.5f), this, _simulationShape);

                    stand.RunTicks(CLIMB_BEFORE_DEATH_TICKS, (uint tick, ref HumanoidPoseInput input) => body.Step(tick, _forward, true, ref input), watcher);
                    stand.RunTicks(
                        DEATH_TICKS,
                        (uint tick, ref HumanoidPoseInput input) =>
                        {
                            body.Hold(tick, ref input);
                            input.IsDead = true;
                        },
                        watcher
                    );
                }
            );
        }

        private void RunWithClimbAndSwim(MovementTestWorld world, Action play)
        {
            ClimbSettings climb = ScriptableObject.CreateInstance<ClimbSettings>();
            SwimSettings swim = ScriptableObject.CreateInstance<SwimSettings>();

            try
            {
                world.MovementSettings.ApplyClimbForAuthoring(climb);
                world.MovementSettings.ApplySwimForAuthoring(swim);
                play();
            }
            finally
            {
                Object.DestroyImmediate(climb);
                Object.DestroyImmediate(swim);
            }
        }

        private void PlayGlide(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            Vector3 start = (Vector3)new GroundPositionFinder().At(0.5f, 0.5f) + Vector3.up * GLIDE_HEIGHT;
            int glideTick = 0;

            stand.RunTicks(
                GLIDE_TICKS + GLIDE_CLOSED_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    glideTick++;
                    float seconds = glideTick / (float)SimulationTime.TICK_RATE;
                    float bankShare = math.min(glideTick, GLIDE_TICKS) / (float)GLIDE_TICKS;

                    StandStill(tick, ref input);
                    input.IsGrounded = false;
                    input.RootPosition = start + new Vector3(0f, -GLIDE_SINK_SPEED * seconds, GLIDE_SPEED * seconds);
                    input.Glide = new GlideState
                    {
                        IsOpen = glideTick <= GLIDE_TICKS,
                        Pitch = GLIDE_PITCH,
                        Bank = GLIDE_MAX_BANK * bankShare,
                        Speed = GLIDE_SPEED
                    };
                },
                watcher
            );
        }

        private void PlayStaggerThenDeath(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            AbilitySlots noAbilities = default(AbilitySlots);

            stand.RunTicks(
                STAGGER_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    ArmWith(KATANA_WEAPON_ID, noAbilities, ref input.Action);
                    input.Action.State.PhaseIndex = (byte)CombatActionPhase.Stagger;
                    input.IsStaggered = true;
                },
                watcher
            );
            stand.RunTicks(
                SETTLE_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    ArmWith(KATANA_WEAPON_ID, noAbilities, ref input.Action);
                },
                watcher
            );
            stand.RunTicks(
                DEATH_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    StandStill(tick, ref input);
                    ArmWith(KATANA_WEAPON_ID, noAbilities, ref input.Action);
                    input.IsDead = true;
                },
                watcher
            );
        }

        private void PlayHitStopAndDamageLean(HumanoidPoseStand stand, MovementTestWorld world, IPoseFrameWatcher watcher)
        {
            AbilitySlots noAbilities = default(AbilitySlots);
            CombatFeedbackSettings feedback = new CombatFeedbackSettings();
            int hitTick = 0;

            stand.RunTicks(
                HIT_TICKS,
                (uint tick, ref HumanoidPoseInput input) =>
                {
                    hitTick++;
                    StandStill(tick, ref input);
                    ArmWith(KATANA_WEAPON_ID, noAbilities, ref input.Action);

                    if (hitTick != HIT_AT_TICK)
                        return;

                    stand.Pose.HitReaction.StartWithFlash(_hitDirection, stand.Now, feedback);
                    stand.Pose.HitReaction.ApplyHitStop(stand.Now, HIT_STOP_SECONDS);
                },
                watcher
            );
        }

        private void StandStill(uint tick, ref HumanoidPoseInput input)
        {
            input.RootPosition = new GroundPositionFinder().At(0.5f, 0.5f);
            input.RootRotation = Quaternion.identity;
            input.Look = float2.zero;
            input.IsGrounded = true;
            input.IsSwimming = false;
            input.Climb = default(ClimbState);
            input.Glide = default(GlideState);
            input.Shape = _simulationShape;
            input.IsStaggered = false;
            input.IsDead = false;
            input.Action = default(HumanoidActionInput);
            input.HasBowAim = false;
            input.BowAimPoint = float3.zero;
            input.BowProjectile = null;
        }

        private void Swim(Vector3 position, ref HumanoidPoseInput input)
        {
            StandStill(0u, ref input);
            input.RootPosition = position;
            input.IsGrounded = false;
            input.IsSwimming = true;
        }

        private void ArmWith(ushort weaponId, AbilitySlots abilities, ref HumanoidActionInput action)
        {
            action.IsCombatMode = true;
            action.EquippedWeaponId = weaponId;
            action.Abilities = abilities;
        }

        private readonly struct Scenario
        {
            public Scenario(string name, Action<HumanoidPoseStand, MovementTestWorld, IPoseFrameWatcher> play)
            {
                Name = name;
                Play = play;
            }

            public string Name { get; }

            public Action<HumanoidPoseStand, MovementTestWorld, IPoseFrameWatcher> Play { get; }
        }

        private sealed class SimulatedBody
        {
            private readonly MovementBody _shape;
            private readonly HumanoidPoseScenarios _scenarios;

            private readonly MovementTestWorld _world;

            private PlayerSimulationState _state;
            private PlayerInputButtons _heldButtons;
            private readonly PlayerSimulationStep _playerSimulationStep;
            private readonly AuthoringComposition _testComposition = new AuthoringComposition();
            public SimulatedBody(MovementTestWorld world, float3 feet, HumanoidPoseScenarios scenarios, MovementBody shape)
            {
                _scenarios = scenarios;
                _shape = shape;
                _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
                _world = world;
                _state = new PlayerSimulationState
                {
                    Movement = new MovementState
                    {
                        Position = feet,
                        Rotation = quaternion.identity,
                        IsGrounded = true
                    },
                    Stats = { SwimSpeedShare = SWIM_SPEED_SHARE },
                    Stamina = { Current = FULL_STAMINA },
                };
            }

            public void StartRunning()
            {
                _heldButtons = PlayerInputButtons.Run;
            }

            public void Step(uint tick, float2 moveAxis, bool isJumpRequested, ref HumanoidPoseInput input)
            {
                InputCommand command = new InputCommand(tick, moveAxis, 0f, 0f, isJumpRequested, _heldButtons, PlayerInputButtons.None, byte.MinValue, 0);
                _state = _playerSimulationStep.Execute(
                    _state,
                    command, _shape,
                    _world,
                    _world.MovementSettings,
                    new PlayerCombatContent(new DodgeDefinition())
                );

                WriteState(tick, ref input);
            }

            public void Hold(uint tick, ref HumanoidPoseInput input)
            {
                WriteState(tick, ref input);
            }

            private void WriteState(uint tick, ref HumanoidPoseInput input)
            {
                _scenarios.StandStill(tick, ref input);
                input.RootPosition = _state.Movement.Position;
                input.RootRotation = _state.Movement.Rotation;
                input.IsGrounded = _state.Movement.IsGrounded;
                input.IsSwimming = _state.Movement.IsSwimming;
                input.IsRunning = _state.Movement.IsRunning;
                input.Climb = _state.Climb;
                input.Glide = _state.Glide;
            }
        }

        private sealed class ActionScript
        {
            private readonly ushort _actionId;
            private readonly byte _comboIndex;
            private readonly uint _startTick;
            private readonly List<CombatActionPhase> _phases = new List<CombatActionPhase>();
            private readonly List<int> _phaseTicks = new List<int>();

            private readonly AuthoringComposition _testComposition = new AuthoringComposition();
            private ActionScript(ushort actionId, byte comboIndex, uint startTick)
            {
                _actionId = actionId;
                _comboIndex = comboIndex;
                _startTick = startTick;
                EndTick = startTick;
            }

            public ActionScript(
                CombatCatalog combat,
                ushort weaponId,
                AbilitySlots abilities,
                CombatActionId kind,
                byte comboIndex,
                uint startTick
            ) : this((ushort)kind, comboIndex, startTick
            )
            {
                VisibleCombatAction probe = new VisibleCombatAction((ushort)kind, comboIndex, 0u, 0u, false);

                if (new AuthoringComposition().Get<VisibleActionDefinitionFinder>().TryFind(combat, weaponId, abilities, probe, out CombatActionDefinition definition) == false)
                    throw new InvalidOperationException($"missing definition {kind} #{comboIndex}");

                AddPhase(CombatActionPhase.Windup, definition.WindupTicks);
                AddPhase(CombatActionPhase.Active, definition.ActiveTicks);
                AddPhase(CombatActionPhase.Recovery, definition.RecoveryTicks);
                AddPhase(CombatActionPhase.Finish, definition.FinishTicks);
            }

            public ActionScript(CombatCatalog combat, ushort weaponId, int holdTicks, uint startTick) : this((ushort)CombatActionId.Bow, 0, startTick)
            {
                CombatActionDefinition shot = combat.Definitions.BowWeaponById(weaponId).Shot;
                AddPhase(CombatActionPhase.Draw, new AuthoringComposition().Get<ActionInputRules>().ChargeOf(shot).MaxChargeTicks);
                AddPhase(CombatActionPhase.Hold, holdTicks);
                AddPhase(CombatActionPhase.Release, shot.ActiveTicks);
                AddPhase(CombatActionPhase.Recovery, shot.RecoveryTicks);
            }

            public uint EndTick { get; private set;
            }

            public void WriteIfRunning(uint tick, ref HumanoidActionInput action)
            {
                uint phaseStart = _startTick;

                for (int index = 0; index < _phases.Count; index++)
                {
                    uint phaseEnd = phaseStart + (uint)_phaseTicks[index];
                    bool isInPhase = tick >= phaseStart && tick < phaseEnd;

                    if (isInPhase)
                    {
                        Write(_phases[index], phaseStart, phaseEnd, ref action);

                        return;
                    }

                    phaseStart = phaseEnd;
                }
            }

            private void AddPhase(CombatActionPhase phase, int ticks)
            {
                if (ticks <= 0)
                    return;

                _phases.Add(phase);
                _phaseTicks.Add(ticks);
                EndTick += (uint)ticks;
            }

            private void Write(CombatActionPhase phase, uint phaseStart, uint phaseEnd, ref HumanoidActionInput action)
            {
                uint instanceId = _startTick;
                action.HasVisibleAction = true;
                action.VisibleAction = new VisibleCombatAction(
                    _actionId,
                    _comboIndex,
                    instanceId,
                    _startTick,
                    true,
                    (byte)phase,
                    phaseStart,
                    phaseEnd
                );
                action.State = new CombatActionState
                {
                    ActionId = _actionId,
                    PhaseIndex = (byte)phase,
                    PhaseStartedAtTick = phaseStart,
                    PhaseEndsAtTick = phaseEnd,
                    ActionStartedAtTick = _startTick,
                    ActionInstanceId = instanceId,
                    ComboIndex = _comboIndex
                };
            }
        }
    }
}
