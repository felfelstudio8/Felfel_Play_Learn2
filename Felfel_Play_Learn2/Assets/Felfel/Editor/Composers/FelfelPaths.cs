using System.IO;
using UnityEditor;
using UnityEngine;

namespace Felfel.EditorTools
{
    /// <summary>
    /// Shared paths and asset helpers for the composers.
    ///
    /// The composers are the bridge that exists because this project was authored without a
    /// running Unity Editor: rather than hand-writing scene YAML with cross-asset GUID
    /// references (defect-prone and forbidden as a primary method), the whole project is built
    /// once by real Editor API calls and saved as genuine assets.
    ///
    /// Every composer is IDEMPOTENT: running Compose All twice updates in place and never
    /// duplicates. They are design-time only - nothing here runs at runtime.
    /// </summary>
    public static class FelfelPaths
    {
        public const string Root = "Assets/Felfel";
        public const string Sprites = Root + "/Art/Sprites";
        public const string Atlases = Root + "/Art/Atlases";
        public const string Fonts = Root + "/Art/Fonts";
        public const string Prefabs = Root + "/Prefabs";
        public const string Scenes = Root + "/Scenes";
        public const string Data = Root + "/ScriptableObjects";
        public const string Audio = Root + "/Audio";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        public static void EnsureFolders()
        {
            EnsureFolder(Atlases);
            EnsureFolder(Prefabs + "/Characters");
            EnsureFolder(Prefabs + "/World");
            EnsureFolder(Prefabs + "/ChoiceTargets");
            EnsureFolder(Prefabs + "/VFX");
            EnsureFolder(Prefabs + "/UI");
            EnsureFolder(Scenes);
            EnsureFolder(Data);
            EnsureFolder(Data + "/Rounds");
            EnsureFolder(Audio);
        }

        /// <summary>Load an approved sprite by its contract file name (no extension).</summary>
        public static Sprite Sprite(string name)
        {
            string path = Sprites + "/" + name + ".png";
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null)
                Debug.LogWarning("[Felfel] Sprite not found (is it imported as a Sprite?): " + path);
            return s;
        }

        /// <summary>
        /// Create or update a ScriptableObject asset in place. Reusing the existing instance
        /// keeps its GUID stable, so references from scenes and prefabs survive a re-compose.
        /// </summary>
        public static T Upsert<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        /// <summary>Find or create a child GameObject by name, so composing twice is safe.</summary>
        public static GameObject Child(GameObject parent, string name)
        {
            Transform t = parent.transform.Find(name);
            if (t != null) return t.gameObject;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        public static T Ensure<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        /// <summary>A SpriteRenderer child at a given depth, built from an approved sprite.</summary>
        public static SpriteRenderer SpriteChild(GameObject parent, string name, string spriteName,
                                                 int sortingOrder, Vector3 localPos, float scale = 1f)
        {
            GameObject go = Child(parent, name);
            SpriteRenderer sr = Ensure<SpriteRenderer>(go);
            if (!string.IsNullOrEmpty(spriteName)) sr.sprite = Sprite(spriteName);
            sr.sortingOrder = sortingOrder;
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * scale;
            return sr;
        }
    }
}
