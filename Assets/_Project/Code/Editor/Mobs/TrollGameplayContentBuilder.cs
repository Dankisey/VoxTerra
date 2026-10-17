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
    /// Мир такой вид сам не ставит: он в списке видов только для отладочной клавиши.
    /// </remarks>
    public static class TrollGameplayContentBuilder
    {
        private const ushort SPECIES_ID = 4;
        private const string SPECIES_NAME = "Troll";
        private const string STRIKE_PATH = "Assets/_Project/Settings/Combat/Actions/TrollOverheadStrike.asset";
        private const string CLUB_PATH = "Assets/_Project/Settings/Combat/Weapons/TrollClub.asset";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const string BEHAVIOUR_PATH = "Assets/_Project/Settings/Mobs/Behaviours/TrollBehaviour.asset";
        private const string PATHS_PATH = "Assets/_Project/Settings/Mobs/Paths/TrollPaths.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string TROLL_DEPENDENCY = "зависимость контента тролля";

        private const int TYPICAL_WIDTH = 3;
        private const int TYPICAL_HEIGHT = 4;

        /// <summary>Чуть уже трёх блоков: тело проходит в проём шириной три блока.</summary>
        private const float MOVEMENT_RADIUS = 1.45f;

        /// <summary>На арт-воксель ниже модели в четыре блока, как у игрока: проходит под потолком в четыре блока.</summary>
        private const float MOVEMENT_HEIGHT = 3.9375f;

        private const float MOVE_SPEED = 4f;
        private const float STEP_HEIGHT = 2f;
        private const float NO_JUMP = 0f;
        private const float MAX_TURN_DEGREES_PER_SECOND = 150f;
        private const float PERSONAL_SPACE_RADIUS = 1.8f;
        private const float MAX_HEALTH = 2000f;
        private const float HEAD_DAMAGE_MULTIPLIER = 1.5f;
        private const int PACK_ATTACK_LIMIT = 1;
        private const float STRIKE_REACH = 4.5f;
        private const float STRIKE_LEAD_SHARE = 0.7f;
        private const int STRIKE_MAX_LEAD_TICKS = 15;
        private const int FALL_BLOCKS = 3;

        // Коробки в позе покоя: толстый корпус над короткими ногами и маленькая голова над ним.
        private static readonly BodyBox _torsoBox = new BodyBox(new float3(0f, 1.95f, 0.05f), new float3(2.5f, 2.4f, 2f));
        private static readonly BodyBox _headBox = new BodyBox(new float3(0f, 3.5f, 0.35f), new float3(0.8f, 0.8f, 0.8f));

        public static void Create(MobSettings settings, MobVisualCatalog visuals)
        {
            CombatActionDefinition strike = RequireStrike();
            CreatureWeaponDefinition club = RequireClub();
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_PATH, TROLL_DEPENDENCY);
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH);

            if (species == null)
            {
                species = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                species.WithTypicalBox(TYPICAL_WIDTH, TYPICAL_HEIGHT)
                    .WithFaction(MobFaction.Creatures)
                    .WithPackAttackLimit(PACK_ATTACK_LIMIT)
                    .WithMaxTurnDegreesPerSecond(MAX_TURN_DEGREES_PER_SECOND)
                    .WithHeadDamageMultiplier(HEAD_DAMAGE_MULTIPLIER);
                species.ApplyBodyForAuthoring(MOVEMENT_RADIUS, MOVEMENT_HEIGHT);
                species.ApplyMovementForAuthoring(MOVE_SPEED, STEP_HEIGHT);
                species.ApplyJumpSpeedForAuthoring(NO_JUMP);
                species.ApplyCanSwimForAuthoring(false);
                species.ApplyPersonalSpaceForAuthoring(PERSONAL_SPACE_RADIUS);
                species.ApplyMaxHealthForAuthoring(MAX_HEALTH);
                species.ApplyHitboxForAuthoring(_torsoBox, _headBox);
                MobAttackOption attack = MobAttackOption.Create(strike, STRIKE_REACH)
                    .WithIsReachChecked()
                    .WithLead(STRIKE_LEAD_SHARE, STRIKE_MAX_LEAD_TICKS);
                species.ApplyAttacksForAuthoring(attack);
                AssetDatabase.CreateAsset(species, SPECIES_PATH);
            }

            MobBehaviourDefinition behaviour = AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(BEHAVIOUR_PATH);

            if (behaviour == null)
            {
                behaviour = MobBehaviourDefaults.CreateBrute(MobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions));
                AssetDatabase.CreateAsset(behaviour, BEHAVIOUR_PATH);
            }

            species.ApplyForAuthoring(SPECIES_ID, SPECIES_NAME);
            species.ApplyBehaviourForAuthoring(behaviour);
            species.ApplyPathSettingsForAuthoring(LoadOrCreatePaths());
            settings.AddDebugOnlySpeciesForAuthoring(species);

            CreatureSpecies body = TrollContentBuilder.Create();
            MobWeaponVisual clubVisual = TrollContentBuilder.CreateClubVisual(club);
            TrollContentBuilder.CreateStrikePose(strike);
            visuals.ApplyVisualForAuthoring(species, body, clubVisual).ApplyHealthBarForAuthoring(TrollContentBuilder.HealthBar);

            EditorUtility.SetDirty(species);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(visuals);
            AssetDatabase.SaveAssetIfDirty(species);
            AssetDatabase.SaveAssetIfDirty(settings);
            AssetDatabase.SaveAssetIfDirty(visuals);
        }

        private static CombatActionDefinition RequireStrike()
        {
            CombatActionDefinition strike = ContentAssetStore.LoadRequired<CombatActionDefinition>(STRIKE_PATH, TROLL_DEPENDENCY);
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_PATH, TROLL_DEPENDENCY);

            if (catalog.Definitions.ActionById(strike.Id) != strike)
                throw new InvalidOperationException("Add TrollOverheadStrike to the combat catalog before creating the troll.");

            return strike;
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
