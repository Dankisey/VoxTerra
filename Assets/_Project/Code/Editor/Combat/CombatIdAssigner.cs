using System.Collections.Generic;
using _Project.Code.Shared.Combat.Definitions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Combat
{
    /// <summary>Выдаёт номер новому определению или копии, сохраняя номера уже зарегистрированных ассетов.</summary>
    public sealed class CombatIdAssigner
    {
        private readonly CombatIdRegistry _registry;
        private readonly CombatDefinitionAssets _assets;

        public CombatIdAssigner(CombatIdRegistry registry, CombatDefinitionAssets assets)
        {
            _registry = registry;
            _assets = assets;
        }

        public bool TryAssign(CombatDefinition definition, out ushort id, out string error)
        {
            id = 0;
            List<string> errors = new List<string>();

            if (_registry == null || _registry.TryValidate(errors) == false)
            {
                error = "Combat ID Registry is missing or invalid. " + string.Join("\n", errors);

                return false;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                error = "Stop Play Mode before assigning combat IDs.";

                return false;
            }

            string path = AssetDatabase.GetAssetPath(definition);
            bool isSavedDefinition = definition != null && AssetDatabase.IsMainAsset(definition);

            if (isSavedDefinition == false)
            {
                error = "Select a saved combat definition asset.";

                return false;
            }

            string guid = AssetDatabase.AssetPathToGUID(path);
            CombatIdSpace space = CombatDefinitionAssets.SpaceOf(definition);

            // Восстановление известного владельца не зависит от других отменённых назначений.
            if (_registry.TryFindAsset(guid, out CombatIdRegistry.Reservation reservation))
            {
                id = reservation.Id;

                if (_registry.TryReserve(space, id, guid, out error) == false)
                    return false;

                ApplyId(definition, id);

                return true;
            }

            CombatIdRegistry planned = Object.Instantiate(_registry);
            planned.name = _registry.name;

            try
            {
                if (TryReserveOtherAssets(planned, definition, out error) == false)
                    return false;

                if (TryPlanId(planned, definition, space, guid, out id, out error) == false)
                    return false;

                // Резерв сохраняется раньше ID и не участвует в Undo: отмена создания не освобождает номер.
                EditorUtility.CopySerialized(planned, _registry);
                EditorUtility.SetDirty(_registry);
                AssetDatabase.SaveAssetIfDirty(_registry);

                ApplyId(definition, id);

                return true;
            }
            finally
            {
                Object.DestroyImmediate(planned);
            }
        }

        private void ApplyId(CombatDefinition definition, ushort id)
        {
            if (definition.Id == id)
                return;

            Undo.RecordObject(definition, "Assign combat ID");
            using SerializedObject serialized = new SerializedObject(definition);
            serialized.FindProperty("_id").intValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(definition);
        }

        private bool TryReserveOtherAssets(CombatIdRegistry planned, CombatDefinition selected, out string error)
        {
            foreach (CombatDefinition definition in _assets.ReadAll())
            {
                bool isSkipped = definition == selected || definition.Id == 0;

                if (isSkipped)
                    continue;

                string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(definition));
                CombatIdSpace space = CombatDefinitionAssets.SpaceOf(definition);

                if (planned.TryFindAsset(guid, out _))
                {
                    if (planned.TryReserve(space, definition.Id, guid, out error) == false)
                        return false;
                }
                else if (planned.IsReserved(space, definition.Id) == false)
                {
                    planned.TryReserve(space, definition.Id, guid, out _);
                }
            }

            error = null;

            return true;
        }

        private bool TryPlanId(
            CombatIdRegistry planned,
            CombatDefinition definition,
            CombatIdSpace space,
            string guid,
            out ushort id,
            out string error
        )
        {
            id = definition.Id;

            bool needsNewId = id == 0 || planned.IsReserved(space, id);

            if (needsNewId && planned.TryFindFree(space, out id) == false)
            {
                error = $"All IDs in {space} are already reserved.";

                return false;
            }

            return planned.TryReserve(space, id, guid, out error);
        }
    }
}
