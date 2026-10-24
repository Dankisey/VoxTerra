using System;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using UnityEditor;

namespace _Project.Code.Editor.Mobs
{
    public sealed class MobCampContentBuilder
    {
        private const string CAMPS_FOLDER = "Assets/_Project/Settings/Mobs/Camps";
        private const string WOLVES_PATH = CAMPS_FOLDER + "/Wolves.asset";
        private const string BATS_PATH = CAMPS_FOLDER + "/Bats.asset";
        private const string GOBLINS_PATH = CAMPS_FOLDER + "/Goblins.asset";
        private const string GOBLIN_GANG_PATH = CAMPS_FOLDER + "/GoblinGang.asset";
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const string GOBLIN_ARCHER_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string GOBLIN_SPEARMAN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinSpearman.asset";
        private const string TROLL_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const string CAMP_DEPENDENCY = "species for camp groups; run its builder first";

        private const int COMMON_CAMP_WEIGHT = 3;
        private const int GANG_WEIGHT = 1;
        private const int WOLF_COUNT_MIN = 6;
        private const int WOLF_COUNT_MAX = 8;
        private const int WOLF_BUDGET = 3;
        private const int BAT_COUNT_MIN = 6;
        private const int BAT_COUNT_MAX = 8;
        private const int BAT_BUDGET = 5;
        private const int GOBLIN_COUNT_MIN = 5;
        private const int GOBLIN_COUNT_MAX = 7;
        private const int GOBLIN_BUDGET = 2;
        private const int GANG_GOBLIN_COUNT_MIN = 4;
        private const int GANG_GOBLIN_COUNT_MAX = 6;
        private const int GANG_BUDGET = 3;
        private const float GANG_LEADER_CHANCE = 1f;
        private readonly MobCampDefinition.MobCampDefinitionCreator _campCreator = new MobCampDefinition.MobCampDefinitionCreator();
        private readonly ContentAssetStore _contentAssetStore = new ContentAssetStore();
        public void Create(MobSettings settings)
        {
            MobSpeciesDefinition wolf = _contentAssetStore.LoadRequired<MobSpeciesDefinition>(WOLF_PATH, CAMP_DEPENDENCY);
            MobSpeciesDefinition bat = _contentAssetStore.LoadRequired<MobSpeciesDefinition>(BAT_PATH, CAMP_DEPENDENCY);
            MobSpeciesDefinition archer = _contentAssetStore.LoadRequired<MobSpeciesDefinition>(GOBLIN_ARCHER_PATH, CAMP_DEPENDENCY);
            MobSpeciesDefinition spearman = _contentAssetStore.LoadRequired<MobSpeciesDefinition>(GOBLIN_SPEARMAN_PATH, CAMP_DEPENDENCY);
            MobSpeciesDefinition troll = _contentAssetStore.LoadRequired<MobSpeciesDefinition>(TROLL_PATH, CAMP_DEPENDENCY);
            _contentAssetStore.EnsureFolder(CAMPS_FOLDER);

            MobCampDefinition wolves = LoadOrCreate(WOLVES_PATH, () => _campCreator.Create(new MobCampGroup(WOLF_COUNT_MIN, WOLF_COUNT_MAX, new MobSpeciesChance(wolf)))
                .WithWeight(COMMON_CAMP_WEIGHT)
                .WithAttackBudget(WOLF_BUDGET)
            );
            MobCampDefinition bats = LoadOrCreate(BATS_PATH, () => _campCreator.Create(new MobCampGroup(BAT_COUNT_MIN, BAT_COUNT_MAX, new MobSpeciesChance(bat)))
                .WithWeight(COMMON_CAMP_WEIGHT)
                .WithAttackBudget(BAT_BUDGET)
            );
            MobCampDefinition goblins = LoadOrCreate(GOBLINS_PATH, () => _campCreator.Create(new MobCampGroup(GOBLIN_COUNT_MIN, GOBLIN_COUNT_MAX, new MobSpeciesChance(archer)))
                .WithWeight(COMMON_CAMP_WEIGHT)
                .WithAttackBudget(GOBLIN_BUDGET)
            );
            MobCampDefinition gang = LoadOrCreate(GOBLIN_GANG_PATH, () => _campCreator.Create(new MobCampGroup(GANG_GOBLIN_COUNT_MIN, GANG_GOBLIN_COUNT_MAX, new MobSpeciesChance(archer)))
                .WithWeight(GANG_WEIGHT)
                .WithAttackBudget(GANG_BUDGET)
                .WithLeader(troll, GANG_LEADER_CHANCE)
            );

            AddToGoblinLines(goblins, spearman);
            AddToGoblinLines(gang, spearman);
            MobSpawnSettings spawning = settings.Spawning;
            spawning.AddCampForAuthoring(wolves);
            spawning.AddCampForAuthoring(bats);
            spawning.AddCampForAuthoring(goblins);
            spawning.AddCampForAuthoring(gang);

            if (spawning.Wanderers.Count == 0)
                spawning.WithWanderers(new MobSpeciesChance(wolf), new MobSpeciesChance(bat), new MobSpeciesChance(archer));

            spawning.AddWandererIfMissingForAuthoring(new MobSpeciesChance(spearman));
            MobSpeciesDefinition largeSpecies = settings.DebugLargeSpecies != null ? settings.DebugLargeSpecies : troll;
            MobCampDefinition debugCamp = settings.DebugCamp != null ? settings.DebugCamp : gang;
            MobSpeciesDefinition debugGoblin = settings.DebugGoblinSpecies != null ? settings.DebugGoblinSpecies : spearman;
            settings.SetDebugSpawnsForAuthoring(debugGoblin, largeSpecies, debugCamp);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private void AddToGoblinLines(MobCampDefinition camp, MobSpeciesDefinition spearman)
        {
            foreach (MobCampGroup group in camp.Groups)
                group?.AddSpeciesIfMissingForAuthoring(new MobSpeciesChance(spearman));

            EditorUtility.SetDirty(camp);
            AssetDatabase.SaveAssetIfDirty(camp);
        }

        private MobCampDefinition LoadOrCreate(string path, Func<MobCampDefinition> create)
        {
            MobCampDefinition camp = AssetDatabase.LoadAssetAtPath<MobCampDefinition>(path);

            if (camp != null)
                return camp;

            camp = create();
            AssetDatabase.CreateAsset(camp, path);

            return camp;
        }
    }
}
