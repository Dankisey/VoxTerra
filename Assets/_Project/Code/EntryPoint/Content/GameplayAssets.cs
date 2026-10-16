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
using UnityEngine;

namespace _Project.Code.EntryPoint.Content
{
    /// <summary>Корень контента сцены: все зависимости загружаются до сборки её контейнера.</summary>
    [CreateAssetMenu(menuName = "CubePG/Content/Gameplay Assets")]
    public sealed class GameplayAssets : ScriptableObject
    {
        public const string ADDRESS = "configs/gameplay";
        public const string CONFIG_LABEL = "configs";
        public const string SCENE_ADDRESS = "scenes/gameplay";
        public const string BOOTSTRAP_SCENE = "Bootstrap";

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
        [SerializeField] private CreatureDebugSettings _creatureDebugSettings;
        [SerializeField] private MobSettings _mobSettings;
        [SerializeField] private MobVisualCatalog _mobVisualCatalog;
        [SerializeField] private PathSearchSettings _pathSearchSettings;
        [SerializeField] private CreatureRigDefinition _characterRig;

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
        public CreatureDebugSettings CreatureDebugSettings => _creatureDebugSettings;
        public MobSettings MobSettings => _mobSettings;
        public MobVisualCatalog MobVisualCatalog => _mobVisualCatalog;
        public PathSearchSettings PathSearchSettings => _pathSearchSettings;
        public CreatureRigDefinition CharacterRig => _characterRig;
    }
}
