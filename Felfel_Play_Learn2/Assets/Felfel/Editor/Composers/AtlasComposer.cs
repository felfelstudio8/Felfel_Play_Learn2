using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Felfel.EditorTools
{
    /// <summary>
    /// One sprite atlas per scene, so a gameplay frame stays inside the draw-call budget.
    ///
    /// Grouping is by name prefix, which is exactly what the approved library's naming contract
    /// already encodes: prop_ng_* belongs to Number Garden, ui_* is shared, and so on.
    /// Backdrops stay out of atlases - a 2048 backdrop would blow the atlas page on its own.
    /// </summary>
    public static class AtlasComposer
    {
        private class Group
        {
            public string Name;
            public string[] Prefixes;
            public Group(string name, params string[] prefixes) { Name = name; Prefixes = prefixes; }
        }

        private static readonly Group[] Groups =
        {
            new Group("Atlas_Shared_UI",     "ui_", "vfx_"),
            new Group("Atlas_Characters",    "char_"),
            new Group("Atlas_NumberGarden",  "prop_ng_"),
            new Group("Atlas_ShapeHouse",    "prop_sh_"),
            new Group("Atlas_StarGoal",      "prop_sg_"),
            new Group("Atlas_HomeWorld",     "map_", "seed_"),
        };

        public static void ComposeAll()
        {
            FelfelPaths.EnsureFolder(FelfelPaths.Atlases);

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { FelfelPaths.Sprites });
            List<string> paths = new List<string>(guids.Length);
            for (int i = 0; i < guids.Length; i++) paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));

            for (int g = 0; g < Groups.Length; g++)
            {
                Group group = Groups[g];
                string atlasPath = FelfelPaths.Atlases + "/" + group.Name + ".spriteatlasv2";

                SpriteAtlasAsset asset = null;
                if (System.IO.File.Exists(atlasPath))
                {
                    SpriteAtlasAsset[] loaded = SpriteAtlasAsset.Load(atlasPath);
                    if (loaded != null && loaded.Length > 0) asset = loaded[0];
                }
                if (asset == null) asset = new SpriteAtlasAsset();

                SpriteAtlasPackingSettings packing = new SpriteAtlasPackingSettings
                {
                    enableRotation = false,
                    enableTightPacking = false,
                    padding = 4,
                };
                asset.SetPackingSettings(packing);

                SpriteAtlasTextureSettings texture = new SpriteAtlasTextureSettings
                {
                    generateMipMaps = false,
                    filterMode = FilterMode.Bilinear,
                    sRGB = true,
                };
                asset.SetTextureSettings(texture);

                TextureImporterPlatformSettings android = new TextureImporterPlatformSettings
                {
                    name = "Android",
                    overridden = true,
                    maxTextureSize = 2048,
                    format = TextureImporterFormat.ASTC_6x6,
                    textureCompression = TextureImporterCompression.Compressed,
                };
                asset.SetPlatformSettings(android);

                List<Object> members = new List<Object>();
                for (int i = 0; i < paths.Count; i++)
                {
                    string file = System.IO.Path.GetFileNameWithoutExtension(paths[i]);
                    if (!MatchesAny(file, group.Prefixes)) continue;
                    // Reference art and backdrops never go into a gameplay atlas.
                    if (file.StartsWith("bg_") || file.StartsWith("keyart_") || file.StartsWith("sheet_")) continue;

                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                    if (sprite != null) members.Add(sprite);
                }

                if (members.Count == 0) continue;

                asset.Remove(asset.GetMasterAtlas() != null ? new Object[0] : new Object[0]);
                asset.Add(members.ToArray());

                SpriteAtlasAsset.Save(asset, atlasPath);
            }

            AssetDatabase.Refresh();
        }

        private static bool MatchesAny(string file, string[] prefixes)
        {
            for (int i = 0; i < prefixes.Length; i++)
                if (file.StartsWith(prefixes[i])) return true;
            return false;
        }
    }
}
