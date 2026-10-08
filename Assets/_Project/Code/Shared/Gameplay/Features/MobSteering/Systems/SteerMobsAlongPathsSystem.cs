using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Navigation;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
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
        private const float PARTIAL_FLIGHT_END_REACH = 0.01f;

        /// <summary>Насколько ближе к точке отрыва существо прыгает, метры: ступни в середине клетки перед разрывом.</summary>
        private const float TAKEOFF_REACH = 0.4f;

        /// <summary>
        /// Разница высот, при которой наземное существо ещё «на уровне» точки или цели: меньше ступени-уступа в блок
        /// с запасом. Было 2 м — и волк под игроком на уступе в 2 блока считал себя пришедшим и не прыгал (отзыв 2026-10-05).
        /// </summary>
        private const float GROUND_LEVEL_HEIGHT = 0.9f;

        /// <summary>
        /// Старый явный запрос фиксированной высоты использует точки наземного fallback только по XZ.
        /// Воздушные точки PathMove.Fly всегда требуют своей высоты.
        /// </summary>
        private const float FLYING_LEVEL_HEIGHT = float.PositiveInfinity;

        /// <summary>Доля скорости, которая остаётся у самой цели: без неё существо подползало бы вечно.</summary>
        private const float ARRIVAL_MIN_SHARE = 0.15f;

        /// <summary>Насколько вперёд проверяется прямая к следующей точке, метры: угол, о который цепляется тело, — у самого тела.</summary>
        private const float WAY_CHECK_DISTANCE = 1f;

        /// <summary>Шаг проверки прямой, метры: мельче, чем угол блока успел бы проскочить между коробками.</summary>
        private const float WAY_CHECK_STEP = 0.1f;

        private const int FIRST_STEP = 1;
        private const float FULL_SPEED_SHARE = 1f;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly MobSettings _settings;

        public SteerMobsAlongPathsSystem(Contexts contexts, IWorld world, MobSettings settings)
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
            _world = world;
            _settings = settings;
        }

        protected override void Execute(GameEntity mob)
        {
            bool isClimbing = mob.hasClimb && mob.climb.Value.Mode != ClimbMode.None;

            if (isClimbing)
                return;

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
            bool hasSeparateLook = mob.hasMobLookGoal && mob.mobLookGoal.WhileMoving && mob.hasMobMoveGoal;

            if (hasSeparateLook)
                steering.SpeedShare = math.min(steering.SpeedShare, mob.mobMoveGoal.SpeedShare);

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
            float levelHeight = LevelHeightOf(mob, species);
            float goalHeight = GoalHeightOf(mob, species, goal.Point);

            // В прыжке не «пришёл»: на взлёте к уступу волк оказывался на уровне цели, останавливался в воздухе,
            // падал обратно и прыгал снова — «подлетал» раз за разом (отзыв 2026-10-05).
            bool isStanding = mob.isGrounded || mob.isSwimming || mob.hasFlight;
            // Частичная высота ещё не цель дома: ранний «пришёл» выключал следующий запрос и оставлял тело наверху.
            // До первого воздушного пути текущая TargetHeight тоже не доказывает высоту новой цели.
            bool canFinishFlight = mob.hasFlight == false || (mob.hasPath && mob.path.Failure != PathFailure.NodeLimit);
            bool isAtGoal = isStanding && canFinishFlight && distanceToGoal <= stopDistance && math.abs(goalHeight - position.y) <= levelHeight;

            if (isAtGoal)
            {
                mob.isMobArrived = true;
                ResetProgress(mob, tick, ref steering);

                return;
            }

            mob.isMobArrived = false;
            RequestPathIfNeeded(mob, species, goal, tick, ref steering);

            if (TryHeadingAlongPath(mob, species, goal, tick, ref steering, out heading, out bool needsRunUp) == false)
                return;

            // Цель на уступе бывает ближе дистанции торможения: волк прыгал на 15% скорости, не долетал до верха
            // и прыгал снова (отзыв 2026-10-05). Прыжку нужен разбег.
            float brakingShare = math.saturate((distanceToGoal - goal.StopDistance) / math.max(species.BrakingDistance, math.EPSILON));
            float goalShare = needsRunUp ? 1f : math.max(brakingShare, ARRIVAL_MIN_SHARE);
            wantedShare = goal.SpeedShare * goalShare;
        }

        /// <summary>Направление к следующей точке пути; пути нет или он кончился, не дойдя, — стоять.</summary>
        /// <param name="needsRunUp">Впереди прыжок, а существо ещё не приземлилось после него: тормозить нельзя.</param>
        private bool TryHeadingAlongPath(
            GameEntity mob,
            MobSpeciesDefinition species,
            MobMoveGoalComponent goal,
            uint tick,
            ref MobSteeringComponent steering,
            out float3 heading,
            out bool needsRunUp
        )
        {
            heading = float3.zero;
            needsRunUp = false;

            if (mob.hasPath == false || mob.path.Waypoints == null || mob.path.Waypoints.Length == 0)
                return false;

            PathComponent path = mob.path;

            if (path.FoundAtTick != steering.PathFoundAtTick)
            {
                steering.PathFoundAtTick = path.FoundAtTick;
                steering.WaypointIndex = FIRST_STEP;
            }

            float3 position = mob.position.Value;
            bool isPartialFlight = mob.hasFlight && path.ReachesGoal == false && path.Failure == PathFailure.NodeLimit;
            float endReach = isPartialFlight ? PARTIAL_FLIGHT_END_REACH : WAYPOINT_REACH;
            steering.WaypointIndex = PassedWaypointsFrom(mob, species, path.Waypoints, steering.WaypointIndex, LevelHeightOf(mob, species), endReach);

            if (steering.WaypointIndex >= path.Waypoints.Length)
            {
                // Пути до самой цели нет — ближе подойти нельзя, и стоящий у края не застрял: искать заново незачем,
                // пока цель не сдвинется. Путь есть — последний отрезок прямо к цели, она могла сдвинуться.
                if (path.ReachesGoal == false)
                {
                    // Короткий воздушный путь ограничен бюджетом, а не непроходимостью: нужен следующий поиск.
                    if (mob.hasFlight && path.Failure == PathFailure.NodeLimit)
                        return false;

                    mob.isMobArrived = true;
                    ResetProgress(mob, tick, ref steering);

                    return false;
                }

                float3 towardsGoal = Flat(goal.Point - position);
                float flatDistance = math.length(towardsGoal);
                bool isWithinStop = flatDistance <= goal.StopDistance;
                bool isFlightAtGoalHeight = mob.hasFlight == false || math.abs(GoalHeightOf(mob, species, goal.Point) - position.y) <= species.FlightNavigation.LevelTolerance;

                // Цель в воздухе путь опускает до земли под ней: стоящий под ней по горизонтали уже пришёл,
                // иначе он ждал бы той же высоты вечно.
                if (isWithinStop && isFlightAtGoalHeight)
                {
                    mob.isMobArrived = true;
                    ResetProgress(mob, tick, ref steering);

                    return false;
                }

                // Летун над точкой, но не на её высоте, меняет только высоту: у ожидания остановка нулевая, и
                // нормированный остаток в сантиметры разворачивал корпус каждый тик (отзыв 2026-10-07).
                bool holdsAboveGoal = mob.hasFlight && isFlightAtGoalHeight == false && flatDistance <= math.max(goal.StopDistance, WAYPOINT_REACH);

                if (isWithinStop || holdsAboveGoal)
                    return false;

                heading = math.normalizesafe(towardsGoal);

                return true;
            }

            int index = steering.WaypointIndex;
            float3 aim = AimAlongPath(mob, species, path.Waypoints, index);

            if (mob.hasFlight && path.Waypoints[index].Move == PathMove.Fly)
                mob.ReplaceFlight(aim.y, mob.flight.VerticalSpeed, mob.flight.VerticalAcceleration);

            bool isOverVerticalLeg = IsOverVerticalLeg(mob, species, path.Waypoints, index);
            heading = isOverVerticalLeg ? float3.zero : math.normalizesafe(Flat(aim - position));
            needsRunUp = IsJumpAhead(path.Waypoints, index) && IsAtTakeoffLevel(mob, path.Waypoints, index);
            JumpIfAtTakeoff(mob, path.Waypoints, index);

            return true;
        }

        /// <remarks>
        /// Точка засчитывается ближе <see cref="WAYPOINT_REACH"/>, а у поворота за угол между боком волка и стеной
        /// всего 5 см: срезав поворот, он упирался в угол боком и полз вдоль стены почти поперёк хода, а новый путь
        /// начинался с той же клетки (отзыв 2026-10-05). Пока прямая к следующей точке задевает блок, существо идёт
        /// к середине пройденной: прямую от неё проверил путь.
        /// </remarks>
        private float3 AimAlongPath(GameEntity mob, MobSpeciesDefinition species, PathWaypoint[] waypoints, int index)
        {
            PathWaypoint next = waypoints[index];
            PathWaypoint passed = waypoints[index - 1];
            float3 position = mob.position.Value;
            float levelHeight = mob.hasFlight ? species.FlightNavigation.LevelTolerance : GROUND_LEVEL_HEIGHT;
            bool isPassedOnOurLevel = math.abs(passed.Feet.y - position.y) <= levelHeight;
            bool walksAroundCorner = next.Move == PathMove.Walk && mob.isGrounded && mob.hasSteppingUp == false && mob.hasFlight == false;
            bool fliesAroundCorner = next.Move == PathMove.Fly && mob.hasFlight;
            bool canCatchOnCorner = (walksAroundCorner || fliesAroundCorner) && isPassedOnOurLevel;
            float radius = mob.hasCapsuleShape ? mob.capsuleShape.Radius : species.Radius;
            float height = mob.hasCapsuleShape ? mob.capsuleShape.Height : species.Height;

            if (canCatchOnCorner == false || IsWayClear(position, next.Feet, radius, height))
                return next.Feet;

            return passed.Feet;
        }

        private bool IsWayClear(float3 position, float3 target, float radius, float height)
        {
            float3 towardsTarget = Flat(target - position);
            float distance = math.min(math.length(towardsTarget), WAY_CHECK_DISTANCE);
            float3 direction = math.normalizesafe(towardsTarget);
            int checks = (int)math.ceil(distance / WAY_CHECK_STEP);

            for (int check = 1; check <= checks; check++)
            {
                float travelled = math.min(check * WAY_CHECK_STEP, distance);
                float3 point = position + direction * travelled;

                if (VoxelBox.IsBlocked(_world, point, radius, height, out _, out _))
                    return false;
            }

            return true;
        }

        /// <remarks>
        /// Точка пройдена, если ступни рядом с ней, или если существо уже за ней по ходу отрезка: на повороте
        /// разгон проносит его мимо, и без этого оно возвращалось бы к точке за спиной.
        /// </remarks>
        private int PassedWaypointsFrom(
            GameEntity mob,
            MobSpeciesDefinition species,
            PathWaypoint[] waypoints,
            int index,
            float levelHeight,
            float endReach
        )
        {
            float3 position = mob.position.Value;

            while (index < waypoints.Length)
            {
                float3 feet = waypoints[index].Feet;
                bool isLevel = math.abs(feet.y - position.y) <= levelHeight;
                float reach = index == waypoints.Length - 1 ? endReach : WAYPOINT_REACH;
                float flatDistance = math.length(Flat(feet - position));
                bool isNear = flatDistance <= reach;
                bool isStraight = waypoints[index].Move == PathMove.Walk || waypoints[index].Move == PathMove.Fly;
                bool isBehind = isStraight && IsPast(waypoints, index, position);
                bool isBesideVerticalLeg = IsBesideVerticalLeg(mob, species, waypoints, index, flatDistance);
                bool isPassed = isLevel && (isNear || isBehind || isBesideVerticalLeg);

                if (isPassed == false)
                    break;

                index++;
            }

            return index;
        }

        /// <remarks>
        /// Вертикальный ход полёта начинается и кончается над одной точкой; личная дистанция держала соседей дальше
        /// 0.35 м от неё, и к врагу спускалась одна мышь из стаи (отзыв 2026-10-07). У вертикали точку засчитывает
        /// радиус личной дистанции, если собственный вертикальный ход тела свободен с зазором над землёй. Угол стены
        /// так не срезается: вертикаль проверена из места тела, горизонталь после неё проверяет <see cref="AimAlongPath"/>.
        /// </remarks>
        private bool IsBesideVerticalLeg(GameEntity mob, MobSpeciesDefinition species, PathWaypoint[] waypoints, int index, float flatDistance)
        {
            float verticalReach = math.max(WAYPOINT_REACH, species.PersonalSpaceRadius);
            bool isFlightPoint = mob.hasFlight && waypoints[index].Move == PathMove.Fly;

            if (isFlightPoint == false || flatDistance > verticalReach)
                return false;

            bool endsVerticalLeg = index > 0 && IsVerticalLeg(waypoints[index - 1], waypoints[index]);

            if (endsVerticalLeg)
                return true;

            bool startsVerticalLeg = index + 1 < waypoints.Length && IsVerticalLeg(waypoints[index], waypoints[index + 1]);

            return startsVerticalLeg && HasVerticalRoom(mob, species, waypoints[index + 1].Feet.y);
        }

        /// <remarks>
        /// Вертикаль стоит над XZ старта пути, а личная дистанция и капсулы сдвигают тело на сантиметры: нормированный
        /// остаток разворачивал корпус каждый тик, и мышь крутилась на спуске и подъёме (отзыв 2026-10-07). Ближе
        /// <see cref="WAYPOINT_REACH"/> при свободном ходе из места тела меняется только высота; корпус держит курс
        /// или смотрит на <c>MobLookGoal</c>. Дальше тело подлетает к вертикали ровным курсом: стоя у колонки соседней
        /// клетки, оно начинало каждый новый путь с отхода назад и не поднималось на уступ при частых поисках.
        /// </remarks>
        private bool IsOverVerticalLeg(GameEntity mob, MobSpeciesDefinition species, PathWaypoint[] waypoints, int index)
        {
            bool isFlightPoint = mob.hasFlight && waypoints[index].Move == PathMove.Fly;

            if (isFlightPoint == false || IsVerticalLeg(waypoints[index - 1], waypoints[index]) == false)
                return false;

            float flatDistance = math.length(Flat(waypoints[index].Feet - mob.position.Value));

            return flatDistance <= WAYPOINT_REACH && HasVerticalRoom(mob, species, waypoints[index].Feet.y);
        }

        private bool HasVerticalRoom(GameEntity mob, MobSpeciesDefinition species, float toHeight)
        {
            float radius = mob.hasCapsuleShape ? mob.capsuleShape.Radius : species.Radius;
            float height = mob.hasCapsuleShape ? mob.capsuleShape.Height : species.Height;
            float clearance = species.FlightNavigation.GroundClearance;

            return FlightStepRules.HasVerticalRoom(_world, mob.position.Value, toHeight, radius, height, clearance);
        }

        private static bool IsVerticalLeg(PathWaypoint from, PathWaypoint to)
        {
            bool isFlight = from.Move == PathMove.Fly && to.Move == PathMove.Fly;
            bool isOverOnePoint = math.lengthsq(Flat(to.Feet - from.Feet)) <= math.EPSILON;
            bool changesHeight = math.abs(to.Feet.y - from.Feet.y) > math.EPSILON;

            return isFlight && isOverOnePoint && changesHeight;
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
        /// Прыжок — только с высоты отрыва. Тело стоит на краю уступа, свесив середину
        /// над клеткой отрыва: по горизонтали он ещё «у отрыва» и прыгал с уступа снова (отзыв 2026-10-05).
        /// </remarks>
        private static void JumpIfAtTakeoff(GameEntity mob, PathWaypoint[] waypoints, int index)
        {
            bool canTakeOff = IsJumpAhead(waypoints, index) && mob.isGrounded && IsAtTakeoffLevel(mob, waypoints, index);

            if (canTakeOff == false)
                return;

            float distanceToTakeoff = math.length(Flat(waypoints[index - 1].Feet - mob.position.Value));

            if (distanceToTakeoff <= TAKEOFF_REACH)
                mob.isJumpSelfRequest = true;
        }

        private static bool IsJumpAhead(PathWaypoint[] waypoints, int index)
        {
            if (index <= 0)
                return false;

            PathMove move = waypoints[index].Move;

            return move == PathMove.Jump || move == PathMove.JumpUp;
        }

        /// <remarks>В воздухе существо ещё на пути прыжка: разбег держится до приземления.</remarks>
        private static bool IsAtTakeoffLevel(GameEntity mob, PathWaypoint[] waypoints, int index)
        {
            float takeoffHeight = waypoints[index - 1].Feet.y;
            bool isOnTakeoffLevel = math.abs(mob.position.Value.y - takeoffHeight) <= GROUND_LEVEL_HEIGHT;

            return isOnTakeoffLevel || mob.isGrounded == false;
        }

        /// <summary>Просит путь, если его нет, цель ушла от конца пути или существо застряло, — но не чаще периода.</summary>
        private void RequestPathIfNeeded(GameEntity mob, MobSpeciesDefinition species, MobMoveGoalComponent goal, uint tick, ref MobSteeringComponent steering)
        {
            if (mob.hasFindPathSelfRequest || mob.hasPathAgent == false)
                return;

            bool hasPath = mob.hasPath;
            bool isPathStale = hasPath && math.distance(mob.path.Goal, goal.Point) > _settings.RepathDistance;
            bool needsHeightPath = NeedsTargetHeightPath(mob, species, goal.Point);
            bool isStuck = IsStuck(mob, tick, ref steering);
            bool isWaitOver = tick - steering.LastRequestTick >= (uint)_settings.RepathTicks;
            bool needsPath = hasPath == false || ((isPathStale || isStuck || needsHeightPath) && isWaitOver);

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
        /// <remarks>Обычный разворот тормозит шаг. Намеренный шаг спиной или боком с отдельным взглядом этого не требует.</remarks>
        private static float AlignedShareOf(GameEntity mob, float3 heading, float turningShare)
        {
            if (math.lengthsq(heading) <= math.EPSILON)
                return 0f;

            bool looksWhileMoving = mob.hasMobLookGoal && mob.mobLookGoal.WhileMoving;

            if (looksWhileMoving)
                return FULL_SPEED_SHARE;

            float3 forward = Flat(math.mul(mob.rotation.Value, math.forward()));
            float alignment = math.dot(math.normalizesafe(forward), heading);

            return math.max(alignment, turningShare);
        }

        private bool NeedsTargetHeightPath(GameEntity mob, MobSpeciesDefinition species, float3 goal)
        {
            bool hasTargetPath = mob.hasFlight && HasLivingTarget(mob) && mob.hasPath && mob.path.Waypoints != null && mob.path.Waypoints.Length > 0;

            if (hasTargetPath == false)
                return false;

            bool isNearTarget = math.distance(mob.position.Value.xz, goal.xz) <= species.FlightNavigation.LocalRadius;
            float lastHeight = mob.path.Waypoints[mob.path.Waypoints.Length - 1].Feet.y;
            float goalHeight = GoalHeightOf(mob, species, goal);

            return isNearTarget && math.abs(lastHeight - goalHeight) > species.FlightNavigation.LevelTolerance;
        }

        private float GoalHeightOf(GameEntity mob, MobSpeciesDefinition species, float3 goal)
        {
            if (mob.hasFlight == false)
                return goal.y;

            if (HasLivingTarget(mob))
            {
                bool isGoalAtEnemy = FlightGoalRules.IsGoalAtEnemy(mob, goal, _settings.RepathDistance);

                return isGoalAtEnemy ? goal.y + species.FlightNavigation.GoalHeightOffset : goal.y;
            }

            bool hasEnd = mob.hasPath && mob.path.Waypoints != null && mob.path.Waypoints.Length > 0;

            return hasEnd ? mob.path.Waypoints[mob.path.Waypoints.Length - 1].Feet.y : mob.flight.TargetHeight;
        }

        private bool HasLivingTarget(GameEntity mob)
        {
            GameEntity target = mob.hasMobTarget ? _game.GetEntityWithNetworkId(mob.mobTarget.NetworkId) : null;

            return target != null && target.isDead == false && target.hasPosition;
        }

        private static float LevelHeightOf(GameEntity mob, MobSpeciesDefinition species)
        {
            if (mob.hasFlight == false)
                return GROUND_LEVEL_HEIGHT;

            bool usesFixedHeightPath = mob.hasPath && mob.path.Waypoints != null
                && mob.path.Waypoints.Length > 0 && mob.path.Waypoints[0].Move != PathMove.Fly;

            return usesFixedHeightPath ? FLYING_LEVEL_HEIGHT : species.FlightNavigation.LevelTolerance;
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
