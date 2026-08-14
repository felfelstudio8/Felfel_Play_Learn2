using UnityEditor;
using UnityEngine;

namespace Felfel.EditorTools
{
    /// <summary>
    /// The single menu item the owner runs once after cloning: Felfel -> Compose All.
    ///
    /// It builds and SAVES every ScriptableObject, prefab, TMP font asset and scene as real
    /// project assets. It is idempotent - running it again updates in place and never
    /// duplicates - and it is design-time only.
    ///
    /// After one run and a commit, the repository contains real authored assets, and nothing
    /// persistent is ever constructed at runtime.
    /// </summary>
    public static class ComposeAll
    {
        [MenuItem("Felfel/Compose All", priority = 0)]
        public static void Run()
        {
            if (!EditorUtility.DisplayDialog(
                    "Felfel — Compose All",
                    "This builds every ScriptableObject, prefab, font asset and scene for Felfel.\n\n" +
                    "It is safe to run more than once: existing assets are updated in place.\n\n" +
                    "Any unsaved scene changes will be lost.",
                    "Compose", "Cancel"))
                return;

            try
            {
                AssetDatabase.StartAssetEditing();

                EditorUtility.DisplayProgressBar("Felfel", "Preparing folders…", 0.05f);
                FelfelPaths.EnsureFolders();

                EditorUtility.DisplayProgressBar("Felfel", "TextMeshPro essentials…", 0.12f);
                FontComposer.EnsureTmpEssentials();

                EditorUtility.DisplayProgressBar("Felfel", "Arabic font assets…", 0.25f);
                FontComposer.ComposeFonts();

                EditorUtility.DisplayProgressBar("Felfel", "Content (localization, banks, world map)…", 0.45f);
                ContentComposer.ComposeAll();

                EditorUtility.DisplayProgressBar("Felfel", "Prefabs (characters, targets, VFX)…", 0.62f);
                PrefabComposer.ComposeAll();

                EditorUtility.DisplayProgressBar("Felfel", "Sprite atlases…", 0.72f);
                AtlasComposer.ComposeAll();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            try
            {
                // Scenes are composed outside the batched asset editing block, because scene
                // saving needs the asset database to be live.
                EditorUtility.DisplayProgressBar("Felfel", "Scenes…", 0.85f);
                SceneComposer.ComposeAll();

                EditorUtility.DisplayProgressBar("Felfel", "Project settings…", 0.95f);
                ProjectSettingsComposer.Apply();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log("[Felfel] Compose All finished. Open Assets/Felfel/Scenes/00_Boot.unity and press Play.");
            EditorUtility.DisplayDialog("Felfel — Compose All",
                "Done.\n\nOpen Assets/Felfel/Scenes/00_Boot.unity and press Play.\n\n" +
                "Then run Felfel → Validate Content to check the round banks.", "OK");
        }

        [MenuItem("Felfel/Compose Scenes Only", priority = 1)]
        public static void ScenesOnly()
        {
            SceneComposer.ComposeAll();
            AssetDatabase.SaveAssets();
            Debug.Log("[Felfel] Scenes recomposed.");
        }
    }
}
