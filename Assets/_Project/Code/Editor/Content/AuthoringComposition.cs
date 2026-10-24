using _Project.Code.EntryPoint.Installers;
using Zenject;
using _Project.Code.Editor;
using _Project.Code.Editor.Build;
using _Project.Code.Editor.Combat;
using _Project.Code.Editor.Creatures;
using _Project.Code.Editor.Mobs;
using _Project.Code.Editor.Net;
using _Project.Code.Editor.Poses.Editing;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Editor.Vox;

namespace _Project.Code.Editor.Content
{
    public sealed class AuthoringComposition
    {
        private readonly DiContainer _container = new DiContainer();
        public AuthoringComposition()
        {
            SharedCalculatorsInstaller.Install(_container);
#if !UNITY_SERVER
            ClientCalculatorsInstaller.Install(_container);
#endif
            ServerCalculatorsInstaller.Install(_container);
            _container.Bind<PlayerBuild>().AsSingle();
            _container.Bind<CameraSettingsAssetMenu>().AsSingle();
            _container.Bind<CombatAuthoringMenu>().AsSingle();
            _container.Bind<CombatCatalogAssetMenu>().AsSingle();
            _container.Bind<CombatIdSpaceReader>().AsSingle();
            _container.Bind<AddressablesContentMenu>().AsSingle();
            _container.Bind<ContentAssetStore>().AsSingle();
            _container.Bind<ContentAuthoringGuard>().AsSingle();
            _container.Bind<GameplayAssetsAssignerLoader>().AsSingle();
            _container.Bind<GeneratedAssetLabel>().AsSingle();
            _container.Bind<GuidReferenceFinder>().AsSingle();
            _container.Bind<PlayModeStartScene>().AsSingle();
            _container.Bind<CreatureArtAssets>().AsSingle();
            _container.Bind<WerewolfContentMenu>().AsSingle();
            _container.Bind<EntitasInspectorStyleAliases>().AsSingle();
            _container.Bind<GoblinCarriedTrack>().AsSingle();
            _container.Bind<GoblinContentBuilder>().AsSingle();
            _container.Bind<GoblinGameplayContentBuilder>().AsSingle();
            _container.Bind<GoblinSpearTracks>().AsSingle();
            _container.Bind<GoblinSpearmanContentBuilder>().AsSingle();
            _container.Bind<GoblinSpearmanGaitSettings>().AsSingle();
            _container.Bind<GoblinVoxelParts>().AsSingle();
            _container.Bind<MobBehaviourDefaults>().AsSingle();
            _container.Bind<MobCampContentBuilder>().AsSingle();
            _container.Bind<MobContentMenu>().AsSingle();
            _container.Bind<TrollActionPresentationBuilder>().AsSingle();
            _container.Bind<TrollContentBuilder>().AsSingle();
            _container.Bind<TrollGaitSettings>().AsSingle();
            _container.Bind<TrollGameplayContentBuilder>().AsSingle();
            _container.Bind<TrollMoveTracks>().AsSingle();
            _container.Bind<TrollPoseParts>().AsSingle();
            _container.Bind<TrollRoarTrack>().AsSingle();
            _container.Bind<TrollStrikeTrack>().AsSingle();
            _container.Bind<TrollThrowTracks>().AsSingle();
            _container.Bind<TrollVoxelParts>().AsSingle();
            _container.Bind<EntityReplicatorMenu>().AsSingle();
            _container.Bind<FishNetPrefabAuthoring>().AsSingle();
            _container.Bind<PosePartCapabilities>().AsSingle();
            _container.Bind<PoseTrackPreviewWindowOpener>().AsSingle();
            _container.Bind<MobStandBodies>().AsSingle();
            _container.Bind<VoxByteReader>().AsSingle();
            _container.Bind<VoxChunkReader>().AsSingle();
            _container.Bind<VoxMeshBuilder>().AsSingle();
            _container.Bind<VoxParser>().AsSingle();
            _container.Bind<VoxSizeCalculator>().AsSingle();
        }

        public T AddComponent<T>(UnityEngine.GameObject owner)
            where T : UnityEngine.Component
        {
            T component = owner.AddComponent<T>();
            _container.Inject(component);
            return component;
        }

        public DiContainer Container => _container;

        public T Get<T>()
        {
            return _container.HasBinding<T>() ? _container.Resolve<T>() : _container.Instantiate<T>();
        }
    }
}
