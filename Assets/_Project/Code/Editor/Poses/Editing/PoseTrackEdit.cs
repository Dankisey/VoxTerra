using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Poses.Editing
{
    /// <summary>Правит исходную дорожку через сериализацию редактора: числовые поля и рукоятки используют один объект с Undo.</summary>
    public sealed class PoseTrackEdit : IDisposable
    {
        private readonly SerializedObject _source;

        public PoseTrackEdit(PoseTrack track)
        {
            _source = new SerializedObject(track);
        }

        public SerializedObject Source => _source;

        public bool CanRestoreSaved => string.IsNullOrEmpty(AssetDatabase.GetAssetPath(_source.targetObject)) == false;

        public SerializedProperty PhaseAt(int phase)
        {
            return _source.FindProperty("_phases").GetArrayElementAtIndex(phase);
        }

        public SerializedProperty PartAt(int phase, int part)
        {
            return PhaseAt(phase).FindPropertyRelative("_parts").GetArrayElementAtIndex(part);
        }

        public void Update()
        {
            _source.Update();
        }

        public bool Apply()
        {
            return _source.ApplyModifiedProperties();
        }

        public void Dispose()
        {
            _source.Dispose();
        }

        public void SetVector(int phase, int part, string key, string field, Vector3 value)
        {
            Update();
            SerializedProperty property = PartAt(phase, part);

            if (string.IsNullOrEmpty(key) == false)
                property = property.FindPropertyRelative(key);

            property.FindPropertyRelative(field).vector3Value = value;
            Apply();
        }

        /// <summary>Возвращает весь ассет к последней записи на диске; несохранённый вариант остаётся в Undo.</summary>
        public bool TryRestoreSaved()
        {
            if (CanRestoreSaved == false)
                return false;

            Object track = _source.targetObject;
            string path = AssetDatabase.GetAssetPath(track);
            Object[] savedObjects = InternalEditorUtility.LoadSerializedFileAndForget(path);

            try
            {
                foreach (Object saved in savedObjects)
                {
                    if (saved is not PoseTrack)
                        continue;

                    Undo.RegisterCompleteObjectUndo(track, "Restore saved pose track");
                    EditorUtility.CopySerialized(saved, track);
                    EditorUtility.SetDirty(track);
                    Update();

                    return true;
                }

                Debug.LogError("Saved pose track could not be loaded: " + path, track);

                return false;
            }
            finally
            {
                foreach (Object saved in savedObjects)
                    Object.DestroyImmediate(saved);
            }
        }

        public static bool HasPoint(PosePart part)
        {
            return part != PosePart.Torso && part != PosePart.Head;
        }

        public static bool IsFoot(PosePart part)
        {
            return part == PosePart.LeftFoot || part == PosePart.RightFoot;
        }

        public static bool IsHand(PosePart part)
        {
            return part == PosePart.LeftHand || part == PosePart.RightHand || part == PosePart.WeaponHand || part == PosePart.FreeHand;
        }
    }
}
