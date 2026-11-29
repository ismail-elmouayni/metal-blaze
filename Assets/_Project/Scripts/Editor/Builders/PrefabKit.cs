using MetalSlugX.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MetalSlugX.EditorTools
{
    /// <summary>Small helpers shared by the prefab and scene builders.</summary>
    public static class PrefabKit
    {
        public const string Prefabs = "Assets/_Project/Prefabs/";
        public const string Sprites = "Assets/_Project/Art/Sprites/";
        public const string Data = DataAssetBuilder.Root;

        public static T Asset<T>(string rel) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Data + rel + ".asset");
        public static T Ev<T>(string name) where T : Object => Asset<T>("Events/EVT_" + name);
        public static T Cue<T>(string name) where T : Object => Asset<T>("Audio/Cues/" + name);
        public static T Prefab<T>(string rel) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Prefabs + rel + ".prefab");

        public static AnimatorController Controller(string name) =>
            AssetDatabase.LoadAssetAtPath<AnimatorController>($"{AnimatorBuilder.Folder}/{name}.controller");

        /// <summary>First sprite found inside a (possibly sliced) texture under Art/Sprites, or null.</summary>
        public static Sprite Spr(string rel)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Sprites + rel))
                if (o is Sprite s) return s;
            return null;
        }

        public static Sprite Box() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        public static Sprite Dot() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        public static GameObject Child(GameObject parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            return go;
        }

        public static SpriteRenderer SpriteChild(GameObject parent, string name, Sprite sprite, Color color, Vector2 size, string sortingLayer, Vector3 pos = default)
        {
            var go = Child(parent, name, pos);
            var sr = go.AddComponent<SpriteRenderer>();
            bool placeholder = sprite == null;
            sr.sprite = placeholder ? Box() : sprite;
            sr.color = placeholder ? color : Color.white;
            if (placeholder) go.transform.localScale = new Vector3(size.x, size.y, 1f);
            sr.sortingLayerName = sortingLayer;
            return sr;
        }

        public static GameObject Save(GameObject go, string rel)
        {
            string path = rel.StartsWith("Assets/") ? rel : Prefabs + rel + ".prefab";
            BuilderUtil.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            BuilderUtil.Log("prefab " + path);
            return saved;
        }

        public static PhysicsMaterial2D NoFriction()
        {
            const string path = Data + "Physics/NoFriction.physicsMaterial2D";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(Data + "Physics");
                mat = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(mat, path);
                BuilderUtil.Log("created " + path);
            }
            if (mat == null) BuilderUtil.Error("NoFriction material could not be created at " + path);
            return mat;
        }
    }
}
