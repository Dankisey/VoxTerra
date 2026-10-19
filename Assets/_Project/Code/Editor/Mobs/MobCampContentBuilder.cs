using System;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using UnityEditor;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Собирает составы лагерей и список бродячих из уже созданных видов.</summary>
    /// <remarks>
    /// Числа ставятся только новому ассету; подобранные в инспекторе потом не переписываются.
    /// Бродячие заполняются, только пока их список пуст; отладочные ссылки — только пустые. Копейщик дописывается
    /// в строки гоблинов и в бродячих, если его там нет: строки гоблинов — лучники и копейщики поровну.
    /// </remarks>
    public static class MobCampContentBuilder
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
        private const string CAMP_DEPENDENCY = "вид для составов лагерей; сначала его сборщик";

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

        public static void Create(MobSettings settings)
        {
            MobSpeciesDefinition wolf = ContentAssetStore.LoadRequired<MobSpeciesDefinition>(WOLF_PATH, CAMP_DEPENDENCY);
            MobSpeciesDefinition bat = ContentAssetStore.LoadRequired<MobSpeciesDefinition>(BAT_PATH, CAMP_DEPENDENCY);
            MobSpeciesDefinition archer = ContentAssetStore.LoadRequired<MobSpeciesDefinition>(GOBLIN_ARCHER_PATH, CAMP_DEPENDENCY);
            MobSpeciesDefinition spearman = ContentAssetStore.LoadRequired<MobSpeciesDefinition>(GOBLIN_SPEARMAN_PATH, CAMP_DEPENDENCY);
            MobSpeciesDefinition troll = ContentAssetStore.LoadRequired<MobSpeciesDefinition>(TROLL_PATH, CAMP_DEPENDENCY);
            ContentAssetStore.EnsureFolder(CAMPS_FOLDER);

            MobCampDefinition wolves = LoadOrCreate(WOLVES_PATH, () => MobCampDefinition
                .Create(MobCampGroup.Create(WOLF_COUNT_MIN, WOLF_COUNT_MAX, MobSpeciesChance.Create(wolf)))
                .WithWeight(COMMON_CAMP_WEIGHT)
                .WithAttackBudget(WOLF_BUDGET)
            );
            MobCampDefinition bats = LoadOrCreate(BATS_PATH, () => MobCampDefinition
                .Create(MobCampGroup.Create(BAT_COUNT_MIN, BAT_COUNT_MAX, MobSpeciesChance.Create(bat)))
                .WithWeight(COMMON_CAMP_WEIGHT)
                .WithAttackBudget(BAT_BUDGET)
            );
            MobCampDefinition goblins = LoadOrCreate(GOBLINS_PATH, () => MobCampDefinition
                .Create(MobCampGroup.Create(GOBLIN_COUNT_MIN, GOBLIN_COUNT_MAX, MobSpeciesChance.Create(archer)))
                .WithWeight(COMMON_CAMP_WEIGHT)
                .WithAttackBudget(GOBLIN_BUDGET)
            );
            MobCampDefinition gang = LoadOrCreate(GOBLIN_GANG_PATH, () => MobCampDefinition
                .Create(MobCampGroup.Create(GANG_GOBLIN_COUNT_MIN, GANG_GOBLIN_COUNT_MAX, MobSpeciesChance.Create(archer)))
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
                spawning.WithWanderers(MobSpeciesChance.Create(wolf), MobSpeciesChance.Create(bat), MobSpeciesChance.Create(archer));

            spawning.AddWandererIfMissingForAuthoring(MobSpeciesChance.Create(spearman));
            MobSpeciesDefinition largeSpecies = settings.DebugLargeSpecies != null ? settings.DebugLargeSpecies : troll;
            MobCampDefinition debugCamp = settings.DebugCamp != null ? settings.DebugCamp : gang;
            MobSpeciesDefinition debugGoblin = settings.DebugGoblinSpecies != null ? settings.DebugGoblinSpecies : spearman;
            settings.SetDebugSpawnsForAuthoring(debugGoblin, largeSpecies, debugCamp);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private static void AddToGoblinLines(MobCampDefinition camp, MobSpeciesDefinition spearman)
        {
            foreach (MobCampGroup group in camp.Groups)
                group?.AddSpeciesIfMissingForAuthoring(MobSpeciesChance.Create(spearman));

            EditorUtility.SetDirty(camp);
            AssetDatabase.SaveAssetIfDirty(camp);
        }

        private static MobCampDefinition LoadOrCreate(string path, Func<MobCampDefinition> create)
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
