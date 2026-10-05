using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Navigation;
using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering.Systems
{
    /// <summary>Ведёт существо к точке, которую выбрало поведение: просит путь, идёт по его точкам, прыгает, тормозит у цели.</summary>
    /// <remarks>
    /// Единственный владелец <c>Direction</c> существа и флага <c>MobArrived</c>. Длина направления меньше
    /// единицы — доля скорости: движение умножает её на <c>MoveSpeed</c>. Доля набирается разгоном вида и спадает
    /// за дистанцию торможения; дошедшее существо трогается снова, только когда цель ушла дальше зазора, —
    /// всё это перенесено с отладочного водителя, без которого существо дёргалось у медленной цели.
    /// Путь просится заново, когда цель отошла от конца пути, существо застряло или пути ещё нет, —
    /// но не чаще заданного: поиск пути — самое дорогое, что делает существо.
    /// Стоит после поиска путей: путь, найденный в этом тике, ведёт существо уже сейчас.
    /// </remarks>
    public sealed class SteerMobsAlongPathsSystem : IteratingSystem
    {
        /// <summary>Ближе этого по горизонтали точка пути считается пройденной, метры.</summary>
        private const float WAYPOINT_REACH = 0.35f;

        /// <summary>Насколько ближе к точке отрыва существо прыгает, метры: ступни в середине клетки перед разрывом.</summary>
        private const float TAKEOFF_REACH = 0.4f;

        /// <summary>
        /// Разница высот, при которой наземное существо ещё «на уровне» точки или цели: меньше ступени-уступа в блок
        /// с запасом. Было 2 м — и волк под игроком на уступе в 2 блока считал себя пришедшим и не прыгал (отзыв 2026-10-05).
        /// </summary>
        private const float GROUND_LEVEL_HEIGHT = 0.9f;

        /// <summary>
        /// Летающий меряет точки и цель только по горизонтали: высоту он держит постоянной от места появления
        /// (высота над рельефом — шаг 10 M7), и над низиной точки пути лежат глубоко под ним. С допуском 2.5 м мышь
        /// их не засчитывала и вертелась над точкой (отзыв 2026-10-05).
        /// </summary>
        private const float FLYING_LEVEL_HEIGHT = float.PositiveInfinity;

        /// <summary>Доля скорости, которая остаётся у самой цели: без неё существо подползало бы вечно.</summary>
        private const float ARRIVAL_MIN_SHARE = 0.15f;

        private const int FIRST_STEP = 1;

        private readonly GameContext _game;
        private readonly MobSettings _settings;

        public SteerMobsAlongPathsSystem(Contexts contexts, MobSettings settings)
            : base(contexts.game, GameMatcher.AllOf(
                    GameMatcher.Mob,
                    GameMatcher.MobSpeciesId,
                    GameMatcher.MobSteering,
                    GameMatcher.Position,
                    GameMatcher.Rotation,
                    GameMatcher.Direction,
                    GameMatcher.MoveSpeed
                )
                .NoneOf(GameMatcher.Dead)
            )
        {
            _game = contexts.game;
            _settings = settings;
        }

        protected override void Execute(GameEntity mob)
        {
            MobSpeciesDefinition species = _settings.SpeciesById(mob.mobSpeciesId.Value);

            if (species == null)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            MobSteeringComponent steering = mob.mobSteering;
            Steer(mob, species, tick, ref steering, out float3 heading, out float wantedShare);

            float speedChange = species.Acceleration / math.max(mob.moveSpeed.Value, math.EPSILON) * SimulationTime.TICK_DELTA;
            bool hasHeading = math.lengthsq(heading) > math.EPSILON;

            // Без направления существо стоит: остаток разгона иначе бросил бы его с места рывком при следующем старте.
            steering.SpeedShare = hasHeading ? MovedTowards(steering.SpeedShare, wantedShare, speedChange) : 0f;

            float alignedShare = steering.SpeedShare * AlignedShareOf(mob, heading, species.TurningSpeedShare);
            mob.ReplaceDirection(heading * alignedShare);
            mob.ReplaceMobSteering(
                steering.SpeedShare,
                steering.WaypointIndex,
                steering.PathFoundAtTick,
                steering.LastRequestTick,
                steering.ProgressPosition,
                steering.ProgressTick
            );
        }

        /// <summary>Куда смотреть и какую долю скорости хотеть в этом тике.</summary>
        private void Steer(
            GameEntity mob,
            MobSpeciesDefinition species,
            uint tick,
            ref MobSteeringComponent steering,
            out float3 heading,
            out float wantedShare
        )
        {
            heading = float3.zero;
            wantedShare = 0f;

            if (mob.hasMobMoveGoal == false)
            {
                mob.isMobArrived = false;
                ResetProgress(mob, tick, ref steering);

                return;
            }

            MobMoveGoalComponent goal = mob.mobMoveGoal;
            float3 position = mob.position.Value;
            float distanceToGoal = math.length(Flat(goal.Point - position));
            float stopDistance = mob.isMobArrived ? goal.StopDistance + species.RestartMargin : goal.StopDistance;
            float levelHeight = LevelHeightOf(mob);

            // В прыжке не «пришёл»: на взлёте к уступу волк оказывался на уровне цели, останавливался в воздухе,
            // падал обратно и прыгал снова — «подлетал» раз за разом (отзыв 2026-10-05).
            bool isStanding = mob.isGrounded || mob.isSwimming || mob.hasFlight;
            bool isAtGoal = isStanding && distanceToGoal <= stopDistance && math.abs(goal.Point.y - position.y) <= levelHeight;

            if (isAtGoal)
            {
                mob.isMobArrived = true;
                ResetProgress(mob, tick, ref steering);

                return;
            }

            mob.isMobArrived = false;
            RequestPathIfNeeded(mob, goal, tick, ref steering);

            if (TryHeadingAlongPath(mob, goal, tick, ref steering, out heading) == false)
                return;

            float brakingShare = math.saturate((distanceToGoal - goal.StopDistance) / math.max(species.BrakingDistance, math.EPSILON));
            wantedShare = goal.SpeedShare * math.max(brakingShare, ARRIVAL_MIN_SHARE);
        }

        /// <summary>Направление к следующей точке пути; пути нет или он кончился, не дойдя, — стоять.</summary>
        private bool TryHeadingAlongPath(
            GameEntity mob,
            MobMoveGoalComponent goal,
            uint tick,
            ref MobSteeringComponent steering,
            out float3 heading
        )
        {
            heading = float3.zero;

            if (mob.hasPath == false || mob.path.Waypoints == null || mob.path.Waypoints.Length == 0)
                return false;

            PathComponent path = mob.path;

            if (path.FoundAtTick != steering.PathFoundAtTick)
            {
                steering.PathFoundAtTick = path.FoundAtTick;
                steering.WaypointIndex = FIRST_STEP;
            }

            float3 position = mob.position.Value;
            steering.WaypointIndex = PassedWaypointsFrom(path.Waypoints, steering.WaypointIndex, position, LevelHeightOf(mob));

            if (steering.WaypointIndex >= path.Waypoints.Length)
            {
                // Пути до самой цели нет — ближе подойти нельзя, и стоящий у края не застрял: искать заново незачем,
                // пока цель не сдвинется. Путь есть — последний отрезок прямо к цели, она могла сдвинуться.
                if (path.ReachesGoal == false)
                {
                    mob.isMobArrived = true;
                    ResetProgress(mob, tick, ref steering);

                    return false;
                }

                float3 towardsGoal = Flat(goal.Point - position);

                // Цель в воздухе путь опускает до земли под ней: стоящий под ней по горизонтали уже пришёл,
                // иначе он ждал бы той же высоты вечно.
                if (math.length(towardsGoal) <= goal.StopDistance)
                {
                    mob.isMobArrived = true;
                    ResetProgress(mob, tick, ref steering);

                    return false;
                }

                heading = math.normalizesafe(towardsGoal);

                return true;
            }

            PathWaypoint next = path.Waypoints[steering.WaypointIndex];
            heading = math.normalizesafe(Flat(next.Feet - position));
            JumpIfAtTakeoff(mob, path.Waypoints, steering.WaypointIndex);

            return true;
        }

        /// <remarks>
        /// Точка пройдена, если ступни рядом с ней, или если существо уже за ней по ходу отрезка: на повороте
        /// разгон проносит его мимо, и без этого оно возвращалось бы к точке за спиной.
        /// </remarks>
        private static int PassedWaypointsFrom(PathWaypoint[] waypoints, int index, float3 position, float levelHeight)
        {
            while (index < waypoints.Length)
            {
                float3 feet = waypoints[index].Feet;
                bool isLevel = math.abs(feet.y - position.y) <= levelHeight;
                bool isNear = math.length(Flat(feet - position)) <= WAYPOINT_REACH;
                bool isBehind = waypoints[index].Move == PathMove.Walk && IsPast(waypoints, index, position);

                if (isLevel == false || (isNear == false && isBehind == false))
                    break;

                index++;
            }

            return index;
        }

        private static bool IsPast(PathWaypoint[] waypoints, int index, float3 position)
        {
            float3 segment = Flat(waypoints[index].Feet - waypoints[index - 1].Feet);
            float3 beyond = Flat(position - waypoints[index].Feet);

            return math.dot(segment, beyond) > 0f;
        }

        /// <remarks>
        /// Прыжок — из середины клетки перед разрывом или уступом: с неё путь мерил дальность и высоту, с неё их
        /// проверяют тесты прыжка.
        /// </remarks>
        private static void JumpIfAtTakeoff(GameEntity mob, PathWaypoint[] waypoints, int index)
        {
            PathMove move = waypoints[index].Move;
            bool isJumpAhead = (move == PathMove.Jump || move == PathMove.JumpUp) && index > 0;

            if (isJumpAhead == false || mob.isGrounded == false)
                return;

            float distanceToTakeoff = math.length(Flat(waypoints[index - 1].Feet - mob.position.Value));

            if (distanceToTakeoff <= TAKEOFF_REACH)
                mob.isJumpSelfRequest = true;
        }

        /// <summary>Просит путь, если его нет, цель ушла от конца пути или существо застряло, — но не чаще периода.</summary>
        private void RequestPathIfNeeded(GameEntity mob, MobMoveGoalComponent goal, uint tick, ref MobSteeringComponent steering)
        {
            if (mob.hasFindPathSelfRequest || mob.hasPathAgent == false)
                return;

            bool hasPath = mob.hasPath;
            bool isPathStale = hasPath && math.distance(mob.path.Goal, goal.Point) > _settings.RepathDistance;
            bool isStuck = IsStuck(mob, tick, ref steering);
            bool isWaitOver = tick - steering.LastRequestTick >= (uint)_settings.RepathTicks;
            bool needsPath = hasPath == false || ((isPathStale || isStuck) && isWaitOver);

            if (needsPath == false)
                return;

            mob.AddFindPathSelfRequest(goal.Point, tick);
            steering.LastRequestTick = tick;
        }

        /// <remarks>Застрявшее — то, что хочет идти, но за срок почти не сдвинулось. Отметка продвижения обновляется по сроку.</remarks>
        private bool IsStuck(GameEntity mob, uint tick, ref MobSteeringComponent steering)
        {
            if (tick - steering.ProgressTick < (uint)_settings.StuckTicks)
                return false;

            float3 position = mob.position.Value;
            bool hasMoved = math.distance(position, steering.ProgressPosition) >= _settings.StuckDistance;
            steering.ProgressPosition = position;
            steering.ProgressTick = tick;

            return hasMoved == false;
        }

        private static void ResetProgress(GameEntity mob, uint tick, ref MobSteeringComponent steering)
        {
            steering.ProgressPosition = mob.position.Value;
            steering.ProgressTick = tick;
        }

        /// <summary>Доля скорости при взгляде под углом к нужному направлению: косинус угла, но не меньше остатка на разворот.</summary>
        /// <remarks>Существо, которому надо назад, почти стоит и разворачивается на месте, а не описывает петлю.</remarks>
        private static float AlignedShareOf(GameEntity mob, float3 heading, float turningShare)
        {
            if (math.lengthsq(heading) <= math.EPSILON)
                return 0f;

            float3 forward = Flat(math.mul(mob.rotation.Value, math.forward()));
            float alignment = math.dot(math.normalizesafe(forward), heading);

            return math.max(alignment, turningShare);
        }

        private static float LevelHeightOf(GameEntity mob)
        {
            return mob.hasFlight ? FLYING_LEVEL_HEIGHT : GROUND_LEVEL_HEIGHT;
        }

        private static float MovedTowards(float current, float wanted, float maxChange)
        {
            return current + math.clamp(wanted - current, -maxChange, maxChange);
        }

        private static float3 Flat(float3 vector)
        {
            return new float3(vector.x, 0f, vector.z);
        }
    }
}
