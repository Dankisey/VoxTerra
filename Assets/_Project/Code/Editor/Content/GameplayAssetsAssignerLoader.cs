using System;
using System.Reflection;
using _Project.Code.EntryPoint.Content;
using UnityEditor;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Content
{
    public sealed class GameplayAssetsAssignerLoader
    {
        private readonly AddressablesContentMenu _addressablesContentMenu = new AddressablesContentMenu();
        private readonly ContentAuthoringGuard _contentAuthoringGuard = new ContentAuthoringGuard();
        public GameplayAssetsAssigner LoadRequired(params string[] fieldNames)
        {
            _contentAuthoringGuard.RequireEditMode();
            GameplayAssets assets = AssetDatabase.LoadAssetAtPath<GameplayAssets>(AddressablesContentMenu.ROOT_PATH);
            if (assets == null)
                throw new InvalidOperationException("GameplayAssets is missing. Run VoxTerra > Content > Configure Addressables first.");
            _addressablesContentMenu.RequireConfiguredContent();
            GameplayAssetsAssigner assigner = new GameplayAssetsAssigner(new SerializedObject(assets));
            try
            {
                foreach (string fieldName in fieldNames)
                    assigner.RequireField(fieldName);
                return assigner;
            }
            catch
            {
                assigner.Dispose();
                throw;
            }
        }
    }
}
