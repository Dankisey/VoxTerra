using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Navigation;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Связывает готовую модель гоблина с дальним поведением, общим луком и боевым каталогом.</summary>
    public static class GoblinGameplayContentBuilder
    {
        /// <summary>Выстрел начинается в полосе стрельбы кирпича; дальше неё таблица не пускает.</summary>
        private const float SHOT_REACH = 16f;

        private const ushort SPECIES_ID = 3;
        private const ushort SHOT_ID = 302;
        private const ushort BOW_ID = 2;
        private const int TYPICAL_WIDTH = 1;
        private const int TYPICAL_HEIGHT = 2;
        private const int PACK_ATTACK_LIMIT = 2;
        private const float MOVEMENT_RADIUS = 0.28f;
        private const float MOVEMENT_HEIGHT = 1.32f;
        private const float SWIMMING_HITBOX_PIVOT_HEIGHT = 1.1f;
        // Коробки гоблина сняты с модели в позе покоя: торс и череп с рылом, без ушей.
        private static readonly BodyBox _torsoBox = new BodyBox(new float3(0f, 0.63f, 0f), new float3(0.36f, 0.54f, 0.36f));
        private static readonly BodyBox _headBox = new BodyBox(new float3(0f, 1.08f, 0.045f), new float3(0.54f, 0.54f, 0.54f));
        private const float ATTACK_WAIT_DISTANCE = 12f;
        private const float ATTACK_APPROACH_DISTANCE = 18f;
        private const int CLIMB_BLOCKS = 6;
        private const string PATHS_PATH = "Assets/_Project/Settings/Mobs/Paths/GoblinPaths.asset";
        private const string GOBLIN_DEPENDENCY = "зависимость контента гоблина";
        private const string SPECIES_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string BEHAVIOUR_PATH = "Assets/_Project/Settings/Mobs/Behaviours/GoblinArcherBehaviour.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string WEAPONS_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";

        public static void Create(MobSettings settings, MobVisualCatalog visuals, MobPathSettings paths)
        {
            RequireDependencies();
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_PATH, GOBLIN_DEPENDENCY);
            CombatActionDefinition shot = catalog.Definitions.ActionById(SHOT_ID);
            BowWeaponDefinition bow = catalog.Definitions.BowWeaponById(BOW_ID);

            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(SPECIES_PATH);

            if (species == null)
            {
                species = ScriptableObject.CreateInstance<MobSpeciesDefinition>();
                species.WithTypicalBox(TYPICAL_WIDTH, TYPICAL_HEIGHT).WithFaction(MobFaction.Creatures).WithPackAttackLimit(PACK_ATTACK_LIMIT);
                species.ApplyBodyForAuthoring(MOVEMENT_RADIUS, MOVEMENT_HEIGHT);
                species.ApplyHitboxForAuthoring(_torsoBox, _headBox);
                species.ApplyAttackDistancesForAuthoring(ATTACK_WAIT_DISTANCE, ATTACK_APPROACH_DISTANCE);
                AssetDatabase.CreateAsset(species, SPECIES_PATH);
            }

            MobBehaviourDefinition behaviour = AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(BEHAVIOUR_PATH);

            if (behaviour == null)
            {
                behaviour = MobBehaviourDefaults.CreateArcher(MobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions));
                AssetDatabase.CreateAsset(behaviour, BEHAVIOUR_PATH);
            }

            species.ApplyForAuthoring(SPECIES_ID, "Goblin Archer");
            species.ApplyAttacksForAuthoring(MobAttackOption.Create(shot, SHOT_REACH));
            species.ApplySwimmingHitboxForAuthoring(SWIMMING_HITBOX_PIVOT_HEIGHT);
            species.ApplyBehaviourForAuthoring(behaviour);
            species.ApplyPathSettingsForAuthoring(LoadOrCreatePaths(paths));
            CreatureSpecies body = GoblinContentBuilder.Create();
            MobWeaponVisual bowVisual = GoblinContentBuilder.CreateBowVisual(ContentAssetStore.LoadRequired<WeaponVisualCatalog>(WEAPONS_PATH, GOBLIN_DEPENDENCY), bow);
            visuals.ApplyVisualForAuthoring(species, body, bowVisual);
            settings.AddSpeciesForAuthoring(species);
            AddPlayerRelationIfMissing(settings, species.Faction);
            ActionPresentationCatalog presentation = ContentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, GOBLIN_DEPENDENCY);

            if (presentation.TryGetPose(bow.Shot, out BowAnimation bowDraw) == false)
                throw new InvalidOperationException("The existing bow needs its procedural BowAnimation.");

            presentation.ApplyPoseForAuthoring(shot, bowDraw);
            EditorUtility.SetDirty(species);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(visuals);
            EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssetIfDirty(species);
            AssetDatabase.SaveAssetIfDirty(settings);
            AssetDatabase.SaveAssetIfDirty(visuals);
            AssetDatabase.SaveAssetIfDirty(presentation);
        }

        public static void RequireDependencies()
        {
            CombatCatalog catalog = ContentAssetStore.LoadRequired<CombatCatalog>(COMBAT_PATH, GOBLIN_DEPENDENCY);
            CombatActionDefinition shot = catalog.Definitions.ActionById(SHOT_ID);
            BowWeaponDefinition bow = catalog.Definitions.BowWeaponById(BOW_ID);

            if (shot == null || bow == null)
                throw new InvalidOperationException("Rebuild combat content before creating the goblin archer.");

            WeaponVisualCatalog weapons = ContentAssetStore.LoadRequired<WeaponVisualCatalog>(WEAPONS_PATH, GOBLIN_DEPENDENCY);
            ActionPresentationCatalog presentation = ContentAssetStore.LoadRequired<ActionPresentationCatalog>(PRESENTATION_PATH, GOBLIN_DEPENDENCY);

            if (presentation.TryGetPose(bow.Shot, out BowAnimation _) == false)
                throw new InvalidOperationException("The existing bow needs its procedural BowAnimation.");

            bool needsBehaviour = AssetDatabase.LoadAssetAtPath<MobBehaviourDefinition>(BEHAVIOUR_PATH) == null;
            bool isMissingShield = needsBehaviour && MobBehaviourDefaults.FindReturnHomeShield(catalog.Definitions) == null;

            if (isMissingShield)
                throw new InvalidOperationException("Rebuild combat content before creating the goblin behaviour.");

            GoblinContentBuilder.RequireDependencies();
            GoblinContentBuilder.RequireBowModel(weapons, bow);
        }

        private static void AddPlayerRelationIfMissing(MobSettings settings, MobFaction faction)
        {
            if (faction == MobFaction.Players)
                return;

            foreach (MobFactionPair pair in settings.FactionRelations)
            {
                bool isExplicit = pair != null && pair.IsBetween(faction, MobFaction.Players);

                if (isExplicit)
                    return;
            }

            List<MobFactionPair> relations = new(settings.FactionRelations);
            relations.Add(MobFactionPair.Create(faction, MobFaction.Players).WithRelation(MobFactionRelation.Hostile));
            settings.ApplyFactionsForAuthoring(new List<MobFactionSettings>(settings.Factions), relations);
        }

        private static MobPathSettings LoadOrCreatePaths(MobPathSettings template)
        {
            MobPathSettings paths = AssetDatabase.LoadAssetAtPath<MobPathSettings>(PATHS_PATH);

            if (paths != null)
                return paths;

            PathAgent source = template.ToAgent(MOVEMENT_RADIUS, MOVEMENT_HEIGHT, 1f);
            paths = ScriptableObject.CreateInstance<MobPathSettings>();
            paths.ApplyMovesForAuthoring(source.FallBlocks, source.JumpBlocks, CLIMB_BLOCKS);
            paths.ApplyCostsForAuthoring(source.Costs);
            AssetDatabase.CreateAsset(paths, PATHS_PATH);

            return paths;
        }
    }
}
