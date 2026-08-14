using UnityEditor;
using UnityEngine;

namespace Felfel.EditorTools
{
    /// <summary>
    /// Enforces import settings for the approved art library.
    ///
    /// This exists because all 103 .meta files arrived at Unity defaults - textureType Default,
    /// spriteMode None - which means not one of them would import as a usable Sprite. Fixing
    /// that centrally is both correct and reproducible: a fresh clone imports identically
    /// without anyone touching 103 meta files by hand.
    /// </summary>
    public class FelfelAssetPostprocessor : AssetPostprocessor
    {
        private const string SpriteRoot = "Assets/Felfel/Art/Sprites/";
        private const float PixelsPerUnit = 100f;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SpriteRoot)) return;

            TextureImporter importer = (TextureImporter)assetImporter;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;

            // 2D art at a fixed camera distance gains nothing from mipmaps and loses crispness.
            importer.mipmapEnabled = false;

            // Full-rect for anything that gets scaled or faded as a whole; tight meshes can clip
            // a soft glow's edges, which is exactly what the VFX and character art rely on.
            importer.spriteMeshType = SpriteMeshType.FullRect;
            importer.spriteExtrude = 1;

            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            importer.maxTextureSize = MaxSizeFor(file);

            TextureImporterPlatformSettings android = new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = importer.maxTextureSize,
                format = TextureImporterFormat.ASTC_6x6,
                compressionQuality = 50,
                textureCompression = TextureImporterCompression.Compressed,
            };
            importer.SetPlatformTextureSettings(android);
        }

        /// <summary>
        /// Backdrops need their full resolution; a 200 px UI icon does not. Keeping the small
        /// art small is most of what keeps the APK lean.
        /// </summary>
        private static int MaxSizeFor(string fileName)
        {
            if (fileName.StartsWith("bg_") || fileName.StartsWith("keyart_")) return 2048;
            if (fileName.StartsWith("map_district_") || fileName.StartsWith("sheet_")) return 1024;
            if (fileName.StartsWith("char_") || fileName.StartsWith("seed_")) return 1024;
            if (fileName.StartsWith("ui_") || fileName.StartsWith("vfx_")) return 512;
            return 512;   // props
        }

        /// <summary>Fonts must not be compressed into unreadable Arabic.</summary>
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Felfel/Audio/")) return;

            AudioImporter importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;

            bool isMusic = assetPath.Contains("/Music/");
            s.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = isMusic ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.quality = isMusic ? 0.7f : 1f;

            importer.defaultSampleSettings = s;
            importer.forceToMono = !isMusic;
        }
    }
}
