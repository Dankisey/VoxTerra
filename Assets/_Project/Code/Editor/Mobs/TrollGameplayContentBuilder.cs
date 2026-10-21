using System;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Собирает игровую часть крупного монстра: вид, путь, поведение, удар сверху из боевого каталога и его отображение.</summary>
    /// <remarks>
    /// Числа ставятся только новому ассету; подобранные в инспекторе потом не переписываются.
    /// Мир ставит тролля только вожаком лагеря (<see cref="MobCampContentBuilder"/>); отдельно — отладочная клавиша.
    /// </remarks>
    public static class TrollGameplayContentBuilder
    {
        private const ushort SPECIES_ID = 4;
        private const string SPECIES_NAME = "Troll";
        private const string STRIKE_PATH = "Assets/_Project/Settings/Combat/Actions/TrollOverheadStrike.asset";
        private const string SWEEP_PATH = "Assets/_Project/Settings/Combat/Actions/TrollSweep.asset";
        private const string FLOP_PATH = "Assets/_Project/Settings/Combat/Actions/TrollBellyFlop.asset";
        private const string TORNADO_PATH = "Assets/_Project/Settings/Combat/Actions/TrollTornado.asset";
        private const string LONG_TORNADO_PATH = "Assets/_Project/Settings/Combat/Actions/TrollLongTornado.asset";
        private const string THROW_PATH = "Assets/_Project/Settings/Combat/Actions/TrollGoblinThrow.asset";
        private const string EMPTY_HAND_PATH = "Assets/_Project/Settings/Combat/Actions/TrollEmptyHand.asset";
        private const string ROAR_PATH = "Assets/_Project/Settings/Combat/Actions/TrollRoar.asset";
        private const string CLUB_PATH = "Assets/_Project/Settings/Combat/Weapons/TrollClub.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const string BEHAVIOUR_PATH = "Assets/_Project/Settings/Mobs/Behaviours/TrollBehaviour.asset";
        private const string PATHS_PATH = "Assets/_Project/Settings/Mobs/Paths/TrollPaths.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string TROLL_DEPENDENCY = "зависимость контента тролля";

        /// <summary>Чуть уже трёх блоков: тело проходит в проём шириной три блока.</summary>
        private const float MOVEMENT_RADIUS = 1.45f;

        /// <summary>На арт-воксель ниже модели в четыре блока, как у игрока: проходит под потолком в четыре блока.</summary>
        private const float MOVEMENT_HEIGHT = 3.9375f;

        private const float MOVE_SPEED = 4f;
        private const float STEP_HEIGHT = 2f;
        private const float NO_JUMP = 0f;
        private const float MAX_TURN_DEGREES_PER_SECOND = 150f;
        private const float PERSONAL_SPACE_RADIUS = 1.8f;
        private const float MAX_HEALTH = 600f;
        private const float HEAD_DAMAGE_MULTIPLIER = 1.5f;
        private const int PACK_ATTACK_LIMIT = 1;

        /// <summary>Тролль занимает два места очереди: пока он бьёт, рядом атакует меньше гоблинов.</summary>
        private const int PACK_TURN_COST = 2;
        private const float STRIKE_MIN_DISTANCE = 3.75f;
        private const float STRIKE_REACH = 6.75f;
        private const int STRIKE_WEIGHT = 3;
        private const float SWEEP_REACH = 5.25f;
        private const int SWEEP_WEIGHT = 3;
        private const int SWEEP_COOLDOWN_TICKS = 90;
        private const float FLOP_MIN_DISTANCE = 2f;
        private const float FLOP_REACH = 7f;
        private const int FLOP_WEIGHT = 2;
        private const int FLOP_COOLDOWN_TICKS = 240;
        private const float TORNADO_MIN_DISTANCE = 4.5f;
        private const float TORNADO_REACH = 9.75f;
        private const int TORNADO_WEIGHT = 1;
        private const int TORNADO_COOLDOWN_TICKS = 600;
        private const float KNOCKBACK_SHARE = 0.2f;
        private const int WINDOW_STAGGER_TICKS = 90;
        private const float STRIKE_LEAD_SHARE = 0.7f;
        private const int STRIKE_MAX_LEAD_TICKS = 15;
        private const int FALL_BLOCKS = 3;
        private const float THROW_MIN_DISTANCE = 7f;
        private const float THROW_REACH = 18f;
        private const int THROW_WEIGHT = 4;
        private const int THROW_COOLDOWN_TICKS = 180;
        private const float THROW_LEAD_SHARE = 0.7f;
        private const float LATER_PHASE_COOLDOWN_SHARE = 0.75f;
        private const int THROW_MAX_LEAD_TICKS = 30;

        /// <summary>Ждёт очереди вплотную, а место берёт издали: бросок своего начинается с 18 м.</summary>
        private const float ATTACK_WAIT_DISTANCE = 4f;
        private const float ATTACK_APPROACH_DISTANCE = 18f;

        // Коробки в позе покоя: толстый корпус над короткими ногами и маленькая голова над ним.
        private static readonly BodyBox _torsoBox = new BodyBox(new float3(0f, 1.95f, 0.05f), new float3(2.5f, 2.4f, 2f));
        private static readonly BodyBox _headBox = new BodyBox(new float3(0f, 3.5f, 0.35f), new float3(0.8f, 0.8f, 0.8f));

        // Оглушённый, он сидит, сильно откинувшись назад и запрокинув голову: голова ниже и позади тела. Сняты с модели в посадке тролля.
        private static readonly BodyBox _staggerTorsoBox = new BodyBox(new float3(0f, 1.3f, -0.9f), new float3(2.5f, 2.6f, 3f));
        private static readonly BodyBox _staggerHeadBox = new BodyBox(new float3(0f, 2.5f, -2.1f), new float3(0.8f, 0.8f, 0.8f));

        public static void Create(MobSettings settings, MobVisualCatalog visuals)
        {
            CombatActionDefinition strike = RequireAction(STRIKE_PATH);
            CreatureWeaponDefinition club = RequireClub();
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_PATH, TROLL_DEPENDENCY);
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH);

            if (species == null)
            {
                species = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                species.WithFaction(MobFaction.Creatures)
                    .WithPackAttackLimit(PACK_ATTACK_LIMIT)
                    .WithPackTurnCost(PACK_TURN_COST)
                    .WithMaxTurnDegreesPerSecond(MAX_TURN_DEGREES_PER_SECOND)
                    .WithHeadDamageMultiplier(HEAD_DAMAGE_MULTIPLIER)
                    .WithKnockbackShare(KNOCKBACK_SHARE)
                    .WithLaterPhaseCooldownShare(LATER_PHASE_COOLDOWN_SHARE)
                    .WithStaggerOnlyInWindows(WINDOW_STAGGER_TICKS);
                species.ApplyBodyForAuthoring(MOVEMENT_RADIUS, MOVEMENT_HEIGHT);
                species.ApplyMovementForAuthoring(MOVE_SPEED, STEP_HEIGHT);
                species.ApplyJumpSpeedForAuthoring(NO_JUMP);
                species.ApplyCanSwimForAuthoring(false);
                species.ApplyPersonalSpaceForAuthoring(PERSONAL_SPACE_RADIUS);
                species.ApplyMaxHealthForAuthoring(MAX_HEALTH);
                species.ApplyHitboxForAuthoring(_torsoBox, _headBox);
                species.ApplyStaggerHitboxForAuthoring(_staggerTorsoBox, _staggerHeadBox);
                species.ApplyAttackDistancesForAuthoring(ATTACK_WAIT_DISTANCE, ATTACK_APPROACH_DISTANCE);
                species.ApplyAttacksForAuthoring(Attacks(strike));
                AssetDatabase.CreateAsset(species, SPECIES_PATH);
            }

            MobBehaviourDefinition behaviour = AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(BEHAVIOUR_PATH);

            if (behaviour == null)
            {
                behaviour = MobBehaviourDefaults.CreateBrute(MobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions), RequireAction(ROAR_PATH));
                AssetDatabase.CreateAsset(behaviour, BEHAVIOUR_PATH);
            }

            species.ApplyForAuthoring(SPECIES_ID, SPECIES_NAME);
            species.ApplyBehaviourForAuthoring(behaviour);
            species.ApplyPathSettingsForAuthoring(LoadOrCreatePaths());
            settings.AddSpeciesForAuthoring(species);

            CreatureSpecies body = TrollContentBuilder.Create();
            MobWeaponVisual clubVisual = TrollContentBuilder.CreateClubVisual(club);
            TrollContentBuilder.CreateStrikePose(strike);
            TrollContentBuilder.CreateMovePoses(
                RequireAction(SWEEP_PATH),
                RequireAction(FLOP_PATH),
                RequireAction(TORNADO_PATH),
                RequireAction(LONG_TORNADO_PATH)
            );
            TrollContentBuilder.CreateThrowPoses(RequireAction(THROW_PATH), RequireAction(EMPTY_HAND_PATH));
            TrollContentBuilder.CreateRoarPose(RequireAction(ROAR_PATH));
            MobVisual visual = visuals.ApplyVisualForAuthoring(species, body, clubVisual);
            visual.ApplyHealthBarForAuthoring(TrollContentBuilder.HealthBar);
            visual.ApplyPhaseLookForAuthoring(new MobPhaseLook());

            EditorUtility.SetDirty(species);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(visuals);
            AssetDatabase.SaveAssetIfDirty(species);
            AssetDatabase.SaveAssetIfDirty(settings);
            AssetDatabase.SaveAssetIfDirty(visuals);
        }

        /// <remarks>
        /// Удар сверху — издали, размах — вплотную, плюх — на ближнем подходе, оба торнадо — на подходе; до фаз боя торнадо выпадают редко.
        /// Удары дубиной начинаются, только если объём достаёт врага: с уступа над ним тролль не машет, а спускается.
        /// Плюх прыгает к месту удара, а торнадо идёт к цели само — их досягаемость от места старта не проверяется.
        /// Бросок своего — дальше любого удара, и только когда под рукой есть гоблин шайки.
        /// </remarks>
        private static MobAttackOption[] Attacks(CombatActionDefinition strike)
        {
            return new[]
            {
                MobAttackOption.Create(strike, STRIKE_REACH)
                    .WithMinDistance(STRIKE_MIN_DISTANCE)
                    .WithWeight(STRIKE_WEIGHT)
                    .WithIsReachChecked()
                    .WithLead(STRIKE_LEAD_SHARE, STRIKE_MAX_LEAD_TICKS),
                MobAttackOption.Create(RequireAction(SWEEP_PATH), SWEEP_REACH).WithWeight(SWEEP_WEIGHT).WithCooldownTicks(SWEEP_COOLDOWN_TICKS).WithIsReachChecked(),
                MobAttackOption.Create(RequireAction(FLOP_PATH), FLOP_REACH)
                    .WithMinDistance(FLOP_MIN_DISTANCE)
                    .WithWeight(FLOP_WEIGHT)
                    .WithCooldownTicks(FLOP_COOLDOWN_TICKS),
                Tornado(RequireAction(TORNADO_PATH)).WithCombatPhases(0, 0),
                Tornado(RequireAction(LONG_TORNADO_PATH)).WithCombatPhases(1),
                MobAttackOption.Create(RequireAction(THROW_PATH), THROW_REACH)
                    .WithMinDistance(THROW_MIN_DISTANCE)
                    .WithWeight(THROW_WEIGHT)
                    .WithCooldownTicks(THROW_COOLDOWN_TICKS)
                    .WithLead(THROW_LEAD_SHARE, THROW_MAX_LEAD_TICKS),
                MobAttackOption.Create(RequireAction(ROAR_PATH), THROW_REACH).WithOnlyFromBehaviour()
            };
        }

        private static MobAttackOption Tornado(CombatActionDefinition tornado)
        {
            return MobAttackOption.Create(tornado, TORNADO_REACH)
                .WithMinDistance(TORNADO_MIN_DISTANCE)
                .WithWeight(TORNADO_WEIGHT)
                .WithCooldownTicks(TORNADO_COOLDOWN_TICKS);
        }

        private static CombatActionDefinition RequireAction(string path)
        {
            CombatActionDefinition action = ContentAssetStore.LoadRequired<CombatActionDefinition>(path, TROLL_DEPENDENCY);
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_PATH, TROLL_DEPENDENCY);

            if (catalog.Definitions.ActionById(action.Id) != action)
                throw new InvalidOperationException("Add " + action.name + " to the combat catalog before creating the troll.");

            return action;
        }

        private static CreatureWeaponDefinition RequireClub()
        {
            CreatureWeaponDefinition club = ContentAssetStore.LoadRequired<CreatureWeaponDefinition>(CLUB_PATH, TROLL_DEPENDENCY);
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_PATH, TROLL_DEPENDENCY);

            if (catalog.Definitions.WeaponById(club.Id) != club)
                throw new InvalidOperationException("Add TrollClub to the combat catalog before creating the troll.");

            return club;
        }

        /// <remarks>Тяжёлое тело не прыгает и не карабкается: уступ выше ступени и разрыв для него — стена.</remarks>
        private static MobPathSettings LoadOrCreatePaths()
        {
            MobPathSettings paths = AssetDatabase.LoadAssetAtPath<MobPathSettings>(PATHS_PATH);

            if (paths != null)
                return paths;

            paths = ScriptableObject.CreateInstance<MobPathSettings>();
            paths.ApplyMovesForAuthoring(FALL_BLOCKS, 0, 0);
            AssetDatabase.CreateAsset(paths, PATHS_PATH);

            return paths;
        }
    }
}
