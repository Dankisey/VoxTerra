using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Server.Features.Players;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Client.Presentation.Characters.Stage;
using UnityEngine;
using UnityEngine.UIElements;

namespace _Project.Code.EntryPoint.Content
{
    [CreateAssetMenu(menuName = "VoxTerra/Content/Gameplay Assets")]
    public sealed class GameplayAssets : ScriptableObject
    {
        public const string ADDRESS = "configs/gameplay";
        public const string CONFIG_LABEL = "configs";
        public const string SCENE_ADDRESS = "scenes/gameplay";
        public const string BOOTSTRAP_SCENE = "Bootstrap";
        internal const string WORLD_SETTINGS_FIELD = nameof(_worldSettings);
        internal const string TERRAIN_SETTINGS_FIELD = nameof(_terrainSettings);
        internal const string MOVEMENT_SETTINGS_FIELD = nameof(_movementSettings);
        internal const string PLAYER_SETTINGS_FIELD = nameof(_playerSettings);
        internal const string SPAWN_SETTINGS_FIELD = nameof(_spawnSettings);
        internal const string COMBAT_CATALOG_FIELD = nameof(_combatCatalog);
        internal const string CHARACTER_CATALOG_FIELD = nameof(_characterCatalog);
        internal const string WEAPON_VISUAL_CATALOG_FIELD = nameof(_weaponVisualCatalog);
        internal const string ACTION_PRESENTATION_CATALOG_FIELD = nameof(_actionPresentationCatalog);
        internal const string COMBAT_VISUAL_CATALOG_FIELD = nameof(_combatVisualCatalog);
        internal const string CHARACTER_MATERIAL_FIELD = nameof(_characterMaterial);
        internal const string AREA_MATERIAL_FIELD = nameof(_areaMaterial);
        internal const string OUTLINE_MATERIAL_FIELD = nameof(_outlineMaterial);
        internal const string CHARACTER_ANIMATION_FIELD = nameof(_characterAnimation);
        internal const string CAMERA_SETTINGS_FIELD = nameof(_cameraSettings);
        internal const string MOB_SETTINGS_FIELD = nameof(_mobSettings);
        internal const string MOB_VISUAL_CATALOG_FIELD = nameof(_mobVisualCatalog);
        internal const string PATH_SEARCH_SETTINGS_FIELD = nameof(_pathSearchSettings);
        internal const string CHARACTER_RIG_FIELD = nameof(_characterRig);
        internal const string CHARACTER_STAGE_FIELD = nameof(_characterStage);
        internal const string PANEL_SETTINGS_FIELD = nameof(_panelSettings);
        internal const string GAMEPLAY_MENUS_LAYOUT_FIELD = nameof(_gameplayMenusLayout);

        [SerializeField] private WorldSettings _worldSettings;
        [SerializeField] private TerrainSettings _terrainSettings;
        [SerializeField] private MovementSettings _movementSettings;
        [SerializeField] private PlayerSettings _playerSettings;
        [SerializeField] private SpawnSettings _spawnSettings;
        [SerializeField] private CombatCatalog _combatCatalog;
        [SerializeField] private CharacterPartCatalog _characterCatalog;
        [SerializeField] private WeaponVisualCatalog _weaponVisualCatalog;
        [SerializeField] private ActionPresentationCatalog _actionPresentationCatalog;
        [SerializeField] private CombatVisualCatalog _combatVisualCatalog;
        [SerializeField] private Material _characterMaterial;
        [SerializeField] private Material _areaMaterial;
        [SerializeField] private Material _outlineMaterial;
        [SerializeField] private CharacterAnimationSettings _characterAnimation;
        [SerializeField] private CameraSettings _cameraSettings;
        [SerializeField] private MobSettings _mobSettings;
        [SerializeField] private MobVisualCatalog _mobVisualCatalog;
        [SerializeField] private PathSearchSettings _pathSearchSettings;
        [SerializeField] private CreatureRigDefinition _characterRig;
        [SerializeField] private CharacterStageSettings _characterStage;
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private VisualTreeAsset _gameplayMenusLayout;

        public WorldSettings WorldSettings => _worldSettings;
        public TerrainSettings TerrainSettings => _terrainSettings;
        public MovementSettings MovementSettings => _movementSettings;
        public PlayerSettings PlayerSettings => _playerSettings;
        public SpawnSettings SpawnSettings => _spawnSettings;
        public CombatCatalog CombatCatalog => _combatCatalog;
        public CharacterPartCatalog CharacterCatalog => _characterCatalog;
        public WeaponVisualCatalog WeaponVisualCatalog => _weaponVisualCatalog;
        public ActionPresentationCatalog ActionPresentationCatalog => _actionPresentationCatalog;
        public CombatVisualCatalog CombatVisualCatalog => _combatVisualCatalog;
        public Material CharacterMaterial => _characterMaterial;
        public Material AreaMaterial => _areaMaterial;
        public Material OutlineMaterial => _outlineMaterial;
        public CharacterAnimationSettings CharacterAnimation => _characterAnimation;
        public CameraSettings CameraSettings => _cameraSettings;
        public MobSettings MobSettings => _mobSettings;
        public MobVisualCatalog MobVisualCatalog => _mobVisualCatalog;
        public PathSearchSettings PathSearchSettings => _pathSearchSettings;
        public CreatureRigDefinition CharacterRig => _characterRig;
        public CharacterStageSettings CharacterStage => _characterStage;
        public PanelSettings PanelSettings => _panelSettings;
        public VisualTreeAsset GameplayMenusLayout => _gameplayMenusLayout;
    }
}
