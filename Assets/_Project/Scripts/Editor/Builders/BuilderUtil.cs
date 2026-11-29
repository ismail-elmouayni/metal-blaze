using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MetalSlugX.EditorTools
{
    /// <summary>Shared helpers for the idempotent builders: load-or-create, field assignment via SerializedObject, logging.</summary>
    public static class BuilderUtil
    {
        public static int Errors { get; private set; }

        public static void ResetErrors() => Errors = 0;

        public static void Log(string message) => Debug.Log("[MetalBlitz] " + message);

        public static void Error(string message)
        {
            Errors++;
            Debug.LogError("[MetalBlitz] " + message);
        }

        public static void EnsureFolder(string assetFolder)
        {
            assetFolder = assetFolder.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) return;
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetFolder));
        }

        /// <summary>Loads the asset at path or creates a new one (never duplicates).</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            Log("created " + path);
            return created;
        }

        public static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        public static SerializedProperty Prop(SerializedObject so, string field)
        {
            var p = so.FindProperty(field);
            if (p == null) Error($"{so.targetObject.GetType().Name}.{field} not found");
            return p;
        }

        public static void SetInt(Object target, string field, int v) => Apply(target, field, p => p.intValue = v);
        public static void SetFloat(Object target, string field, float v) => Apply(target, field, p => p.floatValue = v);
        public static void SetBool(Object target, string field, bool v) => Apply(target, field, p => p.boolValue = v);
        public static void SetString(Object target, string field, string v) => Apply(target, field, p => p.stringValue = v);
        public static void SetVector2(Object target, string field, Vector2 v) => Apply(target, field, p => p.vector2Value = v);
        public static void SetEnum(Object target, string field, int index) => Apply(target, field, p => p.enumValueIndex = index);
        public static void SetMask(Object target, string field, int mask) => Apply(target, field, p => p.intValue = mask);
        public static void SetRef(Object target, string field, Object value) => Apply(target, field, p => p.objectReferenceValue = value);

        public static void SetRefArray(Object target, string field, IList<Object> values)
        {
            Apply(target, field, p =>
            {
                p.arraySize = values.Count;
                for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            });
        }

        /// <summary>Sets a nested relative property, e.g. SetRelativeRef(so, "entries", 0, "prefab", obj).</summary>
        public static void SetArrayElementRef(Object target, string field, int index, string sub, Object value)
        {
            Apply(target, field, p =>
            {
                var element = p.GetArrayElementAtIndex(index);
                var s = element.FindPropertyRelative(sub);
                if (s == null) { Error($"{field}[].{sub} not found"); return; }
                s.objectReferenceValue = value;
            });
        }

        public static void SetArrayElementInt(Object target, string field, int index, string sub, int value)
        {
            Apply(target, field, p =>
            {
                var s = p.GetArrayElementAtIndex(index).FindPropertyRelative(sub);
                if (s == null) { Error($"{field}[].{sub} not found"); return; }
                s.intValue = value;
            });
        }

        public static void SetArraySize(Object target, string field, int size) => Apply(target, field, p => p.arraySize = size);

        public static void Apply(Object target, string field, System.Action<SerializedProperty> set)
        {
            if (target == null) { Error("Apply on null target for " + field); return; }
            var so = new SerializedObject(target);
            var p = Prop(so, field);
            if (p == null) return;
            set(p);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        public static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }

        public static void Save() => AssetDatabase.SaveAssets();
    }
}
