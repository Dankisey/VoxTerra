using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <remarks>
    /// Атака, которой нет в каталоге, для игры не существует: по номеру из состояния действия её
    /// не найдёт ни сервер, ни клиент, и существо молча не будет бить.
    /// </remarks>
    public static class MobSettingsValidator
    {
        private const ushort NO_ID = 0;
        private const float DIAMETER_PER_RADIUS = 2f;

        public static bool TryValidate(MobSettings settings, CombatCatalogData definitions, List<string> errors)
        {
            int errorCountBefore = errors.Count;

            if (settings == null)
            {
                errors.Add("Настройки мобов не заданы");

                return false;
            }

            HashSet<ushort> ids = new HashSet<ushort>();
            ValidateFactions(settings, errors);
            ValidateSpawning(settings.Spawning, errors);
            ValidateAttackMargins(settings, errors);

            foreach (MobSpeciesDefinition species in settings.Species)
                Validate(species, settings, definitions, ids, errors);

            foreach (MobSpeciesDefinition species in settings.DebugOnlySpecies)
                Validate(species, settings, definitions, ids, errors);

            return errors.Count == errorCountBefore;
        }

        /// <remarks>Запас отмены не меньше запаса старта: иначе удар, начатый у края, отменялся бы на следующем тике.</remarks>
        private static void ValidateAttackMargins(MobSettings settings, List<string> errors)
        {
            bool areFinite = math.isfinite(settings.AttackStartMargin) && math.isfinite(settings.AttackCancelMargin);
            bool isOrdered = settings.AttackStartMargin >= 0f && settings.AttackCancelMargin >= settings.AttackStartMargin;

            if (areFinite == false || isOrdered == false)
                errors.Add("Атаки мобов: запасы досягаемости конечные, неотрицательные, запас отмены не меньше запаса старта");
        }

        private static void ValidateSpawning(MobSpawnSettings spawning, List<string> errors)
        {
            if (spawning == null)
            {
                errors.Add("Настройки появления мобов не заданы");

                return;
            }

            bool hasValidChances = IsInFiniteRange(spawning.CampChance, 0f, 1f)
                && IsInFiniteRange(spawning.WandererChance, 0f, 1f);

            if (hasValidChances == false)
                errors.Add("Спавн мобов: вероятности должны быть конечными числами от 0 до 1");

            bool hasValidCampSize = spawning.MinCampMobs >= 1
                && spawning.MaxCampMobs >= spawning.MinCampMobs
                && spawning.MaxCampMobs <= ushort.MaxValue;

            if (hasValidCampSize == false)
                errors.Add("Спавн мобов: границы размера лагеря должны идти по возрастанию от 1 до " + ushort.MaxValue);

            bool hasValidDistances = IsPositiveFinite(spawning.MobSpacing)
                && IsInFiniteRange(spawning.MinWandererDistance, 0f, float.MaxValue);

            if (hasValidDistances == false)
                errors.Add("Спавн мобов: шаг размещения должен быть положительным, минимальная дистанция — неотрицательной; оба числа конечные");

            if (IsInFiniteRange(spawning.ViewAngleDegrees, 0f, 360f) == false)
                errors.Add("Спавн мобов: угол зрения должен быть конечным числом от 0 до 360 градусов");

            bool hasValidTicks = spawning.RespawnTicks >= 1 && spawning.CheckIntervalTicks >= 1;

            if (hasValidTicks == false)
                errors.Add("Спавн мобов: сроки восстановления и проверки должны быть положительными целыми тиками");

            if (spawning.MaxSpawnsPerCheck < 1)
                errors.Add("Спавн мобов: бюджет появления за проверку должен быть положительным");
        }

        private static bool IsInFiniteRange(float value, float minimum, float maximum)
        {
            return math.isfinite(value) && value >= minimum && value <= maximum;
        }

        private static void ValidateFactions(MobSettings settings, List<string> errors)
        {
            HashSet<MobFaction> factions = new HashSet<MobFaction>();

            foreach (MobFactionSettings faction in settings.Factions)
            {
                if (faction == null || MobFactionRules.IsKnown(faction.Faction) == false)
                {
                    errors.Add("Фракция мобов потеряна или неизвестна");

                    continue;
                }

                if (factions.Add(faction.Faction) == false)
                    errors.Add("Фракция мобов " + faction.Faction + ": повторяется в настройках");

                if (MobFactionRules.IsKnownRelation(faction.WithinFactionRelation) == false)
                    errors.Add("Фракция мобов " + faction.Faction + ": неизвестное отношение внутри фракции");
            }

            if (factions.Contains(MobFaction.Players) == false)
                errors.Add("Общая фракция Players для всех игроков не задана");

            HashSet<int> pairs = new HashSet<int>();

            foreach (MobFactionPair pair in settings.FactionRelations)
                ValidateFactionPair(pair, factions, pairs, errors);
        }

        private static void ValidateFactionPair(MobFactionPair pair, HashSet<MobFaction> factions, HashSet<int> pairs, List<string> errors)
        {
            if (pair == null)
            {
                errors.Add("Отношение между фракциями потеряно");

                return;
            }

            bool haveFactions = factions.Contains(pair.First) && factions.Contains(pair.Second);

            if (haveFactions == false)
                errors.Add("Отношение между фракциями ссылается на неизвестную фракцию");

            if (pair.First == pair.Second)
                errors.Add("Отношение внутри фракции задаётся в её настройках, отдельно от пар");

            int first = (int)pair.First;
            int second = (int)pair.Second;
            const int FACTION_KEY_WIDTH = 256;
            int key = System.Math.Min(first, second) * FACTION_KEY_WIDTH + System.Math.Max(first, second);

            if (pairs.Add(key) == false)
                errors.Add("Пара фракций повторяется, в том числе в обратном порядке");

            if (MobFactionRules.IsKnownRelation(pair.Relation) == false)
                errors.Add("Неизвестное отношение между фракциями");
        }

        private static void Validate(MobSpeciesDefinition species, MobSettings settings, CombatCatalogData definitions, HashSet<ushort> ids, List<string> errors)
        {
            if (species == null)
            {
                errors.Add("Вид существа потерян или не задан");

                return;
            }

            string owner = "Вид существа " + species.Id;
            bool hasMobFaction = MobFactionRules.IsKnown(species.Faction)
                && settings.FactionById(species.Faction) != null;

            if (hasMobFaction == false)
                errors.Add(owner + ": фракция моба неизвестна или отсутствует в настройках");

            if (species.Id == NO_ID)
                errors.Add(owner + ": номер ноль зарезервирован под «вида нет»");
            else if (ids.Add(species.Id) == false)
                errors.Add(owner + ": номер повторяется");

            ValidateBody(species, owner, errors);
            ValidateHitbox(species, owner, errors);
            ValidateFlight(species, owner, errors);
            ValidatePack(species, owner, errors);
            bool hasValidPersonalSpace = species.PersonalSpaceRadius >= 0f && species.PersonalSpaceRadius < float.PositiveInfinity;

            if (hasValidPersonalSpace == false)
                errors.Add(owner + ": радиус личной дистанции должен быть неотрицательным конечным числом");

            if (species.PathSettings == null)
                errors.Add(owner + ": настройки пути не заданы — существо не найдёт дорогу");
            else
                ValidatePathLimits(species.ToPathAgent(), owner, errors);

            MobBehaviourValidator.Validate(species.Behaviour, owner, errors);
            ValidateBehaviourStatuses(species.Behaviour, definitions, owner, errors);

            ValidateAttacks(species, definitions, owner, errors);
        }

        private static void ValidateAttacks(MobSpeciesDefinition species, CombatCatalogData definitions, string owner, List<string> errors)
        {
            if (species.Attacks.Count == 0)
            {
                errors.Add(owner + ": таблица атак пуста");

                return;
            }

            if (species.Attacks.Count > MobSpeciesDefinition.MAX_ATTACKS)
                errors.Add(owner + ": в таблице атак больше " + MobSpeciesDefinition.MAX_ATTACKS + " строк");

            for (int index = 0; index < species.Attacks.Count; index++)
            {
                MobAttackOption option = species.Attacks[index];
                string row = owner + ": атака " + index;

                if (option?.Action == null)
                {
                    errors.Add(row + " не задана");

                    continue;
                }

                bool isAttackKnown = definitions != null && definitions.ActionById(option.Action.Id) == option.Action;

                if (isAttackKnown == false)
                    errors.Add(row + " (" + option.Action.Id + ") нет в боевом каталоге");

                bool hasValidBand = IsPositiveFinite(option.MaxDistance) && option.MinDistance <= option.MaxDistance;

                if (hasValidBand == false)
                    errors.Add(row + ": дистанция должна быть конечной, с началом не дальше конца");

                if (option.Weight < 1 || option.CooldownTicks < 0)
                    errors.Add(row + ": вес не меньше 1, откат не меньше 0");

                bool hasReachVolume = StrikeVolumeFinder.FindTargetVolume(option.Action) != null;

                if (option.IsReachChecked && hasReachVolume == false)
                    errors.Add(row + ": досягаемость не проверить — у действия нет объёма поиска целей");

                bool hasValidLead = math.isfinite(option.LeadShare) && option.LeadShare >= 0f && option.LeadShare <= 1f
                    && option.MaxLeadTicks >= 0;

                if (hasValidLead == false)
                    errors.Add(row + ": доля упреждения от 0 до 1, предел тиков не меньше 0");
            }
        }

        /// <remarks>Статус, которого нет в каталоге, не найдётся по номеру, и защита молча не наложится.</remarks>
        private static void ValidateBehaviourStatuses(MobBehaviourDefinition behaviour, CombatCatalogData definitions, string owner, List<string> errors)
        {
            if (behaviour == null)
                return;

            foreach (MobStateData state in behaviour.States)
            {
                StatusDefinition status = state?.Activity?.UsedStatus;

                if (status == null)
                    continue;

                bool isKnown = definitions != null && definitions.StatusById(status.Id) == status;

                if (isKnown == false)
                    errors.Add(owner + ", состояние «" + state.Name + "»: статуса " + status.Id + " нет в боевом каталоге");
            }
        }

        private static void ValidatePack(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            if (species.PackAttackLimit < 1 || species.AttackTurnTicks < 1)
                errors.Add(owner + ": размер очереди и срок подхода должны быть положительными");

            bool hasValidDistances = IsPositiveFinite(species.AttackWaitDistance)
                && IsPositiveFinite(species.AttackApproachDistance)
                && species.AttackApproachDistance > species.AttackWaitDistance;

            if (hasValidDistances == false)
                errors.Add(owner + ": дистанция подхода должна быть больше положительной дистанции ожидания");
        }

        private static void ValidateBody(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            bool hasTypicalBox = species.TypicalBox.x > 0 && species.TypicalBox.y > 0;

            if (hasTypicalBox == false)
                errors.Add(owner + ": типовая коробка должна иметь положительные ширину и высоту в целых блоках");

            bool hasValidBody = IsPositiveFinite(species.Radius) && IsPositiveFinite(species.Height);

            if (hasValidBody == false)
            {
                errors.Add(owner + ": реальные радиус и высота должны быть положительными конечными числами");

                return;
            }

            bool fitsTypicalBox = species.Radius * DIAMETER_PER_RADIUS <= species.TypicalBox.x
                && species.Height <= species.TypicalBox.y;

            if (hasTypicalBox && fitsTypicalBox == false)
                errors.Add(owner + ": реальное тело не помещается в типовую коробку");
        }

        private static void ValidateHitbox(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            BodyHitbox hitbox = species.Hitbox;
            bool isHeadOff = hitbox.Head.Size.Equals(float3.zero);

            if (IsValidBox(hitbox.Torso) == false)
                errors.Add(owner + ": коробка торса должна иметь конечный центр и положительные размеры");

            if (isHeadOff == false && IsValidBox(hitbox.Head) == false)
                errors.Add(owner + ": коробка головы должна иметь конечный центр и положительные размеры либо нулевой размер");
        }

        private static bool IsValidBox(BodyBox box)
        {
            bool hasFiniteCenter = math.all(math.isfinite(box.Center));
            bool hasPositiveSize = IsPositiveFinite(box.Size.x) && IsPositiveFinite(box.Size.y) && IsPositiveFinite(box.Size.z);

            return hasFiniteCenter && hasPositiveSize;
        }

        private static void ValidateFlight(MobSpeciesDefinition species, string owner, List<string> errors)
        {
            bool isKnownLocomotion = species.Locomotion == MobLocomotion.Ground || species.Locomotion == MobLocomotion.Flying;

            if (isKnownLocomotion == false)
                errors.Add(owner + ": неизвестный способ передвижения");

            if (species.IsFlying == false)
                return;

            if (IsPositiveFinite(species.HoverHeight) == false)
                errors.Add(owner + ": высота появления в полёте должна быть положительным конечным числом");

            if (IsPositiveFinite(species.VerticalSpeed) == false)
                errors.Add(owner + ": вертикальная скорость полёта должна быть положительным конечным числом");

            if (IsPositiveFinite(species.VerticalAcceleration) == false)
                errors.Add(owner + ": вертикальное ускорение полёта должно быть положительным конечным числом");

            FlightNavigationSettings flight = species.FlightNavigation;
            bool hasSurfaceLimits = flight.SurfaceRiseBlocks > 0 && flight.SurfaceDropBlocks > 0 && flight.SurfaceSearchDepth > 0;

            if (hasSurfaceLimits == false)
                errors.Add(owner + ": пределы поиска поверхности полёта должны быть положительными");

            bool hasClearance = IsPositiveFinite(flight.GroundClearance) && flight.GroundClearance <= species.HoverHeight;

            if (hasClearance == false)
                errors.Add(owner + ": зазор полёта должен быть положительным и не превышать высоту зависания");

            bool hasLocalRadius = IsPositiveFinite(flight.LocalRadius) && flight.LocalRadius >= 1f;

            if (hasLocalRadius == false)
                errors.Add(owner + ": радиус ближнего полёта должен быть конечным и не меньше блока");

            bool hasHeightOffset = math.isfinite(flight.GoalHeightOffset);
            bool hasTolerance = IsPositiveFinite(flight.LevelTolerance) && flight.LevelTolerance <= flight.GroundClearance;

            if (hasHeightOffset == false || hasTolerance == false)
                errors.Add(owner + ": высота у цели должна быть конечной, допуск положительным и не больше зазора полёта");
        }

        /// <remarks>
        /// Граф связности строится в этих пределах: виду с ходом дальше предела или телом крупнее
        /// граф мог бы ответить «пути нет», хотя путь есть. Ступень и сход на блок граф считает
        /// доступными любому виду.
        /// </remarks>
        private static void ValidatePathLimits(PathAgent agent, string owner, List<string> errors)
        {
            if (agent.StepBlocks < 1 || agent.FallBlocks < 1)
                errors.Add(owner + ": ступень и сход должны быть не меньше блока — граф связности считает их доступными всем");

            if (agent.FallBlocks > PathGraphLimits.MAX_FALL)
                errors.Add(owner + ": сход глубже " + PathGraphLimits.MAX_FALL + " блоков граф не знает");

            if (agent.JumpBlocks > PathGraphLimits.MAX_JUMP)
                errors.Add(owner + ": прыжок длиннее " + PathGraphLimits.MAX_JUMP + " блоков граф не знает");

            if (math.max(agent.HighestRise, agent.ClimbBlocks) > PathGraphLimits.MAX_RISE)
                errors.Add(owner + ": подъём выше " + PathGraphLimits.MAX_RISE + " блоков граф не знает");

            if (agent.Width > PathGraphLimits.MAX_WIDTH || PathGraphLimits.HeightBlocksOf(agent) > PathGraphLimits.MAX_HEIGHT)
                errors.Add(owner + ": тело крупнее " + PathGraphLimits.MAX_WIDTH + "×" + PathGraphLimits.MAX_HEIGHT + " блоков граф не проверяет");
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && value < float.PositiveInfinity;
        }
    }
}
