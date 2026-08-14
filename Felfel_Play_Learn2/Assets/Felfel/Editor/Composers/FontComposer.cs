using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace Felfel.EditorTools
{
    /// <summary>
    /// Generates the TMP font assets for Arabic.
    ///
    /// Two things here are load-bearing for "no glyph boxes anywhere":
    ///
    ///  1. The character set covers Arabic (U+0600-06FF), Presentation Forms-B (U+FE70-FEFF),
    ///     Arabic-Indic digits, and basic Latin. ArabicShaper emits base code points for
    ///     isolated forms and presentation forms for joined ones, so BOTH ranges must be in the
    ///     atlas or a joined letter renders as tofu.
    ///  2. Noto Naskh Arabic is wired as Cairo's fallback. Cairo ships no isolated presentation
    ///     forms and no harakat forms; Noto has the complete block, so the pair covers
    ///     everything the shaper can produce.
    /// </summary>
    public static class FontComposer
    {
        private const string CairoPath = FelfelPaths.Fonts + "/Cairo-Variable.ttf";
        private const string NotoPath = FelfelPaths.Fonts + "/NotoNaskhArabic-Variable.ttf";
        private const string CairoAsset = FelfelPaths.Fonts + "/Cairo_TMP.asset";
        private const string NotoAsset = FelfelPaths.Fonts + "/NotoNaskh_TMP.asset";

        /// <summary>
        /// Unicode ranges the atlas must contain. Written as a TMP character sequence string.
        /// </summary>
        private const string CharacterRanges =
            "32-126," +          // basic Latin, for developer-facing and English strings
            "1536-1791," +       // U+0600-06FF Arabic, including ٠-٩ Arabic-Indic digits
            "64336-65023," +     // U+FB50-FDFF Presentation Forms-A (lam-alef and ligatures)
            "65136-65279";       // U+FE70-FEFF Presentation Forms-B (joined letter forms)

        /// <summary>
        /// TextMeshPro refuses to work until its essential resources exist. Importing them here
        /// means a fresh clone plus one Compose All never shows the TMP import dialog.
        /// </summary>
        public static void EnsureTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset") != null)
                return;

            // The importer lives in an internal editor type, so it is invoked reflectively.
            // If the API moves in a future TMP version this fails loudly rather than silently
            // producing a project full of tofu.
            System.Type t = System.Type.GetType("TMPro.TMP_PackageResourceImporter, Unity.TextMeshPro.Editor");
            if (t == null) t = System.Type.GetType("TMPro.TMP_PackageResourceImporter, Unity.TextMeshPro-Editor");

            if (t != null)
            {
                MethodInfo m = t.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static);
                if (m != null)
                {
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 3) m.Invoke(null, new object[] { true, false, false });
                    else if (ps.Length == 0) m.Invoke(null, null);
                    AssetDatabase.Refresh();
                    Debug.Log("[Felfel] Imported TextMeshPro essential resources.");
                    return;
                }
            }

            Debug.LogWarning("[Felfel] Could not auto-import TextMeshPro essentials. " +
                             "Run Window > TextMeshPro > Import TMP Essential Resources once, then Compose All again.");
        }

        public static void ComposeFonts()
        {
            TMP_FontAsset noto = BuildFontAsset(NotoPath, NotoAsset, 1024);
            TMP_FontAsset cairo = BuildFontAsset(CairoPath, CairoAsset, 1024);

            // Cairo is the child-facing face; Noto covers anything Cairo lacks so tofu is
            // impossible even if a future string uses a form Cairo does not ship.
            if (cairo != null && noto != null)
            {
                if (cairo.fallbackFontAssetTable == null)
                    cairo.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                if (!cairo.fallbackFontAssetTable.Contains(noto))
                {
                    cairo.fallbackFontAssetTable.Add(noto);
                    EditorUtility.SetDirty(cairo);
                }
            }

            if (cairo != null)
            {
                TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(
                    "Assets/TextMesh Pro/Resources/TMP Settings.asset");
                if (settings != null)
                {
                    SerializedObject so = new SerializedObject(settings);
                    SerializedProperty def = so.FindProperty("m_defaultFontAsset");
                    if (def != null)
                    {
                        def.objectReferenceValue = cairo;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static TMP_FontAsset BuildFontAsset(string ttfPath, string assetPath, int atlasSize)
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            Font source = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (source == null)
            {
                Debug.LogError("[Felfel] Font not found: " + ttfPath);
                return null;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(
                source,
                90,                                  // sampling point size
                9,                                   // padding
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                atlasSize, atlasSize,
                AtlasPopulationMode.Dynamic,         // dynamic so a missing glyph is added, not dropped
                true);

            if (asset == null)
            {
                Debug.LogError("[Felfel] Failed to create TMP font asset for " + ttfPath);
                return null;
            }

            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(asset, assetPath);

            // The atlas texture and material are sub-assets of the font asset.
            if (asset.atlasTextures != null && asset.atlasTextures.Length > 0 && asset.atlasTextures[0] != null)
            {
                asset.atlasTextures[0].name = asset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            }
            if (asset.material != null)
            {
                asset.material.name = asset.name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            // Pre-populate the atlas with the ranges the shaper can emit, so first display of a
            // string does not stall while glyphs are rasterized.
            asset.TryAddCharacters(CharacterRanges);

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[Felfel] Created TMP font asset: " + assetPath);
            return asset;
        }
    }
}
